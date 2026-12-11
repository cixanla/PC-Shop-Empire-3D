using System;
using System.Collections.Generic;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Retail;

namespace PCShopEmpire3D.Fulfillment
{
    /// <summary>
    /// Owns the terminal customer-handover decision for one exact sealed package.
    /// Package custody can enter CustomerHandover only through the private capability
    /// acquired by this authority, so ordinary carry/drop commands cannot forge a
    /// completed delivery.
    /// </summary>
    public sealed class CustomPcDeliveryAuthority
    {
        private readonly CustomPcPackageAuthority _packages;
        private readonly CustomPcPackageDeliveryAccess _packageAccess;
        private readonly Dictionary<
            StableId<CustomPcDeliveryIdScope>,
            CustomPcDeliveryReceipt> _deliveries =
                new Dictionary<
                    StableId<CustomPcDeliveryIdScope>,
                    CustomPcDeliveryReceipt>();
        private readonly Dictionary<
            StableId<CustomPcDeliveryOperationIdScope>,
            CustomPcDeliveryReceipt> _deliveriesByOperation =
                new Dictionary<
                    StableId<CustomPcDeliveryOperationIdScope>,
                    CustomPcDeliveryReceipt>();
        private readonly Dictionary<
            StableId<CustomPcPackageIdScope>,
            CustomPcDeliveryReceipt> _deliveriesByPackage =
                new Dictionary<
                    StableId<CustomPcPackageIdScope>,
                    CustomPcDeliveryReceipt>();
        private readonly List<CustomPcDeliveryReceipt> _history =
            new List<CustomPcDeliveryReceipt>();

        private CustomPcDeliveryAuthority(
            CustomPcPackageAuthority packages,
            CustomPcPackageDeliveryAccess packageAccess)
        {
            _packages = packages;
            _packageAccess = packageAccess;
        }

        public CustomPcPackageAuthority Packages => _packages;

        public long Revision { get; private set; }

        public int DeliveryCount => _deliveries.Count;

        public static OperationResult<CustomPcDeliveryAuthority> Create(
            CustomPcPackageAuthority packages)
        {
            if (packages == null || packages.ValidateReceiptHistory().IsFailure)
            {
                return OperationResult<CustomPcDeliveryAuthority>.Fail(
                    CustomPcDeliveryFailures.ConfigurationMissing);
            }

            OperationResult<CustomPcPackageDeliveryAccess> access =
                packages.AcquireDeliveryAccess();
            if (access.IsFailure)
            {
                return OperationResult<CustomPcDeliveryAuthority>.Fail(
                    access.Error ==
                        CustomPcPackageFailures
                            .DeliveryAuthorityAlreadyRegistered
                        ? CustomPcDeliveryFailures.AuthorityAlreadyRegistered
                        : CustomPcDeliveryFailures.ConfigurationMissing);
            }

            return OperationResult<CustomPcDeliveryAuthority>.Success(
                new CustomPcDeliveryAuthority(packages, access.Value));
        }

        /// <summary>
        /// Side-effect-free gate used before moving and hiding the physical package.
        /// The following commit is deterministic on the single Unity write lane.
        /// </summary>
        public OperationResult ValidateDelivery(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            StableId<CustomPcPackageCustodyOperationIdScope>
                custodyOperationId,
            CustomPcPackageReceipt package,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            long expectedDeliveryRevision,
            long expectedPackageRevision)
        {
            OperationResult history = ValidateReceiptHistory();
            if (history.IsFailure)
            {
                return history;
            }

            Failure invalid = ValidateCommandIds(
                deliveryId,
                operationId,
                custodyOperationId,
                customerBindingId);
            if (!invalid.IsNone)
            {
                return OperationResult.Fail(invalid);
            }

            return ValidateNewDelivery(
                deliveryId,
                operationId,
                custodyOperationId,
                package,
                customerBindingId,
                expectedDeliveryRevision,
                expectedPackageRevision);
        }

        public OperationResult<CustomPcDeliveryReceipt> TryDeliverToCustomer(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            StableId<CustomPcPackageCustodyOperationIdScope>
                custodyOperationId,
            CustomPcPackageReceipt package,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            long expectedDeliveryRevision,
            long expectedPackageRevision)
        {
            OperationResult history = ValidateReceiptHistory();
            if (history.IsFailure)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(
                    history.Error);
            }

            Failure invalid = ValidateCommandIds(
                deliveryId,
                operationId,
                custodyOperationId,
                customerBindingId);
            if (!invalid.IsNone)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(invalid);
            }

            if (_deliveriesByOperation.TryGetValue(
                    operationId,
                    out CustomPcDeliveryReceipt replay))
            {
                return replay.MatchesCommand(
                        deliveryId,
                        operationId,
                        custodyOperationId,
                        package,
                        customerBindingId,
                        expectedDeliveryRevision,
                        expectedPackageRevision)
                    ? OperationResult<CustomPcDeliveryReceipt>.Success(replay)
                    : OperationResult<CustomPcDeliveryReceipt>.Fail(
                        CustomPcDeliveryFailures.OperationConflict);
            }

