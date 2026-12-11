using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;
using PCShopEmpire3D.Save;

namespace PCShopEmpire3D.Tests.EditMode.Actors
{
    public sealed class CustomerVisitSnapshotTests
    {
        private readonly StableId<ProductDefinitionIdScope> _product = Id<ProductDefinitionIdScope>("gpu");
        private readonly StableId<CustomerVisitIdScope> _visit = Id<CustomerVisitIdScope>("visit");
        private readonly StableId<CustomerConsultationIdScope> _meeting = Id<CustomerConsultationIdScope>("consultation");
        private ProductCatalog _catalog;
        private CustomerVisitAuthority _visits;

        [SetUp]
        public void SetUp()
        {
            var product = ProductDefinition.Create(_product, Id<ProductCategoryIdScope>("hardware"), "GPU",
                ProductTrackingPolicy.SerializedInstance, 365).Value;
            _catalog = ProductCatalog.Create(new[] { product }).Value;
            _visits = CustomerVisitAuthority.Create(_catalog, SimulationDuration.FromMilliseconds(10), 2).Value;
        }

        [TestCase("browsing")]
        [TestCase("fulfilled")]
        [TestCase("declined")]
        [TestCase("timeout")]
        [TestCase("route-fallback")]
        public void ConsultationAndCurrentVisitSurviveFileLoadWithExactOwnership(string path)
        {
            Start();
            Ok(_visits.ReportRouteFailure(_visit, At(2)));
            Ok(_visits.MarkBrowseArrival(_visit, At(3)));
            var sourceBrowsing = Current(_visits);
            var original = CustomerConsultationAuthority.Create(_visits).Value;
            // Consultation time does not advance the visit clock. Later visit commands at 4 are legitimate.
            Ok(original.RecordConsultation(_meeting, sourceBrowsing, At(50)));
            Assert.That(original.TryGetConsultation(_meeting, out var sourceMeeting), Is.True);
            switch (path)
            {
                case "fulfilled":
                    Ok(_visits.BeginCheckoutNavigation(_visit, At(4)));
                    Ok(_visits.MarkCheckoutArrival(_visit, At(5)));
                    Ok(_visits.BeginExit(_visit, CustomerVisitExitReason.Fulfilled, At(6)));
                    Ok(_visits.MarkExitArrival(_visit, At(7)));
                    break;
                case "declined":
                    Ok(_visits.BeginOfferDeclinedExit(_visit, At(4)));
                    Ok(_visits.MarkExitArrival(_visit, At(5)));
                    break;
                case "timeout":
                    Ok(_visits.AdvanceTime(At(13)));
                    Ok(_visits.ReportRouteFailure(_visit, At(14)));
                    Ok(_visits.AdvanceTime(At(24)));
                    break;
                case "route-fallback":
                    Ok(_visits.BeginCheckoutNavigation(_visit, At(4)));
                    Ok(_visits.ReportRouteFailure(_visit, At(5)));
                    Ok(_visits.ReportRouteFailure(_visit, At(6)));
                    Ok(_visits.ReportRouteFailure(_visit, At(7)));
                    Ok(_visits.ReportRouteFailure(_visit, At(8)));
                    break;
            }
            var snapshot = _visits.CaptureSnapshot().Value;
            var candidate = Restore(FileRoundTrip(snapshot));
            var current = Current(candidate);
            var meetings = candidate.Consultations;
            Assert.That(meetings.TryGetForVisit(_visit, out var restored), Is.True);
            Assert.That(meetings.TryGetConsultation(_meeting, out var byId), Is.True);
            Assert.That(restored, Is.SameAs(byId));
            Assert.That(restored, Is.Not.SameAs(sourceMeeting));
            Assert.That(restored.RecordedAt, Is.EqualTo(At(50)));
            Assert.That(restored.VisitLastUpdatedAt, Is.EqualTo(At(3)));
            Assert.That(restored.IsOwnedFor(current), Is.EqualTo(path == "browsing"));
            Assert.That(restored.IsOwnedFor(sourceBrowsing), Is.False);
            Assert.That(current.State, Is.EqualTo(path == "browsing" ? CustomerVisitState.Browsing : CustomerVisitState.Exited));
            Assert.That(current.TotalRouteFailureCount, Is.EqualTo(Current(_visits).TotalRouteFailureCount));
            Assert.That(candidate.Revision, Is.EqualTo(_visits.Revision));
            Ok(meetings.ValidateInvariants());
            Ok(candidate.MarkBrowseArrival(_visit, At(3)));
            Assert.That(candidate.CaptureSnapshot().Value, Is.EqualTo(snapshot));
            var components = PcComponentCatalog.Create(_catalog, new[] {
                PcComponentSpecification.CreateProcessor(_catalog, _product, CpuSocketFamily.Am5).Value }).Value;
            var quotes = CustomPcQuoteAuthority.Create(_catalog, components, InventoryAuthority.Create(_catalog).Value, meetings).Value;
            var binding = CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>("binding"),
                restored.CustomerId, Id<RetailCustomerIdScope>("retail")).Value;
            var request = Id<CustomPcRequestIdScope>("request");
            var budget = ShelfPrice.Create("EUR", 20000).Value;
            Assert.That(quotes.AcceptRequest(request, binding, sourceMeeting, CustomPcBuildProfile.GraphicsFirstGaming,
                budget, At(51)).Error, Is.EqualTo(CustomPcQuoteFailures.ConsultationMismatch));
            Ok(quotes.AcceptRequest(request, binding, restored, CustomPcBuildProfile.GraphicsFirstGaming, budget, At(51)));
            Assert.That(quotes.RequestCount, Is.EqualTo(1));
            Assert.That(_visits.CaptureSnapshot().Value, Is.EqualTo(snapshot));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EmptySessionRestoresClockAndConsultationAttachment(bool attached)
        {
            if (attached) CustomerConsultationAuthority.Create(_visits);
            Ok(_visits.AdvanceTime(At(42)));
            var restored = Restore(_visits.CaptureSnapshot().Value);
            Assert.That(restored.Consultations != null, Is.EqualTo(attached));
            Assert.That(restored.Count, Is.Zero);
            Assert.That(restored.Revision, Is.Zero);
            Assert.That(restored.AdvanceTime(At(41)).Error, Is.EqualTo(CustomerVisitFailures.NonMonotonicTimestamp));
            if (attached) Assert.That(CustomerConsultationAuthority.Create(restored).Error,
                Is.EqualTo(CustomerConsultationFailures.AuthorityAlreadyAttached));
        }

