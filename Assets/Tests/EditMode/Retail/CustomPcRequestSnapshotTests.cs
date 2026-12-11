using System.Linq;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Tests.EditMode.Retail
{
    public sealed class CustomPcRequestSnapshotTests
    {
        private readonly StableId<ProductDefinitionIdScope> _product = Id<ProductDefinitionIdScope>("gpu");
        private readonly StableId<CustomerConsultationIdScope> _meeting = Id<CustomerConsultationIdScope>("meeting");
        private readonly StableId<CustomerIdScope> _customer = Id<CustomerIdScope>("customer");
        private readonly StableId<CustomPcRequestIdScope> _request = Id<CustomPcRequestIdScope>("request");
        private ProductCatalog _catalog;
        private PcComponentCatalog _components;
        private InventoryAuthority _inventory;
        private CustomerVisitAuthority _visits;
        private CustomPcQuoteAuthority _quotes;
        private CustomerRetailIdentityBinding _binding;
        private ShelfPrice _budget;

        [SetUp]
        public void SetUp()
        {
            var definition = ProductDefinition.Create(_product, Id<ProductCategoryIdScope>("hardware"), "GPU",
                ProductTrackingPolicy.SerializedInstance, 365).Value;
            _catalog = ProductCatalog.Create(new[] { definition }).Value;
            var cpu = PcComponentSpecification.CreateProcessor(_catalog, _product, CpuSocketFamily.Am5).Value;
            _components = PcComponentCatalog.Create(_catalog, new[] { cpu }).Value;
            _inventory = InventoryAuthority.Create(_catalog).Value;
            _visits = CreateVisit("visit-a", "intent", 3);
            _quotes = CustomPcQuoteAuthority.Create(_catalog, _components, _inventory, _visits.Consultations).Value;
            Assert.That(_visits.Consultations.TryGetConsultation(_meeting, out var meeting), Is.True);
            _binding = CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>("binding"),
                _customer, Id<RetailCustomerIdScope>("retail-customer")).Value;
            _budget = ShelfPrice.Create("EUR", 250000).Value;
            Ok(_quotes.AcceptRequest(_request, _binding, meeting, CustomPcBuildProfile.GraphicsFirstGaming, _budget, At(10)));
        }

        [Test]
        public void PendingRequestReplaysOnlyWithLoadedMeetingAndDoesNotReserveStock()
        {
            var payload = _quotes.CaptureSnapshot().Value;
            var inventory = InventoryAuthority.RestoreSnapshot(_catalog, _inventory.CaptureSnapshot().Value).Value;
            var visits = CustomerVisitAuthority.RestoreSnapshot(_catalog, _visits.CaptureSnapshot().Value).Value;
            var result = CustomPcQuoteAuthority.RestoreSnapshot(_catalog, _components, inventory, visits.Consultations, payload);
            Assert.That(result.IsSuccess, Is.True, result.Error.Code);
            var candidate = result.Value;
            Assert.That(candidate.TryGetRequest(_request, out var request), Is.True);
            Assert.That(visits.Consultations.TryGetConsultation(_meeting, out var loadedMeeting), Is.True);
            Assert.That(request.Consultation, Is.SameAs(loadedMeeting));
            Assert.That(_visits.Consultations.TryGetConsultation(_meeting, out var originalMeeting), Is.True);
            Assert.That(candidate.AcceptRequest(_request, _binding, originalMeeting, request.Profile, _budget, At(10)).IsFailure, Is.True);
            Ok(candidate.AcceptRequest(_request, _binding, loadedMeeting, request.Profile, _budget, At(10)));
            Assert.That(candidate.CaptureSnapshot().Value, Is.EqualTo(payload));
            Assert.That(candidate.Revision, Is.EqualTo(1));
            Assert.That(candidate.QuoteCount, Is.Zero);
            Assert.That(inventory.ReservationCount, Is.Zero);
            Assert.That(candidate.RequiresWorkOrderPublisherRebind, Is.False);
        }

        [TestCase("visit-b", "intent", 3)]
        [TestCase("visit-a", "another-intent", 3)]
        [TestCase("visit-a", "intent", 5)]
        public void SameCustomerAndMeetingIdFromAnotherHistoryCannotOwnRequest(string visit, string intent, int time)
        {
            var other = CreateVisit(visit, intent, time);
            var candidate = CustomerVisitAuthority.RestoreSnapshot(_catalog, other.CaptureSnapshot().Value).Value;
            var inventory = InventoryAuthority.RestoreSnapshot(_catalog, _inventory.CaptureSnapshot().Value).Value;
            var bytes = _quotes.CaptureSnapshot().Value;
            var result = CustomPcQuoteAuthority.RestoreSnapshot(_catalog, _components, inventory, candidate.Consultations, bytes);
            Assert.That(result.IsFailure, Is.True);
            Assert.That(_quotes.CaptureSnapshot().Value, Is.EqualTo(bytes));
            Assert.That(candidate.CaptureSnapshot().Value, Is.EqualTo(other.CaptureSnapshot().Value));
        }

        [Test]
        public void RejectsEveryTruncatedRequestAndTrailingBytes()
        {
            var inventory = InventoryAuthority.RestoreSnapshot(_catalog, _inventory.CaptureSnapshot().Value).Value;
            var visits = CustomerVisitAuthority.RestoreSnapshot(_catalog, _visits.CaptureSnapshot().Value).Value;
            var bytes = _quotes.CaptureSnapshot().Value;
            for (int length = 0; length < bytes.Length; length++)
                Assert.That(CustomPcQuoteAuthority.RestoreSnapshot(_catalog, _components, inventory, visits.Consultations,
                    bytes.Take(length).ToArray()).IsFailure, Is.True, "length " + length);
            Assert.That(CustomPcQuoteAuthority.RestoreSnapshot(_catalog, _components, inventory, visits.Consultations,
                bytes.Concat(new byte[] { 0 }).ToArray()).IsFailure, Is.True);
        }

        private CustomerVisitAuthority CreateVisit(string visit, string intent, int recordedAt)
        {
            var visits = CustomerVisitAuthority.Create(_catalog, SimulationDuration.FromMilliseconds(20), 2).Value;
            var id = Id<CustomerVisitIdScope>(visit);
            Ok(visits.StartVisit(id, Id<CustomerIntentIdScope>(intent), _customer, _product, CustomerNeedKind.GraphicsUpgrade, At(1)));
            Ok(visits.MarkBrowseArrival(id, At(2)));
            Assert.That(visits.TryGetVisit(id, out var browsing), Is.True);
            var meetings = CustomerConsultationAuthority.Create(visits).Value;
            Ok(meetings.RecordConsultation(_meeting, browsing, At(recordedAt)));
            return visits;
        }

        private static void Ok(OperationResult result) => Assert.That(result.IsSuccess, Is.True, result.Error.Code);
        private static SimulationTimestamp At(int milliseconds) => SimulationTimestamp.Create(0, milliseconds);
        private static StableId<T> Id<T>(string value) where T : IStableIdScope => StableId<T>.Parse(value);
    }
}
