using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PCShopEmpire3D.Editor.GaragePrototype
{
    public static partial class GarageGrayboxSceneBuilder
    {
        // Bake once in the editor. The player draws one static mesh per hand, without
        // per-frame geometry, additional colliders or materials created at runtime.
        [MenuItem("PC Shop Empire/Prototype/Rebuild work gloves")]
        public static void RebuildWorkGloves()
        {
            BakeGlove("LeftHand", -1);
            BakeGlove("RightHand", 1);
            AssetDatabase.SaveAssets();
            Debug.Log("WORK_GLOVES_BAKED");
        }

        private static Mesh BakeGlove(string hand, int side)
        {
            string path = $"{MeshRoot}/{hand}Glove.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = hand + "Glove" };
            new GloveGeometry(side).Build(mesh);
            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void FitWorkGlove(GameObject hand, Material fabric, int side)
        {
            hand.AddComponent<MeshFilter>().sharedMesh = BakeGlove(hand.name, side);
            MeshRenderer renderer = hand.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[]
            {
                fabric,
                AssetDatabase.LoadAssetAtPath<Material>($"{MaterialRoot}/WorkshopRubber.mat"),
                AssetDatabase.LoadAssetAtPath<Material>($"{MaterialRoot}/SafetyAccent.mat")
            };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private sealed class GloveGeometry
        {
            private const int Sides = 12;
            private const int Fabric = 0, Rubber = 1, Trim = 2;
            private readonly float _side;
            private readonly List<Vector3> _points = new();
            private readonly List<Vector2> _uv = new();
            private readonly List<int>[] _triangles = { new(), new(), new() };

            internal GloveGeometry(int side) => _side = side;

            // Dimensions are millimetres. Mirror the right hand including triangle winding.
            private readonly struct Ring
            {
                internal readonly float X, Y, Z, Width, Height;

                internal Ring(float x, float y, float z, float width, float height)
                {
                    X = x;
                    Y = y;
                    Z = z;
                    Width = width;
                    Height = height;
                }
            }

            private void Triangle(int material, int a, int b, int c)
            {
                var indices = _triangles[material];
                indices.Add(a);
                indices.Add(_side > 0 ? b : c);
                indices.Add(_side > 0 ? c : b);
            }

            private void Loft(int material, params Ring[] rings)
            {
                int start = _points.Count;
                for (int j = 0; j < rings.Length; j++)
                {
                    var r = rings[j];
                    for (int i = 0; i < Sides; i++)
                    {
                        float angle = 2f * Mathf.PI * i / Sides;
                        float x = Mathf.Cos(angle);
                        float y = Mathf.Sin(angle);
                        _points.Add(new Vector3(_side * (r.X + r.Width * x), r.Y + r.Height * y, r.Z) * 0.001f);
                        _uv.Add(new Vector2((x + 1f) * 0.5f, (float)j / (rings.Length - 1)));
                        if (j == 0) continue;
                        int a = start + (j - 1) * Sides + i;
                        int b = start + (j - 1) * Sides + (i + 1) % Sides;
                        Triangle(material, a, b, b + Sides);
                        Triangle(material, a, b + Sides, a + Sides);
                    }
                }

                int end = start + Sides * (rings.Length - 1);
                for (int i = 1; i < Sides - 1; i++)
                {
                    Triangle(material, start, start + i + 1, start + i);
                    Triangle(material, end, end + i, end + i + 1);
                }
            }

            private void Finger(float x, float length, float radius, float spread)
            {
                float tip = x + spread;
                Loft(Fabric, new Ring(x, 0, 33, radius, radius),
                    new Ring(x, 4, 60, radius, radius),
                    new Ring(tip, 2, 60 + length * 0.45f, radius, radius),
                    new Ring(tip, -8, 60 + length * 0.75f, radius - 1, radius),
                    new Ring(tip, -19, 60 + length, radius - 2, radius - 1));
                Loft(Rubber, new Ring(tip, -7, 60 + length * 0.74f, radius, radius + 1),
                    new Ring(tip, -20, 60 + length, radius - 1, radius),
                    new Ring(tip, -21, 65 + length, radius - 4, radius - 3),
                    new Ring(tip, -21, 68 + length, 2, 2));
                Loft(Rubber, new Ring(x, 16, 29, 6, 3),
                    new Ring(x, 20, 42, radius - 3, 5),
                    new Ring(x, 16, 56, radius - 4, 4),
                    new Ring(x, 14, 60, 4, 2));
            }

            internal void Build(Mesh mesh)
            {
                // Sleeve, elastic cuff, narrow safety stripe and wrist strap.
                Loft(Fabric, new Ring(94, -173, -545, 97, 88), new Ring(47, -86, -315, 83, 75),
                    new Ring(19, -36, -190, 71, 66), new Ring(16, -32, -171, 75, 67),
                    new Ring(10, -26, -151, 68, 61), new Ring(6, -21, -125, 64, 56),
                    new Ring(2, -13, -110, 56, 49));
                Loft(Rubber, new Ring(6, -19, -134, 66, 57), new Ring(5, -17, -128, 69, 59),
                    new Ring(2, -11, -89, 61, 50), new Ring(0, -9, -84, 55, 45));
                Loft(Trim, new Ring(5, -16, -121, 69, 59), new Ring(4, -15, -114, 68, 58));
                Loft(Fabric, new Ring(0, -8, -98, 53, 44), new Ring(0, -6, -59, 49, 39),
                    new Ring(0, -4, -24, 55, 34), new Ring(0, -3, 14, 60, 31),
                    new Ring(0, -1, 38, 58, 25), new Ring(0, 0, 53, 53, 19));
                Loft(Rubber, new Ring(0, -6, -83, 55, 45), new Ring(0, -6, -77, 57, 46),
                    new Ring(0, -6, -53, 54, 43), new Ring(0, -6, -49, 50, 40));
                Loft(Trim, new Ring(-10, 39, -74, 15, 2), new Ring(-10, 39, -60, 15, 2));
                // Index to little finger, then the opposed thumb.
                Finger(-42, 68, 14, -5);
                Finger(-14, 75, 14, -1);
                Finger(14, 65, 13, 3);
                Finger(40, 50, 12, 6);
                Loft(Fabric, new Ring(-30, -10, -44, 21, 20), new Ring(-47, -13, -15, 23, 21),
                    new Ring(-72, -12, 17, 18, 19), new Ring(-77, -9, 41, 16, 17));
                Loft(Rubber, new Ring(-76, -10, 28, 17, 18), new Ring(-77, -6, 52, 16, 17),
                    new Ring(-75, -4, 66, 12, 12), new Ring(-73, -4, 72, 4, 4));

                mesh.Clear();
                mesh.SetVertices(_points);
                mesh.SetUVs(0, _uv);
                mesh.subMeshCount = _triangles.Length;
                for (int i = 0; i < _triangles.Length; i++)
                    mesh.SetTriangles(_triangles[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
            }
        }
    }
}
