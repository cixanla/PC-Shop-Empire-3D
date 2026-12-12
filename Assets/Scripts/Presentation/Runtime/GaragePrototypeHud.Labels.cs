using System;
using System.Collections.Generic;
using UnityEngine;

namespace PCShopEmpire3D.Presentation
{
    public sealed partial class GaragePrototypeHud
    {
        private readonly List<StationLabel> _stationLabels = new();

        private sealed class StationLabel
        {
            internal readonly Renderer Renderer;
            internal readonly bool IsKit;
            internal bool Hidden;

            internal StationLabel(Renderer renderer, bool isKit)
            {
                Renderer = renderer;
                IsKit = isKit;
            }

            internal void Show(bool visible)
            {
                // Do not re-enable a disabled renderer or undo another system's visibility choice.
                bool hide = !visible;
                if (Renderer == null || Hidden == hide) return;
                if (hide && Renderer.forceRenderingOff) return;
                Renderer.forceRenderingOff = hide;
                Hidden = hide;
            }
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            foreach (var text in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.gameObject.scene != gameObject.scene) continue;
                bool kit = text.name.EndsWith("BuildKitProgressText", StringComparison.Ordinal);
                if (!kit && !text.name.EndsWith("StatusText", StringComparison.Ordinal) &&
                    text.name != "RetailShelfLabel") continue;
                if (text.TryGetComponent<Renderer>(out var renderer))
                    _stationLabels.Add(new StationLabel(renderer, kit));
            }
        }

        private void OnDisable()
        {
            foreach (var label in _stationLabels) label.Show(true);
            _stationLabels.Clear();
        }

        internal static bool VisibleFrom(Camera view, Vector3 point, out float score)
        {
            score = float.PositiveInfinity;
            Vector3 offset = point - view.transform.position;
            if (offset.sqrMagnitude > 3.2f * 3.2f) return false;
            var screen = view.WorldToViewportPoint(point);
            if (screen.z < Mathf.Max(0.1f, view.nearClipPlane) || screen.x < 0.06f || screen.x > 0.94f ||
                screen.y < 0.04f || screen.y > 0.96f) return false;
            float distance = offset.magnitude;
            // Leave room for the sign's own mounting surface at the end of the ray.
            if (Physics.Raycast(view.transform.position, offset, distance - 0.06f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            score = (new Vector2(screen.x, screen.y) - Vector2.one * 0.5f).sqrMagnitude;
            return true;
        }

        private void LateUpdate()
        {
            Camera view = customerFlow != null ? customerFlow.PlayerCamera : null;
            if (view == null) return;
            StationLabel nearest = null;
            float best = float.PositiveInfinity;
            bool paused = motor != null && motor.IsPaused;
            foreach (var label in _stationLabels)
            {
                Renderer target = label.Renderer;
                if (target == null || !target.enabled || !target.gameObject.activeInHierarchy ||
                    (target.forceRenderingOff && !label.Hidden)) continue;
                float score = float.PositiveInfinity;
                bool visible = !paused && VisibleFrom(view, target.transform.position, out score);
                if (!label.IsKit) label.Show(visible);
                else if (visible && score < best)
                {
                    nearest = label;
                    best = score;
                }
            }

            // The kit trays are adjacent. Show one progress label at the player's focus.
            foreach (var label in _stationLabels)
                if (label.IsKit) label.Show(label == nearest);
        }
    }
}
