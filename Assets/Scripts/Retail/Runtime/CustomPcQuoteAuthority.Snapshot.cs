using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Retail
{
    public sealed partial class CustomPcQuoteAuthority
    {
        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("retail.quote-snapshot-invalid");
        private static readonly Failure UnsupportedSnapshot = Failure.FromCode("retail.quote-snapshot-unsupported");
        private static readonly Failure OversizedSnapshot = Failure.FromCode("retail.quote-snapshot-too-large");
        private readonly HashSet<StableId<ContainerIdScope>> _pendingPublisherRebind = new HashSet<StableId<ContainerIdScope>>();
        public bool RequiresWorkOrderPublisherRebind => _pendingPublisherRebind.Count != 0;

        // A saved bench can acquire a publisher only after Orders has validated every bench.
        internal bool TryBindRestoredWorkOrderPublishers(IReadOnlyDictionary<StableId<ContainerIdScope>, object> publishers)
        {
            if (publishers.Count == 0 || !_pendingPublisherRebind.SetEquals(publishers.Keys))
                return false;

            foreach (var entry in publishers)
            {
                if (entry.Value == null || _workOrderPublishersByWorkbench.ContainsKey(entry.Key))
                    return false;
            }

            foreach (var entry in publishers)
                _workOrderPublishersByWorkbench.Add(entry.Key, entry.Value);
            _pendingPublisherRebind.Clear();
            return true;
        }

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (ValidateInvariants().IsFailure) return OperationResult<byte[]>.Fail(InvalidSnapshot);
            int publisherCount = _workOrderPublishersByWorkbench.Count + _pendingPublisherRebind.Count;
            if (RequestCount > 50000 || QuoteCount > 50000 || publisherCount > 50000)
                return OperationResult<byte[]>.Fail(OversizedSnapshot);
            try
            {
                using (var writer = new SnapshotSectionWriter())
                {
                    writer.Int(SnapshotVersion);
                    writer.Long(Revision);
                    writer.Int(RequestCount);
                    foreach (var request in GetRequests())
                    {
                        writer.Id(request.Id);
                        writer.Id(request.Consultation.Id);
                        writer.Id(request.Consultation.VisitId);
                        writer.Id(request.Consultation.IntentId);
                        writer.Id(request.Consultation.ProductId);
                        writer.Int((int)request.Consultation.Need);
                        writer.Int((int)request.Consultation.VisitState);
                        WriteTime(writer, request.Consultation.VisitLastUpdatedAt);
                        WriteTime(writer, request.Consultation.RecordedAt);
                        writer.Id(request.CustomerBinding.Id);
                        writer.Id(request.CustomerBinding.ActorCustomerId);
                        writer.Id(request.CustomerBinding.RetailCustomerId);
                        writer.Int((int)request.Profile);
                        WritePrice(writer, request.MaximumBudget);
                        WriteTime(writer, request.AcceptedAt);
                    }
                    writer.Int(QuoteCount);
                    foreach (var quote in GetQuotes())
                    {
                        writer.Id(quote.Id);
                        writer.Id(quote.Request.Id);
                        writer.Id(quote.InventoryClaimId);
                        writer.Long(_reservationSetsByQuote[quote.Id].AppliedRevision);
                        WriteTime(writer, quote.QuotedAt);
                        WritePrice(writer, quote.TotalPrice);
                        writer.Int(quote.Lines.Count);
                        foreach (var line in quote.Lines)
                        {
                            writer.Id(line.LineId);
                            writer.Id(line.ProductId);
                            writer.Id(line.ItemId);
                            writer.Id(line.ReservationId);
                            writer.Int((int)line.ComponentKind);
                            writer.Int((int)line.PowerCableType);
                            writer.Text(line.UnitCost.CurrencyCode);
                            writer.Long(line.UnitCost.MinorUnits);
                            WritePrice(writer, line.UnitPrice);
                        }
                    }
                    writer.Int(publisherCount);
                    foreach (var bench in _workOrderPublishersByWorkbench.Keys.Concat(_pendingPublisherRebind)
                        .OrderBy(id => id.Value, StringComparer.Ordinal)) writer.Id(bench);
                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(OversizedSnapshot); }
        }

        public static OperationResult<CustomPcQuoteAuthority> RestoreSnapshot(ProductCatalog catalog, PcComponentCatalog components,
            InventoryAuthority inventory, CustomerConsultationAuthority consultations, byte[] payload)
        {
            if (inventory == null || consultations == null || !inventory.IsSnapshotCandidate ||
                !consultations.VisitAuthority.IsSnapshotCandidateFor(catalog) || payload == null)
                return OperationResult<CustomPcQuoteAuthority>.Fail(InvalidSnapshot);
            if (payload.Length > SnapshotSectionWriter.MaximumBytes) return OperationResult<CustomPcQuoteAuthority>.Fail(OversizedSnapshot);
            var candidate = Create(catalog, components, inventory, consultations);
            if (candidate.IsFailure) return candidate;
            try
            {
                using (var reader = new SnapshotSectionReader((byte[])payload.Clone()))
                {
                    if (reader.Int() != SnapshotVersion) return OperationResult<CustomPcQuoteAuthority>.Fail(UnsupportedSnapshot);
                    var authority = candidate.Value;
                    authority.Revision = reader.Long();
                    int requests = reader.Count();
                    string previous = string.Empty;
                    for (int i = 0; i < requests; i++) authority.ReadRequest(reader, ref previous);
                    int quotes = reader.Count();
                    previous = string.Empty;
                    for (int i = 0; i < quotes; i++) authority.ReadQuote(reader, ref previous);
                    int publishers = reader.Count();
                    previous = string.Empty;
                    for (int i = 0; i < publishers; i++)
                    {
                        var bench = ReadOrderedId<ContainerIdScope>(reader, ref previous);
                        if (!inventory.TryGetContainer(bench, out var container) || container.Kind != InventoryContainerKind.Workbench)
                            throw new InvalidDataException();
                        authority._pendingPublisherRebind.Add(bench);
                    }
                    reader.Finish();
                    if (authority.Revision != (long)requests + quotes || authority.ValidateInvariants().IsFailure)
                        throw new InvalidDataException();
                    return candidate;
                }
            }
            catch (InvalidDataException) { return OperationResult<CustomPcQuoteAuthority>.Fail(InvalidSnapshot); }
            catch (IOException) { return OperationResult<CustomPcQuoteAuthority>.Fail(InvalidSnapshot); }
            catch (ArgumentException) { return OperationResult<CustomPcQuoteAuthority>.Fail(InvalidSnapshot); }
        }

        private void ReadRequest(SnapshotSectionReader reader, ref string previous)
        {
            var id = ReadOrderedId<CustomPcRequestIdScope>(reader, ref previous);
            if (!_consultations.TryGetConsultation(reader.Id<CustomerConsultationIdScope>(), out var consultation))
                throw new InvalidDataException();
            if (consultation.VisitId != reader.Id<CustomerVisitIdScope>() ||
                consultation.IntentId != reader.Id<CustomerIntentIdScope>() ||
                consultation.ProductId != reader.Id<ProductDefinitionIdScope>() ||
                consultation.Need != (CustomerNeedKind)reader.Int() || consultation.VisitState != (CustomerVisitState)reader.Int() ||
                consultation.VisitLastUpdatedAt != ReadTime(reader) || consultation.RecordedAt != ReadTime(reader))
                throw new InvalidDataException();
            var binding = CustomerRetailIdentityBinding.Create(reader.Id<CustomerRetailIdentityBindingIdScope>(),
                reader.Id<CustomerIdScope>(), reader.Id<RetailCustomerIdScope>());
            if (binding.IsFailure) throw new InvalidDataException();
            var request = new CustomPcRequestRecord(id, binding.Value, consultation, (CustomPcBuildProfile)reader.Int(),
                ReadPrice(reader), ReadTime(reader));
            _requests.Add(id, request);
            _requestsByConsultation.Add(consultation.Id, request);
        }

        private void ReadQuote(SnapshotSectionReader reader, ref string previous)
        {
            var id = ReadOrderedId<CustomPcQuoteIdScope>(reader, ref previous);
            if (!_requests.TryGetValue(reader.Id<CustomPcRequestIdScope>(), out var request)) throw new InvalidDataException();
            var claim = reader.Id<InventoryClaimIdScope>();
            if (!_inventory.TryResolveSnapshotReservationSet(claim, out var access) ||
                access.OperationId != CreateInventoryReservationSetOperationId(id) || access.AppliedRevision != reader.Long()) throw new InvalidDataException();
            var at = ReadTime(reader);
            var total = ReadPrice(reader);
            if (reader.Count() != GraphicsFirstGamingLineCount) throw new InvalidDataException();
            var lines = new CustomPcQuoteLineSnapshot[GraphicsFirstGamingLineCount];
            var items = new HashSet<StableId<ItemInstanceIdScope>>();
            var reservations = new HashSet<StableId<ReservationIdScope>>();
            string previousLine = string.Empty;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = ReadOrderedId<CustomPcBomLineIdScope>(reader, ref previousLine);
                var product = reader.Id<ProductDefinitionIdScope>();
                var item = reader.Id<ItemInstanceIdScope>();
                var reservation = reader.Id<ReservationIdScope>();
                var kind = (PcComponentKind)reader.Int();
                var cable = (PowerCableType)reader.Int();
                var cost = InventoryUnitCost.Create(reader.Text(), reader.Long());
                if (cost.IsFailure || !_components.TryGet(product, out var component) || component.Kind != kind ||
                    component.PowerCableType != cable || !items.Add(item) || !reservations.Add(reservation))
                    throw new InvalidDataException();
                lines[i] = new CustomPcQuoteLineSnapshot(line, product, item, reservation, kind, cable, cost.Value, ReadPrice(reader));
            }
            var quote = new CustomPcQuoteRecord(id, request, claim, at, total, Array.AsReadOnly(lines));
            _quotes.Add(id, quote);
            _quotesByRequest.Add(request.Id, quote);
            _quotesByInventoryClaim.Add(claim, quote);
            _reservationSetsByQuote.Add(id, access);
        }

        private static StableId<T> ReadOrderedId<T>(SnapshotSectionReader reader, ref string previous) where T : IStableIdScope
        {
            var id = reader.Id<T>();
            if (string.CompareOrdinal(previous, id.Value) >= 0) throw new InvalidDataException();
            previous = id.Value;
            return id;
        }

        private static ShelfPrice ReadPrice(SnapshotSectionReader reader)
        {
            var price = ShelfPrice.Create(reader.Text(), reader.Long());
            if (price.IsFailure) throw new InvalidDataException();
            return price.Value;
        }
        private static void WritePrice(SnapshotSectionWriter writer, ShelfPrice price)
        {
            writer.Text(price.Currency.Value);
            writer.Long(price.MinorUnits);
        }
        private static SimulationTimestamp ReadTime(SnapshotSectionReader reader) => SimulationTimestamp.Create(reader.Long(), reader.Long());
        private static void WriteTime(SnapshotSectionWriter writer, SimulationTimestamp at)
        {
            writer.Long(at.Tick);
            writer.Long(at.ElapsedMilliseconds);
        }
    }
}
