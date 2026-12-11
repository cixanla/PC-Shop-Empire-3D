using System.Collections.Generic;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PSE.Economy")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PCShopEmpire3D.EditModeTests")]

namespace PCShopEmpire3D.Assembly
{
    internal sealed class AssemblyTerminalClosurePlan
    {
        internal AssemblyTerminalClosurePlan(AssemblyBuildAuthority owner,
            InventoryWorkOrderConsumptionPlan inventoryPlan, AssemblyBuildSnapshot assembly,
            ElectricalReadinessSnapshot electrical)
        {
            Owner = owner;
            InventoryPlan = inventoryPlan;
            Assembly = assembly;
            Electrical = electrical;
        }

        internal AssemblyBuildAuthority Owner { get; }
        internal InventoryWorkOrderConsumptionPlan InventoryPlan { get; }
        internal AssemblyBuildSnapshot Assembly { get; }
        internal ElectricalReadinessSnapshot Electrical { get; }
    }

    public sealed partial class AssemblyBuildAuthority
    {
        private AssemblyTerminalClosurePlan _terminalClosure;

        public bool IsTerminalClosed => _terminalClosure != null;

        internal OperationResult<AssemblyTerminalClosurePlan> PrepareTerminalClosure(
            InventoryWorkOrderConsumptionPlan inventoryPlan)
        {
            if (IsTerminalClosed || inventoryPlan == null || inventoryPlan.IsReplay ||
                _isElectricallyEnergized || _electricalPowerStateOwner == null ||
                _inventory.ValidatePreparedWorkOrderConsumption(inventoryPlan).IsFailure ||
                ValidateInvariants().IsFailure)
            {
                return OperationResult<AssemblyTerminalClosurePlan>.Fail(AssemblyFailures.TerminalClosureInvalid);
            }

            var ready = EvaluateElectricalReadiness();
            if (ready.IsFailure || !HasExactTerminalItems(inventoryPlan.Receipt, ready.Value))
                return OperationResult<AssemblyTerminalClosurePlan>.Fail(AssemblyFailures.TerminalClosureInvalid);

            return OperationResult<AssemblyTerminalClosurePlan>.Success(new AssemblyTerminalClosurePlan(
                this, inventoryPlan, GetSnapshot(), ready.Value));
        }

        internal OperationResult ValidatePreparedTerminalClosure(AssemblyTerminalClosurePlan plan)
        {
            if (plan == null || !ReferenceEquals(plan.Owner, this) || IsTerminalClosed ||
                _isElectricallyEnergized || _electricalPowerStateOwner == null ||
                plan.InventoryPlan == null || plan.InventoryPlan.IsReplay ||
                _inventory.ValidatePreparedWorkOrderConsumption(plan.InventoryPlan).IsFailure ||
                !GetSnapshot().HasSameStateAs(plan.Assembly) ||
                !CreateElectricalReadinessSnapshot().HasSameStateAs(plan.Electrical) ||
                !HasExactTerminalItems(plan.InventoryPlan.Receipt, plan.Electrical) ||
                ValidateInvariants().IsFailure)
                return OperationResult.Fail(AssemblyFailures.TerminalClosureInvalid);
            return OperationResult.Success();
        }

        /// <summary>
        /// Commits Inventory and the mechanical terminal state together. No callback or
        /// fallible domain operation occurs after Inventory commits. A settlement coordinator
        /// must finish its ledger/delivery/tender preflight before entering this method.
        /// </summary>
        internal OperationResult<InventoryWorkOrderConsumptionReceipt> CommitPreparedTerminalClosure(
            AssemblyTerminalClosurePlan plan)
        {
            var valid = ValidatePreparedTerminalClosure(plan);
            if (valid.IsFailure)
                return OperationResult<InventoryWorkOrderConsumptionReceipt>.Fail(valid.Error);
            var consumed = _inventory.CommitPreparedWorkOrderConsumption(plan.InventoryPlan);
            if (consumed.IsFailure) return consumed;
            _terminalClosure = plan;
            return consumed;
        }

        internal bool OwnsTerminalConsumption(InventoryWorkOrderConsumptionReceipt receipt) =>
            _terminalClosure != null && ReferenceEquals(_terminalClosure.InventoryPlan.Receipt, receipt) &&
            ValidateInvariants().IsSuccess;

        private bool ValidateTerminalClosureInvariant()
        {
            if (_terminalClosure == null) return true;
            return ReferenceEquals(_terminalClosure.Owner, this) && !_isElectricallyEnergized &&
                   _electricalPowerStateOwner != null &&
                   _terminalClosure.InventoryPlan != null && !_terminalClosure.InventoryPlan.IsReplay &&
                   _inventory.OwnsWorkOrderConsumption(_terminalClosure.InventoryPlan.Receipt) &&
                   GetSnapshot().HasSameStateAs(_terminalClosure.Assembly) &&
                   CreateElectricalReadinessSnapshot().HasSameStateAs(_terminalClosure.Electrical) &&
                   HasExactTerminalItems(_terminalClosure.InventoryPlan.Receipt, _terminalClosure.Electrical);
        }

        private bool TryGetHistoricalAssemblyItem(StableId<ItemInstanceIdScope> itemId,
            out InventoryItemRecord item)
        {
            if (!IsTerminalClosed) return _inventory.TryGetSerializedItem(itemId, out item);
            item = null;
            if (!ValidateTerminalClosureInvariant()) return false;
            foreach (var line in _terminalClosure.InventoryPlan.Receipt.Lines)
            {
                if (line.Item.Id != itemId) continue;
                item = line.Item;
                return true;
            }
            return false;
        }

        private static bool HasExactTerminalItems(InventoryWorkOrderConsumptionReceipt receipt,
            ElectricalReadinessSnapshot ready)
        {
            if (receipt == null || ready == null || receipt.Lines.Count != 10) return false;
            var items = new HashSet<StableId<ItemInstanceIdScope>> {
                ready.MotherboardItemId, ready.ProcessorItemId, ready.MemoryItemId,
                ready.StorageItemId, ready.ProcessorCoolerItemId, ready.GraphicsCardItemId,
                ready.PowerSupplyItemId, ready.Atx24PowerCableItemId, ready.Eps12vPowerCableItemId,
                ready.PcieGpuPowerCableItemId };
            if (items.Count != 10 || items.Contains(default)) return false;
            foreach (var line in receipt.Lines)
                if (line?.Item == null || !items.Remove(line.Item.Id)) return false;
            return items.Count == 0;
        }
    }
}
