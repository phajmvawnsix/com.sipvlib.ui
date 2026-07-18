using System;

namespace SiPVLib.UI
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class UIRefAttribute : Attribute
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