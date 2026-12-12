using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using PCShopEmpire3D.Actors;
using PCShopEmpire3D.Assembly;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;
using PCShopEmpire3D.Inventory;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Tests.EditMode.Orders
{
    using PCShopEmpire3D.Orders;

    public sealed class CustomPcWorkOrderSnapshotTests
    {
        [Test]
        public void EmptyWorkbenchCapturesOnlyVersionRevisionAndWorkbench()
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            byte[] bytes = Require(authority.CaptureSnapshot());

            using (var reader = Open(bytes))
            {
                AssertHeader(reader, authority, 0);
                Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));
            }

            Assert.That(Require(authority.CaptureSnapshot()), Is.EqualTo(bytes));
            Assert.That(authority.WorkTicketCount, Is.Zero);
        }

        [Test]
        public void IssuedOrderCapturesTicketOperationAndExactLinesDeterministically()
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            var quote = fixture.CreateQuote();
            var issue = fixture.Issue(quote);
            var order = issue.BuildOrder;
            var ticket = issue.WorkTicket;
            Assert.That(authority.TryGetWorkTicket(ticket.Id, out var posted), Is.True);
            Assert.That(posted, Is.SameAs(ticket));
            Assert.That(ticket.BuildOrder, Is.SameAs(order));
            byte[] inventoryBefore = Require(authority.Inventory.CaptureSnapshot()).CopyBytes();

            byte[] bytes = Require(authority.CaptureSnapshot());
            using (var reader = Open(bytes))
            {
                AssertHeader(reader, authority, 1);
                Assert.That(ReadText(reader), Is.EqualTo(order.Id.Value));
                Assert.That(ReadText(reader), Is.EqualTo(ticket.Id.Value));
                Assert.That(ReadText(reader), Is.EqualTo(order.OperationId.Value));
                Assert.That(ReadText(reader), Is.EqualTo(quote.Id.Value));
                Assert.That(ReadText(reader), Is.EqualTo(quote.Request.Id.Value));
                Assert.That(ReadText(reader), Is.EqualTo(quote.Request.CustomerBinding.Id.Value));
                Assert.That(ReadText(reader), Is.EqualTo(quote.InventoryClaimId.Value));
                Assert.That(reader.ReadInt64(), Is.EqualTo(order.IssuedAt.Tick));
                Assert.That(reader.ReadInt64(), Is.EqualTo(order.IssuedAt.ElapsedMilliseconds));
                Assert.That(reader.ReadInt64(), Is.EqualTo(order.InventoryAllocationRevision));
                Assert.That(reader.ReadInt32(), Is.EqualTo((int)order.Status));
                Assert.That(reader.ReadInt32(), Is.EqualTo((int)ticket.Status));
                Assert.That(reader.ReadInt32(), Is.EqualTo(10));
                foreach (var line in order.Lines)
                {
                    Assert.That(ReadText(reader), Is.EqualTo(line.LineId.Value));
                    Assert.That(ReadText(reader), Is.EqualTo(line.ProductId.Value));
                    Assert.That(ReadText(reader), Is.EqualTo(line.ItemId.Value));
                    Assert.That(ReadText(reader), Is.EqualTo(line.ReservationId.Value));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)line.ComponentKind));
                    Assert.That(reader.ReadInt32(), Is.EqualTo((int)line.PowerCableType));
                    Assert.That(ReadText(reader), Is.EqualTo(line.UnitCost.CurrencyCode));
                    Assert.That(reader.ReadInt64(), Is.EqualTo(line.UnitCost.MinorUnits));
                    Assert.That(ReadText(reader), Is.EqualTo(line.UnitPrice.Currency.Value));
                    Assert.That(reader.ReadInt64(), Is.EqualTo(line.UnitPrice.MinorUnits));
                }

                Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));
            }

            Assert.That(fixture.Issue(quote), Is.SameAs(issue));
            Assert.That(Require(authority.CaptureSnapshot()), Is.EqualTo(bytes));
            Assert.That(Require(authority.Inventory.CaptureSnapshot()).CopyBytes(), Is.EqualTo(inventoryBefore));
            bytes[0] = 0;
            Assert.That(Require(authority.CaptureSnapshot())[0], Is.EqualTo(1));
        }

        [Test]
        public void InterruptedWorkOrderPublicationResumesAfterReload()
        {
            var fixture = new Fixture();
            var creation = fixture.Creation;
            var quote = fixture.CreateQuote();
            var order = Id<CustomPcBuildOrderIdScope>("order");
            var ticket = Id<CustomPcWorkTicketIdScope>("ticket");
            var operation = Id<CustomPcWorkOrderOperationIdScope>("operation");
            var allocation = Require(creation.Authority.PrepareInventoryAllocationForRecovery(
                creation.IssueAccess, order, ticket, operation, quote));
            var inventoryBefore = Require(creation.Authority.Inventory.CaptureSnapshot()).CopyBytes();
            var quotes = fixture.LoadQuoteOwners();
            var emptyBench = Require(creation.Authority.CaptureSnapshot());
            var bench = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { emptyBench }))
                [creation.Authority.WorkbenchContainerId];
            Assert.That(bench.Authority.WorkTicketCount, Is.Zero);
            Assert.That(quotes.TryGetQuote(quote.Id, out var savedQuote), Is.True);
            var recovered = Require(bench.Authority.Issue(bench.IssueAccess, order, ticket, operation, savedQuote, At(6)));
            Assert.That(recovered.BuildOrder.InventoryAllocationRevision, Is.EqualTo(allocation.AppliedRevision));
            var replay = Require(bench.Authority.Issue(bench.IssueAccess, order, ticket, operation, savedQuote, At(6)));
            Assert.That(replay, Is.SameAs(recovered));
            Assert.That(bench.Authority.WorkTicketCount, Is.EqualTo(1));
            Assert.That(Require(quotes.Inventory.CaptureSnapshot()).CopyBytes(), Is.EqualTo(inventoryBefore));
        }

        private static (CustomPcBuildKitAuthority, List<CustomPcBuildKitReceipt>) StageKit(
            CustomPcWorkOrderAuthority orderAuthority, CustomPcBuildOrderRecord order,
            StableId<ContainerIdScope> floor, StableId<ContainerIdScope> hands, StableId<ContainerIdScope>[] bins,
            StableId<ContainerIdScope> socket = default, StableId<ContainerIdScope> dimm = default)
        {
            var kit = Require(CustomPcBuildKitAuthority.Create(orderAuthority, floor, hands,
                bins[0], bins[1], bins[2], bins[3], bins[4], bins[5], bins[6], bins[7], bins[8], bins[9], socket, dimm));
            var steps = new List<CustomPcBuildKitReceipt>();

            void Stage(
                Func<StableId<CustomPcBuildKitOperationIdScope>, CustomPcBuildOrderRecord, OperationResult<CustomPcBuildKitReceipt>> pickup,
                Func<CustomPcBuildKitReceipt, OperationResult<CustomPcBuildKitReceipt>> place)
            {
                var held = Require(pickup(Id<CustomPcBuildKitOperationIdScope>("pickup." + (20 - steps.Count)), order));
                steps.Add(held);
                if (steps.Count == 1)
                    CheckBuildKitCapture(kit, order, steps);
                steps.Add(Require(place(held)));
            }

            Stage(kit.PickupCanonicalMotherboard, kit.PlaceCanonicalMotherboard);
            Stage(kit.PickupCanonicalProcessor, kit.PlaceCanonicalProcessor);
            Stage(kit.PickupCanonicalMemoryModule, kit.PlaceCanonicalMemoryModule);
            Stage(kit.PickupCanonicalStorage, kit.PlaceCanonicalStorage);
            Stage(kit.PickupCanonicalProcessorCooler, kit.PlaceCanonicalProcessorCooler);
            Stage(kit.PickupCanonicalGraphicsCard, kit.PlaceCanonicalGraphicsCard);
            Stage(kit.PickupCanonicalPowerSupply, kit.PlaceCanonicalPowerSupply);
            Stage(kit.PickupCanonicalAtx24PowerCable, kit.PlaceCanonicalAtx24PowerCable);
            Stage(kit.PickupCanonicalEps12vPowerCable, kit.PlaceCanonicalEps12vPowerCable);
            Stage(kit.PickupCanonicalPcieGpuPowerCable, kit.PlaceCanonicalPcieGpuPowerCable);
            return (kit, steps);
        }

        [Test]
        public void MissingReservedMemoryRoundTripRejectsEvenAnEmptySlotBeforeBindingStock()
        {
            var f = new Fixture();
            var order = f.Issue(f.CreateQuote()).BuildOrder;
            var owner = f.Creation.Authority;
            var inventory = owner.Inventory;
            var hands = Id<ContainerIdScope>("hands");
            var socket = Id<ContainerIdScope>("socket");
            var dimm = Id<ContainerIdScope>("dimm");
            var bins = Enumerable.Range(0, 10).Select(i => Id<ContainerIdScope>("kit." + i)).ToArray();
            void Register(StableId<ContainerIdScope> id, InventoryContainerKind kind) =>
                Ok(inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(id, kind, 1))));
            Register(hands, InventoryContainerKind.ActorHands);
            Register(socket, InventoryContainerKind.Workbench);
            Register(dimm, InventoryContainerKind.Workbench);
            foreach (var bin in bins) Register(bin, InventoryContainerKind.BuildKit);
            var slot = Require(DimmSlotDefinition.Create(Id<AssemblySlotIdScope>("ram"),
                Id<AssemblyRetentionIdScope>("latch"), dimm, Id<AssemblyMemoryChannelIdScope>("channel"),
                Id<AssemblyMemoryBankIdScope>("bank"), 1, DimmType.Ddr5Udimm));
            var b = Require(AssemblyBuildAuthority.CreateWithProcessorSocketAndMemorySlot(owner.Quotes.Components,
                inventory, Id<PcBuildIdScope>("build"), Id<ChassisIdScope>("case"), Id<AssemblySlotIdScope>("board"),
                Id<AssemblyFastenerIdScope>("screw"), Id<AssemblySlotIdScope>("cpu"), Id<AssemblyRetentionIdScope>("lock"),
                slot, hands, order.WorkbenchContainerId, socket, MotherboardFormFactor.MicroAtx, CpuSocketFamily.Lga1700));
            var (kit, _) = StageKit(owner, order, Id<ContainerIdScope>("floor"), hands, bins, socket, dimm);
            var board = Require(kit.ReleaseCanonicalMotherboardForAssembly(Id<CustomPcBuildKitAssemblyOperationIdScope>("board"),
                order, b.WorkbenchContainerId, kit.Revision, inventory.Revision)).Line.ItemId;
            var attach = Id<AssemblyOperationIdScope>("attach");
            var secure = Id<AssemblyOperationIdScope>("secure");
            Require(b.AttachMotherboard(attach, board, b.MotherboardSlotId));
            Require(b.SecureMotherboardFastener(secure, board, b.MotherboardSlotId, b.MotherboardFastenerId, attach, 1));
            var cpu = Require(kit.ReleaseCanonicalProcessorForAssembly(Id<CustomPcBuildKitAssemblyOperationIdScope>("cpu"),
                order, socket, kit.Revision, inventory.Revision)).Line.ItemId;
            Require(b.SeatProcessor(Id<AssemblyOperationIdScope>("seat.cpu"), cpu, b.ProcessorSlotId, attach, secure, 2));
            var ram = Require(kit.ReleaseCanonicalMemoryModuleForAssembly(Id<CustomPcBuildKitAssemblyOperationIdScope>("ram"),
                order, dimm, kit.Revision, inventory.Revision)).Line.ItemId;
            var oldBoard = Require(b.CaptureMotherboardSnapshot());
            var oldCpu = Require(b.CaptureProcessorSocketSnapshot());
            var oldRam = Require(b.CaptureMemorySlotSnapshot());
            var oldHistory = Require(b.CaptureMemoryAssemblyHistory());
            var seat = Id<AssemblyOperationIdScope>("seat.ram");
            Require(b.SeatMemoryModule(seat, ram, slot.SlotId, DimmKeyOrientation.NotchAligned, attach, secure, 3));
            Require(b.RemoveMemoryModule(Id<AssemblyOperationIdScope>("remove"), ram, slot.SlotId, seat, 4));

            var saved = Require(inventory.CaptureSnapshot());
            var stock = Require(InventoryAuthority.RestoreSnapshot(owner.Quotes.Catalog, saved));
            Assert.That(b.RestoreMemorySlotSnapshot(stock, oldBoard, oldCpu, oldRam, oldHistory).IsFailure, Is.True);
            var loaded = Require(b.RestoreMemorySlotSnapshot(stock, Require(b.CaptureMotherboardSnapshot()),
                Require(b.CaptureProcessorSocketSnapshot()), Require(b.CaptureMemorySlotSnapshot()),
                Require(b.CaptureMemoryAssemblyHistory())));
            Assert.That(Require(stock.CaptureSnapshot()).CopyBytes(), Is.EqualTo(saved.CopyBytes()));
            Require(loaded.SeatMemoryModule(Id<AssemblyOperationIdScope>("next"), ram, slot.SlotId,
                DimmKeyOrientation.NotchAligned, attach, secure, 5));
            Assert.That(stock.TryGetSerializedItem(ram, out var item), Is.True);
            Assert.That(item.ContainerId, Is.EqualTo(dimm));
            Ok(stock.ValidateInvariants());
        }

        [Test]
        public void BuildKitCapturePreservesHeldStagedAndHandedOffHistory()
        {
            var fixture = new Fixture();
            var order = fixture.Issue(fixture.CreateQuote()).BuildOrder;
            var orderAuthority = fixture.Creation.Authority;
            var inventory = orderAuthority.Inventory;
            var hands = Id<ContainerIdScope>("hands");
            var floor = Id<ContainerIdScope>("floor");
            var bins = Enumerable.Range(0, 10).Select(i => Id<ContainerIdScope>("kit." + i)).ToArray();
            Ok(inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(hands, InventoryContainerKind.ActorHands, 1))));
            foreach (var bin in bins)
                Ok(inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(bin, InventoryContainerKind.BuildKit, 1))));
            Require(inventory.ClaimManagedSerializedTransferContainer(order.WorkbenchContainerId));
            var (kit, steps) = StageKit(orderAuthority, order, floor, hands, bins);
            var beforeHandoff = Require(kit.CaptureSnapshot());
            var prepared = Require(kit.PrepareInventoryMotherboardAssemblyHandoffForRecovery(
                Id<CustomPcBuildKitAssemblyOperationIdScope>("handoff"), order, order.WorkbenchContainerId,
                kit.Revision, inventory.Revision));
            Assert.That(kit.CaptureSnapshot().IsFailure, Is.True);
            var handoff = Require(kit.ReleaseCanonicalMotherboardForAssembly(
                Id<CustomPcBuildKitAssemblyOperationIdScope>("handoff"), order, order.WorkbenchContainerId,
                kit.Revision, inventory.Revision));

            Assert.That(handoff.InventoryAppliedRevision, Is.EqualTo(prepared.AppliedRevision));
            CheckBuildKitCapture(kit, order, steps, handoff);
            var quotes = fixture.LoadQuoteOwners();
            var bench = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { Require(orderAuthority.CaptureSnapshot()) }))
                [order.WorkbenchContainerId].Authority;
            OperationResult<CustomPcBuildKitAuthority> Load(byte[] section) => CustomPcBuildKitAuthority.RestoreSnapshot(
                bench, floor, hands, bins, Array.Empty<StableId<ContainerIdScope>>(), section);
            Assert.That(Load(beforeHandoff).IsFailure, Is.True);
            var loaded = Require(Load(Require(kit.CaptureSnapshot())));
            Assert.That(bench.TryGetWorkOrder(order.Id, out var loadedOrder), Is.True);
            var revision = quotes.Inventory.Revision;
            var replay = Require(loaded.ReleaseCanonicalMotherboardForAssembly(handoff.OperationId, loadedOrder,
                bench.WorkbenchContainerId, loaded.Revision, revision));
            Assert.That(replay.InventoryAppliedRevision, Is.EqualTo(handoff.InventoryAppliedRevision));
            Assert.That(quotes.Inventory.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void EmptyKitBindsOnlyBinsManagedAtSaveTime()
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            var floor = Id<ContainerIdScope>("floor");
            var hands = Id<ContainerIdScope>("hands");
            var bin = Id<ContainerIdScope>("kit");
            var spare = Id<ContainerIdScope>("spare");
            Ok(authority.Inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(floor, InventoryContainerKind.WorldFloor, 10))));
            Ok(authority.Inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(hands, InventoryContainerKind.ActorHands, 1))));
            foreach (var id in new[] { bin, spare })
                Ok(authority.Inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(id, InventoryContainerKind.BuildKit, 1))));
            var kit = Require(CustomPcBuildKitAuthority.Create(authority, floor, hands, bin));
            var bytes = Require(kit.CaptureSnapshot());
            var quotes = fixture.LoadQuoteOwners();
            var bench = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { Require(authority.CaptureSnapshot()) }))
                [authority.WorkbenchContainerId].Authority;
            Require(quotes.Inventory.ClaimManagedSerializedTransferContainer(spare));
            OperationResult<CustomPcBuildKitAuthority> Load(StableId<ContainerIdScope> slot) =>
                CustomPcBuildKitAuthority.RestoreSnapshot(bench, floor, hands, new[] { slot },
                    Array.Empty<StableId<ContainerIdScope>>(), bytes);
            Assert.That(Load(spare).IsFailure, Is.True);
            Assert.That(Require(Load(bin)).Revision, Is.Zero);
            Assert.That(Load(bin).IsFailure, Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeldOrStagedPartResumesOnlyFromItsLoadedReceipt(bool staged)
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            var order = fixture.Issue(fixture.CreateQuote()).BuildOrder;
            var hands = Id<ContainerIdScope>("hands");
            var bin = Id<ContainerIdScope>("kit");
            var floor = Id<ContainerIdScope>("floor");
            Ok(authority.Inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(hands, InventoryContainerKind.ActorHands, 1))));
            Ok(authority.Inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(bin, InventoryContainerKind.BuildKit, 1))));
            var kit = Require(CustomPcBuildKitAuthority.Create(authority, floor, hands, bin));
            var operation = Id<CustomPcBuildKitOperationIdScope>("pickup");
            var held = Require(kit.PickupCanonicalMotherboard(operation, order));
            var heldBytes = Require(kit.CaptureSnapshot());
            if (staged) Require(kit.PlaceCanonicalMotherboard(held));
            var bytes = Require(kit.CaptureSnapshot());
            var quotes = fixture.LoadQuoteOwners();
            var bench = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { Require(authority.CaptureSnapshot()) }))
                [order.WorkbenchContainerId].Authority;
            OperationResult<CustomPcBuildKitAuthority> Load(byte[] section) => CustomPcBuildKitAuthority.RestoreSnapshot(
                bench, floor, hands, new[] { bin }, Array.Empty<StableId<ContainerIdScope>>(), section);

            var inventoryBefore = Require(quotes.Inventory.CaptureSnapshot()).CopyBytes();
            var corrupt = (byte[])bytes.Clone();
            corrupt[corrupt.Length - 1] ^= 1;
            Assert.That(Load(corrupt).IsFailure, Is.True);
            Assert.That(Load(bytes.Take(bytes.Length - 1).ToArray()).IsFailure, Is.True);
            if (staged) Assert.That(Load(heldBytes).IsFailure, Is.True);
            var loaded = Require(Load(bytes));
            Assert.That(Load(bytes).IsFailure, Is.True);
            Assert.That(Require(loaded.CaptureSnapshot()), Is.EqualTo(bytes));
            Assert.That(Require(quotes.Inventory.CaptureSnapshot()).CopyBytes(), Is.EqualTo(inventoryBefore));
            Assert.That(bench.TryGetWorkOrder(order.Id, out var savedOrder), Is.True);
            var pickup = Require(loaded.PickupCanonicalMotherboard(operation, savedOrder));
            Assert.That(pickup.BuildOrder, Is.SameAs(savedOrder));
            Assert.That(pickup, Is.Not.SameAs(held));
            Assert.That(loaded.PlaceCanonicalMotherboard(held).IsFailure, Is.True);
            var before = quotes.Inventory.Revision;
            var placed = Require(loaded.PlaceCanonicalMotherboard(pickup));
            Assert.That(Require(loaded.PlaceCanonicalMotherboard(pickup)), Is.SameAs(placed));
            Assert.That(quotes.Inventory.Revision, Is.EqualTo(before + (staged ? 0 : 1)));
            Assert.That(loaded.Revision, Is.EqualTo(2));
        }

        private static void CheckBuildKitCapture(CustomPcBuildKitAuthority kit, CustomPcBuildOrderRecord order,
            IReadOnlyList<CustomPcBuildKitReceipt> steps,
            CustomPcBuildKitAssemblyHandoffReceipt handoff = null)
        {
            var bytes = Require(kit.CaptureSnapshot());
            using (var reader = Open(bytes))
            {
                int count = steps.Count + (handoff == null ? 0 : 1);
                Assert.That(reader.ReadInt32(), Is.EqualTo(1));
                Assert.That(reader.ReadInt64(), Is.EqualTo(count));
                Assert.That(ReadText(reader), Is.EqualTo(order.WorkbenchContainerId.Value));
                Assert.That(reader.ReadInt32(), Is.EqualTo(count));
                for (int i = 0; i < steps.Count; i++)
                    AssertBuildKitStep(reader, i % 2 + 1, steps[i].InventoryAppliedRevision, steps[i]);

                if (handoff != null)
                {
                    AssertBuildKitStep(reader, 3, handoff.InventoryAppliedRevision, handoff.StagingReceipt);
                    Assert.That(ReadText(reader), Is.EqualTo(handoff.OperationId.Value));
                    Assert.That(ReadText(reader), Is.EqualTo(handoff.WorkbenchContainerId.Value));
                }
                Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));
            }
            Assert.That(Require(kit.CaptureSnapshot()), Is.EqualTo(bytes));
        }

        private static void AssertBuildKitStep(BinaryReader reader, int kind, long revision, CustomPcBuildKitReceipt receipt)
        {
            Assert.That(reader.ReadInt32(), Is.EqualTo(kind));
            Assert.That(reader.ReadInt64(), Is.EqualTo(revision));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.OperationId.Value));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.BuildOrder.Id.Value));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.Line.LineId.Value));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.SourceContainerId.Value));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.HandsContainerId.Value));
            Assert.That(ReadText(reader), Is.EqualTo(receipt.BuildKitContainerId.Value));
            Assert.That(reader.ReadInt32(), Is.EqualTo((int)receipt.Stage));
        }

        [Test]
        public void CorruptWorkbenchFormatPreservesPendingOwnerForRetry()
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            var bytes = Require(authority.CaptureSnapshot());
            var quotes = fixture.LoadQuoteOwners();
            var bad = (byte[])bytes.Clone();
            bad[0] = 2;
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bad }).IsFailure, Is.True);
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
            var restored = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bytes }));
            Assert.That(restored[authority.WorkbenchContainerId].Authority.WorkTicketCount, Is.Zero);
        }

        [Test]
        public void CorruptWorkbenchRevisionPreservesPendingOwnerForRetry()
        {
            var fixture = new Fixture();
            var authority = fixture.Creation.Authority;
            var bytes = Require(authority.CaptureSnapshot());
            var quotes = fixture.LoadQuoteOwners();
            var bad = (byte[])bytes.Clone();
            bad[4] = 2;
            Assert.That(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bad }).IsFailure, Is.True);
            Assert.That(quotes.RequiresWorkOrderPublisherRebind, Is.True);
            var restored = Require(CustomPcWorkOrderAuthority.RestoreSnapshots(quotes, new[] { bytes }));
            Assert.That(restored[authority.WorkbenchContainerId].Authority.WorkTicketCount, Is.Zero);
        }

        private static void AssertHeader(BinaryReader reader, CustomPcWorkOrderAuthority authority, int count)
        {
            Assert.That(CustomPcWorkOrderAuthority.SnapshotVersion, Is.EqualTo(1));
            Assert.That(reader.ReadInt32(), Is.EqualTo(1));
            Assert.That(reader.ReadInt64(), Is.EqualTo(count));
            Assert.That(ReadText(reader), Is.EqualTo(authority.WorkbenchContainerId.Value));
            Assert.That(reader.ReadInt32(), Is.EqualTo(count));
        }

        private static BinaryReader Open(byte[] bytes) => new BinaryReader(new MemoryStream(bytes, false));
        private static string ReadText(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(reader.ReadInt32()));

        private static T Require<T>(OperationResult<T> result)
        {
            Check(result.IsSuccess, result.Error.Code);
            return result.Value;
        }

        private static void Check(bool success, string code) => Assert.That(success, Is.True, code);
        private static void Ok(OperationResult result) => Check(result.IsSuccess, result.Error.Code);
        private static SimulationTimestamp At(int tick) => SimulationTimestamp.Create(tick, tick * 1000L);
        private static StableId<T> Id<T>(string value) where T : IStableIdScope => StableId<T>.Parse(value);

        private sealed class Fixture
        {
            private readonly ProductCatalog _catalog;
            private readonly CustomerVisitAuthority _visits;
            private readonly StableId<ProductDefinitionIdScope>[] _products =
                new[] { "board", "cpu", "ram", "ssd", "cooler", "gpu", "psu", "atx", "eps", "pcie" }
                    .Select(Id<ProductDefinitionIdScope>).ToArray();
            private readonly StableId<ContainerIdScope> _floor = Id<ContainerIdScope>("floor");

            internal Fixture()
            {
                var category = Id<ProductCategoryIdScope>("hardware");
                _catalog = Require(ProductCatalog.Create(_products.Select(product =>
                    Require(ProductDefinition.Create(product, category, product.Value,
                        ProductTrackingPolicy.SerializedInstance, 365))).ToArray()));
                var socket = CpuSocketFamily.Lga1700;
                var dimm = DimmType.Ddr5Udimm;
                var storage = M2StorageType.NvmePcie4X4_2280;
                var graphics = GraphicsCardType.Pcie4X16FullHeightDualSlot;
                var components = Require(PcComponentCatalog.Create(_catalog, new[]
                {
                    Require(PcComponentSpecification.CreateMotherboard(_catalog, _products[0],
                        MotherboardFormFactor.MicroAtx, socket, dimm, storage, graphics)),
                    Require(PcComponentSpecification.CreateProcessor(_catalog, _products[1], socket)),
                    Require(PcComponentSpecification.CreateMemoryModule(_catalog, _products[2], dimm)),
                    Require(PcComponentSpecification.CreateStorageDevice(_catalog, _products[3], storage)),
                    Require(PcComponentSpecification.CreateProcessorCooler(_catalog, _products[4],
                        ProcessorCoolerType.Lga1700TopDownAirPreAppliedTim, socket)),
                    Require(PcComponentSpecification.CreateGraphicsCard(_catalog, _products[5], graphics)),
                    Require(PcComponentSpecification.CreatePowerSupply(_catalog, _products[6], PowerSupplyType.AtxPs2)),
                    Require(PcComponentSpecification.CreatePowerCable(_catalog, _products[7],
                        PowerCableType.ModularAtx24SplitPsuToMotherboard)),
                    Require(PcComponentSpecification.CreatePowerCable(_catalog, _products[8],
                        PowerCableType.ModularEps12v8PinPsuToMotherboard)),
                    Require(PcComponentSpecification.CreatePowerCable(_catalog, _products[9],
                        PowerCableType.ModularPcie8PinPsuToGraphicsCard))
                }));
                var inventory = Require(InventoryAuthority.Create(_catalog));
                var bench = Id<ContainerIdScope>("bench");
                Ok(inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(bench, InventoryContainerKind.Workbench, 1))));
                _visits = Require(CustomerVisitAuthority.Create(_catalog, SimulationDuration.FromMilliseconds(20000), 2));
                var meetings = Require(CustomerConsultationAuthority.Create(_visits));
                var quotes = Require(CustomPcQuoteAuthority.Create(_catalog, components, inventory, meetings));
                Creation = Require(CustomPcWorkOrderAuthority.Create(quotes, bench));
            }

            internal CustomPcWorkOrderAuthorityCreation Creation { get; }

            internal CustomPcQuoteAuthority LoadQuoteOwners()
            {
                var original = Creation.Authority.Quotes;
                var visits = Require(CustomerVisitAuthority.RestoreSnapshot(_catalog, Require(_visits.CaptureSnapshot())));
                var inventory = Require(InventoryAuthority.RestoreSnapshot(_catalog, Require(original.Inventory.CaptureSnapshot())));
                return Require(CustomPcQuoteAuthority.RestoreSnapshot(_catalog, original.Components, inventory,
                    visits.Consultations, Require(original.CaptureSnapshot())));
            }

            internal CustomPcQuoteRecord CreateQuote()
            {
                var authority = Creation.Authority;
                var inventory = authority.Inventory;
                var quotes = authority.Quotes;
                var customer = Id<CustomerIdScope>("customer");
                var visit = Id<CustomerVisitIdScope>("visit");
                var meetingId = Id<CustomerConsultationIdScope>("meeting");
                Ok(_visits.StartVisit(visit, Id<CustomerIntentIdScope>("intent"), customer, _products[5],
                    CustomerNeedKind.GraphicsUpgrade, At(1)));
                Ok(_visits.MarkBrowseArrival(visit, At(2)));
                Assert.That(_visits.TryGetVisit(visit, out var browsing), Is.True);
                Ok(_visits.Consultations.RecordConsultation(meetingId, browsing, At(3)));
                Assert.That(_visits.Consultations.TryGetConsultation(meetingId, out var meeting), Is.True);
                var binding = Require(CustomerRetailIdentityBinding.Create(Id<CustomerRetailIdentityBindingIdScope>("binding"),
                    customer, Id<RetailCustomerIdScope>("retail-customer")));
                var request = Id<CustomPcRequestIdScope>("request");
                Ok(quotes.AcceptRequest(request, binding, meeting, CustomPcBuildProfile.GraphicsFirstGaming,
                    Require(ShelfPrice.Create("EUR", 100000)), At(4)));

                Ok(inventory.RegisterContainer(Require(InventoryContainerDefinition.Create(_floor, InventoryContainerKind.WorldFloor, 10))));
                var drafts = new CustomPcQuoteLineDraft[_products.Length];
                for (int i = 0; i < _products.Length; i++)
                {
                    var product = _products[i];
                    var item = Id<ItemInstanceIdScope>("item." + product.Value);
                    Ok(inventory.ReceiveSerializedItem(item, product, _floor, InventoryCondition.New,
                        Require(InventoryUnitCost.Create("EUR", 400 + i))));
                    drafts[i] = Require(CustomPcQuoteLineDraft.Create(Id<CustomPcBomLineIdScope>("line." + product.Value),
                        product, item, Id<ReservationIdScope>("reservation." + product.Value),
                        Require(ShelfPrice.Create("EUR", 1000 + i))));
                }

                var quoteId = Id<CustomPcQuoteIdScope>("quote");
                Ok(quotes.CreateQuoteAndReserve(quoteId, request, Id<InventoryClaimIdScope>("claim"), drafts, At(5)));
                Assert.That(quotes.TryGetQuote(quoteId, out var quote), Is.True);
                return quote;
            }

            internal CustomPcWorkOrderIssueResult Issue(CustomPcQuoteRecord quote) =>
                Require(Creation.Authority.Issue(Creation.IssueAccess,
                    Id<CustomPcBuildOrderIdScope>("order"), Id<CustomPcWorkTicketIdScope>("ticket"),
                    Id<CustomPcWorkOrderOperationIdScope>("operation"), quote, At(6)));
        }
    }
}
