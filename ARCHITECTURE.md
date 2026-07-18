# UI Module — Architecture

## Folder map

```
UI/                            [SiPV.UI.asmdef — runtime + editor, single assembly]
├── UIManager.cs                 runtime facade (MonoSingleton), 5 ViewLayer roots, pooled spawn/despawn
├── UIRefAttribute.cs            [UIRef] marker attribute (runtime-safe, no editor deps)
├── BaseTypes/
│   └── ViewLayer.cs             enum: Screen | Window | Popup | Top | Tutorial (bottom-to-top)
├── Component/
│   ├── UIBase.cs                abstract base: PooledObject + Id/UIParam/Layer, Init(uiId, param)
│   ├── UIView.cs                abstract UIView : UIBase (Show/Hide/OnHideRequested/OnDespawned)
│   │                             + abstract UIView<TResult> : UIView (Completed event, Complete(result))
│   └── UIParam.cs               empty [Serializable] marker base for per-view show-parameters
├── Config/
│   └── ViewConfig.cs            ViewConfig : PoolConfig (SiPV.Pool.Config) — view pooling tunables;
│                                 editor-only [MenuItem] to generate one asset per selected prefab
├── Editor/                      #if UNITY_EDITOR — same asmdef as runtime, not a separate assembly
│   ├── UIRefAttributeDrawer.cs  Odin drawer for [UIRef]: dropdown of child UIBase.Ids in the target prefab
│   ├── UIIdsGenerator.cs        scans t:ViewConfig, writes Generated/UIIds.g.cs
│   └── UIIdsAssetPostprocessor.cs  debounced auto-regen on ViewConfig asset changes
├── Generated/
│   └── UIIds.g.cs               auto-generated const string per ViewConfig.Id — checked into source control
└── SiPV.UI.asmdef
```

Unlike `Config`, this module does **not** split runtime/editor into two assemblies — `Editor/`
files live in the same `SiPV.UI` asmdef, gated by `#if UNITY_EDITOR`, matching the pre-existing
`UIRefAttributeDrawer.cs` convention.

## Class hierarchy

```
PooledObject (SiPV.Pool)
└── UIBase
    └── UIView                  (Show/Hide, OnHideRequested, OnDespawned)
        └── UIView<TResult>     (Completed event, Complete(result))

PoolConfig (SiPV.Pool.Config)
└── ViewConfig

MonoSingleton<T> (SiPV.Utilities)
└── UIManager
```

## Pooling + config integration chain

`UIManager` runtime code never calls `ConfigManager` directly — no `SiPVLib.Config` runtime API is
used in `UIManager.cs`. The chain instead goes through Pool:

```
UIManager.SpawnView<T>(uiId, ...)
        │
        ▼
PoolManager.Spawn<T>(uiId, spawnParams)      (SiPV.Pool)
        │  pool miss →
        ▼
ConfigManager.Get<PoolConfig>(uiId)          (SiPV.Config, called from inside SiPV.Pool)
        │  resolves the ViewConfig asset (Id = uiId) →
        ▼
Object.Instantiate(viewConfig.Prefab) / reuse from pool queue
```

`SiPV.UI.asmdef` **does** reference `SiPV.Config` (confirmed: `SiPV.Config`'s own GUID,
`bd2e0c9a577a4101a17fea2ce7ea124f`, is in `SiPV.UI`'s reference list) — needed for two compile-time
reasons unrelated to `UIManager` itself: `ViewConfig : PoolConfig` inherits from a type whose base
(`GameConfig`) lives in `SiPV.Config`, and `Editor/UIRefAttributeDrawer.cs` calls
`SiPVLib.Config.ConfigRootRefsEditor.GetConfig<ViewConfig>()` directly (editor-only).

## Show/Hide/Complete flow

```
ShowX(uiId, param)
        │
        ▼
SpawnView<T>()
        │  PoolManager.Spawn<T>(uiId, spawnParams)
        │  view.Init(uiId, param); view.Layer = layer
        │  track in _spawnedViewLayers + per-layer active list (or _activeScreen)
        │  subscribe view.OnHideRequested and view.OnDespawned
        ▼
await view.Show()  →  PlayShowAnimation()
        ▼
EventManager.Invoke(EventUiViewShow, UIShowData)


HideX(view)
        │
        ▼
view.Hide()  →  PlayHideAnimation()  →  clears + invokes OnHideRequested
        ▼
UIManager.OnViewHideRequested(view)
        │  RemoveFromTracking(view, layer)
        │  PoolManager.Despawn(view)   ← this itself triggers OnDespawn() → OnDespawned,
        │                                 but OnViewForceDespawned no-ops: already untracked
        ▼
EventManager.Invoke(EventUiViewHide, UIHideData)


PoolManager.DespawnAll(poolId)  (forced despawn, bypasses Hide())
        │
        ▼
Pool.DespawnAllActive()  →  view.OnDespawn()  →  invokes OnDespawned
        ▼
UIManager.OnViewForceDespawned(view)
        │  RemoveFromTracking(view, layer)   — tracking cleaned up
        ▼
(no EventUiViewHide — no hide animation ran; see README.md)
```

`RemoveFromTracking` (removes from `_spawnedViewLayers`, the per-layer active list, and
`_activeScreen`) is shared between `OnViewHideRequested` and `OnViewForceDespawned` — both guard on
`_spawnedViewLayers.TryGetValue` first, so whichever handler runs first does the removal and the
other no-ops, regardless of dispatch order.

## `UIIds` codegen flow (editor)

Mirrors Config's `ConfigAssetPostprocessor` → `ConfigRootEditorSync` auto-update pattern:

```
ViewConfig asset added / removed / moved
        │
        ▼
UIIdsAssetPostprocessor.OnPostprocessAllAssets()   debounced via EditorApplication.delayCall
        ▼
UIIdsGenerator.Generate()
        │  AssetDatabase.FindAssets("t:ViewConfig") project-wide
        │  sanitize each Id → PascalCase const name (strip "View." prefix)
        │  duplicate name → CustomLog.LogError, both entries excluded
        │  sort alphabetically, write Generated/UIIds.g.cs
        ▼
AssetDatabase.Refresh()

SiPV/UI/Regenerate UIIds (manual menu item) → same UIIdsGenerator.Generate() entry point
```

## Module dependencies

- **`SiPV.Pool`** — `PoolManager.Spawn<T>`/`Despawn`/`DespawnAll` (all view instantiation/pooling);
  `PooledObject`/`IPoolable` (`UIBase` base, `OnSpawn`/`OnDespawn` hooks).
- **`SiPV.Config`** — `ViewConfig : PoolConfig` (compile-time base type); `ConfigRootRefsEditor`
  (editor-only, `UIRefAttributeDrawer`). No runtime `ConfigManager` calls from `UIManager` itself.
- **`SiPV.Event`** — `EventManager.Invoke<T>` for `EventUiViewShow`/`EventUiViewHide`/
  `EventUiViewComplete`.
- **`SiPV.Debugging`** — `CustomLog` for all logging (spawn failures, `UIIdsGenerator` errors/summary).
- **`SiPV.Utilities`** — `MonoSingleton<T>` (base of `UIManager`); `SiPV.Utilities.Extensions` —
  `GameObjectExtensionUtils.GetOrAddComponent<T>()` (replaces a prior `Unity.VisualScripting.Core`
  dependency used for the same helper).
- **Third-party**: Odin Inspector (`[ReadOnly]` inspector fields on `UIManager`,
  `OdinAttributeDrawer<,>` for `UIRefAttributeDrawer`), UniTask (all async).
