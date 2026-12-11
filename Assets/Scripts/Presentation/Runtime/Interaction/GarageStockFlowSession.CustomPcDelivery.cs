using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Fulfillment;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public sealed partial class GarageStockFlowSession
    {
        public const string PrototypeCustomPcDeliveryIdValue =
            "fulfillment.custom-pc-delivery.prototype-001";
        public const string PrototypeCustomPcDeliveryOperationIdValue =
            "fulfillment.custom-pc-delivery-operation.prototype-001";

        private CustomPcDeliveryAuthority _customPcDeliveries;

        public StableId<CustomPcDeliveryIdScope> PrototypeCustomPcDeliveryId =>
            StableId<CustomPcDeliveryIdScope>.Parse(
                PrototypeCustomPcDeliveryIdValue);

        public CustomPcDeliveryAuthority CustomPcDeliveries
        {
            get
            {
                OperationResult<CustomPcDeliveryAuthority> ensured =
                    EnsureCustomPcDeliveryAuthority();
                return ensured.TryGetValue(out CustomPcDeliveryAuthority authority)
                    ? authority
                    : null;
            }
        }

        public OperationResult<CustomPcDeliveryAuthority>
            EnsureCustomPcDeliveryAuthority()
        {
            if (_customPcDeliveries != null)
            {
                return OperationResult<CustomPcDeliveryAuthority>.Success(
                    _customPcDeliveries);
            }

            OperationResult<CustomPcPackageAuthority> packages =
                EnsureCustomPcPackageAuthority();
            if (packages.IsFailure)
            {
                return OperationResult<CustomPcDeliveryAuthority>.Fail(
                    packages.Error);
            }

            OperationResult<CustomPcDeliveryAuthority> created =
                CustomPcDeliveryAuthority.Create(packages.Value);
            if (created.IsFailure)
            {
                return created;
            }

            _customPcDeliveries = created.Value;
            return OperationResult<CustomPcDeliveryAuthority>.Success(
                _customPcDeliveries);
        }

        public bool TryGetCustomPcDeliveryAuthority(
            out CustomPcDeliveryAuthority authority)
        {
            authority = _customPcDeliveries;
            return authority != null;
        }

        public bool TryGetPrototypeCustomPcDelivery(
            out CustomPcDeliveryReceipt receipt)
        {
            receipt = null;
            return _customPcDeliveries != null &&
                   _customPcDeliveries.TryGetDelivery(
                       PrototypeCustomPcDeliveryId,
                       out receipt);
        }

        public StableId<CustomPcDeliveryOperationIdScope>
            CreatePrototypeCustomPcDeliveryOperationId()
        {
            return StableId<CustomPcDeliveryOperationIdScope>.Parse(
                PrototypeCustomPcDeliveryOperationIdValue);
        }

        public StableId<CustomPcPackageCustodyOperationIdScope>
            CreatePrototypeCustomPcDeliveryCustodyOperationId(
                long expectedPackageRevision)
        {
            return CreatePrototypeCustomPcPackageCustodyOperationId(
                CustomPcPackageCustody.ActorHands,
                CustomPcPackageCustody.CustomerHandover,
                expectedPackageRevision);
        }
    }
}
