using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    public sealed partial class CustomPcBuildKitAuthorityTests
    {
        [TestCase("reservation-revision", false)]
        [TestCase("unit-cost", false)]
        [TestCase("unit-cost", true)]
        [TestCase("duplicate-item", false)]
        [TestCase("duplicate-reservation", true)]
        public void QuoteRefusesAlteredReservationAndFrozenCostWithoutChangingInventory(string field, bool paid)
        {
            var fixture = CreateSettlementFixture();
            if (paid) Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var source = fixture.Quality.Session;
            var quote = fixture.Quality.WorkOrder.SourceQuote;
            var inventoryBytes = source.Inventory.CaptureSnapshot().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(source.Catalog, inventoryBytes).Value;
            var visits = CustomerVisitAuthority.RestoreSnapshot(source.Catalog, source.CustomerVisits.CaptureSnapshot().Value).Value;
            var original = source.CustomPcQuotes.CaptureSnapshot().Value;
            var bytes = (byte[])original.Clone();

            if (field == "reservation-revision")
            {
                int offset = EndOfUniqueId(bytes, quote.InventoryClaimId.Value);
                bytes[offset] ^= 1;
            }
            else if (field == "unit-cost")
            {
                // In schema 1 the reservation ID is followed by component, cable, then currency and cost.
                int offset = EndOfUniqueId(bytes, quote.Lines[0].ReservationId.Value);
                using (var stream = new MemoryStream(bytes, true))
                using (var reader = new BinaryReader(stream))
                {
                    stream.Position = offset + sizeof(int) * 2;
                    var currency = reader.ReadBytes(reader.ReadInt32());
                    Assert.That(System.Text.Encoding.ASCII.GetString(currency), Is.EqualTo(quote.Lines[0].UnitCost.CurrencyCode));
                    int costOffset = (int)stream.Position;
                    Assert.That(reader.ReadInt64(), Is.EqualTo(quote.Lines[0].UnitCost.MinorUnits));
                    bytes[costOffset] ^= 1;
                }
            }
            else
            {
                string first = field == "duplicate-item" ? quote.Lines[0].ItemId.Value : quote.Lines[0].ReservationId.Value;
                string second = field == "duplicate-item" ? quote.Lines[1].ItemId.Value : quote.Lines[1].ReservationId.Value;
                int secondEnd = EndOfUniqueId(bytes, second);
                int start = secondEnd - second.Length - sizeof(int);
                using (var stream = new MemoryStream())
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write(bytes, 0, start);
                    writer.Write(first.Length);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes(first));
                    writer.Write(bytes, secondEnd, bytes.Length - secondEnd);
                    bytes = stream.ToArray();
                }
            }

            var bad = CustomPcQuoteAuthority.RestoreSnapshot(source.Catalog, source.Components, inventory, visits.Consultations, bytes);
            Assert.That(bad.IsFailure, Is.True, field);
            Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(inventoryBytes.CopyBytes()));
            Assert.That(source.CustomPcQuotes.CaptureSnapshot().Value, Is.EqualTo(original));
        }

        private static int EndOfUniqueId(byte[] bytes, string id)
        {
            var encoded = System.Text.Encoding.ASCII.GetBytes(id);
            int found = -1;
            for (int i = sizeof(int); i + encoded.Length <= bytes.Length; i++)
            {
                if (bytes[i - 4] != encoded.Length || bytes[i - 3] != 0 || bytes[i - 2] != 0 || bytes[i - 1] != 0)
                    continue;
                if (!encoded.SequenceEqual(new ArraySegment<byte>(bytes, i, encoded.Length))) continue;
                Assert.That(found, Is.EqualTo(-1), "Duplicate fixture identity " + id);
                found = i + encoded.Length;
            }
            Assert.That(found, Is.GreaterThan(0), id);
            return found;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QuoteRestoresFromDiskAgainstTheSameLoadedConsultationAndExactLiveOrConsumedInventory(bool paid)
        {
            var fixture = CreateSettlementFixture();
            if (paid) Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var source = fixture.Quality.Session;
            var oldQuote = fixture.Quality.WorkOrder.SourceQuote;
            var sections = new[]
            {
                new SaveSection("actors", CustomerVisitAuthority.SnapshotVersion, source.CustomerVisits.CaptureSnapshot().Value),
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, source.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("pc-quotes", CustomPcQuoteAuthority.SnapshotVersion, source.CustomPcQuotes.CaptureSnapshot().Value)
            };
            var contract = new SaveContract(1, new string('a',64), new string('b',64), sections.Select(s => s.Schema).ToArray());
            var slot = Guid.NewGuid();
            var file = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1, contract.BuildFingerprint, contract.CatalogFingerprint, sections);
            var directory = Path.Combine(Path.GetTempPath(), "pse-quote-save-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AtomicSaveStore(directory, contract);
                Assert.That(store.Write(file, default).IsSuccess, Is.True);
                var payloads = store.Read(slot).Value.Snapshot.Sections.ToDictionary(section => section.Schema.Id, section => section.CopyPayload());
                var inventory = InventoryAuthority.RestoreSnapshot(source.Catalog, new InventorySnapshot(payloads["inventory"])).Value;
                var visits = CustomerVisitAuthority.RestoreSnapshot(source.Catalog, payloads["actors"]).Value;
                var result = CustomPcQuoteAuthority.RestoreSnapshot(source.Catalog, source.Components, inventory, visits.Consultations, payloads["pc-quotes"]);
                Assert.That(result.IsSuccess, Is.True, result.Error.Code);
                var quotes = result.Value;
                Assert.That(quotes.TryGetQuote(oldQuote.Id, out var saved), Is.True);
                Assert.That(quotes.TryGetQuoteForRequest(saved.Request.Id, out var byRequest), Is.True);
                Assert.That(saved, Is.SameAs(byRequest));
                Assert.That(saved, Is.Not.SameAs(oldQuote));
                Assert.That(saved.TotalPrice, Is.EqualTo(oldQuote.TotalPrice));
                Assert.That(visits.Consultations.TryGetConsultation(saved.Request.Consultation.Id, out var meeting), Is.True);
                Assert.That(saved.Request.Consultation, Is.SameAs(meeting));
                Assert.That(saved.Request.Consultation, Is.Not.SameAs(oldQuote.Request.Consultation));
                Assert.That(quotes.TryGetOwnedReservationSetHistory(saved, out var access), Is.True);
                Assert.That(access.Owner, Is.SameAs(inventory));
                Assert.That(quotes.TryGetOwnedReservationSet(saved, out _), Is.EqualTo(!paid));
                Assert.That(quotes.TryGetOwnedReservationSetHistory(oldQuote, out _), Is.False);
                Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
                Assert.That(CustomPcWorkOrderAuthority.Create(quotes, source.WorkbenchContainerId).Error,
                    Is.EqualTo(CustomPcWorkOrderFailures.PublisherAlreadyRegistered));
                Assert.That(quotes.CaptureSnapshot().Value, Is.EqualTo(payloads["pc-quotes"]));
                var drafts = saved.Lines.Select(line => CustomPcQuoteLineDraft.Create(line.LineId, line.ProductId, line.ItemId,
                    line.ReservationId, line.UnitPrice).Value).ToArray();
                long inventoryRevision = inventory.Revision;
                Assert.That(quotes.CreateQuoteAndReserve(saved.Id, saved.Request.Id, saved.InventoryClaimId, drafts, saved.QuotedAt).IsSuccess, Is.True);
                Assert.That(inventory.Revision, Is.EqualTo(inventoryRevision));
                Assert.That(quotes.Revision, Is.EqualTo(source.CustomPcQuotes.Revision));
                Assert.That(quotes.ValidateInvariants().IsSuccess, Is.True);
                Assert.That(CustomPcQuoteAuthority.RestoreSnapshot(source.Catalog, source.Components, source.Inventory, visits.Consultations, payloads["pc-quotes"]).IsFailure, Is.True);
                Assert.That(CustomPcQuoteAuthority.RestoreSnapshot(source.Catalog, source.Components, inventory, source.CustomerConsultations, payloads["pc-quotes"]).IsFailure, Is.True);
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }
    }
}
