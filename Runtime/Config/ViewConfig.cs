using System;
using System.IO;
using System.Linq;
using SiPVLib.Debugging;
using SiPVLib.Pool.Config;

#if UNITY_EDITOR
using SiPVLib.UI.Component;
using UnityEditor;
#endif

namespace SiPVLib.UI.Config
{
    public class ViewConfig : PoolConfig
    {
#if UNITY_EDITOR
        [MenuItem("Assets/Create/SiPV/Config/View", false, 0)]
        private static void CreatePoolConfigFromPrefabs()
        {
            var selectedObjs = Selection.gameObjects
                .Where(go => PrefabUtility.GetPrefabAssetType(go) != PrefabAssetType.NotAPrefab)
                .ToArray();

            if (selectedObjs.Length == 0)
            {
                CustomLog.LogWarning("No prefabs selected. Please select one or more prefabs to create ViewConfig assets.");
                return;
            }

            foreach (var go in selectedObjs)
            {
                var prefabPath = AssetDatabase.GetAssetPath(go);
                var directory  = Path.GetDirectoryName(prefabPath);
                if (string.IsNullOrEmpty(directory))
                    directory = "Assets";

                try
                {
                    var viewObj = go.GetComponent<UIView>();
                    if (viewObj == null)
                    {
                        CustomLog.LogError($"Prefab '{go.name}' does not have a UIView component.");
                        continue;
                    }

                    var poolId = $"View.{go.name}";
                    var config = CreateInstance<ViewConfig>();

                    config._id          = poolId;
                    config._prefab      = go;
                    config._prewarm     = true;
                    config._prewarmSize = 1;
                    config._maxSize     = 1;
                    config._autoCleanup = false;

                    var configPath = AssetDatabase.GenerateUniqueAssetPath(
                        Path.Combine(directory, $"{go.name}.asset"));

                    AssetDatabase.CreateAsset(config, configPath);
                    CustomLog.Log($"Created ViewConfig at: {configPath}");
                }
                catch (Exception ex)
                {
                    CustomLog.LogError($"Failed to create ViewConfig for '{go.name}': {ex.Message}");
                }
            }
        }
#endif
    }
}