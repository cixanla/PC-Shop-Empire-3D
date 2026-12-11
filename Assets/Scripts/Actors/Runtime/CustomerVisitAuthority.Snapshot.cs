using System;
using System.IO;
using PCShopEmpire3D.Catalog;
using PCShopEmpire3D.Core.Primitives;
using PCShopEmpire3D.Core.Time;

namespace PCShopEmpire3D.Actors
{
    public sealed partial class CustomerVisitAuthority
    {
        public const int SnapshotVersion = 1;
        private const int MaximumSnapshotRows = 50000;
        private static readonly Failure InvalidSnapshot = Failure.FromCode("actors.snapshot-invalid");
        private static readonly Failure UnsupportedSnapshot = Failure.FromCode("actors.snapshot-schema-unsupported");
        private static readonly Failure OversizedSnapshot = Failure.FromCode("actors.snapshot-limit-exceeded");

        private bool _restoredFromSnapshot;
        internal bool IsSnapshotCandidateFor(ProductCatalog catalog) => _restoredFromSnapshot && ReferenceEquals(catalog, _catalog);

        public CustomerConsultationAuthority Consultations => _consultationAuthority;

        public OperationResult<byte[]> CaptureSnapshot()
        {
            if (ValidateInvariants().IsFailure ||
                (Consultations != null && Consultations.ValidateInvariants().IsFailure))
                return OperationResult<byte[]>.Fail(InvalidSnapshot);
            if (Count > MaximumSnapshotRows) return OperationResult<byte[]>.Fail(OversizedSnapshot);
            try
            {
                using (var writer = new SnapshotSectionWriter())
                {
                    writer.Int(SnapshotVersion);
                    writer.Long(StateTimeout.Milliseconds);
                    writer.Int(RouteAttemptLimit);
                    writer.Long(Revision);
                    writer.Flag(_hasObservedTime);
                    WriteTime(writer, _lastObservedAt);
                    writer.Int(Count);
                    foreach (var visit in GetVisits()) WriteVisit(writer, visit);
                    writer.Flag(Consultations != null);
                    Consultations?.WriteSnapshot(writer);
                    return OperationResult<byte[]>.Success(writer.Finish());
                }
            }
            catch (SnapshotSectionLimitException) { return OperationResult<byte[]>.Fail(OversizedSnapshot); }
        }

        public static OperationResult<CustomerVisitAuthority> RestoreSnapshot(ProductCatalog catalog, byte[] payload)
        {
            if (payload == null || catalog == null) return OperationResult<CustomerVisitAuthority>.Fail(InvalidSnapshot);
            if (payload.Length > SnapshotSectionWriter.MaximumBytes) return OperationResult<CustomerVisitAuthority>.Fail(OversizedSnapshot);
            try
            {
                using (var reader = new SnapshotSectionReader((byte[])payload.Clone()))
                {
                    if (reader.Int() != SnapshotVersion) return OperationResult<CustomerVisitAuthority>.Fail(UnsupportedSnapshot);
                    var result = Create(catalog, SimulationDuration.FromMilliseconds(reader.Long()), reader.Int());
                    if (result.IsFailure) return OperationResult<CustomerVisitAuthority>.Fail(InvalidSnapshot);
                    var candidate = result.Value;
                    candidate.Revision = reader.Long();
                    candidate._hasObservedTime = reader.Flag();
                    candidate._lastObservedAt = ReadTime(reader);
                    int count = reader.Count();
                    string previous = string.Empty;
                    long commandRevisions = count;
                    for (int i = 0; i < count; i++)
                    {
                        var visit = ReadVisit(reader);
                        RequireIncreasingId(ref previous, visit.Id.Value);
                        candidate._visits.Add(visit.Id, visit);
                        commandRevisions += visit.CommandReceipts.Count;
                    }
                    if ((!candidate._hasObservedTime && candidate._lastObservedAt != default) ||
                        candidate.ValidateInvariants().IsFailure)
                        throw new InvalidDataException();
                    int minimumTimeoutCalls = 0;
                    long maximumTimeoutCalls = 0;
                    foreach (var visit in candidate._visits.Values)
                    {
                        int expirations = candidate.ValidateSavedVisit(visit);
                        minimumTimeoutCalls = Math.Max(minimumTimeoutCalls, expirations);
                        maximumTimeoutCalls += expirations;
                    }
                    // A single AdvanceTime may expire several visits, but never two states of one visit.
                    if (candidate.Revision < commandRevisions + minimumTimeoutCalls ||
                        candidate.Revision > commandRevisions + maximumTimeoutCalls) throw new InvalidDataException();
                    if (reader.Flag()) CustomerConsultationAuthority.ReadSnapshot(reader, candidate);
                    reader.Finish();
                    candidate._restoredFromSnapshot = true;
                    return result;
                }
            }
            catch (IOException) { return OperationResult<CustomerVisitAuthority>.Fail(InvalidSnapshot); }
            catch (InvalidDataException) { return OperationResult<CustomerVisitAuthority>.Fail(InvalidSnapshot); }
            catch (ArgumentException) { return OperationResult<CustomerVisitAuthority>.Fail(InvalidSnapshot); }
        }

