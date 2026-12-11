using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.World.Interaction;
using UnityEngine;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeMarker
    {
        [SerializeField]
        private CustomPcPackagingStationProjection customPcPackagingStation;
        [SerializeField]
        private CustomPcPackageDispatchProjection customPcPackageDispatch;
        [SerializeField]
        private CustomPcCustomerHandoverProjection customPcCustomerHandover;
        [SerializeField]
        private CustomPcPackagePhysicalBinding customPcPackageBinding;
        [SerializeField]
        private PhysicalItemProjection customPcPackage;

        public CustomPcPackagingStationProjection CustomPcPackagingStation =>
            customPcPackagingStation;

        public CustomPcPackageDispatchProjection CustomPcPackageDispatch =>
            customPcPackageDispatch;

        public CustomPcCustomerHandoverProjection CustomPcCustomerHandover =>
            customPcCustomerHandover;

        public CustomPcPackagePhysicalBinding CustomPcPackageBinding =>
            customPcPackageBinding;

        public PhysicalItemProjection CustomPcPackage => customPcPackage;

        public bool HasCustomPcPackagingR68Runtime =>
            customPcPackagingStation != null &&
            customPcPackagingStation.StockFlow == stockFlow &&
            customPcPackagingStation.PlayerInput == playerInput &&
            customPcPackagingStation.PlayerMotor == playerMotor &&
            customPcPackagingStation.PlayerCarry == playerCarry &&
            customPcPackageDispatch != null &&
            customPcPackageDispatch.PlayerInput == playerInput &&
            customPcPackageDispatch.PlayerMotor == playerMotor &&
            customPcPackageDispatch.PlayerCarry == playerCarry &&
            customPcPackageBinding != null &&
            customPcPackageBinding.StockFlow == stockFlow &&
            customPcPackageBinding.PackageItem == customPcPackage &&
            customPcPackageBinding.SourceProjections.Count ==
                CustomPcPackagePhysicalBinding.RequiredSourceProjectionCount &&
            customPcPackage != null &&
            customPcPackage.CarryProfile == PhysicalCarryProfile.LargeBox &&
            customPcPackage.ItemIdValue ==
                GarageStockFlowSession.PrototypeCustomPcPackageIdValue &&
            customPcPackagingStation.PackageBinding == customPcPackageBinding &&
            customPcPackageDispatch.PackageBinding == customPcPackageBinding;

        public bool HasCustomPcCustomerHandoverR69Runtime =>
            HasCustomPcPackagingR68Runtime &&
            customPcCustomerHandover != null &&
            customPcCustomerHandover.StockFlow == stockFlow &&
            customPcCustomerHandover.PlayerInput == playerInput &&
            customPcCustomerHandover.PlayerMotor == playerMotor &&
            customPcCustomerHandover.PlayerCarry == playerCarry &&
            customPcCustomerHandover.PackageBinding == customPcPackageBinding &&
            customPcCustomerHandover.InteractionCollider != null &&
            customPcCustomerHandover.HandoverAnchor != null &&
            customPcCustomerHandover.StatusText != null;

        public void ConfigureCustomPcPackaging(
            CustomPcPackagingStationProjection packagingStation,
            CustomPcPackageDispatchProjection dispatchProjection,
            CustomPcCustomerHandoverProjection customerHandoverProjection,
            CustomPcPackagePhysicalBinding packageBinding,
            PhysicalItemProjection packageProjection)
        {
            customPcPackagingStation = packagingStation;
            customPcPackageDispatch = dispatchProjection;
            customPcCustomerHandover = customerHandoverProjection;
            customPcPackageBinding = packageBinding;
            customPcPackage = packageProjection;
        }
    }
}