        [TestCase(11)]
        [TestCase(12)]
        public void RouteRetryPreservesActualTimeoutEntryTime(long entry)
        {
            Start();
            Ok(_visits.AdvanceTime(At(entry)));
            Ok(_visits.ReportRouteFailure(_visit, At(13)));
            var candidate = Restore(_visits.CaptureSnapshot().Value);
            Assert.That(Current(candidate).StateEnteredAt, Is.EqualTo(At(entry)));
            Assert.That(Current(candidate).LastUpdatedAt, Is.EqualTo(At(13)));
            Assert.That(Current(candidate).StateDeadline, Is.EqualTo(At(23)));
            Ok(candidate.AdvanceTime(At(23)));
            Assert.That(Current(candidate).RouteFallbackUsed, Is.True);
            Assert.That(Current(_visits).State, Is.EqualTo(CustomerVisitState.Exiting));
        }

        [Test]
        public void TruncatedTrailingForeignAndOversizeSectionsFailWithoutChangingSource()
        {
            Start();
            Ok(_visits.MarkBrowseArrival(_visit, At(2)));
            var owner = CustomerConsultationAuthority.Create(_visits).Value;
            Ok(owner.RecordConsultation(_meeting, Current(_visits), At(3)));
            var bytes = _visits.CaptureSnapshot().Value;
            for (int n = 0; n < bytes.Length; n++)
                Assert.That(CustomerVisitAuthority.RestoreSnapshot(_catalog, bytes.Take(n).ToArray()).IsFailure, Is.True, "length " + n);
            Assert.That(CustomerVisitAuthority.RestoreSnapshot(_catalog, bytes.Concat(new byte[] { 0 }).ToArray()).IsFailure, Is.True);
            var other = ProductDefinition.Create(Id<ProductDefinitionIdScope>("other"), Id<ProductCategoryIdScope>("hardware"),
                "Other", ProductTrackingPolicy.SerializedInstance, 1).Value;
            Assert.That(CustomerVisitAuthority.RestoreSnapshot(ProductCatalog.Create(new[] { other }).Value, bytes).IsFailure, Is.True);
            Assert.That(CustomerVisitAuthority.RestoreSnapshot(_catalog, new byte[4 * 1024 * 1024 + 1]).IsFailure, Is.True);
            Assert.That(_visits.CaptureSnapshot().Value, Is.EqualTo(bytes));
        }