        internal static void RequireIncreasingId(ref string previous, string current)
        {
            if (string.CompareOrdinal(previous, current) >= 0) throw new InvalidDataException();
            previous = current;
        }

        internal static void WriteTime(SnapshotSectionWriter writer, SimulationTimestamp time)
        {
            writer.Long(time.Tick);
            writer.Long(time.ElapsedMilliseconds);
        }

        internal static SimulationTimestamp ReadTime(SnapshotSectionReader reader) =>
            SimulationTimestamp.Create(reader.Long(), reader.Long());

        private static void WriteVisit(SnapshotSectionWriter writer, CustomerVisitRecord visit)
        {
            writer.Id(visit.Id);
            writer.Id(visit.Intent.Id);
            writer.Id(visit.Intent.CustomerId);
            writer.Id(visit.Intent.ProductId);
            writer.Int((int)visit.Intent.Need);
            writer.Int((int)visit.State);
            WriteTime(writer, visit.StartedAt);
            WriteTime(writer, visit.StateEnteredAt);
            WriteTime(writer, visit.LastUpdatedAt);
            WriteTime(writer, visit.StateDeadline);
            writer.Int(visit.RouteFailureCount);
            writer.Int(visit.TotalRouteFailureCount);
            WriteTime(writer, visit.LastRouteFailureAt);
            writer.Flag(visit.HasRouteFailureReport);
            writer.Int((int)visit.ExitReason);
            writer.Flag(visit.RouteFallbackUsed);
            writer.Int(visit.CommandReceipts.Count);
            for (int i = 0; i < visit.CommandReceipts.Count; i++)
            {
                var receipt = visit.CommandReceipts[i];
                writer.Int((int)receipt.Kind);
                WriteTime(writer, receipt.At);
                writer.Int((int)receipt.ExitReason);
                writer.Int((int)receipt.AcceptedFromState);
            }
        }

        private static CustomerVisitRecord ReadVisit(SnapshotSectionReader reader)
        {
            var id = reader.Id<CustomerVisitIdScope>();
            var intent = new CustomerIntentRecord(reader.Id<CustomerIntentIdScope>(), reader.Id<CustomerIdScope>(),
                reader.Id<ProductDefinitionIdScope>(), (CustomerNeedKind)reader.Int());
            var state = (CustomerVisitState)reader.Int();
            var started = ReadTime(reader);
            var entered = ReadTime(reader);
            var updated = ReadTime(reader);
            var deadline = ReadTime(reader);
            int routeFailures = reader.Int();
            int totalFailures = reader.Int();
            var lastFailure = ReadTime(reader);
            bool hasFailure = reader.Flag();
            var reason = (CustomerVisitExitReason)reader.Int();
            bool fallback = reader.Flag();
            int count = reader.Count();
            if (count > CustomerVisitCommandReceipts.MaximumCount) throw new InvalidDataException();
            var receipts = CustomerVisitCommandReceipts.Empty;
            for (int i = 0; i < count; i++)
            {
                var receipt = new CustomerVisitCommandReceipt((CustomerVisitCommandKind)reader.Int(), ReadTime(reader),
                    (CustomerVisitExitReason)reader.Int(), (CustomerVisitState)reader.Int());
                if (!receipts.TryAppend(receipt, out receipts)) throw new InvalidDataException();
            }
            return new CustomerVisitRecord(id, intent, state, started, entered, updated, deadline,
                routeFailures, totalFailures, lastFailure, hasFailure, reason, fallback, receipts);
        }

