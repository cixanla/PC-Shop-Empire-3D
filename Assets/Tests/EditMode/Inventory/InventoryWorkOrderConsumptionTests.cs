using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Inventory;
using Allocation = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderAllocationReceipt;
using KitReceipt = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitReceipt;
using KitStage = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitStage;
using Transfer = PCShopEmpire3D.Inventory.InventorySerializedReservationWorkOrderBuildKitAssemblyTransferReceipt;

namespace PCShopEmpire3D.Tests.EditMode.Inventory
{
    public sealed class InventoryWorkOrderConsumptionTests
    {
        [TestCase(1)]
        [TestCase(10)]
        public void CloseConsumesTheWholeSetOnceAndPreservesOwnedHistory(int count)
        {
            var fixture = new Fixture(count);
            InventoryAuthority inventory = fixture.Inventory;
            long before = inventory.Revision;
            var plan = fixture.Prepare();
            Assert.That(inventory.SerializedItemCount, Is.EqualTo(count));
            Assert.That(inventory.ReservationCount, Is.EqualTo(count));
            Assert.That(inventory.Revision, Is.EqualTo(before));
            Assert.That(inventory.OwnsWorkOrderConsumption(plan.Receipt), Is.False);

            var result = inventory.CommitPreparedWorkOrderConsumption(plan);
            Assert.That(result.IsSuccess, Is.True, result.Error.ToString());
            Assert.That(inventory.Revision, Is.EqualTo(before + 1));
            Assert.That(inventory.SerializedItemCount, Is.Zero);
            Assert.That(inventory.ReservationCount, Is.Zero);
            Assert.That(result.Value.Lines.Count, Is.EqualTo(count));
            Assert.That(inventory.OwnsWorkOrderConsumption(result.Value), Is.True);
            Assert.That(inventory.OwnsSerializedReservationWorkOrderAllocation(fixture.Allocation), Is.False);
            Assert.That(inventory.OwnsSerializedReservationWorkOrderAllocationHistory(fixture.Allocation), Is.True);
            Assert.That(inventory.OwnsManagedSerializedReservationSet(fixture.Allocation.ReservationSetAccess), Is.False);
            Assert.That(inventory.OwnsManagedSerializedReservationSetHistory(fixture.Allocation.ReservationSetAccess), Is.True);
            Assert.That(inventory.ValidateInvariants().IsSuccess, Is.True);

            var replay = fixture.Prepare();
            Assert.That(replay.IsReplay, Is.True);
            Assert.That(inventory.CommitPreparedWorkOrderConsumption(replay).Value, Is.SameAs(result.Value));
            Assert.That(inventory.Revision, Is.EqualTo(before + 1));
            Assert.That(inventory.CommitPreparedWorkOrderConsumption(plan).Error,
                Is.EqualTo(InventoryFailures.WorkOrderConsumptionStale));
            Assert.That(inventory.PrepareWorkOrderConsumption(Id<InventoryWorkOrderConsumptionIdScope>("close.other"),
                fixture.Allocation).IsFailure, Is.True);
            foreach (var line in result.Value.Lines)
            {
                Assert.That(inventory.TryGetSerializedItem(line.Item.Id, out _), Is.False);
                Assert.That(line.Item.UnitCost, Is.EqualTo(fixture.Cost));
                Assert.That(inventory.OwnsWorkOrderBuildKitReceipt(line.Placement), Is.False);
                Assert.That(inventory.PrepareSerializedItemTransfer(line.Item.Id, fixture.Hands,
                    line.AssemblyHandoff.AssemblyAccess).IsFailure, Is.True);
            }
        }