        [TestCase("schema")]
        [TestCase("revision")]
        [TestCase("impossible-revision")]
        [TestCase("observation")]
        [TestCase("receipt-state")]
        [TestCase("consultation-time")]
        [TestCase("deadline")]
        public void SemanticallyInconsistentSectionIsRejected(string target)
        {
            Start();
            Ok(_visits.MarkBrowseArrival(_visit, At(2)));
            var owner = CustomerConsultationAuthority.Create(_visits).Value;
            Ok(owner.RecordConsultation(_meeting, Current(_visits), At(3)));
            var bytes = _visits.CaptureSnapshot().Value;
            using (var stream = new MemoryStream(bytes, true))
            using (var reader = new BinaryReader(stream))
            using (var writer = new BinaryWriter(stream))
            {
                stream.Position = 48; // first visit after schema/config, revision, observed clock and count
                for (int i = 0; i < 4; i++) { int length = reader.ReadInt32(); stream.Position += length; }
                long need = stream.Position;
                switch (target)
                {
                    case "schema": stream.Position = 0; writer.Write(99); break;
                    case "revision": stream.Position = 16; writer.Write(0L); break;
                    case "impossible-revision": stream.Position = 16; writer.Write(long.MaxValue); break;
                    case "observation": stream.Position = 24; writer.Write(0); break;
                    case "receipt-state": stream.Position = need + 4; writer.Write((int)CustomerVisitState.Entering); break;
                    case "deadline": stream.Position = need + 8 + 3 * 16 + 8; writer.Write(99L); break;
                    case "consultation-time": stream.Position = bytes.Length - 8; writer.Write(0L); break;
                }
            }
            Assert.That(CustomerVisitAuthority.RestoreSnapshot(_catalog, bytes).IsFailure, Is.True, target);
        }

        [TestCase(true, 4L)]
        [TestCase(false, 5L)]
        public void SimultaneousTimeoutsPreserveAggregateRevision(bool grouped, long expected)
        {
            Start();
            Ok(_visits.StartVisit(Id<CustomerVisitIdScope>("visit2"), Id<CustomerIntentIdScope>("intent2"),
                Id<CustomerIdScope>("customer2"), _product, CustomerNeedKind.GraphicsUpgrade, At(2)));
            if (!grouped) Ok(_visits.AdvanceTime(At(11)));
            Ok(_visits.AdvanceTime(At(12)));
            Ok(_visits.AdvanceTime(At(32)));
            var candidate = Restore(_visits.CaptureSnapshot().Value);
            Assert.That(candidate.Revision, Is.EqualTo(expected));
            Assert.That(candidate.Count, Is.EqualTo(2));
            Assert.That(candidate.ActiveCount, Is.Zero);
        }

        private byte[] FileRoundTrip(byte[] bytes)
        {
            var section = new SaveSection("actors", CustomerVisitAuthority.SnapshotVersion, bytes);
            var contract = new SaveContract(1, new string('a', 64), new string('b', 64), new[] { section.Schema });
            var slot = Guid.NewGuid();
            var snapshot = new SaveSnapshot(slot, Guid.NewGuid(), 1, 1, contract.BuildFingerprint,
                contract.CatalogFingerprint, new[] { section });
            var directory = Path.Combine(Path.GetTempPath(), "pse-actor-save-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new AtomicSaveStore(directory, contract);
                Assert.That(store.Write(snapshot, default).IsSuccess, Is.True);
                return store.Read(slot).Value.Snapshot.Sections[0].CopyPayload();
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        private void Start() => Ok(_visits.StartVisit(_visit, Id<CustomerIntentIdScope>("intent"),
            Id<CustomerIdScope>("customer"), _product, CustomerNeedKind.GraphicsUpgrade, At(1)));
        private CustomerVisitAuthority Restore(byte[] bytes)
        {
            var restored = CustomerVisitAuthority.RestoreSnapshot(_catalog, bytes);
            Assert.That(restored.IsSuccess, Is.True, restored.Error.Code);
            return restored.Value;
        }
        private CustomerVisitRecord Current(CustomerVisitAuthority authority)
        {
            Assert.That(authority.TryGetVisit(_visit, out var visit), Is.True);
            return visit;
        }
        private static void Ok(OperationResult result) => Assert.That(result.IsSuccess, Is.True, result.Error.Code);
        private static SimulationTimestamp At(long milliseconds) => SimulationTimestamp.Create(0, milliseconds);
        private static StableId<T> Id<T>(string value) where T : IStableIdScope => StableId<T>.Parse(value);
    }
}
