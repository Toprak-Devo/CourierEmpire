using UnityEditor;
using UnityEngine;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// UI ikon ve 9-slice skin PNG'lerini piksel gorunmeden net gosterecek
    /// tek tikli TextureImporter optimizasyon araci.
    /// </summary>
    public static class UIQualityFixTool
    {
        [MenuItem("Courier Empire/UI/Optimize UI Textures (Remove Pixelation)")]
        public static void OptimizeAllUITextures()
        {
            string[] folders =
            {
                "Assets/Resources/UI/KenneyIcons",
                "Assets/Resources/UI/KenneySkin",
                "Assets/UI/Icons",
                "Assets/UI/Sprites"
            };

            int updated = 0;
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;

                    imp.textureType = TextureImporterType.Sprite;
                    imp.mipmapEnabled = false;
                    imp.filterMode = FilterMode.Bilinear;
                    imp.anisoLevel = 0;
                    imp.alphaIsTransparency = true;
                    imp.npotScale = TextureImporterNPOTScale.None;
                    imp.maxTextureSize = 512;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                    updated++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[UIQualityFixTool] {updated} UI dokusu sikistirmasiz/keskin (Bilinear, Mipmap Off) olarak guncellendi.");
        }
    }
}
