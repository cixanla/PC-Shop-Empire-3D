using PCShopEmpire3D.Presentation.Interaction;
using UnityEngine;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeHud
    {
        [SerializeField]
        private CustomPcPackagingStationProjection customPcPackagingStation;
        [SerializeField]
        private CustomPcPackageDispatchProjection customPcPackageDispatch;
        [SerializeField]
        private CustomPcCustomerHandoverProjection customPcCustomerHandover;

        public CustomPcPackagingStationProjection CustomPcPackagingStation =>
            customPcPackagingStation;

        public CustomPcPackageDispatchProjection CustomPcPackageDispatch =>
            customPcPackageDispatch;

        public CustomPcCustomerHandoverProjection CustomPcCustomerHandover =>
            customPcCustomerHandover;

        public void ConfigureCustomPcPackage(
            CustomPcPackagingStationProjection packagingStation,
            CustomPcPackageDispatchProjection dispatchProjection,
            CustomPcCustomerHandoverProjection customerHandoverProjection)
        {
            customPcPackagingStation = packagingStation;
            customPcPackageDispatch = dispatchProjection;
            customPcCustomerHandover = customerHandoverProjection;
        }

        private string ResolveCustomPcPackagePrompt()
        {
            string prompt = customPcCustomerHandover != null
                ? customPcCustomerHandover.PromptText
                : string.Empty;
            if (!string.IsNullOrEmpty(prompt))
            {
                return prompt;
            }

            prompt = customPcPackageDispatch != null
                ? customPcPackageDispatch.PromptText
                : string.Empty;
            return string.IsNullOrEmpty(prompt) &&
                   customPcPackagingStation != null
                ? customPcPackagingStation.PromptText
                : prompt;
        }
    }
}
