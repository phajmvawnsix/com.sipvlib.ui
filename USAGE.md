# SiPV.UI

Screen/Window/Popup/Top/Tutorial view management behind one facade (`UIManager`), views pooled via
`SiPV.Pool`, tuned via `SiPV.Config` (`ViewConfig`), with lifecycle broadcasts over `SiPV.Event`.

Depends on `SiPV.Pool` (spawn/despawn), `SiPV.Config` (`ViewConfig`), `SiPV.Event` (Show/Hide/Complete
broadcasts), `SiPV.Debugging` (`CustomLog`), `SiPV.Utilities`/`SiPV.Utilities.Extensions`.

See [ARCHITECTURE.md](ARCHITECTURE.md) for structure/flow diagrams.

---

## The 5-layer model

| Layer | Behavior | Use for |
|---|---|---|
| `Screen` | Exclusive — showing a new screen auto-hides the previous one. | Full-screen states: main menu, gameplay, results. |
| `Window` | Stacking — caller manages instances via the returned `UIView`. | Persistent panels: inventory, settings. |
| `Popup` | Stacking. | Modal dialogs, confirmations. |
| `Top` | Stacking, always above Popup. | Toasts, loading spinners, always-on-top overlays. |
| `Tutorial` | Stacking, highest layer. | Coaching marks, onboarding overlays. |

Sorting order per layer = `(int)layer * _sortingOrderPerLayer` (`UIManager` Inspector field,
default 100).

---

## Showing / hiding views

```csharp
using SiPVLib.UI;
using SiPVLib.UI.BaseTypes;
using SiPVLib.UI.Generated; // UIIds

// Fire-and-forget
UIManager.Instance.ShowScreen(UIIds.MainMenu);
UIManager.Instance.ShowPopup(UIIds.ConfirmQuit);

// Awaitable, typed — returns the spawned view
var popup = await UIManager.Instance.ShowPopup<ConfirmQuitPopup>(UIIds.ConfirmQuit);

// With a per-view parameter (subclass UIParam)
UIManager.Instance.ShowWindow(UIIds.Inventory, new InventoryParam { StartTab = "Weapons" });

// Hide
UIManager.Instance.HidePopup(popup);
await UIManager.Instance.HidePopupAsync(popup);

// Hide everything on a layer, or everything everywhere
UIManager.Instance.HideAllPopups();
await UIManager.Instance.HideAllAsync();
```

`Show*`/`HideAll*` methods have both a void fire-and-forget overload and an `async UniTask`/
`UniTask<T>` awaitable overload. `HideAll*` variants (and `HideAllAsync`) hide every tracked view on
their scope **in parallel**, not one after another.

`ShowWindow`/`ShowPopup`/`ShowTop`/`ShowTutorial` allow showing the same `uiId` more than once —
each call spawns a new stacking instance; there's no built-in duplicate guard (see Known
limitations).

---

## Defining a new view

1. Subclass `UIView` (fire-and-forget lifecycle) or `UIView<TResult>` (returns a result via
   `Complete(result)`, e.g. a dialog choice) in `SiPVLib.UI.Component` terms — your own namespace.
2. Override `PlayShowAnimation()`/`PlayHideAnimation()` for custom transitions (default: no
   animation, resolves immediately).
3. Attach your view component to a prefab, select it in the Project window, and run
   **Assets/Create/SiPV/Config/View** — creates a `ViewConfig` asset next to the prefab with
   `Id = "View.{prefabName}"`, `Prewarm = true`, `PrewarmSize = 1`, `MaxSize = 1`,
   `AutoCleanup = false` (single-instance-per-type pooling by default; edit the asset afterward if
   you need a multi-instance pool, e.g. a stacking toast).
4. Regenerate `UIIds` (see below) and call `UIManager.Instance.ShowX(UIIds.YourView)`.

---

## `UIIds` generated consts

`UI/Editor/UIIdsGenerator.cs` scans every `ViewConfig` asset in the project and writes
`UI/Generated/UIIds.g.cs` — one `const string` per view (Id's `"View."` prefix stripped, PascalCased),
so call sites get autocomplete and a compile error instead of a silent runtime failure on typo.

- Regenerates automatically whenever a `ViewConfig` asset is added/removed/moved
  (`UIIdsAssetPostprocessor`, debounced).
- Or run manually: **SiPV/UI/Regenerate UIIds**.
- Two `ViewConfig` assets whose Ids sanitize to the same const name are both skipped with a
  `CustomLog.LogError` naming both assets — rename one to disambiguate.
- `UIIds.g.cs` is checked into source control (not gitignored) — call sites must compile on machines
  that haven't opened the Editor since the last regeneration (CI, fresh clone).

---

## Show/Hide/Complete events

```csharp
using SiPVLib.Event;
using SiPVLib.UI;

this.ListenEvent<UIShowData>(UIManager.EventUiViewShow, data => { });
this.ListenEvent<UIHideData>(UIManager.EventUiViewHide, data => { });
this.ListenEvent<UICompleteData>(UIManager.EventUiViewComplete, data => { });
```

| Const | Payload | Fires when |
|---|---|---|
| `EventUiViewShow` | `UIShowData { id, layer, param }` | A view's show animation completes. |
| `EventUiViewHide` | `UIHideData { id, layer }` | A view finishes its **normal** `Hide()` animation and is despawned. |
| `EventUiViewComplete` | `UICompleteData { id, layer, resultType, result }` | A `UIView<TResult>.Complete(result)` call. |

**`EventUiViewHide` does not fire on a forced despawn** (e.g. `PoolManager.DespawnAll(poolId)`
bypassing `UIManager`). `UIManager` still reconciles its internal tracking in that case (via
`UIView.OnDespawned`, which fires on every despawn path) so `IsViewActive`/`GetActiveView` stay
correct — but no `EventUiViewHide` broadcast happens, since no hide animation ran. If you need to
react to forced despawns specifically, don't rely on this event.

---

## `BlockUI` / `UnblockUI`

Reference-counted per-layer input-blocking overlay:

```csharp
UIManager.Instance.BlockUI(ViewLayer.Popup, "loading");
// ... async work ...
UIManager.Instance.UnblockUI(ViewLayer.Popup, "loading");
```

Reasons are matched by exact string in a `HashSet<string>` — a typo'd unblock reason leaves the
block stuck forever with no error. Define your own reason constants rather than inline literals:

```csharp
public static class BlockReasons
{
    public const string Loading = "Loading";
    public const string NetworkRetry = "NetworkRetry";
}
```

---

## `UIRefAttribute`

Pairs a string field holding a child `UIBase.Id` with the sibling field holding the view's id, and
gets a dropdown editor (sourced live from the target `ViewConfig`'s prefab) instead of a hand-typed
string:

```csharp
[SerializeField] private string _viewId; // e.g. via [ConfigRef] or UIIds
[UIRef(nameof(_viewId))]
[SerializeField] private string _confirmButtonId;
```

Optionally constrain to a specific `UIBase` subtype: `[UIRef(nameof(_viewId), typeof(MyButton))]`.

---

## Known limitations

- **Splash screen** (`_splashUI` Inspector field, `HideSplash()`) bypasses the view/pool system
  entirely — it's a plain `GameObject.SetActive`, not a `UIView`/`ViewConfig`.
- **No duplicate-id guard** on `ShowWindow`/`ShowPopup`/`ShowTop`/`ShowTutorial` — calling the same
  id twice spawns two stacking instances by design.
- `UIManager` requires `Canvas`, `CanvasScaler`, and `GraphicRaycaster` on its own GameObject
  (`[RequireComponent]`).
