using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    public sealed partial class CustomPcBuildKitAuthorityTests
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void WorkTicketReloadsFromDiskWithLiveOrConsumedParts(bool paid, bool reuseBench)
        {
            var fixture = CreateSettlementFixture();
            if (paid) Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var session = fixture.Quality.Session;
            var order = fixture.Quality.WorkOrder;
            var nextOperation = StableId<CustomPcBuildKitOperationIdScope>.Parse("order-save.next-board");
            var nextOrder = reuseBench ? IssueSecondJob(session, order.SourceQuote) : null;
            if (nextOrder != null)
            {
                var pickup = session.CustomPcBuildKit.PickupCanonicalMotherboard(nextOperation, nextOrder);
                Assert.That(pickup.IsSuccess, Is.True, pickup.Error.Code);
            }
            var parts = new[]
            {
                new SaveSection("visits", 1, session.CustomerVisits.CaptureSnapshot().Value),
                new SaveSection("inventory", InventorySnapshot.SchemaVersion, session.Inventory.CaptureSnapshot().Value.CopyBytes()),
                new SaveSection("quotes", 1, session.CustomPcQuotes.CaptureSnapshot().Value),
                new SaveSection("orders", 1, session.CustomPcWorkOrders.CaptureSnapshot().Value),
                new SaveSection("kit", 1, session.CustomPcBuildKit.CaptureSnapshot().Value)
            };
            var contract = new SaveContract(1, new string('a', 64), new string('b', 64), parts.Select(p => p.Schema).ToArray());
            var slot = Guid.NewGuid();
            var snapshot = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1, contract.BuildFingerprint, contract.CatalogFingerprint, parts);
            var directory = Path.Combine(Path.GetTempPath(), "pcshop-order-save-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AtomicSaveStore(directory, contract);
                Assert.That(store.Write(snapshot, default).IsSuccess, Is.True);
                var bytes = store.Read(slot).Value.Snapshot.Sections.ToDictionary(part => part.Schema.Id, part => part.CopyPayload());
                var visits = CustomerVisitAuthority.RestoreSnapshot(session.Catalog, bytes["visits"]).Value;
                var inventory = InventoryAuthority.RestoreSnapshot(session.Catalog, new InventorySnapshot(bytes["inventory"])).Value;
                var quotes = CustomPcQuoteAuthority.RestoreSnapshot(session.Catalog, session.Components, inventory,
                    visits.Consultations, bytes["quotes"]).Value;
                var loaded = CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bytes["orders"] });
                Assert.That(loaded.IsSuccess, Is.True, loaded.Error.Code);
                var bench = loaded.Value[order.WorkbenchContainerId];
                Assert.That(bench.Authority.TryGetWorkTicket(order.WorkTicketId, out var ticket), Is.True);
                Assert.That(bench.Authority.TryGetWorkOrder(order.Id, out var saved), Is.True);
                Assert.That(ticket.BuildOrder, Is.SameAs(saved));
                Assert.That(quotes.TryGetQuote(order.SourceQuoteId, out var quote), Is.True);
                Assert.That(saved.SourceQuote, Is.SameAs(quote));
                Assert.That(bench.Authority.HasTerminalConsumption(saved), Is.EqualTo(paid));
                Assert.That(bench.Authority.HasHistoricalSerializedLines(order), Is.False);
                if (reuseBench)
                {
                    var damaged = (byte[])bytes["kit"].Clone();
                    damaged[damaged.Length - 1] ^= 1;
                    Assert.That(GarageStockFlowSession.RestoreBuildKit(bench.Authority, damaged).IsFailure, Is.True);
                    Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
                }
                var restoredKit = GarageStockFlowSession.RestoreBuildKit(bench.Authority, bytes["kit"]);
                Assert.That(restoredKit.IsSuccess, Is.True, restoredKit.Error.Code);
                var kit = restoredKit.Value;
                var operation = session.PrototypeMotherboardAssemblyHandoffOperationId;
                Assert.That(kit.TryGetAssemblyHandoff(operation, out var handoff), Is.True);
                Assert.That(handoff.BuildOrder, Is.SameAs(saved));
                var beforeReplay = kit.Revision;
                var released = kit.ReleaseCanonicalMotherboardForAssembly(operation, saved, saved.WorkbenchContainerId,
                    kit.Revision, inventory.Revision);
                Assert.That(released.IsSuccess, Is.True, released.Error.Code);
                Assert.That(released.Value, Is.SameAs(handoff));
                Assert.That(kit.Revision, Is.EqualTo(beforeReplay));
                Assert.That(kit.CaptureSnapshot().Value, Is.EqualTo(bytes["kit"]));
                var replay = bench.Authority.Issue(bench.IssueAccess, order.Id, order.WorkTicketId, order.OperationId, quote, order.IssuedAt);
                Assert.That(replay.IsSuccess, Is.True, replay.Error.Code);
                Assert.That(replay.Value.WorkTicket, Is.SameAs(ticket));
                Assert.That(bench.Authority.Issue(bench.IssueAccess, order.Id, order.WorkTicketId, order.OperationId,
                    order.SourceQuote, order.IssuedAt).IsFailure, Is.True);
                Assert.That(bench.Authority.CaptureSnapshot().Value, Is.EqualTo(bytes["orders"]));
                Assert.That(inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(bytes["inventory"]));
                Assert.That(quotes.CaptureSnapshot().Value, Is.EqualTo(bytes["quotes"]));
                if (reuseBench)
                {
                    Assert.That(bench.Authority.TryGetWorkOrder(nextOrder.Id, out var savedNextOrder), Is.True);
                    Assert.That(kit.TryGetReceipt(nextOperation, out var held), Is.True);
                    Assert.That(held.BuildOrder, Is.SameAs(savedNextOrder));
                    var revision = inventory.Revision;
                    var staged = kit.PlaceCanonicalMotherboard(held);
                    Assert.That(staged.IsSuccess, Is.True, staged.Error.Code);
                    Assert.That(kit.PlaceCanonicalMotherboard(held).Value, Is.SameAs(staged.Value));
                    Assert.That(inventory.Revision, Is.EqualTo(revision + 1));
                    Assert.That(bench.Authority.HasTerminalConsumption(saved), Is.True);
                }
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StockWithStagedOrConsumedPartsRequiresItsPublishedTicket(bool paid)
        {
            var fixture = CreateSettlementFixture();
            if (paid) Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var session = fixture.Quality.Session;
            var quotes = LoadQuoteOwners(session);
            var empty = GarageStockFlowSession.CreateArrived(true).CustomPcWorkOrders.CaptureSnapshot().Value;
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { empty }).IsFailure, Is.True);
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
            var actual = session.CustomPcWorkOrders.CaptureSnapshot().Value;
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { actual }).IsSuccess, Is.True);
        }

        [Test]
        public void TwoBenchesPublishTogetherOnlyAfterBothSectionsValidate()
        {
            var session = CreateSettlementFixture().Quality.Session;
            var second = StableId<ContainerIdScope>.Parse("order-save.second-bench");
            Assert.That(session.Inventory.RegisterContainer(InventoryContainerDefinition.Create(second,
                InventoryContainerKind.Workbench, 10).Value).IsSuccess, Is.True);
            var other = CustomPcWorkOrderAuthority.Create(session.CustomPcQuotes, second).Value.Authority;
            var firstBytes = session.CustomPcWorkOrders.CaptureSnapshot().Value;
            var secondBytes = other.CaptureSnapshot().Value;
            var quotes = LoadQuoteOwners(session);
            var original = quotes.CaptureSnapshot().Value;
            var bad = secondBytes.Concat(new byte[] { 0 }).ToArray();
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { firstBytes, bad }).IsFailure, Is.True);
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { firstBytes }).IsFailure, Is.True);
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { firstBytes, firstBytes }).IsFailure, Is.True);
            Assert.That(quotes.CaptureSnapshot().Value, Is.EqualTo(original));
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
            var loaded = CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { secondBytes, firstBytes });
            Assert.That(loaded.IsSuccess, Is.True, loaded.Error.Code);
            Assert.That(loaded.Value[second].Authority.WorkTicketCount, Is.Zero);
            Assert.That(loaded.Value[session.WorkbenchContainerId].Authority.WorkTicketCount, Is.EqualTo(1));
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.False);
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { secondBytes, firstBytes }).IsFailure, Is.True);
        }

        [Test]
        public void CorruptSecondTicketOnReusedBenchAllowsExactRetryIncludingFirstPaidTicket()
        {
            var fixture = CreateSettlementFixture();
            Assert.That(PayCustomPc(fixture).IsSuccess, Is.True);
            var session = fixture.Quality.Session;
            var first = fixture.Quality.WorkOrder;
            var last = IssueSecondJob(session, first.SourceQuote);
            var bytes = session.CustomPcWorkOrders.CaptureSnapshot().Value;
            var quotes = LoadQuoteOwners(session);
            var stock = quotes.Inventory.CaptureSnapshot().Value.CopyBytes();

            var bad = (byte[])bytes.Clone();
            int idEnd = EndOfUniqueId(bad, last.OperationId.Value);
            bad[idEnd - 1] = (byte)'x';
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bad }).IsFailure, Is.True);
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
            Assert.That(quotes.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock));

            var restored = CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bytes });
            Assert.That(restored.IsSuccess, Is.True, restored.Error.Code);
            var owner = restored.Value[first.WorkbenchContainerId].Authority;
            Assert.That(owner.TryGetWorkTicket(first.WorkTicketId, out var paid), Is.True);
            Assert.That(owner.HasTerminalConsumption(paid.BuildOrder), Is.True);
            Assert.That(owner.TryGetWorkTicket(last.WorkTicketId, out var open), Is.True);
            Assert.That(owner.HasTerminalConsumption(open.BuildOrder), Is.False);
            Assert.That(owner.CaptureSnapshot().Value, Is.EqualTo(bytes));
            Assert.That(owner.Inventory.CaptureSnapshot().Value.CopyBytes(), Is.EqualTo(stock));
        }

        private static CustomPcBuildOrderRecord IssueSecondJob(GarageStockFlowSession session, CustomPcQuoteRecord first)
        {
            var receiving = StableId<ContainerIdScope>.Parse("order-save.receiving");
            Assert.That(session.Inventory.RegisterContainer(InventoryContainerDefinition.Create(receiving,
                InventoryContainerKind.Receiving, 20).Value).IsSuccess, Is.True);
            var visit = StableId<CustomerVisitIdScope>.Parse("order-save.visit");
            var customer = StableId<CustomerIdScope>.Parse("order-save.customer");
            var intent = StableId<CustomerIntentIdScope>.Parse("order-save.intent");
            Assert.That(session.CustomerVisits.StartVisit(visit, intent, customer, first.Request.Consultation.ProductId,
                CustomerNeedKind.GraphicsUpgrade, Time(1000)).IsSuccess, Is.True);
            Assert.That(session.CustomerVisits.MarkBrowseArrival(visit, Time(1001)).IsSuccess, Is.True);
            Assert.That(session.CustomerVisits.TryGetVisit(visit, out var record), Is.True);
            var meetingId = StableId<CustomerConsultationIdScope>.Parse("order-save.meeting");
            Assert.That(session.CustomerConsultations.RecordConsultation(meetingId, record, Time(1002)).IsSuccess, Is.True);
            Assert.That(session.CustomerConsultations.TryGetConsultation(meetingId, out var meeting), Is.True);
            var binding = CustomerRetailIdentityBinding.Create(StableId<CustomerRetailIdentityBindingIdScope>.Parse("order-save.binding"),
                customer, StableId<RetailCustomerIdScope>.Parse("order-save.customer")).Value;
            var request = StableId<CustomPcRequestIdScope>.Parse("order-save.request");
            Assert.That(session.CustomPcQuotes.AcceptRequest(request, binding, meeting, first.Request.Profile,
                first.Request.MaximumBudget, Time(1003)).IsSuccess, Is.True);
            var lines = first.Lines.Select((line, index) =>
            {
                var item = StableId<ItemInstanceIdScope>.Parse("order-save.item." + index);
                var reservation = StableId<ReservationIdScope>.Parse("order-save.reservation." + index);
                Assert.That(session.Inventory.ReceiveSerializedItem(item, line.ProductId, receiving,
                    InventoryCondition.New, line.UnitCost).IsSuccess, Is.True);
                var deliveredToFloor = session.Inventory.TransferSerializedItem(item, session.WorldFloorContainerId);
                Assert.That(deliveredToFloor.IsSuccess, Is.True, deliveredToFloor.Error.Code);
                return CustomPcQuoteLineDraft.Create(line.LineId, line.ProductId, item, reservation, line.UnitPrice).Value;
            }).ToArray();
            var quoteId = StableId<CustomPcQuoteIdScope>.Parse("order-save.quote");
            var claim = StableId<InventoryClaimIdScope>.Parse("order-save.claim");
            Assert.That(session.CustomPcQuotes.CreateQuoteAndReserve(quoteId, request, claim, lines, Time(1004)).IsSuccess, Is.True);
            Assert.That(session.CustomPcQuotes.TryGetQuote(quoteId, out var quote), Is.True);
            var issued = session.CustomPcWorkOrders.Issue(IssueAccess(session.CustomPcWorkOrders),
                StableId<CustomPcBuildOrderIdScope>.Parse("order-save.order"), StableId<CustomPcWorkTicketIdScope>.Parse("order-save.ticket"),
                StableId<CustomPcWorkOrderOperationIdScope>.Parse("order-save.operation"), quote, Time(1005));
            Assert.That(issued.IsSuccess, Is.True, issued.Error.Code);
            return issued.Value.BuildOrder;
        }

        private static CustomPcQuoteAuthority LoadQuoteOwners(GarageStockFlowSession session)
        {
            var visits = CustomerVisitAuthority.RestoreSnapshot(session.Catalog, session.CustomerVisits.CaptureSnapshot().Value).Value;
            var inventory = InventoryAuthority.RestoreSnapshot(session.Catalog, session.Inventory.CaptureSnapshot().Value).Value;
            return CustomPcQuoteAuthority.RestoreSnapshot(session.Catalog, session.Components, inventory,
                visits.Consultations, session.CustomPcQuotes.CaptureSnapshot().Value).Value;
        }
    }
}