        [Test]
        public void IncompleteAssemblyCustodyAndGenericManagedConsumptionDoNotMutate()
        {
            var fixture = new Fixture(2, stageLast: false);
            long revision = fixture.Inventory.Revision;
            Assert.That(fixture.Inventory.PrepareWorkOrderConsumption(fixture.CloseId, fixture.Allocation).IsFailure,
                Is.True);
            Assert.That(fixture.Inventory.ConsumeReservations(new[] { fixture.Requests[0].ReservationId }).IsFailure,
                Is.True);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void StaleForeignNullAndOverflowPlansLeaveEveryItemUntouched()
        {
            var fixture = new Fixture(2);
            var foreign = new Fixture(2);
            var plan = fixture.Prepare();
            Assert.That(foreign.Inventory.CommitPreparedWorkOrderConsumption(plan).IsFailure, Is.True);
            Assert.That(fixture.Inventory.CommitPreparedWorkOrderConsumption(null).IsFailure, Is.True);
            Assert.That(fixture.Inventory.PrepareWorkOrderConsumption(default, fixture.Allocation).IsFailure, Is.True);
            Assert.That(fixture.Inventory.PrepareWorkOrderConsumption(fixture.CloseId, foreign.Allocation).IsFailure, Is.True);
            fixture.Register("container.unrelated", InventoryContainerKind.WorldFloor, 1);
            long revision = fixture.Inventory.Revision;
            Assert.That(fixture.Inventory.CommitPreparedWorkOrderConsumption(plan).Error,
                Is.EqualTo(InventoryFailures.WorkOrderConsumptionStale));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            SetField(fixture.Inventory, "<Revision>k__BackingField", long.MaxValue);
            Assert.That(fixture.Inventory.PrepareWorkOrderConsumption(fixture.CloseId, fixture.Allocation).Error,
                Is.EqualTo(InventoryFailures.RevisionOverflow));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.EqualTo(2));
        }

