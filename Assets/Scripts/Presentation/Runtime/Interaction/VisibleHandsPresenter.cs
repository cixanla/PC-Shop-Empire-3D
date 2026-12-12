using System;
using UnityEngine;

namespace PCShopEmpire3D.Presentation.Interaction
{
    public enum VisibleHandsState
    {
        Empty = 0,
        TargetFocused = 1,
        CarryingSmallItem = 2,
        DropBlocked = 3,
        Recovering = 4,
        CarryingLargeItem = 5,
        LargeDropBlocked = 6,
        DrivingTransportCart = 7
    }

    public enum SmallItemGrip
    {
        Default,
        Motherboard,
        MemoryModule,
        M2Storage,
        ProcessorCooler
    }

    [DisallowMultipleComponent]
    public sealed class VisibleHandsPresenter : MonoBehaviour
    {
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;

        private Vector3 _leftIdlePosition;
        private Vector3 _rightIdlePosition;
        private Quaternion _leftIdleRotation;
        private Quaternion _rightIdleRotation;
        private bool _configured;

        public VisibleHandsState State { get; private set; }

        public void Configure(Transform left, Transform right)
        {
            leftHand = left != null ? left : throw new ArgumentNullException(nameof(left));
            rightHand = right != null ? right : throw new ArgumentNullException(nameof(right));
            CaptureIdlePose();
            SetState(VisibleHandsState.Empty);
        }

        public void SetState(VisibleHandsState state, SmallItemGrip grip = SmallItemGrip.Default)
        {
            EnsureConfigured();
            State = state;
            Vector3 leftOffset;
            Vector3 rightOffset;
            Vector3 leftEuler;
            Vector3 rightEuler;
            switch (state)
            {
                case VisibleHandsState.TargetFocused:
                    leftOffset = new Vector3(0.015f, 0.02f, 0.035f);
                    rightOffset = new Vector3(-0.015f, 0.02f, 0.035f);
                    leftEuler = new Vector3(-3f, 3f, 0f);
                    rightEuler = new Vector3(-3f, -3f, 0f);
                    break;
                case VisibleHandsState.CarryingSmallItem:
                case VisibleHandsState.DropBlocked:
                    if (grip == SmallItemGrip.ProcessorCooler)
                    {
                        // Support the heat sink on both sides. Keep thumbs outside the fan.
                        leftOffset = new Vector3(0.097f, 0.086f, -0.140f);
                        rightOffset = new Vector3(-0.097f, 0.086f, -0.140f);
                        leftEuler = new Vector3(-35f, 27f, 29f);
                        rightEuler = new Vector3(-35f, -27f, -29f);
                        break;
                    }
                    if (grip == SmallItemGrip.M2Storage)
                    {
                        // Bring the 80 mm card closer. Keep its label and M-key visible between the thumbs.
                        leftOffset = new Vector3(0.109f, 0.105f, -0.149f);
                        rightOffset = new Vector3(-0.109f, 0.105f, -0.149f);
                        leftEuler = new Vector3(-32f, 33f, 25f);
                        rightEuler = new Vector3(-32f, -33f, -25f);
                        break;
                    }
                    if (grip == SmallItemGrip.MemoryModule)
                    {
                        // Support the short edges, leaving the chips and the lower notch visible.
                        leftOffset = new Vector3(0.085f, 0.083f, -0.052f);
                        rightOffset = new Vector3(-0.085f, 0.083f, -0.052f);
                        leftEuler = new Vector3(-32f, 42f, 24f);
                        rightEuler = new Vector3(-32f, -42f, -24f);
                        break;
                    }
                    if (grip == SmallItemGrip.Motherboard)
                    {
                        // Support the board by its edges without covering the socket.
                        leftOffset = new Vector3(0.072f, 0.04f, 0.105f);
                        rightOffset = new Vector3(-0.072f, 0.04f, 0.105f);
                        leftEuler = new Vector3(-20f, 14f, -62f);
                        rightEuler = new Vector3(-20f, -14f, 62f);
                        break;
                    }

                    leftOffset = new Vector3(-0.09f, -0.035f, 0.48f);
                    rightOffset = new Vector3(0.09f, -0.035f, 0.48f);
                    leftEuler = new Vector3(-19f, 16f, -55f);
                    rightEuler = new Vector3(-19f, -16f, 55f);
                    break;
                case VisibleHandsState.CarryingLargeItem:
                case VisibleHandsState.LargeDropBlocked:
                    leftOffset = new Vector3(-0.18f, 0.06f, 0.33f);
                    rightOffset = new Vector3(0.18f, 0.06f, 0.33f);
                    leftEuler = new Vector3(-12f, -28f, 10f);
                    rightEuler = new Vector3(-12f, 28f, -10f);
                    break;
                case VisibleHandsState.DrivingTransportCart:
                    leftOffset = new Vector3(-0.08f, 0.12f, 0.40f);
                    rightOffset = new Vector3(0.08f, 0.12f, 0.40f);
                    leftEuler = new Vector3(-24f, -12f, 8f);
                    rightEuler = new Vector3(-24f, 12f, -8f);
                    break;
                case VisibleHandsState.Recovering:
                    leftOffset = new Vector3(0f, -0.05f, -0.04f);
                    rightOffset = new Vector3(0f, -0.05f, -0.04f);
                    leftEuler = Vector3.zero;
                    rightEuler = Vector3.zero;
                    break;
                default:
                    leftOffset = Vector3.zero;
                    rightOffset = Vector3.zero;
                    leftEuler = Vector3.zero;
                    rightEuler = Vector3.zero;
                    break;
            }

            leftHand.localPosition = _leftIdlePosition + leftOffset;
            rightHand.localPosition = _rightIdlePosition + rightOffset;
            leftHand.localRotation = _leftIdleRotation * Quaternion.Euler(leftEuler);
            rightHand.localRotation = _rightIdleRotation * Quaternion.Euler(rightEuler);
        }

        private void Awake()
        {
            EnsureConfigured();
        }

        private void CaptureIdlePose()
        {
            _leftIdlePosition = leftHand.localPosition;
            _rightIdlePosition = rightHand.localPosition;
            _leftIdleRotation = leftHand.localRotation;
            _rightIdleRotation = rightHand.localRotation;
            _configured = true;
        }

        private void EnsureConfigured()
        {
            if (_configured)
            {
                return;
            }

            if (leftHand == null || rightHand == null)
            {
                return;
            }

            CaptureIdlePose();
        }
    }
}