            OperationResult validation = ValidateNewDelivery(
                deliveryId,
                operationId,
                custodyOperationId,
                package,
                customerBindingId,
                expectedDeliveryRevision,
                expectedPackageRevision);
            if (validation.IsFailure)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(
                    validation.Error);
            }

            OperationResult<CustomPcPackageCustodyReceipt> handover =
                _packages.TryCommitCustomerHandover(
                    _packageAccess,
                    custodyOperationId,
                    package,
                    expectedPackageRevision);
            if (handover.IsFailure)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(
                    handover.Error);
            }

            long nextRevision = Revision + 1L;
            var receipt = new CustomPcDeliveryReceipt(
                this,
                deliveryId,
                operationId,
                package,
                handover.Value,
                customerBindingId,
                expectedDeliveryRevision,
                nextRevision,
                expectedPackageRevision);
            _deliveries.Add(deliveryId, receipt);
            _deliveriesByOperation.Add(operationId, receipt);
            _deliveriesByPackage.Add(package.PackageId, receipt);
            _history.Add(receipt);
            Revision = nextRevision;
            return OperationResult<CustomPcDeliveryReceipt>.Success(receipt);
        }

        public OperationResult<CustomPcDeliveryReceipt> EvaluateCurrentDelivery(
            StableId<CustomPcDeliveryIdScope> deliveryId)
        {
            OperationResult history = ValidateReceiptHistory();
            if (history.IsFailure)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(
                    history.Error);
            }

            if (!_deliveries.TryGetValue(
                    deliveryId,
                    out CustomPcDeliveryReceipt receipt) ||
                !_packages.TryGetCurrentCustody(
                    receipt.Package,
                    out CustomPcPackageCustody custody) ||
                custody != CustomPcPackageCustody.CustomerHandover)
            {
                return OperationResult<CustomPcDeliveryReceipt>.Fail(
                    CustomPcDeliveryFailures.NotCurrent);
            }

            return OperationResult<CustomPcDeliveryReceipt>.Success(receipt);
        }

        public bool TryGetDelivery(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            out CustomPcDeliveryReceipt receipt)
        {
            return _deliveries.TryGetValue(deliveryId, out receipt);
        }

        public bool TryGetDeliveryForPackage(
            CustomPcPackageReceipt package,
            out CustomPcDeliveryReceipt receipt)
        {
            receipt = null;
            return package != null &&
                   _deliveriesByPackage.TryGetValue(
                       package.PackageId,
                       out receipt) &&
                   ReferenceEquals(receipt.Package, package);
        }

        public OperationResult ValidateReceiptHistory()
        {
            if (_packages == null || _packageAccess == null ||
                _packages.ValidateReceiptHistory().IsFailure ||
                Revision != _history.Count ||
                _deliveries.Count != _history.Count ||
                _deliveriesByOperation.Count != _history.Count ||
                _deliveriesByPackage.Count != _history.Count)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.ReceiptHistoryInvalid);
            }

            for (int index = 0; index < _history.Count; index++)
            {
                CustomPcDeliveryReceipt receipt = _history[index];
                long revision = index + 1L;
                if (!ValidateHistoricalDelivery(receipt, revision).IsNone)
                {
                    return OperationResult.Fail(
                        CustomPcDeliveryFailures.ReceiptHistoryInvalid);
                }
            }

            return OperationResult.Success();
        }

        private OperationResult ValidateNewDelivery(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            StableId<CustomPcPackageCustodyOperationIdScope> custodyOperationId,
            CustomPcPackageReceipt package,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId,
            long expectedDeliveryRevision,
            long expectedPackageRevision)
        {
            if (expectedDeliveryRevision != Revision)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.RevisionMismatch);
            }

            if (Revision == long.MaxValue)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.RevisionOverflow);
            }

            if (expectedPackageRevision != _packages.Revision)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.PackageRevisionMismatch);
            }

            if (package == null ||
                !_packages.TryGetPackage(
                    package.PackageId,
                    out CustomPcPackageReceipt owned) ||
                !ReferenceEquals(owned, package))
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.PackageInvalid);
            }

            OperationResult<CustomPcPackageReceipt> current =
                _packages.EvaluateCurrentPackage(package.PackageId);
            if (current.IsFailure || !ReferenceEquals(current.Value, package))
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.PackageNotCurrent);
            }

            if (package.CustomerBindingId != customerBindingId)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.CustomerMismatch);
            }

            if (_deliveries.ContainsKey(deliveryId))
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.DeliveryAlreadyExists);
            }

            if (_deliveriesByPackage.ContainsKey(package.PackageId))
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.PackageAlreadyDelivered);
            }

            if (!_packages.TryGetCurrentCustody(
                    package,
                    out CustomPcPackageCustody custody) ||
                custody != CustomPcPackageCustody.ActorHands)
            {
                return OperationResult.Fail(
                    CustomPcDeliveryFailures.PackageNotInActorHands);
            }

            if (!_packages.HasDispatchPickup(package, expectedPackageRevision))
            {
                return OperationResult.Fail(CustomPcDeliveryFailures.DispatchRequired);
            }

            if (_deliveriesByOperation.ContainsKey(operationId))
            {
                return OperationResult.Fail(CustomPcDeliveryFailures.OperationConflict);
            }

            if (_packages.TryGetCustodyReceipt(custodyOperationId, out _))
            {
                return OperationResult.Fail(CustomPcPackageFailures.OperationConflict);
            }

            OperationResult handover = _packages.ValidateCustomerHandover(
                _packageAccess,
                package,
                expectedPackageRevision);
            return handover.IsSuccess
                ? OperationResult.Success()
                : OperationResult.Fail(handover.Error);
        }

        private Failure ValidateHistoricalDelivery(
            CustomPcDeliveryReceipt receipt,
            long expectedRevision)
        {
            if (receipt == null || !receipt.IsOwnedBy(this) ||
                receipt.DeliveryId.IsEmpty || receipt.OperationId.IsEmpty ||
                receipt.State != CustomPcDeliveryState.DeliveredToCustomer ||
                receipt.CustomerBindingId.IsEmpty ||
                receipt.ExpectedDeliveryRevision != expectedRevision - 1L ||
                receipt.Revision != expectedRevision ||
                receipt.Package == null ||
                receipt.CustomerBindingId != receipt.Package.CustomerBindingId ||
                !_packages.TryGetPackage(
                    receipt.PackageId,
                    out CustomPcPackageReceipt ownedPackage) ||
                !ReferenceEquals(ownedPackage, receipt.Package) ||
                receipt.HandoverCustodyReceipt == null ||
                receipt.HandoverCustodyReceipt.Source !=
                    CustomPcPackageCustody.ActorHands ||
                receipt.HandoverCustodyReceipt.Target !=
                    CustomPcPackageCustody.CustomerHandover ||
                !ReferenceEquals(
                    receipt.HandoverCustodyReceipt.Package,
                    receipt.Package) ||
                receipt.HandoverCustodyReceipt.ExpectedRevision !=
                    receipt.ExpectedPackageRevision ||
                receipt.ExpectedPackageRevision < 0 ||
                receipt.ExpectedPackageRevision == long.MaxValue ||
                receipt.PackageRevision != receipt.ExpectedPackageRevision + 1L ||
                !_packages.HasDispatchPickup(
                    receipt.Package, receipt.ExpectedPackageRevision) ||
                !_packages.TryGetCustodyReceipt(
                    receipt.HandoverCustodyReceipt.OperationId,
                    out CustomPcPackageCustodyReceipt ownedCustody) ||
                !ReferenceEquals(ownedCustody, receipt.HandoverCustodyReceipt) ||
                !_deliveries.TryGetValue(
                    receipt.DeliveryId,
                    out CustomPcDeliveryReceipt mappedDelivery) ||
                !ReferenceEquals(mappedDelivery, receipt) ||
                !_deliveriesByOperation.TryGetValue(
                    receipt.OperationId,
                    out CustomPcDeliveryReceipt mappedOperation) ||
                !ReferenceEquals(mappedOperation, receipt) ||
                !_deliveriesByPackage.TryGetValue(
                    receipt.PackageId,
                    out CustomPcDeliveryReceipt mappedPackage) ||
                !ReferenceEquals(mappedPackage, receipt))
            {
                return CustomPcDeliveryFailures.ReceiptHistoryInvalid;
            }

            return Failure.None;
        }

        private static Failure ValidateCommandIds(
            StableId<CustomPcDeliveryIdScope> deliveryId,
            StableId<CustomPcDeliveryOperationIdScope> operationId,
            StableId<CustomPcPackageCustodyOperationIdScope>
                custodyOperationId,
            StableId<CustomerRetailIdentityBindingIdScope> customerBindingId)
        {
            if (deliveryId.IsEmpty)
            {
                return CustomPcDeliveryFailures.InvalidDeliveryId;
            }

            if (operationId.IsEmpty)
            {
                return CustomPcDeliveryFailures.InvalidOperationId;
            }

            if (custodyOperationId.IsEmpty)
            {
                return CustomPcDeliveryFailures.InvalidCustodyOperationId;
            }

            return customerBindingId.IsEmpty
                ? CustomPcDeliveryFailures.InvalidCustomerBindingId
                : Failure.None;
        }
    }
}
