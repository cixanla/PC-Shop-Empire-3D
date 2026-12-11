using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Orders;
using PCShopEmpire3D.Quality;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Fulfillment
{
    public sealed class CustomPcDeliveryIdScope : IStableIdScope
    {
    }

    public sealed class CustomPcDeliveryOperationIdScope : IStableIdScope
    {
    }

    public enum CustomPcDeliveryState
    {
        DeliveredToCustomer = 1
    }

    /// <summary>
    /// Immutable terminal proof that one exact sealed customer PC left ActorHands at
    /// the customer handover point. Packaging remains authoritative for the physical
    /// package and its custody history; this receipt only owns the delivery decision.
    /// </summary>
    public sealed class CustomPcDeliveryReceipt
    {
        private readonly CustomPcDeliveryAuthority _owner;

        internal CustomPcDeliveryReceipt(
            CustomPcDeliveryAuthority owner,
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            CustomPcPackageReceipt package,
            CustomPcPackageCustodyReceipt handoverCustodyReceipt,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            long expectedDeliveryRevision,
            long revision,
            long expectedPackageRevision)
        {
            _owner = owner;
            DeliveryId = deliveryId;
            OperationId = operationId;
            Package = package;
            HandoverCustodyReceipt = handoverCustodyReceipt;
            CustomerBindingId = customerBindingId;
            ExpectedDeliveryRevision = expectedDeliveryRevision;
            Revision = revision;
            ExpectedPackageRevision = expectedPackageRevision;
        }

        public StableId<CustomPcDeliveryIdScope> DeliveryId { get; }

        public StableId<CustomPcDeliveryOperationIdScope> OperationId { get; }

        public CustomPcDeliveryState State =>
            CustomPcDeliveryState.DeliveredToCustomer;

        public CustomPcPackageReceipt Package { get; }

        public CustomPcPackageCustodyReceipt HandoverCustodyReceipt { get; }

        public StableId<CustomerRetailIdentityBindingIdScope> CustomerBindingId
        {
            get;
        }

        public StableId<CustomPcPackageIdScope> PackageId => Package.PackageId;

        public StableId<CustomPcQualityReleaseOperationIdScope>
            SourceQualityReleaseOperationId =>
                Package.SourceQualityReleaseOperationId;

        public StableId<CustomPcBuildOrderIdScope> WorkOrderId =>
            Package.WorkOrderId;

        public StableId<CustomPcWorkTicketIdScope> WorkTicketId =>
            Package.WorkTicketId;

        public StableId<InventoryClaimIdScope> InventoryClaimId =>
            Package.InventoryClaimId;

        public StableId<PcBuildIdScope> BuildId => Package.BuildId;

        public StableId<ChassisIdScope> ChassisId => Package.ChassisId;

        public long ExpectedDeliveryRevision { get; }

        public long Revision { get; }

        public long ExpectedPackageRevision { get; }

        public long PackageRevision => HandoverCustodyReceipt.Revision;

        internal bool IsOwnedBy(CustomPcDeliveryAuthority owner)
        {
            return owner != null && ReferenceEquals(_owner, owner);
        }

        internal bool MatchesCommand(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            StableId<CustomPcPackageCustodyOperationIdScope>
                custodyOperationId,
            CustomPcPackageReceipt package,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            long expectedDeliveryRevision,
            long expectedPackageRevision)
        {
            return DeliveryId == deliveryId &&
                   OperationId == operationId &&
                   HandoverCustodyReceipt.OperationId == custodyOperationId &&
                   ReferenceEquals(Package, package) &&
                   CustomerBindingId == customerBindingId &&
                   ExpectedDeliveryRevision == expectedDeliveryRevision &&
                   ExpectedPackageRevision == expectedPackageRevision;
        }
    }

    public static class CustomPcDeliveryFailures
    {
        public static readonly Failure ConfigurationMissing = Failure.FromCode(
            "fulfillment.custom-pc-delivery.configuration-missing");
        public static readonly Failure AuthorityAlreadyRegistered =
            Failure.FromCode(
                "fulfillment.custom-pc-delivery.authority-already-registered");
        public static readonly Failure InvalidDeliveryId = Failure.FromCode(
            "fulfillment.custom-pc-delivery.delivery-id-invalid");
        public static readonly Failure InvalidOperationId = Failure.FromCode(
            "fulfillment.custom-pc-delivery.operation-id-invalid");
        public static readonly Failure InvalidCustodyOperationId =
            Failure.FromCode(
                "fulfillment.custom-pc-delivery.custody-operation-id-invalid");
        public static readonly Failure InvalidCustomerBindingId =
            Failure.FromCode(
                "fulfillment.custom-pc-delivery.customer-binding-id-invalid");
        public static readonly Failure PackageInvalid = Failure.FromCode(
            "fulfillment.custom-pc-delivery.package-invalid");
        public static readonly Failure PackageNotCurrent = Failure.FromCode(
            "fulfillment.custom-pc-delivery.package-not-current");
        public static readonly Failure PackageNotInActorHands = Failure.FromCode(
            "fulfillment.custom-pc-delivery.package-not-in-actor-hands");
        public static readonly Failure DispatchRequired = Failure.FromCode(
            "fulfillment.custom-pc-delivery.dispatch-required");
        public static readonly Failure CustomerMismatch = Failure.FromCode(
            "fulfillment.custom-pc-delivery.customer-mismatch");
        public static readonly Failure DeliveryAlreadyExists = Failure.FromCode(
            "fulfillment.custom-pc-delivery.already-exists");
        public static readonly Failure PackageAlreadyDelivered = Failure.FromCode(
            "fulfillment.custom-pc-delivery.package-already-delivered");
        public static readonly Failure RevisionMismatch = Failure.FromCode(
            "fulfillment.custom-pc-delivery.revision-mismatch");
        public static readonly Failure RevisionOverflow = Failure.FromCode(
            "fulfillment.custom-pc-delivery.revision-overflow");
        public static readonly Failure PackageRevisionMismatch = Failure.FromCode(
            "fulfillment.custom-pc-delivery.package-revision-mismatch");
        public static readonly Failure OperationConflict = Failure.FromCode(
            "fulfillment.custom-pc-delivery.operation-conflict");
        public static readonly Failure ReceiptHistoryInvalid = Failure.FromCode(
            "fulfillment.custom-pc-delivery.receipt-history-invalid");
        public static readonly Failure NotCurrent = Failure.FromCode(
            "fulfillment.custom-pc-delivery.not-current");
    }
}
