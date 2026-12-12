#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Presentation.Interaction;
using PCShopEmpire3D.Orders;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeMarker
    {
        // Two separate player launches sharing only an isolated temporary slot. Camera
        // positioning is assisted. Every gameplay command goes through input actions.
        private IEnumerator RunGarageSaveSmoke(bool resume)
        {
            yield return null;
            if (Application.isEditor || !Debug.isDebugBuild ||
                !System.Array.Exists(System.Environment.GetCommandLineArgs(), arg =>
                    arg.StartsWith("-pse-garage-save-test=", System.StringComparison.Ordinal) &&
                    System.Guid.TryParseExact(arg.Substring("-pse-garage-save-test=".Length), "N", out _)))
            {
                Debug.LogError("GARAGE_SAVE_SMOKE isolated-slot-required");
                if (!Application.isEditor) Application.Quit(1);
                yield break;
            }

            var keyboard = AddNativeSmokeInputDevice<Keyboard>();
            var mouse = AddNativeSmokeInputDevice<Mouse>();
            var session = stockFlow.Session;
            var binding = stockFlow.ItemBinding;
            string stage = "start";
            bool passed = false;
            IEnumerator Press(Key key)
            {
                // Allow a full dynamic input update after a fixed step or assisted pose change.
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                Debug.Log($"GARAGE_SAVE_INPUT stage={stage} key={key} enabled={keyboard.enabled} " +
                    $"edge={keyboard[key].wasPressedThisFrame} focus={Application.isFocused} " +
                    $"paused={playerMotor.IsPaused} remaining={playerInput.InteractPressedThisFrame} " +
                    $"target={playerCarry.FocusedItem?.ItemIdValue} held={playerCarry.HeldItem?.ItemIdValue}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            IEnumerator Click()
            {
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                yield return null;
                Debug.Log($"GARAGE_SAVE_INPUT stage={stage} mouse={mouse.enabled} " +
                    $"edge={mouse.leftButton.wasPressedThisFrame} remaining={playerInput.PrimaryActionPressedThisFrame}");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
            }

            IEnumerator WaitForVisit(CustomerVisitState state)
            {
                float deadline = Time.realtimeSinceStartup + 24f;
                while (Time.realtimeSinceStartup < deadline && customerFlow.CurrentVisit?.State != state)
                    yield return null;
            }

            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                playerMotor.SetPaused(false);
                yield return new WaitForFixedUpdate();
                if (stockFlow.ResumedPaidGarage != resume) yield break;
                // Keep the assisted look pose stable between the queued input and Update.
                // Re-enable the motor before Escape so pause uses the normal input action.
                playerMotor.enabled = false;

                if (!resume)
                {
                    stage = "delivery";
                    SetPlayerPose(new Vector3(2.55f, 0.05f, -1.95f), Quaternion.Euler(0, 180f, 0));
                    yield return Press(Key.E);
                    if (session.Order.Status != PurchaseOrderStatus.Accepted) yield break;
                    stage = "open";
                    yield return Press(Key.E);
                    if (!binding.Parcel.IsOpened) yield break;
                    stage = "carry";
                    yield return Press(Key.E);
                    if (playerCarry.HeldItem != binding.Projection) yield break;
                    stage = "shelf";
                    SetPlayerPose(new Vector3(2.32f, 0.05f, 0.55f), Quaternion.Euler(0, 90f, 0));
                    yield return Click();
                    if (!playerCarry.PlacementValid) yield break;
                    yield return Press(Key.G);
                    if (playerCarry.IsCarrying) yield break;
                    stage = "offer";
                    MovePlayerToPhysicalItem(binding.Projection, -Vector3.right, 1.25f);
                    yield return Press(Key.E);
                    if (!session.TryGetShelfOffer(out _)) yield break;
                    stage = "browse";
                    yield return WaitForVisit(CustomerVisitState.Browsing);
                    if (customerFlow.CurrentVisit?.State != CustomerVisitState.Browsing) yield break;
                    stage = "consult";
                    MovePlayerToCustomPcCustomer();
                    yield return Press(Key.E);
                    if (!customerFlow.ConsultationCompleted) yield break;
                    stage = "buy";
                    MovePlayerToPhysicalItem(binding.Projection, -Vector3.right, 1.25f);
                    yield return Press(Key.G);
                    if (!binding.IsCustomerReserved) yield break;
                    stage = "queue";
                    yield return WaitForVisit(CustomerVisitState.AwaitingCheckout);
                    if (customerFlow.CurrentVisit?.State != CustomerVisitState.AwaitingCheckout) yield break;
                    stage = "checkout";
                    MovePlayerToCheckoutStation(1.45f);
                    yield return Click();
                    if (!binding.RequiresCheckoutCompletion) yield break;
                    stage = "payment";
                    MovePlayerToCheckoutStation(1.45f);
                    yield return Click();
                    if (!binding.IsCheckoutSettled) yield break;
                    stage = "exit";
                    yield return WaitForVisit(CustomerVisitState.Exited);
                    yield return null;
                    if (!stockFlow.CanSave) yield break;
                    stage = "pause";
                    playerMotor.enabled = true;
                    yield return Press(Key.Escape);
                    if (!playerMotor.IsPaused) yield break;
                    stage = "save";
                    yield return Press(Key.F5);
                    if (stockFlow.SaveMessage == null || !stockFlow.SaveMessage.StartsWith("Kaydedildi"))
                        yield break;
                }

                stage = "receipt";
                if (session.Order.Status != PurchaseOrderStatus.Accepted || !binding.Parcel.IsOpened ||
                    !binding.Parcel.OpenedShellVisualRoot.activeInHierarchy ||
                    binding.Projection.gameObject.activeSelf || session.TryGetItem(out _) ||
                    !session.TryGetPrototypeCheckoutSettlement(out var paid) ||
                    session.CheckoutSettlements.TransactionCount != 1 ||
                    session.Inventory.SerializedItemCount != 10 || session.Inventory.ReservationCount != 0 ||
                    customerFlow.CurrentVisit?.State != CustomerVisitState.Exited ||
                    customerFlow.CurrentVisit.ExitReason != CustomerVisitExitReason.Fulfilled ||
                    customerFlow.CustomerVisible || customerFlow.HasAssignedRoute ||
                    !stockFlow.CanSave || session.ValidateInvariants().IsFailure) yield break;

                string pickup = "pending";
                bool advanceStorage = resume && HasCommandLineArgument("-pse-garage-advance-storage");
                bool advanceCooler = resume && HasCommandLineArgument("-pse-garage-advance-cooler");
                if (advanceCooler && advanceStorage) yield break;
                if (advanceCooler)
                {
                    stage = "cooler-prerequisites";
                    if (!storageBinding.IsSecured || !dimmBinding.IsRetained || !processorBinding.IsRetained)
                        yield break;
                    if (!processorCoolerBinding.IsSeated)
                    {
                        stage = "cooler-pickup";
                        MovePlayerToPhysicalItem(processorCoolerBinding.PhysicalItem, -Vector3.forward, 1.25f);
                        yield return Press(Key.E);
                        if (!processorCoolerBinding.IsAuthorityInHands || stockFlow.CanSave) yield break;
                        stage = "cooler-align";
                        MovePlayerToProcessorCoolerSlot();
                        yield return Click();
                        if (!playerCarry.IsProcessorCoolerSeatMode) yield break;
                        yield return Press(Key.R);
                        stage = "cooler-seat";
                        yield return Press(Key.G);
                        if (!processorCoolerBinding.IsSeated || processorCoolerBinding.IsRetained) yield break;
                        pickup = "cooler-seated";
                    }
                    else
                    {
                        stage = "cooler-bracket";
                        bool tight = processorCoolerBinding.IsRetained;
                        MovePlayerToProcessorCoolerSlot();
                        yield return Click();
                        if (!processorCoolerBinding.IsSeated || processorCoolerBinding.IsRetained == tight)
                            yield break;
                        pickup = tight ? "cooler-loosened" : "cooler-secured";
                    }
                    if (session.AssemblyBuild.ProcessorCoolerMountOrientation !=
                        Assembly.ProcessorCoolerMountOrientation.Rotated180) yield break;
                }
                else if (advanceStorage)
                {
                    // Run only on a temporary slot. One launch inserts the SSD, the next
                    // turns its captive screw. Each write must survive a cold restart.
                    stage = "storage-prerequisites";
                    if (!dimmBinding.IsRetained || !processorBinding.IsRetained) yield break;
                    if (!storageBinding.IsSeated)
                    {
                        stage = "storage-pickup";
                        MovePlayerToPhysicalItem(storageBinding.PhysicalItem, -Vector3.forward, 1.25f);
                        yield return Press(Key.E);
                        if (!storageBinding.IsAuthorityInHands || stockFlow.CanSave) yield break;
                        stage = "storage-align";
                        MovePlayerToM2StorageSlot();
                        yield return Click();
                        if (!playerCarry.IsM2StorageSeatMode) yield break;
                        stage = "storage-seat";
                        yield return Press(Key.G);
                        if (!storageBinding.IsSeated || storageBinding.IsSecured) yield break;
                        pickup = "storage-seated";
                    }
                    else
                    {
                        stage = "storage-screw";
                        bool tight = storageBinding.IsSecured;
                        MovePlayerToM2StorageSlot();
                        yield return Click();
                        if (!storageBinding.IsSeated || storageBinding.IsSecured == tight) yield break;
                        pickup = tight ? "storage-loosened" : "storage-secured";
                    }
                }
                if (advanceStorage || advanceCooler)
                {
                    stage = advanceCooler ? "cooler-save" : "storage-save";
                    if (!stockFlow.CanSave || session.ValidateInvariants().IsFailure ||
                        session.CheckoutSettlements.TransactionCount != 1 ||
                        session.Inventory.SerializedItemCount != 10) yield break;
                    playerMotor.enabled = true;
                    yield return Press(Key.Escape);
                    if (!playerMotor.IsPaused) yield break;
                    yield return Press(Key.F5);
                    if (stockFlow.SaveMessage == null || !stockFlow.SaveMessage.StartsWith("Kaydedildi"))
                        yield break;
                }
                else if (resume)
                {
                    stage = "remaining-stock";
                    bool mounted = motherboardBinding.IsSeated;
                    bool memoryInstalled = dimmBinding.IsSeated;
                    bool storageInstalled = storageBinding.IsSeated;
                    bool coolerInstalled = processorCoolerBinding.IsSeated;
                    var loosePart = coolerInstalled ? graphicsCardBinding.PhysicalItem :
                        storageInstalled ? processorCoolerBinding.PhysicalItem :
                        memoryInstalled ? storageBinding.PhysicalItem :
                        mounted ? dimmBinding.PhysicalItem : motherboardBinding.PhysicalItem;
                    pickup = coolerInstalled ? "graphics-card" : storageInstalled ? "processor-cooler" :
                        memoryInstalled ? "storage" : mounted ? "memory" : "motherboard";
                    MovePlayerToPhysicalItem(loosePart, -Vector3.forward, 1.25f);
                    yield return Press(Key.E);
                    if (playerCarry.HeldItem != loosePart ||
                        !(coolerInstalled ? graphicsCardBinding.IsAuthorityInHands :
                            storageInstalled ? processorCoolerBinding.IsAuthorityInHands :
                            memoryInstalled ? storageBinding.IsAuthorityInHands :
                            mounted ? dimmBinding.IsAuthorityInHands : motherboardBinding.IsAuthorityInHands) ||
                        stockFlow.CanSave || session.ValidateInvariants().IsFailure) yield break;
                }
                passed = true;
                Debug.Log($"GARAGE_SAVE_SMOKE result=ok phase={(resume ? "resume" : "sale")} " +
                    $"cash={paid.GrossMinorUnits} transactions=1 stock=10 customer=fulfilled " +
                    $"pickup={pickup} input=keyboard+mouse assisted=true human=false");
            }
            finally
            {
                playerMotor.enabled = true;
                if (keyboard.added) InputSystem.RemoveDevice(keyboard);
                if (mouse.added) InputSystem.RemoveDevice(mouse);
                if (!passed)
                    Debug.LogError($"GARAGE_SAVE_SMOKE result=failed stage={stage} focus={Application.isFocused} " +
                        $"paused={playerMotor.IsPaused} customer={customerFlow.CurrentVisit?.State} " +
                        $"prompt={playerCarry.PromptText} reason={playerCarry.LastFailureCode} slot={stockFlow.SaveMessage}");
                Application.Quit(passed ? 0 : 1);
            }
        }
    }
}
#endif
