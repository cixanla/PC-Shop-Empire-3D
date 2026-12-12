using System;
using UnityEngine;

namespace PCShopEmpire3D.World.Interaction
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class PlacementSurface : MonoBehaviour
    {
        [SerializeField] private string surfaceId = "prototype.placement-surface";
        [SerializeField] private Collider surfaceCollider;
        [SerializeField] private float gridSize = 0.25f;
        [SerializeField] private float yawStepDegrees = 90f;
        [SerializeField] private bool centerShelfDepth;

        public string SurfaceId => surfaceId;

        public Collider SurfaceCollider => surfaceCollider;

        public float GridSize => gridSize;

        public float YawStepDegrees => yawStepDegrees;

        public void Configure(
            string stableSurfaceId,
            Collider placementCollider,
            float positionGridSize,
            float rotationStepDegrees,
            bool centerShelfDepth = false)
        {
            surfaceId = string.IsNullOrWhiteSpace(stableSurfaceId)
                ? throw new ArgumentException("A placement surface ID is required.", nameof(stableSurfaceId))
                : stableSurfaceId.Trim();
            surfaceCollider = placementCollider != null
                ? placementCollider
                : throw new ArgumentNullException(nameof(placementCollider));
            gridSize = Mathf.Max(0.01f, positionGridSize);
            yawStepDegrees = Mathf.Clamp(rotationStepDegrees, 1f, 360f);
            this.centerShelfDepth = centerShelfDepth;
        }

        public Vector3 SnapPoint(Vector3 worldPoint)
        {
            Vector3 localPoint = transform.InverseTransformPoint(worldPoint);
            localPoint.x = Mathf.Round(localPoint.x / gridSize) * gridSize;
            localPoint.z = Mathf.Round(localPoint.z / gridSize) * gridSize;
            return transform.TransformPoint(localPoint);
        }

        internal Vector3 SnapFootprint(Vector3 hit, Vector3 halfExtents, Quaternion rotation)
        {
            Vector3 snapped = SnapPoint(hit);
            if (!centerShelfDepth || !(surfaceCollider is BoxCollider box) || box.transform != transform)
                return snapped;

            // This shelf is one carton deep. Only adjust an actual hit on its top.
            // Keep the lengthwise grid and leave support and obstruction checks to the solver.
            Vector3 local = transform.InverseTransformPoint(snapped);
            Vector3 right = transform.InverseTransformVector(rotation * Vector3.right * halfExtents.x);
            Vector3 forward = transform.InverseTransformVector(rotation * Vector3.forward * halfExtents.z);
            float margin = box.size.z * 0.5f - Mathf.Abs(right.z) - Mathf.Abs(forward.z);
            if (margin < 0f || Mathf.Abs(right.x) + Mathf.Abs(forward.x) > box.size.x * 0.5f + 0.0001f)
                return snapped;

            float first = Mathf.Ceil((box.center.z - margin) / gridSize) * gridSize;
            float last = Mathf.Floor((box.center.z + margin) / gridSize) * gridSize;
            if (first > last) return snapped;
            local.x = box.center.x;
            local.z = Mathf.Clamp(local.z, first, last);
            return transform.TransformPoint(local);
        }

        public Quaternion SnapRotation(Quaternion requestedWorldRotation)
        {
            float surfaceYaw = transform.eulerAngles.y;
            float relativeYaw = Mathf.DeltaAngle(surfaceYaw, requestedWorldRotation.eulerAngles.y);
            float snappedRelativeYaw = Mathf.Round(relativeYaw / yawStepDegrees) * yawStepDegrees;
            return Quaternion.Euler(0f, surfaceYaw + snappedRelativeYaw, 0f);
        }

        private void Awake()
        {
            EnsureContract();
        }

        private void OnValidate()
        {
            surfaceCollider ??= GetComponent<Collider>();
            gridSize = Mathf.Max(0.01f, gridSize);
            yawStepDegrees = Mathf.Clamp(yawStepDegrees, 1f, 360f);
        }

        private void EnsureContract()
        {
            surfaceCollider ??= GetComponent<Collider>();
            if (surfaceCollider == null)
            {
                throw new InvalidOperationException("A placement surface requires a Collider.");
            }

            if (string.IsNullOrWhiteSpace(surfaceId))
            {
                throw new InvalidOperationException("A placement surface ID is required.");
            }
        }
    }
}