        [Test]
        public void ConsumedIdentitiesCannotReturnThroughSingleOrSetIntakeAndReservations()
        {
            var fixture = new Fixture(2);
            var closed = fixture.Inventory.CommitPreparedWorkOrderConsumption(fixture.Prepare()).Value;
            var line = closed.Lines[0];
            long revision = fixture.Inventory.Revision;
            Assert.That(fixture.Inventory.ReceiveSerializedItem(line.Item.Id, fixture.Product, fixture.Floor,
                InventoryCondition.New, fixture.Cost).Error, Is.EqualTo(InventoryFailures.DuplicateItem));
            var intake = InventoryIntake.Create(new[] {
                InventorySerializedIntake.Create(line.Item.Id, fixture.Product, InventoryCondition.New, fixture.Cost).Value,
                InventorySerializedIntake.Create(Id<ItemInstanceIdScope>("item.intake-fresh"), fixture.Product,
                    InventoryCondition.New, fixture.Cost).Value }, null).Value;
            Assert.That(fixture.Inventory.ReceiveIntake(fixture.Floor, intake).Error,
                Is.EqualTo(InventoryFailures.DuplicateItem));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.Zero);
            var fresh = Id<ItemInstanceIdScope>("item.fresh");
            Assert.That(fixture.Inventory.ReceiveSerializedItem(fresh, fixture.Product, fixture.Floor,
                InventoryCondition.New, fixture.Cost).IsSuccess, Is.True);
            var claim = Id<InventoryClaimIdScope>("claim.fresh");
            Assert.That(fixture.Inventory.ReserveSerializedItem(line.Reservation.Id, claim, fresh).Error,
                Is.EqualTo(InventoryFailures.DuplicateReservation));
            Assert.That(fixture.Inventory.ReserveSerializedItems(new[] {
                InventorySerializedReservationRequest.Create(line.Reservation.Id, claim, fresh).Value }).Error,
                Is.EqualTo(InventoryFailures.DuplicateReservation));
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision + 1));
            Assert.That(fixture.Inventory.OwnsWorkOrderConsumption(closed), Is.True);
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void NextWorkOrderReusesWorkbenchAndKitWithoutChangingOldProof()
        {
            var fixture = new Fixture(2);
            var closed = fixture.Inventory.CommitPreparedWorkOrderConsumption(fixture.Prepare()).Value;
            Allocation oldAllocation = fixture.Allocation;
            fixture.CreateOrder("second", stageLast: false);
            Assert.That(fixture.Inventory.OwnsSerializedReservationWorkOrderAllocation(fixture.Allocation), Is.True);
            Assert.That(fixture.Inventory.OwnsSerializedReservationWorkOrderAllocationHistory(oldAllocation), Is.True);
            Assert.That(fixture.Inventory.OwnsWorkOrderConsumption(closed), Is.True);
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [TestCase("item")]
        [TestCase("reservation")]
        [TestCase("pickup")]
        [TestCase("handoff")]
        [TestCase("transfer")]
        [TestCase("append")]
        [TestCase("null-transfer")]
        [TestCase("null-registration")]
        [TestCase("allocation-revision")]
        [TestCase("allocation-workbench")]
        public void CorruptedTerminalEvidenceFailsHistoryInvariantAndReplay(string part)
        {
            var fixture = new Fixture(2);
            var closed = fixture.Inventory.CommitPreparedWorkOrderConsumption(fixture.Prepare()).Value;
            var line = closed.Lines[0];
            switch (part)
            {
                case "item": SetField(line.Item, "<StateFlags>k__BackingField",
                    InventorySerializedItemStateFlags.PreAppliedConsumableConsumed); break;
                case "reservation": SetField(line.Reservation, "<Quantity>k__BackingField", 2); break;
                case "pickup": SetField(line.Pickup, "<AppliedRevision>k__BackingField", 1L); break;
                case "handoff": SetField(line.AssemblyHandoff, "<AppliedRevision>k__BackingField", 1L); break;
                case "transfer": SetField(line.Registration.AssemblyTransferReceipts[0],
                    "<AppliedRevision>k__BackingField", closed.AppliedRevision); break;
                case "append":
                    Assert.That(line.Registration.TryPublishAssemblyTransfer(new Transfer(fixture.Inventory,
                        line.AssemblyHandoff, line.Item.ContainerId, fixture.Hands, KitStage.AssemblyHands,
                        closed.AppliedRevision + 1)), Is.True);
                    break;
                case "null-transfer":
                    ((IList<Transfer>)line.Registration.AssemblyTransferReceipts)[0] = null;
                    break;
                case "null-registration": SetField(line, "<Registration>k__BackingField", null); break;
                case "allocation-revision": SetField(fixture.Allocation, "<AppliedRevision>k__BackingField", 1L); break;
                case "allocation-workbench": SetField(fixture.Allocation, "<WorkbenchContainerId>k__BackingField",
                    Id<ContainerIdScope>("container.assembly.0")); break;
            }
            long revision = fixture.Inventory.Revision;
            Assert.That(fixture.Inventory.OwnsWorkOrderConsumption(closed), Is.False);
            Assert.That(fixture.Inventory.OwnsSerializedReservationWorkOrderAllocationHistory(fixture.Allocation), Is.False);
            Assert.That(fixture.Inventory.ValidateInvariants().IsFailure, Is.True);
            Assert.That(fixture.Inventory.PrepareWorkOrderConsumption(fixture.CloseId, fixture.Allocation).IsFailure, Is.True);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.Zero);
        }

        [Test]
        public void MutatingPreparedEvidenceWithoutRevisionChangeRejectsBeforeAnyConsumption()
        {
            var fixture = new Fixture(2);
            var plan = fixture.Prepare();
            long revision = fixture.Inventory.Revision;
            SetField(plan.Receipt.Lines[1].Item, "<UnitCost>k__BackingField",
                InventoryUnitCost.Create("EUR", 999).Value);
            Assert.That(fixture.Inventory.CommitPreparedWorkOrderConsumption(plan).IsFailure, Is.True);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [Test]
        public void ForgedCrossLinePlanCannotConsumeItemsWithAnotherLinesCustody()
        {
            var fixture = new Fixture(2);
            var prepared = fixture.Prepare();
            var second = prepared.Receipt.Lines[1];
            Assert.That(fixture.Inventory.TryGetSerializedItem(fixture.Requests[0].ItemId, out var item), Is.True);
            Assert.That(fixture.Inventory.TryGetReservation(fixture.Requests[0].ReservationId, out var reservation), Is.True);
            var forgedLine = new InventoryWorkOrderConsumedLine(item, reservation, second.Registration);
            long revision = fixture.Inventory.Revision;
            var forged = new InventoryWorkOrderConsumptionPlan(new InventoryWorkOrderConsumptionReceipt(
                fixture.Inventory, fixture.CloseId, fixture.Allocation, new[] { forgedLine, second }, revision + 1),
                revision, false);
            Assert.That(fixture.Inventory.CommitPreparedWorkOrderConsumption(forged).IsFailure, Is.True);
            Assert.That(fixture.Inventory.Revision, Is.EqualTo(revision));
            Assert.That(fixture.Inventory.SerializedItemCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ReservationCount, Is.EqualTo(2));
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LaterSourceOrHandsClaimCannotInvalidateConsumedHistory(bool hands)
        {
            var fixture = new Fixture(2);
            var closed = fixture.Inventory.CommitPreparedWorkOrderConsumption(fixture.Prepare()).Value;
            Assert.That(fixture.Inventory.ClaimManagedSerializedTransferContainer(
                hands ? fixture.Hands : fixture.Floor).IsSuccess, Is.True);
            Assert.That(fixture.Inventory.OwnsWorkOrderConsumption(closed), Is.True);
            Assert.That(fixture.Inventory.ValidateInvariants().IsSuccess, Is.True);
            Assert.That(fixture.Inventory.CommitPreparedWorkOrderConsumption(fixture.Prepare()).Value, Is.SameAs(closed));
        }

        private static StableId<T> Id<T>(string value) where T : IStableIdScope => StableId<T>.Parse(value);

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(target, value);
        }

        internal sealed class Fixture
        {
            internal readonly StableId<ProductDefinitionIdScope> Product = Id<ProductDefinitionIdScope>("product.board");
            internal readonly StableId<ContainerIdScope> Floor = Id<ContainerIdScope>("container.floor");
            internal readonly StableId<ContainerIdScope> Hands = Id<ContainerIdScope>("container.hands");
            internal readonly StableId<ContainerIdScope> TicketBench = Id<ContainerIdScope>("container.ticket-bench");
            internal readonly StableId<InventoryWorkOrderConsumptionIdScope> CloseId = Id<InventoryWorkOrderConsumptionIdScope>("close.first");
            internal readonly InventoryUnitCost Cost = InventoryUnitCost.Create("EUR", 12500).Value;
            internal readonly InventoryAuthority Inventory;
            internal readonly ProductCatalog Catalog;
            internal readonly InventorySerializedTransferAccess[] KitAccess;
            internal readonly InventorySerializedTransferAccess[] AssemblyAccess;
            internal readonly int Count;
            internal Allocation Allocation;
            internal InventorySerializedReservationRequest[] Requests;

            internal Fixture(int count, bool stageLast = true)
            {
                Count = count;
                var product = ProductDefinition.Create(Product, Id<ProductCategoryIdScope>("pc-components"),
                    "Board", ProductTrackingPolicy.SerializedInstance, 730).Value;
                Catalog = ProductCatalog.Create(new[] { product }).Value;
                Inventory = InventoryAuthority.Create(Catalog).Value;
                Register(Floor.Value, InventoryContainerKind.WorldFloor, 100);
                Register(Hands.Value, InventoryContainerKind.ActorHands, 1);
                Register(TicketBench.Value, InventoryContainerKind.Workbench, 1);
                KitAccess = new InventorySerializedTransferAccess[count];
                AssemblyAccess = new InventorySerializedTransferAccess[count];
                for (int i = 0; i < count; i++)
                {
                    Register("container.kit." + i, InventoryContainerKind.BuildKit, 1);
                    Register("container.assembly." + i, InventoryContainerKind.Workbench, 1);
                    KitAccess[i] = Inventory.ClaimManagedSerializedTransferContainer(Id<ContainerIdScope>("container.kit." + i)).Value;
                    AssemblyAccess[i] = Inventory.ClaimManagedSerializedTransferContainer(Id<ContainerIdScope>("container.assembly." + i)).Value;
                }
                CreateOrder("first", stageLast);
            }

            internal void Register(string id, InventoryContainerKind kind, int capacity) =>
                Assert.That(Inventory.RegisterContainer(InventoryContainerDefinition.Create(
                    Id<ContainerIdScope>(id), kind, capacity).Value).IsSuccess, Is.True);

            internal InventoryWorkOrderConsumptionPlan Prepare()
            {
                var result = Inventory.PrepareWorkOrderConsumption(CloseId, Allocation);
                Assert.That(result.IsSuccess, Is.True, result.Error.ToString());
                return result.Value;
            }

            internal void CreateOrder(string order, bool stageLast)
            {
                Requests = new InventorySerializedReservationRequest[Count];
                for (int i = 0; i < Count; i++)
                {
                    var item = Id<ItemInstanceIdScope>("item." + order + "." + i);
                    Assert.That(Inventory.ReceiveSerializedItem(item, Product, Floor, InventoryCondition.New, Cost).IsSuccess, Is.True);
                    Requests[i] = InventorySerializedReservationRequest.Create(
                        Id<ReservationIdScope>("reservation." + order + "." + i),
                        Id<InventoryClaimIdScope>("claim." + order), item).Value;
                }
                var access = Inventory.ReserveManagedSerializedItems(
                    Id<InventorySerializedReservationSetOperationIdScope>("reserve." + order), Requests);
                Assert.That(access.IsSuccess, Is.True, access.Error.ToString());
                var allocated = Inventory.AllocateManagedSerializedReservationSetToWorkOrder(access.Value,
                    Id<InventorySerializedReservationWorkOrderOperationIdScope>("allocate." + order),
                    Id<InventorySerializedReservationWorkOrderIdScope>("order." + order),
                    Id<InventorySerializedReservationWorkTicketIdScope>("ticket." + order), TicketBench);
                Assert.That(allocated.IsSuccess, Is.True, allocated.Error.ToString());
                Allocation = allocated.Value;
                for (int i = 0; i < Count; i++)
                {
                    var pickup = Inventory.PickupReservedWorkOrderLineForBuildKit(Allocation, KitAccess[i],
                        Id<InventorySerializedReservationWorkOrderBuildKitOperationIdScope>("pickup." + order + "." + i),
                        Id<InventorySerializedReservationWorkOrderLineIdScope>("line." + order + "." + i), Product,
                        Requests[i].ItemId, Requests[i].ReservationId, PcComponentKind.Motherboard,
                        Floor, Hands, Id<ContainerIdScope>("container.kit." + i));
                    Assert.That(pickup.IsSuccess, Is.True, pickup.Error.ToString());
                    var placed = Inventory.PlaceReservedWorkOrderLineInBuildKit(pickup.Value);
                    Assert.That(placed.IsSuccess, Is.True, placed.Error.ToString());
                    if (!stageLast && i == Count - 1) continue;
                    var released = Inventory.ReleaseReservedMotherboardForAssembly(placed.Value,
                        Id<InventorySerializedReservationWorkOrderBuildKitAssemblyOperationIdScope>("handoff." + order + "." + i),
                        Id<ContainerIdScope>("container.assembly." + i), Inventory.Revision);
                    Assert.That(released.IsSuccess, Is.True, released.Error.ToString());
                    var seated = Inventory.PrepareSerializedItemTransfer(Requests[i].ItemId,
                        Id<ContainerIdScope>("container.assembly." + i), AssemblyAccess[i]);
                    Assert.That(seated.IsSuccess, Is.True, seated.Error.ToString());
                    Assert.That(Inventory.CommitPreparedSerializedItemTransfer(seated.Value).IsSuccess, Is.True);
                }
                Assert.That(Inventory.ValidateInvariants().IsSuccess, Is.True);
            }
        }
    }
}
