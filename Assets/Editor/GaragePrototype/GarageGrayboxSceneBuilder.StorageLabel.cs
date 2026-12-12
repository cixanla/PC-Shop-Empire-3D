using UnityEditor;
using UnityEngine;

namespace PCShopEmpire3D.Editor.GaragePrototype
{
    public static partial class GarageGrayboxSceneBuilder
    {
        [MenuItem("PC Shop Empire/Prototype/Rebuild Northstar N4 label")]
        public static void RebuildStorageLabel()
        {
            var material = BakeStorageLabel();
            AssetDatabase.SaveAssetIfDirty(material.GetTexture("_BaseMap"));
            AssetDatabase.SaveAssetIfDirty(material);
            Debug.Log("M2_LABEL_BAKED " + AssetDatabase.GetAssetPath(material));
        }

        // One printed surface on the existing mesh. Mipmaps keep the fine marks quiet at a distance.
        private static Material BakeStorageLabel()
        {
            const int width = 192, height = 64;
            const string path = TextureRoot + "/NorthstarN4.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false)
                {
                    name = "NorthstarN4",
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 4
                };
                AssetDatabase.CreateAsset(texture, path);
            }

            var ink = new Color32(14, 33, 47, 255);
            var paper = new Color32(237, 241, 228, 255);
            var teal = new Color32(49, 224, 193, 255);
            var pixels = new Color32[width * height];
            void Stamp(int left, int top, int w, int h, Color32 color)
            {
                for (int y = top; y < top + h; y++)
                for (int x = left; x < left + w; x++)
                    pixels[(height - 1 - y) * width + x] = color;
            }

            void Glyph(int x, int y, int size, Color32 color, params int[] rows)
            {
                for (int i = 0; i < rows.Length; i++)
                for (int j = 0; j < 5; j++)
                    if ((rows[i] & (16 >> j)) != 0)
                        Stamp(x + j * size, y + i * size, size, size, color);
            }

            Stamp(0, 0, width, height, ink);
            Stamp(0, 0, 10, height, teal);
            Stamp(102, 0, 90, height, paper);
            Glyph(20, 10, 6, paper, 17, 25, 25, 21, 19, 19, 17); // N
            Glyph(58, 10, 6, teal, 2, 6, 10, 18, 31, 2, 2);    // 4
            Glyph(111, 9, 4, ink, 4, 12, 4, 4, 4, 4, 14);     // 1
            Glyph(137, 9, 4, ink, 31, 4, 4, 4, 4, 4, 4);      // T
            Glyph(161, 9, 4, ink, 30, 17, 17, 30, 17, 17, 30); // B
            for (int x = 112; x < 182; x += 5)
                Stamp(x, 44, x % 3 == 0 ? 3 : 1, 11, ink);

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            EditorUtility.SetDirty(texture);
            // Keep the small print readable in shadow. Use the same emission flags as other URP labels.
            var material = GetOrCreateEmissiveMaterial("LabelPaperNorthstarN4",
                Color.white, 0f, 0.24f, new Color(0.38f, 0.38f, 0.38f));
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_MainTex", texture);
            material.SetTexture("_EmissionMap", texture);
            return material;
        }
    }
}