        // A timeout has no command receipt. If a later command proves an earlier timeout,
        // its earliest possible time is the previous deadline. Use the actual entry time
        // when it is still present in the current record (including after a route retry).
        private int ValidateSavedVisit(CustomerVisitRecord visit)
        {
            var state = CustomerVisitState.Entering;
            var entered = visit.StartedAt;
            var updated = entered;
            var reason = CustomerVisitExitReason.None;
            int failures = 0;
            bool fallback = false;
            int expirations = 0;

            void BeginPatienceExit()
            {
                if (state == CustomerVisitState.Exiting || state == CustomerVisitState.Exited ||
                    !TryCreateDeadline(updated, out var deadline).IsNone) throw new InvalidDataException();
                entered = visit.State == CustomerVisitState.Exiting ? visit.StateEnteredAt : deadline;
                if (!entered.IsAtOrAfter(deadline)) throw new InvalidDataException();
                state = CustomerVisitState.Exiting;
                expirations++;
                updated = entered;
                reason = CustomerVisitExitReason.PatienceExpired;
                failures = 0;
            }

            for (int i = 0; i < visit.CommandReceipts.Count; i++)
            {
                var receipt = visit.CommandReceipts[i];
                if (receipt.AcceptedFromState == CustomerVisitState.Exiting && state != CustomerVisitState.Exiting)
                    BeginPatienceExit();
                if (state != receipt.AcceptedFromState || !IsStrictlyAfter(receipt.At, updated))
                    throw new InvalidDataException();
                updated = receipt.At;
                switch (receipt.Kind)
                {
                    case CustomerVisitCommandKind.MarkBrowseArrival: state = CustomerVisitState.Browsing; break;
                    case CustomerVisitCommandKind.BeginCheckoutNavigation: state = CustomerVisitState.NavigatingToCheckout; break;
                    case CustomerVisitCommandKind.MarkCheckoutArrival: state = CustomerVisitState.AwaitingCheckout; break;
                    case CustomerVisitCommandKind.BeginExit:
                        reason = CustomerVisitExitReason.Fulfilled;
                        state = CustomerVisitState.Exiting;
                        break;
                    case CustomerVisitCommandKind.BeginOfferDeclinedExit:
                        reason = CustomerVisitExitReason.OfferDeclined;
                        state = CustomerVisitState.Exiting;
                        break;
                    case CustomerVisitCommandKind.MarkExitArrival: state = CustomerVisitState.Exited; break;
                    case CustomerVisitCommandKind.ReportRouteFailure:
                        failures++;
                        if (failures < RouteAttemptLimit) continue;
                        if (state == CustomerVisitState.Exiting)
                        {
                            fallback = true;
                            state = CustomerVisitState.Exited;
                            entered = updated;
                            continue;
                        }
                        reason = CustomerVisitExitReason.RouteUnavailable;
                        state = CustomerVisitState.Exiting;
                        break;
                    default: throw new InvalidDataException();
                }
                failures = 0;
                entered = updated;
            }

            if (visit.ExitReason == CustomerVisitExitReason.PatienceExpired && reason == CustomerVisitExitReason.None)
                BeginPatienceExit();
            if (visit.State == CustomerVisitState.Exited && state == CustomerVisitState.Exiting)
            {
                if (!TryCreateDeadline(updated, out var exitDeadline).IsNone ||
                    !visit.StateEnteredAt.IsAtOrAfter(exitDeadline)) throw new InvalidDataException();
                state = CustomerVisitState.Exited;
                expirations++;
                entered = updated = visit.StateEnteredAt;
                fallback = true;
            }
            var expectedDeadline = updated;
            if (state != CustomerVisitState.Exited && !TryCreateDeadline(updated, out expectedDeadline).IsNone)
                throw new InvalidDataException();
            if (state != visit.State || reason != visit.ExitReason || entered != visit.StateEnteredAt ||
                updated != visit.LastUpdatedAt || expectedDeadline != visit.StateDeadline ||
                failures != visit.RouteFailureCount || fallback != visit.RouteFallbackUsed)
                throw new InvalidDataException();
            return expirations;
        }

