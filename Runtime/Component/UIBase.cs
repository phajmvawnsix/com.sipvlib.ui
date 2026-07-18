using SiPVLib.Pool;
using SiPVLib.UI.BaseTypes;
using UnityEngine;

namespace SiPVLib.UI.Component
{
    /// <summary>
    /// Base component represent an UI element.
    /// It is designed to be inherited by specific UI components (e.g., buttons, panels, etc.) and provides common properties and methods for managing UI elements in a pooled environment.
    /// </summary>
    public abstract class UIBase : PooledObject
    {
        [SerializeField] protected string id;
        
        protected UIParam _uiParam;
        
        public string Id
        {
            get => id;
            set => id = value;
        }
        
        public UIParam UIParam
        {
            get => _uiParam;
            set => _uiParam = value;
        }

        /// <summary>The UI layer this view was spawned into. Set by UIManager at spawn time.</summary>
        public ViewLayer Layer { get; set; }
        
        public virtual void Init(string uiId, UIParam uiParam)
        {
            id = uiId;
            _uiParam = uiParam;
        }
    }
}