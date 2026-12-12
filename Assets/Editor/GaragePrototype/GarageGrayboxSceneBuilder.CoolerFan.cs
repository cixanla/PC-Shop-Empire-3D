using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PCShopEmpire3D.Editor.GaragePrototype
{
    public static partial class GarageGrayboxSceneBuilder
    {
        private const int CoolerBladeCount = 7;
        private const float BladeOffset = 0.026f;

        [MenuItem("PC Shop Empire/Prototype/Rebuild Northstar T-90 fan")]
        public static void RebuildCoolerFan()
        {
            BuildCoolerFan(null);
            Debug.Log("T90_FAN_BAKED");
        }

        // Mesh and material changes can be baked independently of the rest of the garage.
        private static void BuildCoolerFan(Transform fan)
        {
            var rotor = new FanSurface(1);
            rotor.SweptBlade();
            Mesh blade = rotor.Save("T90Blade");
            var motor = new FanSurface(3);
            motor.Housing();
            Mesh hub = motor.Save("T90Housing");

            // Lift the darkest tones so the contours survive the unlit side of the bench.
            Material slate = Finish("T90Slate", new Color(0.39f, 0.46f, 0.51f), 0.2f);
            Material graphite = Finish("T90Graphite", new Color(0.17f, 0.20f, 0.23f), 0.15f);
            Material nickel = Finish("T90Nickel", new Color(0.70f, 0.77f, 0.80f), 0.68f);
            Material amber = Finish("T90Amber", new Color(1f, 0.53f, 0.12f), 0.3f);
            if (fan == null) return;

            Fit("ProcessorCoolerFanHub", fan, hub, graphite, nickel, amber);
            for (int i = 0; i < CoolerBladeCount; i++)
            {
                Transform pivot = new GameObject($"ProcessorCoolerFanBladePivot_{i + 1}").transform;
                pivot.SetParent(fan, false);
                pivot.localRotation = Quaternion.Euler(0, 0, i * (360f / CoolerBladeCount));
                Fit($"ProcessorCoolerFanBlade_{i + 1}", pivot, blade, slate).localPosition =
                    new Vector3(BladeOffset, 0, 0);
            }

            static Transform Fit(string name, Transform parent, Mesh mesh, params Material[] finish)
            {
                var part = new GameObject(name);
                part.transform.SetParent(parent, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = finish;
                DisableDecorativeRendererCost(renderer);
                return part.transform;
            }

            static Material Finish(string name, Color tint, float metal)
            {
                var material = GetOrCreateEmissiveMaterial(name, tint, metal, 0.48f, tint.linear * 0.38f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                AssetDatabase.SaveAssetIfDirty(material);
                return material;
            }
        }

        // Profiles are specified in millimetres. Axial clearance from the fins to the
        // front of the existing collider is only 9 mm, from -6 to +3 around the fan.
        private sealed class FanSurface
        {
            private readonly List<Vector3> _points = new();
            private readonly List<int>[] _faces;

            public FanSurface(int materials)
            {
                _faces = new List<int>[materials];
                for (int i = 0; i < materials; i++) _faces[i] = new List<int>();
            }

            private int Point(float r, float degrees, float z, Vector2 center = default)
            {
                float a = degrees * Mathf.Deg2Rad;
                _points.Add(0.001f * new Vector3(center.x + r * Mathf.Cos(a), center.y + r * Mathf.Sin(a), z));
                return _points.Count - 1;
            }

            private void Quad(int material, int a, int b, int c, int d)
            {
                List<int> faces = _faces[material];
                faces.Add(a); faces.Add(b); faces.Add(c);
                faces.Add(a); faces.Add(c); faces.Add(d);
            }

            public void SweptBlade()
            {
                const int rows = 12, cols = 6;
                var origin = new Vector2(-BladeOffset * 1000, 0);
                for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    float t = (float)i / rows;
                    float chord = (float)j / cols - 0.5f;
                    float radius = 11 + 34.6f * t - 10 * chord * chord * Mathf.Pow(t, 6);
                    float sweep = -19 + 39 * t * t + chord * (32 + 7 * Mathf.Sin(Mathf.PI * t));
                    float pitch = 4.2f * chord - 3.5f * chord * chord - 0.1f;
                    int a = Point(radius, sweep, pitch, origin);
                    Point(radius, sweep, pitch - 1, origin);
                    if (i == 0 || j == 0) continue;
                    int b = a - 2 * (cols + 1);
                    Quad(0, b - 2, a - 2, a, b);
                    Quad(0, b + 1, a + 1, a - 1, b - 1);
                    if (i == rows) Quad(0, a - 2, a - 1, a + 1, a);
                    if (i == 1) Quad(0, b, b + 1, b - 1, b - 2);
                    if (j == cols) Quad(0, a, a + 1, b + 1, b);
                    if (j == 1) Quad(0, b - 2, b - 1, a - 1, a - 2);
                }
            }

            public void Housing()
            {
                const int dark = 0, steel = 1, stripe = 2;
                Band(dark, 46.5f, -5.8f, 46.5f, 1.3f);
                Band(steel, 46.5f, 1.3f, 47.6f, 2.2f);
                Band(dark, 47.6f, 2.2f, 50.5f, 2.2f);
                Band(dark, 50.5f, 2.2f, 51.5f, -5.8f);
                Band(dark, 0, 2.9f, 9.5f, 2.9f);
                Band(stripe, 9.5f, 2.9f, 11.2f, 2.6f);
                Band(steel, 11.2f, 2.6f, 12.3f, 1.9f);
                Band(dark, 12.3f, 1.9f, 12.3f, -5.8f);

                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    var center = new Vector2(45 * x, 45 * y);
                    Band(dark, 0, 2.4f, 1.3f, 2.4f, center, 6);
                    Band(steel, 1.3f, 2.4f, 3.2f, 2.4f, center, 12);
                    Band(dark, 3.2f, 2.4f, 4, -5.8f, center, 12);
                }

                for (int i = -1; i <= 1; i++)
                {
                    int a = _points.Count;
                    float x = 4 * i;
                    _points.Add(new Vector3(x - 3, -4, 3) * 0.001f);
                    _points.Add(new Vector3(x - 1, -4, 3) * 0.001f);
                    _points.Add(new Vector3(x + 3, 4, 3) * 0.001f);
                    _points.Add(new Vector3(x + 1, 4, 3) * 0.001f);
                    Quad(i == 1 ? stripe : steel, a, a + 1, a + 2, a + 3);
                }
            }

            private void Band(int material, float r0, float z0, float r1, float z1,
                Vector2 center = default, int sides = 48)
            {
                int start = _points.Count;
                if (r0 == 0) Point(0, 0, z0, center);
                for (int i = 0; i < sides; i++)
                {
                    float angle = 360f * i / sides;
                    if (r0 != 0) Point(r0, angle, z0, center);
                    Point(r1, angle, z1, center);
                    int next = (i + 1) % sides;
                    if (r0 == 0)
                    {
                        _faces[material].Add(start);
                        _faces[material].Add(start + i + 1);
                        _faces[material].Add(start + next + 1);
                    }
                    else
                    {
                        int a = start + 2 * i, b = start + 2 * next;
                        Quad(material, a, a + 1, b + 1, b);
                    }
                }
            }

            public Mesh Save(string name)
            {
                string path = $"{MeshRoot}/{name}.asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool create = mesh == null;
                if (create) mesh = new Mesh { name = name };
                mesh.Clear();
                mesh.SetVertices(_points);
                mesh.subMeshCount = _faces.Length;
                for (int i = 0; i < _faces.Length; i++) mesh.SetTriangles(_faces[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                if (create) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssetIfDirty(mesh);
                return mesh;
            }
        }
    }
}
