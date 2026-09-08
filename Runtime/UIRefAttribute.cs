using System;
using UnityEngine;

namespace SiPVLib.UI
{
    /// <summary>
    /// Derives from <see cref="PropertyAttribute"/> (a plain UnityEngine, not UnityEditor, type) —
    /// required for <see cref="UnityEditor.PropertyDrawer.attribute"/> to resolve to this type.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class UIRefAttribute : PropertyAttribute
    {
        public string ViewFieldName { get; }

        public Type UIType { get; }

        public UIRefAttribute(string viewFieldName)
        {
            ViewFieldName = viewFieldName;
            UIType = null;
        }

        public UIRefAttribute(string viewFieldName, Type uiType)
        {
            ViewFieldName = viewFieldName;
            UIType = uiType;
        }
    }
}