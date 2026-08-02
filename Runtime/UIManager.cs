using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using SiPVLib.Event;
using SiPVLib.Debugging;
using SiPVLib.Pool;
using SiPVLib.UI.BaseTypes;
using SiPVLib.UI.Component;
using SiPVLib.Utilities;
using SiPVLib.Utilities.Extensions;
#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace SiPVLib.UI
{
    public class UIBlockSource
    {
        public GameObject blockObj;
        public HashSet<string> reasons = new();
    }

    [Serializable]
    public class UIShowData
    {
        public string id;
        public ViewLayer layer;
        public UIParam param;
    }
    
    [Serializable]
    public class UIHideData
    {
        public string id;
        public ViewLayer layer;
    }
    
    [Serializable]
    public class UICompleteData
    {
        public string id;
        public ViewLayer layer;
        public string resultType;
        public object result;
    }

    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public class UIManager : MonoSingleton<UIManager>
    {
        /// <summary>
        /// Fired after a <see cref="UIView"/> show animation completes.
        /// Subscribe via <see cref="SiPVLib.Event.EventManager.Add{T}(string, System.Action{T})"/>.
        /// </summary>
        /// <seealso cref="UIShowData"/>
        public const string EventUiViewShow = "UI.View.Show";
        
        /// <summary>
        /// Fired after a <see cref="UIView"/> hide animation completes and the view is despawned.
        /// Subscribe via <see cref="SiPVLib.Event.EventManager.Add{T}(string, System.Action{T})"/>.
        /// </summary>
        /// <seealso cref="UIHideData"/>
        public const string EventUiViewHide = "UI.View.Hide";
        
        /// <summary>
        /// Fired after a <see cref="UIView{TResult}"/> calls <c>Complete</c> with a result.
        /// Subscribe via <see cref="SiPVLib.Event.EventManager.Add{T}(string, System.Action{T})"/>.
        /// </summary>
        /// <seealso cref="UICompleteData"/>
        public const string EventUiViewComplete = "UI.View.Complete";
        
        [SerializeField] private int _sortingOrderPerLayer = 100;
        [SerializeField] private GameObject _splashUI;

#if ODIN_INSPECTOR
        [SerializeField, ReadOnly] private UIView _activeScreen;
        [SerializeField, ReadOnly] private List<UIView> _activeWindows;
        [SerializeField, ReadOnly] private List<UIView> _activePopups;
        [SerializeField, ReadOnly] private List<UIView> _activeTopPopups;
        [SerializeField, ReadOnly] private List<UIView> _activeTutorialPopups;
#else
        [SerializeField] private UIView _activeScreen;
        [SerializeField] private List<UIView> _activeWindows;
        [SerializeField] private List<UIView> _activePopups;
        [SerializeField] private List<UIView> _activeTopPopups;
        [SerializeField] private List<UIView> _activeTutorialPopups;
#endif

        private Transform _rootScreen;
        private Transform _rootWindow;
        private Transform _rootPopup;
        private Transform _rootPopupTop;
        private Transform _rootTutorial;

        private Dictionary<ViewLayer, UIBlockSource> _blockingUIRoots = new();

        /// <summary>Tracks which layer each spawned view belongs to for proper cleanup.</summary>
        private Dictionary<UIView, ViewLayer> _spawnedViewLayers = new();

        private bool _showingSplash;

        public bool IsInitialized { get; private set; }

        // ──── Helpers ────────────────────────────────────────────────

        private Transform GetUIRoot(ViewLayer layer) => layer switch
        {
            ViewLayer.Screen   => _rootScreen,
            ViewLayer.Window   => _rootWindow,
            ViewLayer.Popup    => _rootPopup,
            ViewLayer.Top      => _rootPopupTop,
            ViewLayer.Tutorial => _rootTutorial,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null)
        };

        private List<UIView> GetActiveList(ViewLayer layer) => layer switch
        {
            ViewLayer.Screen   => null, // single-slot, tracked via _activeScreen
            ViewLayer.Window   => _activeWindows,
            ViewLayer.Popup    => _activePopups,
            ViewLayer.Top      => _activeTopPopups,
            ViewLayer.Tutorial => _activeTutorialPopups,
            _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null)
        };

        // ──── Setup ──────────────────────────────────────────────────

        private void SetupRoots()
        {
            foreach (ViewLayer layer in Enum.GetValues(typeof(ViewLayer)))
            {
                var go = new GameObject($"Root_{layer}");
                var rt = go.AddComponent<RectTransform>();
                rt.SetParent(transform, false);
                rt.anchorMin        = Vector2.zero;
                rt.anchorMax        = Vector2.one;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta        = Vector2.zero;

                switch (layer)
                {
                    case ViewLayer.Screen:   _rootScreen   = go.transform; break;
                    case ViewLayer.Window:   _rootWindow   = go.transform; break;
                    case ViewLayer.Popup:    _rootPopup    = go.transform; break;
                    case ViewLayer.Top:      _rootPopupTop = go.transform; break;
                    case ViewLayer.Tutorial: _rootTutorial = go.transform; break;
                }
            }
        }

        private void SetupRootUI()
        {
            if (_rootScreen != null)
            {
                var canvas = _rootScreen.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)ViewLayer.Screen * _sortingOrderPerLayer;
                _rootScreen.GetOrAddComponent<GraphicRaycaster>();
            }

            if (_rootWindow != null)
            {
                var canvas = _rootWindow.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)ViewLayer.Window * _sortingOrderPerLayer;
                _rootWindow.GetOrAddComponent<GraphicRaycaster>();
            }

            if (_rootPopup != null)
            {
                var canvas = _rootPopup.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)ViewLayer.Popup * _sortingOrderPerLayer;
                _rootPopup.GetOrAddComponent<GraphicRaycaster>();
            }

            if (_rootPopupTop != null)
            {
                var canvas = _rootPopupTop.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)ViewLayer.Top * _sortingOrderPerLayer;
                _rootPopupTop.GetOrAddComponent<GraphicRaycaster>();
            }

            if (_rootTutorial != null)
            {
                var canvas = _rootTutorial.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = (int)ViewLayer.Tutorial * _sortingOrderPerLayer;
                _rootTutorial.GetOrAddComponent<GraphicRaycaster>();
            }
        }

        private void SetupBlockingUI()
        {
            if (_blockingUIRoots.Count > 0) return;

            foreach (ViewLayer layer in Enum.GetValues(typeof(ViewLayer)))
            {
                var root = GetUIRoot(layer);
                if (root == null) continue;

                var go = new GameObject($"BlockingUI_{layer}");

                var rectTransform = go.GetOrAddComponent<RectTransform>();
                rectTransform.SetParent(root, false);
                rectTransform.anchorMin        = Vector2.zero;
                rectTransform.anchorMax        = Vector2.one;
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.sizeDelta        = Vector2.zero;
                rectTransform.localScale       = Vector3.one;

                var canvasGroup = go.GetOrAddComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable   = true;
                canvasGroup.alpha          = 0f;

                var canvas = go.GetOrAddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder    = ((int)layer + 1) * _sortingOrderPerLayer - 1;

                var image = go.GetOrAddComponent<Image>();
                image.color = Color.clear;

                go.GetOrAddComponent<GraphicRaycaster>();
                go.SetActive(false);

                var uiBlockSource = new UIBlockSource { blockObj = go };
                _blockingUIRoots[layer] = uiBlockSource;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            // Ensure lists are non-null when the object is created at runtime without deserialization
            _activeWindows         ??= new List<UIView>();
            _activePopups          ??= new List<UIView>();
            _activeTopPopups       ??= new List<UIView>();
            _activeTutorialPopups  ??= new List<UIView>();

            SetupRoots();
            SetupRootUI();
            SetupBlockingUI();

            if (_splashUI != null)
            {
                _showingSplash = true;
                _splashUI.SetActive(true);
            }

            IsInitialized = true;
        }

        // ──── Splash ─────────────────────────────────────────────────

        /// <summary>Hides the splash screen.</summary>
        public void HideSplash()
        {
            if (!_showingSplash) return;
            _showingSplash = false;
            if (_splashUI != null) _splashUI.SetActive(false);
        }

        // ──── Block UI ───────────────────────────────────────────────

        /// <summary>Activates the blocking overlay for <paramref name="layer"/> while <paramref name="reason"/> is registered.</summary>
        public void BlockUI(ViewLayer layer, string reason)
        {
            if (!_blockingUIRoots.TryGetValue(layer, out var source)) return;
            source.reasons.Add(reason);
            source.blockObj.SetActive(true);
        }

        /// <summary>Removes <paramref name="reason"/> from the block set; deactivates overlay when no reasons remain.</summary>
        public void UnblockUI(ViewLayer layer, string reason)
        {
            if (!_blockingUIRoots.TryGetValue(layer, out var source)) return;
            source.reasons.Remove(reason);
            if (source.reasons.Count == 0)
                source.blockObj.SetActive(false);
        }

        // ──── Internal Spawn / Despawn ───────────────────────────────

        /// <summary>
        /// Spawns a UIView from the pool, parents it to the correct root, initialises it,
        /// adds it to <paramref name="activeList"/>, subscribes to OnHideRequested, and awaits Show animation.
        /// </summary>
        private async UniTask<T> SpawnView<T>(string uiId, UIParam param, ViewLayer layer, List<UIView> activeList)
            where T : UIView
        {
            var root        = GetUIRoot(layer);
            var spawnParams = new SpawnParams
            {
                parent = root,
                anchoredPosition = Vector2.zero,
                anchorMax = Vector2.one,
                anchorMin = Vector2.zero,
                sizeDelta = Vector2.zero,
            };
            var view        = PoolManager.Spawn<T>(uiId, spawnParams);

            if (view == null)
            {
                CustomLog.LogError($"[UIManager] Failed to spawn UI '{uiId}' on layer '{layer}'.");
                return null;
            }
            
            var uiShowData = new UIShowData
            {
                id    = uiId,
                layer = layer,
                param = param
            };
            
            view.Init(uiId, param);
            view.Layer = layer;

            _spawnedViewLayers[view] = layer;
            activeList?.Add(view);

            view.OnHideRequested += () => OnViewHideRequested(view);
            view.OnDespawned     += () => OnViewForceDespawned(view);

            await view.Show();

            EventManager.Invoke(EventUiViewShow, uiShowData);

            return view;
        }

        /// <summary>Removes a tracked view from <see cref="_spawnedViewLayers"/>, its active list, and <see cref="_activeScreen"/>.</summary>
        private void RemoveFromTracking(UIView view, ViewLayer layer)
        {
            _spawnedViewLayers.Remove(view);

            GetActiveList(layer)?.Remove(view);

            if (layer == ViewLayer.Screen && _activeScreen == view)
                _activeScreen = null;
        }

        /// <summary>Called when a view's hide animation has finished — removes it from tracking and returns it to the pool.</summary>
        private void OnViewHideRequested(UIView view)
        {
            if (!_spawnedViewLayers.TryGetValue(view, out var layer)) return;

            var uiHideData = new UIHideData
            {
                id    = view.Id,
                layer = layer
            };

            RemoveFromTracking(view, layer);

            PoolManager.Despawn(view);

            EventManager.Invoke(EventUiViewHide, uiHideData);
        }

        /// <summary>
        /// Called when a view is despawned outside the normal Hide flow (e.g. PoolManager.DespawnAll).
        /// Only reconciles tracking state — the pool already handled despawn, and no hide animation ran,
        /// so EventUiViewHide is not raised here (see UI/README.md for the distinction).
        /// </summary>
        private void OnViewForceDespawned(UIView view)
        {
            if (!_spawnedViewLayers.TryGetValue(view, out var layer)) return;

            RemoveFromTracking(view, layer);
        }

        /// <summary>Triggers a view's hide animation. Despawn is handled automatically via OnHideRequested.</summary>
        private async UniTask HideViewInternal(UIView view)
        {
            if (view == null) return;
            await view.Hide(); // animation finishes → OnHideRequested → OnViewHideRequested
        }

        /// <summary>Hides every view currently tracked in <paramref name="activeList"/>, in parallel.</summary>
        private UniTask HideAllInternal(List<UIView> activeList)
        {
            var snapshot = new List<UIView>(activeList);
            var tasks    = new UniTask[snapshot.Count];
            for (var i = 0; i < snapshot.Count; i++)
                tasks[i] = HideViewInternal(snapshot[i]);

            return UniTask.WhenAll(tasks);
        }

        // ──── Screen ─────────────────────────────────────────────────

        // --- void (fire-and-forget) ---

        /// <summary>Shows a Screen view without awaiting. Automatically hides the active screen first.</summary>
        public void ShowScreen(string uiId)                      => ShowScreenAsync<UIView>(uiId, null).Forget();
        public void ShowScreen(string uiId, UIParam param)       => ShowScreenAsync<UIView>(uiId, param).Forget();

        // --- async UniTask<T> (awaitable, returns typed view) ---

        /// <summary>Shows a Screen view and returns the typed view reference. Automatically hides the active screen first.</summary>
        public UniTask<T> ShowScreen<T>(string uiId)             where T : UIView => ShowScreenAsync<T>(uiId, null);
        public UniTask<T> ShowScreen<T>(string uiId, UIParam param) where T : UIView => ShowScreenAsync<T>(uiId, param);

        private async UniTask<T> ShowScreenAsync<T>(string uiId, UIParam param) where T : UIView
        {
            if (_activeScreen != null)
                await HideViewInternal(_activeScreen);

            var view = await SpawnView<T>(uiId, param, ViewLayer.Screen, null);
            if (view != null) _activeScreen = view;
            return view;
        }

        // --- hide ---
        public void      HideScreen()      => HideViewInternal(_activeScreen).Forget();
        public UniTask   HideScreenAsync() => HideViewInternal(_activeScreen);

        // ──── Window ─────────────────────────────────────────────────

        // --- void ---
        public void ShowWindow(string uiId)                         => ShowWindow<UIView>(uiId, null).Forget();
        public void ShowWindow(string uiId, UIParam param)          => ShowWindow<UIView>(uiId, param).Forget();

        // --- async UniTask<T> ---
        public UniTask<T> ShowWindow<T>(string uiId)                where T : UIView => SpawnView<T>(uiId, null,  ViewLayer.Window, _activeWindows);
        public UniTask<T> ShowWindow<T>(string uiId, UIParam param) where T : UIView => SpawnView<T>(uiId, param, ViewLayer.Window, _activeWindows);

        // --- hide ---
        public void    HideWindow(UIView view)  => HideViewInternal(view).Forget();
        public UniTask HideWindowAsync(UIView view) => HideViewInternal(view);

        public void    HideAllWindows()       => HideAllWindowsAsync().Forget();
        public UniTask HideAllWindowsAsync()  => HideAllInternal(_activeWindows);

        // ──── Popup ──────────────────────────────────────────────────

        // --- void ---
        public void ShowPopup(string uiId)                         => ShowPopup<UIView>(uiId, null).Forget();
        public void ShowPopup(string uiId, UIParam param)          => ShowPopup<UIView>(uiId, param).Forget();

        // --- async UniTask<T> ---
        public UniTask<T> ShowPopup<T>(string uiId)                where T : UIView => SpawnView<T>(uiId, null,  ViewLayer.Popup, _activePopups);
        public UniTask<T> ShowPopup<T>(string uiId, UIParam param) where T : UIView => SpawnView<T>(uiId, param, ViewLayer.Popup, _activePopups);

        // --- hide ---
        public void    HidePopup(UIView view)      => HideViewInternal(view).Forget();
        public UniTask HidePopupAsync(UIView view) => HideViewInternal(view);

        public void    HideAllPopups()       => HideAllPopupsAsync().Forget();
        public UniTask HideAllPopupsAsync()  => HideAllInternal(_activePopups);

        // ──── Top ────────────────────────────────────────────────────

        // --- void ---
        public void ShowTop(string uiId)                         => ShowTop<UIView>(uiId, null).Forget();
        public void ShowTop(string uiId, UIParam param)          => ShowTop<UIView>(uiId, param).Forget();

        // --- async UniTask<T> ---
        public UniTask<T> ShowTop<T>(string uiId)                where T : UIView => SpawnView<T>(uiId, null,  ViewLayer.Top, _activeTopPopups);
        public UniTask<T> ShowTop<T>(string uiId, UIParam param) where T : UIView => SpawnView<T>(uiId, param, ViewLayer.Top, _activeTopPopups);

        // --- hide ---
        public void    HideTop(UIView view)      => HideViewInternal(view).Forget();
        public UniTask HideTopAsync(UIView view) => HideViewInternal(view);

        public void    HideAllTop()       => HideAllTopAsync().Forget();
        public UniTask HideAllTopAsync()  => HideAllInternal(_activeTopPopups);

        // ──── Tutorial ───────────────────────────────────────────────

        // --- void ---
        public void ShowTutorial(string uiId)                         => ShowTutorial<UIView>(uiId, null).Forget();
        public void ShowTutorial(string uiId, UIParam param)          => ShowTutorial<UIView>(uiId, param).Forget();

        // --- async UniTask<T> ---
        public UniTask<T> ShowTutorial<T>(string uiId)                where T : UIView => SpawnView<T>(uiId, null,  ViewLayer.Tutorial, _activeTutorialPopups);
        public UniTask<T> ShowTutorial<T>(string uiId, UIParam param) where T : UIView => SpawnView<T>(uiId, param, ViewLayer.Tutorial, _activeTutorialPopups);

        // --- hide ---
        public void    HideTutorial(UIView view)      => HideViewInternal(view).Forget();
        public UniTask HideTutorialAsync(UIView view) => HideViewInternal(view);

        public void    HideAllTutorials()       => HideAllTutorialsAsync().Forget();
        public UniTask HideAllTutorialsAsync()  => HideAllInternal(_activeTutorialPopups);

        // ──── Hide All ───────────────────────────────────────────────

        /// <summary>Hides every active UI element across all layers (fire-and-forget).</summary>
        public void HideAll() => HideAllAsync().Forget();

        /// <summary>Hides every active UI element across all layers (awaitable).</summary>
        public UniTask HideAllAsync() => UniTask.WhenAll(
            HideScreenAsync(),
            HideAllWindowsAsync(),
            HideAllPopupsAsync(),
            HideAllTopAsync(),
            HideAllTutorialsAsync());

        // ──── Getters ────────────────────────────────────────────────

        public bool IsViewActive(string viewId, ViewLayer layer)
        {
            if (layer == ViewLayer.Screen)
                return _activeScreen != null && _activeScreen.Id == viewId;

            var activeList = GetActiveList(layer);
            return activeList.Exists(v => v.Id == viewId);
        }

        public UIView GetActiveView(string viewId, ViewLayer layer)
        {
            if (layer == ViewLayer.Screen)
                return _activeScreen != null && _activeScreen.Id == viewId ? _activeScreen : null;

            var activeList = GetActiveList(layer);
            return activeList.Find(v => v.Id == viewId);
        }
    }
}