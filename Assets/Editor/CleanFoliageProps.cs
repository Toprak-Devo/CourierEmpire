#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CourierEmpire.EditorTools
{
    public static class CleanFoliageProps
    {
        [MenuItem("Courier Empire/Clean Props (Keep Only Depot & Workshop)")]
        public static void CleanPropsAndAdjustLight()
        {
            int deletedCount = 0;
            int keptCount = 0;

            GameObject root = GameObject.Find("Environment_Props");
            if (root != null)
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child == null) continue;
                    if (child.name == "Depot_Details" || child.name == "Workshop_Details")
                    {
                        keptCount++;
                    }
                    else
                    {
                        Undo.DestroyObjectImmediate(child.gameObject);
                        deletedCount++;
                    }
                }
            }
            else
            {
                Debug.LogWarning("[CleanFoliageProps] 'Environment_Props' objesi sahnede bulunamadi.");
            }

            // Ana Directional Light kontrast ayari
            Light dirLight = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);
            if (dirLight != null)
            {
                Undo.RecordObject(dirLight, "Adjust Directional Light Contrast");
                dirLight.intensity = 0.90f;
                dirLight.shadowStrength = 0.70f;
                dirLight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                if (ColorUtility.TryParseHtmlString("#FFF5E4", out Color warmSun))
                    dirLight.color = warmSun;
                EditorUtility.SetDirty(dirLight);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log($"[CleanFoliageProps] Tamamlandi! Silinen grup: {deletedCount}, Korunan grup: {keptCount}, Directional Light -> Intensity=0.90, ShadowStrength=0.70");
        }
    }
}
#endif
