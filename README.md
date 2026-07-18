# com.sipvlib.ui

Part of [SiPVLib](https://github.com/phajmvawnsix/SiPVLib). Screen/Window/Popup/Top/Tutorial UI view management behind a single `UIManager` facade, with views pooled via `SiPV.Pool`, tuned via `SiPV.Config` (`ViewConfig`), and lifecycle (Show/Hide/Complete) broadcasts over `SiPV.Event`.

## Install

Add to your project's `Packages/manifest.json`:

```json
"com.sipvlib.ui": "https://github.com/phajmvawnsix/com.sipvlib.ui.git",
"com.sipvlib.config": "https://github.com/phajmvawnsix/com.sipvlib.config.git",
"com.sipvlib.debugging": "https://github.com/phajmvawnsix/com.sipvlib.debugging.git",
"com.sipvlib.event": "https://github.com/phajmvawnsix/com.sipvlib.event.git",
"com.sipvlib.pool": "https://github.com/phajmvawnsix/com.sipvlib.pool.git",
"com.sipvlib.utilities": "https://github.com/phajmvawnsix/com.sipvlib.utilities.git",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask"
```

UPM does not automatically resolve nested git dependencies — you must add the `com.sipvlib.*` and UniTask entries above yourself alongside this package.

## Optional: Odin Inspector

This package integrates with [Odin Inspector](https://odininspector.com) (Sirenix) if you have it installed, but does NOT require it and does NOT bundle it — Odin is a paid Unity Asset Store asset and cannot be redistributed here.

- **Without Odin installed**: `UIManager`'s `_activeScreen`/`_activeWindows`/`_activePopups`/`_activeTopPopups`/`_activeTutorialPopups` fields render as plain, editable Unity Inspector fields instead of Odin's read-only (`[ReadOnly]`) display. `UIRefAttributeDrawer` (the custom dropdown editor for `[UIRef]` fields, sourced live from the target `ViewConfig`'s prefab) is unavailable — `[UIRef]` fields fall back to a plain string field with no dropdown/validation. Runtime UI behavior (Show/Hide/Complete, pooling, blocking) is unaffected either way.
- **With Odin installed** (purchase + import from the Asset Store, which auto-defines the `ODIN_INSPECTOR` scripting define symbol): `UIManager`'s active-view fields render read-only, and `[UIRef]` fields get the full `UIRefAttributeDrawer` dropdown editor.

No manual setup is needed beyond installing Odin itself — detection is automatic via the `ODIN_INSPECTOR` define.

## Documentation
- [Architecture](ARCHITECTURE.md)
- [Usage guide](USAGE.md) — original module documentation carried over from the SiPVLib monolith