        // Browsing has exactly one entry and no in-state mutations. Its immutable source can be
        // reconstructed from the prefix ending at browse arrival, sharing the restored intent.
        internal CustomerVisitRecord RestoreBrowsingSource(CustomerVisitRecord current)
        {
            var prefix = CustomerVisitCommandReceipts.Empty;
            int failures = 0;
            SimulationTimestamp lastFailure = default;
            for (int i = 0; i < current.CommandReceipts.Count; i++)
            {
                var receipt = current.CommandReceipts[i];
                if (!prefix.TryAppend(receipt, out prefix)) throw new InvalidDataException();
                if (receipt.Kind == CustomerVisitCommandKind.MarkBrowseArrival)
                {
                    if (current.State == CustomerVisitState.Browsing) return current;
                    if (!TryCreateDeadline(receipt.At, out var deadline).IsNone) throw new InvalidDataException();
                    return new CustomerVisitRecord(current.Id, current.Intent, CustomerVisitState.Browsing,
                        current.StartedAt, receipt.At, receipt.At, deadline, 0, failures, lastFailure,
                        failures > 0, CustomerVisitExitReason.None, false, prefix);
                }
                if (receipt.Kind != CustomerVisitCommandKind.ReportRouteFailure) throw new InvalidDataException();
                failures++;
                lastFailure = receipt.At;
            }
            throw new InvalidDataException();
        }
    }

    public sealed partial class CustomerConsultationAuthority
    {
        internal void WriteSnapshot(SnapshotSectionWriter writer)
        {
            writer.Long(Revision);
            writer.Int(Count);
            foreach (var consultation in GetConsultations())
            {
                writer.Id(consultation.Id);
                writer.Id(consultation.VisitId);
                CustomerVisitAuthority.WriteTime(writer, consultation.VisitLastUpdatedAt);
                CustomerVisitAuthority.WriteTime(writer, consultation.RecordedAt);
            }
        }

        internal static void ReadSnapshot(SnapshotSectionReader reader, CustomerVisitAuthority visits)
        {
            var owner = Create(visits).Value;
            owner.Revision = reader.Long();
            int count = reader.Count();
            if (owner.Revision != count || count > visits.Count) throw new InvalidDataException();
            string previous = string.Empty;
            for (int i = 0; i < count; i++)
            {
                var id = reader.Id<CustomerConsultationIdScope>();
                CustomerVisitAuthority.RequireIncreasingId(ref previous, id.Value);
                if (!visits.TryGetVisit(reader.Id<CustomerVisitIdScope>(), out var current)) throw new InvalidDataException();
                var source = visits.RestoreBrowsingSource(current);
                var observed = CustomerVisitAuthority.ReadTime(reader);
                var recorded = CustomerVisitAuthority.ReadTime(reader);
                if (source.LastUpdatedAt != observed || !recorded.IsAtOrAfter(observed)) throw new InvalidDataException();
                var record = new CustomerConsultationRecord(owner, id, source, recorded);
                owner._consultations.Add(id, record);
                owner._consultationsByVisit.Add(current.Id, record);
            }
            if (owner.ValidateInvariants().IsFailure) throw new InvalidDataException();
        }
    }
}
