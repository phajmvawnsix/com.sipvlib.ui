#if UNITY_EDITOR
using System;
using System.Linq;
using SiPVLib.Config;
using SiPVLib.Debugging;
using SiPVLib.UI.Component;
using SiPVLib.UI.Config;
using UnityEditor;
using UnityEngine;

namespace SiPVLib.UI.Editor
{
    [CustomPropertyDrawer(typeof(UIRefAttribute))]
    public class UIRefAttributeDrawer : PropertyDrawer
    {
        private const float RowHeight = 18f;
        private const float Spacing = 2f;

        private string[] _cachedUIIds;
        private string _cachedViewId;
        private ViewConfig _cachedViewConfig;
        private bool _showOverride;

        private static readonly GUIContent RefreshContent = new("↻", "Reload component IDs from prefab");

        // OnGUI runs per repaint, so these styles are built once rather than per frame.
        private static GUIStyle _warnStyle;
        private static GUIStyle _okStyle;

        private static GUIStyle WarnStyle => _warnStyle ??=
            new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(1f, 0.75f, 0f) } };

        private static GUIStyle OkStyle => _okStyle ??=
            new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(0.4f, 0.85f, 0.4f) } };

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var attr = (UIRefAttribute) attribute;
            var viewIdProperty = FindSibling(property, attr.ViewFieldName);

            if (viewIdProperty == null || string.IsNullOrWhiteSpace(viewIdProperty.stringValue))
            {
                return RowHeight;
            }

            var viewId = viewIdProperty.stringValue;
            if (_cachedViewId != viewId) UpdateCache(viewId, attr);

            if (_cachedViewConfig == null || _cachedViewConfig.Asset == null)
            {
                return RowHeight;
            }

            var currentValue = property.stringValue;
            var currentIndex = _cachedUIIds != null ? Array.IndexOf(_cachedUIIds, currentValue) : -1;

            var rows = 2; // dropdown/empty row + foldout row
            if (currentIndex < 0 && !string.IsNullOrWhiteSpace(currentValue)) rows++; // "not found" warning
            if (currentIndex >= 0 && !string.IsNullOrWhiteSpace(currentValue)) rows++; // "found" status
            if (_showOverride) rows++; // manual text field

            return rows * RowHeight + (rows - 1) * Spacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var attr = (UIRefAttribute) attribute;
            var currentValue = property.stringValue;

            var row = new Rect(position.x, position.y, position.width, RowHeight);

            // ── Resolve the sibling UIId field ──────────────────────────────
            var viewIdProperty = FindSibling(property, attr.ViewFieldName);
            if (viewIdProperty == null)
            {
                EditorGUI.HelpBox(row, $"[UIRef] Source field '{attr.ViewFieldName}' not found.", MessageType.Error);
                return;
            }

            var viewId = viewIdProperty.stringValue;
            if (string.IsNullOrWhiteSpace(viewId))
            {
                EditorGUI.HelpBox(row, $"Set '{attr.ViewFieldName}' first to browse components.", MessageType.Warning);
                return;
            }

            if (_cachedViewId != viewId) UpdateCache(viewId, attr);

            if (_cachedViewConfig == null)
            {
                EditorGUI.HelpBox(row, $"No ViewConfig found for ID '{viewId}'.", MessageType.Error);
                return;
            }

            if (_cachedViewConfig.Asset == null)
            {
                EditorGUI.HelpBox(row, $"ViewConfig '{viewId}' has no prefab assigned.", MessageType.Error);
                return;
            }

            // ── Dropdown row ─────────────────────────────────────────────────
            var currentIndex = -1;

            if (_cachedUIIds == null || _cachedUIIds.Length == 0)
            {
                EditorGUI.HelpBox(row, $"Prefab '{_cachedViewConfig.Asset.name}' has no UIBase children with IDs.", MessageType.Warning);
            }
            else
            {
                const float refreshWidth = 25f;
                var pickerRect = EditorGUI.PrefixLabel(row, label);
                var popupRect = new Rect(pickerRect.x, pickerRect.y, pickerRect.width - refreshWidth - Spacing, pickerRect.height);
                var refreshRect = new Rect(popupRect.xMax + Spacing, pickerRect.y, refreshWidth, pickerRect.height);

                currentIndex = Array.IndexOf(_cachedUIIds, currentValue);

                var newIndex = EditorGUI.Popup(popupRect, Mathf.Max(currentIndex, 0), _cachedUIIds);
                if (newIndex != currentIndex && newIndex >= 0 && newIndex < _cachedUIIds.Length)
                {
                    property.stringValue = _cachedUIIds[newIndex];
                    currentIndex = newIndex;
                }

                if (GUI.Button(refreshRect, RefreshContent))
                {
                    UpdateCache(viewId, attr);
                }

                row.y += RowHeight + Spacing;

                if (currentIndex < 0 && !string.IsNullOrWhiteSpace(currentValue))
                {
                    var warnIcon = EditorGUIUtility.IconContent("d_console.warnicon.sml");
                    EditorGUI.LabelField(EditorGUI.IndentedRect(row), warnIcon, new GUIContent($"'{currentValue}' not found — using custom value"), WarnStyle);
                    row.y += RowHeight + Spacing;
                }
            }

            // ── Status row (found) ────────────────────────────────────────────
            if (currentIndex >= 0 && !string.IsNullOrWhiteSpace(currentValue))
            {
                var okIcon = EditorGUIUtility.IconContent("d_Valid@2x");
                EditorGUI.LabelField(EditorGUI.IndentedRect(row), okIcon, new GUIContent($"Found in '{_cachedViewConfig.Asset.name}'"), OkStyle);
                row.y += RowHeight + Spacing;
            }

            // ── Custom ID foldout ─────────────────────────────────────────────
            _showOverride = EditorGUI.Foldout(EditorGUI.IndentedRect(row), _showOverride, "Custom ID", true);
            if (_showOverride)
            {
                row.y += RowHeight + Spacing;
                EditorGUI.BeginChangeCheck();
                var manualValue = EditorGUI.TextField(EditorGUI.IndentedRect(row), currentValue ?? string.Empty);
                if (EditorGUI.EndChangeCheck())
                {
                    property.stringValue = manualValue;
                }
            }
        }

        /// <summary>Resolves a sibling field on the same object as <paramref name="property"/>.</summary>
        private static SerializedProperty FindSibling(SerializedProperty property, string siblingName)
        {
            var path = property.propertyPath;
            var lastDot = path.LastIndexOf('.');
            var siblingPath = lastDot < 0 ? siblingName : path[..(lastDot + 1)] + siblingName;

            return property.serializedObject.FindProperty(siblingPath);
        }

        private void UpdateCache(string viewId, UIRefAttribute attr)
        {
            _cachedViewId = viewId;
            _cachedUIIds = Array.Empty<string>();
            _cachedViewConfig = null;

            try
            {
                _cachedViewConfig = ConfigRootRefsEditor.GetConfig<ViewConfig>(viewId);

                if (_cachedViewConfig != null && _cachedViewConfig.Asset != null)
                {
                    var presenters = _cachedViewConfig.Asset.GetComponentsInChildren<UIBase>(true);
                    var typeConstraint = attr.UIType;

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
                        .ToArray();
                }
            }
            catch (Exception ex)
            {
                CustomLog.LogError($"[UIRef] Failed to load IDs from '{viewId}': {ex.Message}");
            }
        }
    }
}
#endif
