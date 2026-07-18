#if UNITY_EDITOR
using UnityEditor;

namespace SiPVLib.UI.Editor
{
    /// <summary>
    /// Watches for <see cref="SiPVLib.UI.Config.ViewConfig"/> assets being added/removed/moved and
    /// regenerates <c>UIIds</c> automatically, instead of requiring a manual
    /// "SiPV/UI/Regenerate UIIds" click. Debounced via <see cref="EditorApplication.delayCall"/> so a
    /// burst of changes (e.g. a git pull) triggers one regeneration pass, not one per asset.
    /// </summary>
    public class UIIdsAssetPostprocessor : AssetPostprocessor
    {
        private static bool _regenerationScheduled;

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            // Deleted assets can no longer be loaded to check their type — treat any deleted .asset
            // as a possible ViewConfig removal (conservative; the debounce keeps this cheap even if
            // an unrelated asset triggers a redundant regen).
            if (!AnyViewConfigChanged(importedAssets) &&
                !AnyAssetPathRemoved(deletedAssets) &&
                !AnyViewConfigChanged(movedAssets) &&
                !AnyAssetPathRemoved(movedFromAssetPaths))
            {
                return;
            }

            if (_regenerationScheduled) return;

            _regenerationScheduled = true;
            EditorApplication.delayCall += Regenerate;
        }

        private static bool AnyViewConfigChanged(string[] paths)
        {
            foreach (var path in paths)
            {
                if (path.EndsWith(".asset") && AssetDatabase.LoadAssetAtPath<Config.ViewConfig>(path) != null)
                    return true;
            }

            return false;
        }

        private static bool AnyAssetPathRemoved(string[] paths)
        {
            foreach (var path in paths)
            {
                if (path.EndsWith(".asset"))
                    return true;
            }

            return false;
        }

        private static void Regenerate()
        {
            _regenerationScheduled = false;
            UIIdsGenerator.Generate();
        }
    }
}
#endif
