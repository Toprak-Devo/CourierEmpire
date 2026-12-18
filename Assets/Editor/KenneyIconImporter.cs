using UnityEditor;
using UnityEngine;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Assets/Resources/UI/KenneyIcons ve KenneySkin altindaki PNG'leri otomatik Sprite (ve 9-slice) olarak iceri aktarir.
    /// </summary>
    public class KenneyIconImporter : AssetPostprocessor
    {
        private const string ICONS_PREFIX = "Assets/Resources/UI/KenneyIcons/";
        private const string SKIN_PREFIX = "Assets/Resources/UI/KenneySkin/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            bool isIcon = normalized.StartsWith(ICONS_PREFIX);
            bool isSkin = normalized.StartsWith(SKIN_PREFIX);
            if (!isIcon && !isSkin) return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            if (isSkin)
            {
                if (normalized.EndsWith("bar_track.png") || normalized.EndsWith("divider.png"))
                    importer.spriteBorder = new Vector4(12f, 8f, 12f, 8f);
                else if (normalized.EndsWith("modal_frame.png") || normalized.EndsWith("modal_border.png"))
                    importer.spriteBorder = new Vector4(28f, 28f, 28f, 28f);
                else
                    importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
            }
        }
    }
}
