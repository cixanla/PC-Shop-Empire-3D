using System;
using System.IO;
using System.Linq;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

namespace PCShopEmpire3D.Retail
{
    public sealed partial class CustomerOfferDecisionActionAuthority
    {
        public const int SnapshotVersion = 1;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("retail.offer-action.snapshot-invalid");

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (Count > 50000 || Revision != Count || ValidateInvariants().IsFailure ||
                _baskets.ValidateInvariants().IsFailure || !HasCompleteHistory())
                return OperationResult<byte[]>.Fail(InvalidSnapshot);
            try
            {
                using var w = new SnapshotSectionWriter();
                w.Int(SnapshotVersion);
                w.Long(Revision);
                w.Int(Count);
                foreach (var a in _actions.Values.OrderBy(x => x.Id.Value, StringComparer.Ordinal))
                {
                    var d = a.SourceDecision;
                    w.Id(a.Id);
                    w.Id(a.CustomerBinding.Id);
                    w.Id(a.CustomerBinding.RetailCustomerId);
                    w.Id(d.Consultation.Id);
                    w.Id(d.OfferId);
                    w.Long(d.OfferRevision);
                    w.Text(d.OfferPrice.Currency.Value);
                    w.Long(d.OfferPrice.MinorUnits);
                    w.Long(d.MaximumAcceptedPrice.MinorUnits);
                    w.Int((int)d.DecisionKind);
                    w.Text(d.ReasonCode);
                    w.Id(a.LineId);
                    w.Id(a.BasketId);
                    w.Id(a.ItemId);
                    w.Id(a.ReservationId);
                    w.Id(a.ClaimId);
                    CustomerVisitAuthority.WriteTime(w, a.AppliedAt);
                    w.Id(d.CustomerId);
                    w.Id(d.VisitId);
                    w.Id(d.IntentId);
                    w.Id(d.IntentProductId);
                    CustomerVisitAuthority.WriteTime(w, d.VisitLastUpdatedAt);
                    CustomerVisitAuthority.WriteTime(w, d.Consultation.RecordedAt);
                    w.Id(d.OfferProductId);
                    w.Id(d.ShelfContainerId);
                }
                return OperationResult<byte[]>.Success(w.Finish());
            }
            catch (IOException) { return OperationResult<byte[]>.Fail(InvalidSnapshot); }
        }

