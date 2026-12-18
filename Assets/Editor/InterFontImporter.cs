using UnityEditor;
using UnityEngine;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Assets/Resources/Fonts altindaki Inter TTF dosyalarini yuksek kaliteli,
    /// pürüzsüz (Smooth Antialiased) ve dinamik Unicode (tam Turkce destekli) olarak ice aktarir.
    /// </summary>
    public class InterFontImporter : AssetPostprocessor
    {
        private const string FONTS_PREFIX = "Assets/Resources/Fonts/";

        private void OnPreprocessAsset()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.StartsWith(FONTS_PREFIX) || !normalized.EndsWith(".ttf")) return;

            var importer = assetImporter as TrueTypeFontImporter;
            if (importer == null) return;

            importer.fontSize = 64;
            importer.fontTextureCase = FontTextureCase.Dynamic;
            importer.fontRenderingMode = FontRenderingMode.HintedSmooth;
            importer.includeFontData = true;
        }
    }
}
