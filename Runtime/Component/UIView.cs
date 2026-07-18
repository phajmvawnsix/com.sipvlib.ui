using System;
using Cysharp.Threading.Tasks;
using SiPVLib.Event;

namespace SiPVLib.UI.Component
{
    /// <summary>
    /// Base component represent a UI Canvas in the scene.
    /// Provides Show/Hide lifecycle with async animation hooks and an event to notify when the view is ready to be despawned.
    /// </summary>
    public abstract class UIView : UIBase
    {
        /// <summary>
        /// Fired after <see cref="Hide"/> animation completes.
        /// UIManager subscribes to this to despawn the view back into the pool.
        /// </summary>
        public event Action OnHideRequested;

        /// <summary>
        /// Fired unconditionally from <see cref="OnDespawn"/>, on every despawn path (normal Hide,
        /// or a forced despawn e.g. via PoolManager.DespawnAll). UIManager subscribes to this to
        /// keep its tracking state in sync even when a view is despawned outside the normal Hide flow.
        /// </summary>
        public event Action OnDespawned;

        /// <summary>Show the view, playing the show animation.</summary>
        public virtual async UniTask Show()
        {
            await PlayShowAnimation();
        }

        /// <summary>Hide the view, play the hide animation, then fire <see cref="OnHideRequested"/>.</summary>
        public virtual async UniTask Hide()
        {
            await PlayHideAnimation();
            // Cache and clear before invoke to prevent re-entrancy issues
            var ev = OnHideRequested;
            OnHideRequested = null;
            ev?.Invoke();
        }

        /// <summary>Override to play a custom show animation. Default: no animation.</summary>
        protected virtual UniTask PlayShowAnimation() => UniTask.CompletedTask;

        /// <summary>Override to play a custom hide animation. Default: no animation.</summary>
        protected virtual UniTask PlayHideAnimation() => UniTask.CompletedTask;

        public override void OnDespawn()
        {
            OnHideRequested = null;
            base.OnDespawn();

            // Cache and clear before invoke to prevent re-entrancy issues
            var ev = OnDespawned;
            OnDespawned = null;
            ev?.Invoke();
        }
    }

    /// <summary>
    /// Base component represent a UI Canvas in the scene that can return a result when completed.
    /// </summary>
    public abstract class UIView<TResult> : UIView
    {
        private bool _completed;
        public event Action<TResult> Completed;

        /// <summary>
        /// Complete this view with a result.
        /// Safe to call once; subsequent calls are ignored.
        /// </summary>
        protected void Complete(TResult result)
        {
            if (_completed) return;
            
            var uiCompleteData = new UICompleteData
            {
                id         = Id,
                layer      = Layer,
                resultType = typeof(TResult).Name,
                result     = result
            };
            
            _completed = true;
            var action = Completed;
            Hide().Forget(); // triggers animation → OnHideRequested → UIManager despawns
            action?.Invoke(result);
            
            EventManager.Invoke(UIManager.EventUiViewComplete, uiCompleteData);
        }

        public override void OnDespawn()
        {
            Completed = null;
            _completed = false;
            base.OnDespawn();
        }

        public override void OnSpawn()
        {
            Completed = null;
            _completed = false;
            base.OnSpawn();
        }
    }
}