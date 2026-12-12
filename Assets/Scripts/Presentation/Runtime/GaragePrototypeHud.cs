using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Presentation.Player;
using UnityEngine;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeHud : MonoBehaviour
    {
        [SerializeField] private FirstPersonMotor motor;
        [SerializeField] private PlayerCarryController carryController;
        [SerializeField] private GarageStockFlowRuntime stockFlow;
        [SerializeField] private GarageCustomerFlowRuntime customerFlow;
        [SerializeField] private CheckoutStationProjection checkoutStation;
        [SerializeField] private CustomPcWorkTicketStationProjection customPcWorkTicketStation;
        [SerializeField]
        private ElectricalPowerTestStationProjection electricalPowerTestStation;

        public CheckoutStationProjection CheckoutStation => checkoutStation;

        public CustomPcWorkTicketStationProjection CustomPcWorkTicketStation =>
            customPcWorkTicketStation;

        public ElectricalPowerTestStationProjection ElectricalPowerTestStation =>
            electricalPowerTestStation;

        public bool UsesCompactAssemblyUi =>
            carryController != null && carryController.HasAssemblyPromptOwnership;

        public string EffectivePromptText
        {
            get
            {
                if (UsesCompactAssemblyUi)
                {
                    return carryController.PromptText;
                }

                string prompt = checkoutStation != null
                    ? checkoutStation.PromptText
                    : string.Empty;
                if (string.IsNullOrEmpty(prompt) && customPcWorkTicketStation != null)
                {
                    prompt = customPcWorkTicketStation.PromptText;
                }

                if (string.IsNullOrEmpty(prompt))
                {
                    prompt = ResolveCustomPcPackagePrompt();
                }

                if (string.IsNullOrEmpty(prompt) && electricalPowerTestStation != null)
                {
                    prompt = electricalPowerTestStation.PromptText;
                }

                if (string.IsNullOrEmpty(prompt) && customerFlow != null)
                {
                    prompt = customerFlow.ContextualPromptText;
                }

                if (string.IsNullOrEmpty(prompt) && carryController != null)
                {
                    prompt = carryController.PromptText;
                }

                return prompt;
            }
        }

        public void Configure(
            FirstPersonMotor playerMotor,
            PlayerCarryController playerCarryController,
            GarageStockFlowRuntime garageStockFlow = null,
            GarageCustomerFlowRuntime garageCustomerFlow = null,
            CheckoutStationProjection physicalCheckoutStation = null,
            CustomPcWorkTicketStationProjection physicalCustomPcWorkTicketStation = null,
            ElectricalPowerTestStationProjection physicalElectricalPowerTestStation = null)
        {
            motor = playerMotor;
            carryController = playerCarryController;
            stockFlow = garageStockFlow;
            customerFlow = garageCustomerFlow;
            checkoutStation = physicalCheckoutStation;
            customPcWorkTicketStation = physicalCustomPcWorkTicketStation;
            electricalPowerTestStation = physicalElectricalPowerTestStation;
        }

        private void OnGUI()
        {
            GUI.color = Color.white;
            if (motor != null && motor.IsPaused)
            {
                DrawPauseMenu();
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            PrepareStyles();
            if (!UsesCompactAssemblyUi && stockFlow != null)
                DrawGarageGuide();
            DrawLoadNotice();
            DrawPrompt(EffectivePromptText);

            float x = Screen.width * 0.5f;
            float y = Screen.height * 0.5f;
            Fill(new Rect(x - 7f, y - 1f, 14f, 2f), Color.white);
            Fill(new Rect(x - 1f, y - 7f, 2f, 14f), Color.white);
        }
    }
}
