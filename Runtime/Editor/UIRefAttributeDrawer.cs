#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.UI.Component;
using SiPVLib.UI.Config;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace SiPVLib.UI.Editor
{
    public class UIRefAttributeDrawer : OdinAttributeDrawer<UIRefAttribute, string>
    {
        private List<string> _cachedUIIds;
        private string[] _cachedUIIdsArray;
        private string _cachedViewId;
        private ViewConfig _cachedViewConfig;
        private bool _showOverride;

        private static readonly GUIContent RefreshContent =
            new GUIContent("↻", "Reload component IDs from prefab");

        // DrawPropertyLayout runs per repaint, so these styles are built once rather than per frame.
        private static GUIStyle _warnStyle;
        private static GUIStyle _okStyle;

        private static GUIStyle WarnStyle => _warnStyle ??=
            new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 0.75f, 0f) } };

        private static GUIStyle OkStyle => _okStyle ??=
            new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(0.4f, 0.85f, 0.4f) } };

        protected override void DrawPropertyLayout(GUIContent label)
        {
            var attr  = Attribute;
            var entry = ValueEntry;
            var currentValue = entry.SmartValue;

            // ── Resolve the sibling UIId field ──────────────────────────────
            var viewIdProperty = entry.Property.Parent.Children
                .FirstOrDefault(p => p.Name == attr.ViewFieldName);

            if (viewIdProperty == null)
            {
                EditorGUILayout.HelpBox($"[UIRef] Source field '{attr.ViewFieldName}' not found.", MessageType.Error);
                EditorGUILayout.LabelField(label, new GUIContent(currentValue ?? string.Empty));
                return;
            }

            var viewId = viewIdProperty.ValueEntry?.WeakSmartValue as string;

            if (string.IsNullOrWhiteSpace(viewId))
            {
                EditorGUILayout.HelpBox($"Set '{attr.ViewFieldName}' first to browse components.", MessageType.Warning);
                EditorGUILayout.LabelField(label, new GUIContent(currentValue ?? string.Empty));
                return;
            }

            if (_cachedViewId != viewId)
                UpdateCache(viewId);

            if (_cachedViewConfig == null)
            {
                EditorGUILayout.HelpBox($"No ViewConfig found for ID '{viewId}'.", MessageType.Error);
                EditorGUILayout.LabelField(label, new GUIContent(currentValue ?? string.Empty));
                return;
            }

            if (_cachedViewConfig.Asset == null)
            {
                EditorGUILayout.HelpBox($"ViewConfig '{viewId}' has no prefab assigned.", MessageType.Error);
                EditorGUILayout.LabelField(label, new GUIContent(currentValue ?? string.Empty));
                return;
            }

            // ── Dropdown row ─────────────────────────────────────────────────
            var currentIndex = -1;

            if (_cachedUIIds == null || _cachedUIIds.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    $"Prefab '{_cachedViewConfig.Asset.name}' has no UIBase children with IDs.",
                    MessageType.Warning);
            }
            else
            {
                EditorGUILayout.BeginHorizontal();

                if (label != null)
                    EditorGUILayout.PrefixLabel(label);

                currentIndex = _cachedUIIds.IndexOf(currentValue);

                var newIndex = EditorGUILayout.Popup(Mathf.Max(currentIndex, 0), _cachedUIIdsArray);

                if (newIndex != currentIndex && newIndex >= 0 && newIndex < _cachedUIIds.Count)
                {
                    entry.SmartValue = _cachedUIIds[newIndex];
                    GUI.changed      = true;
                    currentIndex     = newIndex;
                }

                if (GUILayout.Button(RefreshContent, GUILayout.Width(25)))
                    UpdateCache(viewId);

                EditorGUILayout.EndHorizontal();

                // Inline "not found" warning below the popup (no list injection)
                if (currentIndex < 0 && !string.IsNullOrWhiteSpace(currentValue))
                {
                    EditorGUI.indentLevel++;
                    var warnIcon  = EditorGUIUtility.IconContent("d_console.warnicon.sml");
                    EditorGUILayout.LabelField(warnIcon, new GUIContent($"'{currentValue}' not found — using custom value"), WarnStyle);
                    EditorGUI.indentLevel--;
                }
            }

            // ── Status row (found) ────────────────────────────────────────────
            if (currentIndex >= 0 && !string.IsNullOrWhiteSpace(currentValue))
            {
                EditorGUI.indentLevel++;
                var okIcon  = EditorGUIUtility.IconContent("d_Valid@2x");
                EditorGUILayout.LabelField(okIcon, new GUIContent($"Found in '{_cachedViewConfig.Asset.name}'"), OkStyle);
                EditorGUI.indentLevel--;
            }

            // ── Custom ID foldout ─────────────────────────────────────────────
            EditorGUI.indentLevel++;
            _showOverride = EditorGUILayout.Foldout(_showOverride, "Custom ID", true, EditorStyles.foldout);
            if (_showOverride)
            {
                EditorGUI.BeginChangeCheck();
                var manualValue = EditorGUILayout.TextField(currentValue ?? string.Empty);
                if (EditorGUI.EndChangeCheck())
                {
                    entry.SmartValue = manualValue;
                    GUI.changed      = true;
                }
            }
            EditorGUI.indentLevel--;
        }

        private void UpdateCache(string viewId)
        {
            _cachedViewId   = viewId;
            _cachedUIIds  = new List<string>();
            _cachedViewConfig = null;

            try
            {
                _cachedViewConfig = ConfigRootRefsEditor.GetConfig<ViewConfig>(viewId);

                if (_cachedViewConfig != null && _cachedViewConfig.Asset != null)
                {
                    var presenters     = _cachedViewConfig.Asset.GetComponentsInChildren<UIBase>(true);
                    var typeConstraint = Attribute.UIType;

                    if (typeConstraint != null && !typeof(UIBase).IsAssignableFrom(typeConstraint))
                    {
                        CustomLog.LogError($"[UIRef] TypeConstraint '{typeConstraint.Name}' is not derived from UIBase.");
                        typeConstraint = null;
                    }

                    _cachedUIIds = presenters
                        .Where(p => !string.IsNullOrWhiteSpace(p.Id))
                        .Where(p => typeConstraint == null || typeConstraint.IsInstanceOfType(p))
                        .Select(p => p.Id)
                        .Distinct()
                        .OrderBy(id => id)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                CustomLog.LogError($"[UIRef] Failed to load IDs from '{viewId}': {ex.Message}");
            }

            _cachedUIIdsArray = _cachedUIIds.ToArray();
        }
    }
}
#endif