        public static OperationResult<CustomerOfferDecisionActionAuthority> RestoreSnapshot(
            ProductCatalog catalog, RetailBasketAuthority baskets, CustomerVisitAuthority visits, byte[] payload)
        {
            var invalid = OperationResult<CustomerOfferDecisionActionAuthority>.Fail(InvalidSnapshot);
            if (payload == null || payload.Length > SnapshotSectionWriter.MaximumBytes ||
                visits == null || !visits.IsSnapshotCandidateFor(catalog) || baskets == null ||
                !baskets.OfferAuthority.Inventory.IsSnapshotCandidate || !baskets.OfferAuthority.Inventory.UsesCatalog(catalog) ||
                !Create(baskets.OfferAuthority, baskets, visits, visits.Consultations).TryGetValue(out var candidate))
                return invalid;
            try
            {
                using var r = new SnapshotSectionReader((byte[])payload.Clone());
                if (r.Int() != SnapshotVersion) return invalid;
                candidate.Revision = r.Long();
                int count = r.Count();
                string previous = string.Empty;
                for (int i = 0; i < count; i++)
                {
                    var id = r.Id<CustomerOfferDecisionActionIdScope>();
                    CustomerVisitAuthority.RequireIncreasingId(ref previous, id.Value);
                    var binding = r.Id<CustomerRetailIdentityBindingIdScope>();
                    var retail = r.Id<RetailCustomerIdScope>();
                    if (!visits.Consultations.TryGetConsultation(r.Id<CustomerConsultationIdScope>(), out var c) ||
                        !CustomerRetailIdentityBinding.Create(binding, c.CustomerId, retail).TryGetValue(out var owner) ||
                        !candidate._offers.TryGetOffer(r.Id<ShelfOfferIdScope>(), out var offer)) return invalid;
                    long revision = r.Long();
                    string currency = r.Text();
                    if (!ShelfPrice.Create(currency, r.Long()).TryGetValue(out var price) ||
                        !ShelfPrice.Create(currency, r.Long()).TryGetValue(out var limit) ||
                        revision < 1 || revision > offer.OfferRevision ||
                        (revision == offer.OfferRevision && price != offer.Price) ||
                        (offer.OfferRevision - revision == 1 && price == offer.Price)) return invalid;

                    // The evaluator requires the original browsing object, now private to the consultation.
                    bool same = c.ProductId == offer.ProductId;
                    bool buy = same && price.MinorUnits <= limit.MinorUnits;
                    var kind = buy ? CustomerOfferDecisionKind.Buy : CustomerOfferDecisionKind.Leave;
                    string reason = buy ? CustomerOfferDecisionReasonCodes.BuyExactProductWithinLimit :
                        same ? CustomerOfferDecisionReasonCodes.LeavePriceAboveLimit :
                        CustomerOfferDecisionReasonCodes.LeaveProductMismatch;
                    if (c.Need != CustomerNeedKind.GraphicsUpgrade || c.VisitState != CustomerVisitState.Browsing ||
                        r.Int() != (int)kind || r.Text() != reason) return invalid;
                    var decision = new CustomerOfferDecision(c.CustomerId, c.VisitId, c.IntentId, c.VisitState,
                        c.VisitLastUpdatedAt, c.Need, c.ProductId, c, offer.Id, revision, offer.ShelfContainerId,
                        offer.ProductId, price, limit, kind, reason);
                    var action = new CustomerOfferDecisionActionRecord(id, owner, decision,
                        r.Id<RetailBasketLineIdScope>(), r.Id<RetailBasketIdScope>(), r.Id<ItemInstanceIdScope>(),
                        r.Id<ReservationIdScope>(), r.Id<InventoryClaimIdScope>(), CustomerVisitAuthority.ReadTime(r));
                    if (r.Id<CustomerIdScope>() != c.CustomerId || r.Id<CustomerVisitIdScope>() != c.VisitId ||
                        r.Id<CustomerIntentIdScope>() != c.IntentId || r.Id<ProductDefinitionIdScope>() != c.ProductId ||
                        CustomerVisitAuthority.ReadTime(r) != c.VisitLastUpdatedAt ||
                        CustomerVisitAuthority.ReadTime(r) != c.RecordedAt ||
                        r.Id<ProductDefinitionIdScope>() != offer.ProductId ||
                        r.Id<ContainerIdScope>() != offer.ShelfContainerId) return invalid;
                    candidate._actions.Add(id, action);
                    candidate._actionsByVisit.Add(c.VisitId, action);
                }
                r.Finish();
                return candidate.Revision == count && candidate.ValidateInvariants().IsSuccess &&
                    baskets.ValidateInvariants().IsSuccess && candidate.HasCompleteHistory()
                    ? OperationResult<CustomerOfferDecisionActionAuthority>.Success(candidate) : invalid;
            }
            catch (InvalidDataException) { return invalid; }
            catch (IOException) { return invalid; }
            catch (ArgumentException) { return invalid; }
        }

        private bool HasCompleteHistory()
        {
            foreach (var line in _baskets.GetLines())
                if (line.IsActionOwned && (!TryGetAction(line.OwnerActionId, out var a) || a.LineId != line.Id))
                    return false;

            int matched = 0;
            foreach (var visit in _visits.GetVisits())
            {
                var history = visit.CommandReceipts;
                for (int i = 0; i < history.Count; i++)
                {
                    var step = history[i];
                    bool buy = step.Kind == CustomerVisitCommandKind.BeginCheckoutNavigation;
                    if (!buy && step.Kind != CustomerVisitCommandKind.BeginOfferDeclinedExit) continue;
                    if (!TryGetActionForVisit(visit.Id, out var a) || a.IsBuy != buy || a.AppliedAt != step.At)
                        return false;
                    // Consumed lines require a future checkout receipt join.
                    if (buy && ((visit.State != CustomerVisitState.NavigatingToCheckout &&
                                 visit.State != CustomerVisitState.AwaitingCheckout) ||
                        !_baskets.TryGetLine(a.LineId, out var line) || line.OwnerActionId != a.Id ||
                        line.CustomerId != a.CustomerBinding.RetailCustomerId || line.OfferId != a.SourceDecision.OfferId ||
                        line.BasketId != a.BasketId || line.ItemId != a.ItemId ||
                        line.InventoryReservationId != a.ReservationId || line.InventoryClaimId != a.ClaimId))
                        return false;
                    matched++;
                }
            }
            return matched == Count;
        }
    }
}
