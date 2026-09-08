# Changelog

## [1.1.0] - 2026-09-08

Odin Inspector is no longer required. UIRefAttributeDrawer is rewritten as a plain PropertyDrawer; UIRefAttribute now derives from UnityEngine.PropertyAttribute (required for CustomPropertyDrawer resolution). UIManager's read-only debug fields now use Alchemy (com.annulusgames.alchemy) instead of Sirenix.OdinInspector.

## [1.0.5] - 2026-09-03

Pin com.sipvlib.config/debugging/event/pool/utilities and com.cysharp.unitask to semver versions instead of git URLs, so this package installs cleanly via the OpenUPM registry.

## [1.0.4] - 2026-09-03

Lower minimum Unity Editor version to 2022.3 LTS (was 6000.3) and add a `repository`
field to `package.json`, both required for OpenUPM registry submission.

## [1.0.3] - 2026-09-02

`UIRefAttributeDrawer` allocated two `GUIStyle`s and a `ToArray()` of the cached id list on every
repaint. The styles are now static and lazily built, and the popup's display array is cached
alongside the id list it comes from.

## [1.0.2] - 2026-09-01

`ViewConfig`'s editor asset-creation tool now sets its asset via `AssetConfig.CreateWithAsset`
instead of a direct field assignment, matching the config module's no-public-setter convention.

## [1.0.1] - 2026-08-02

Fix UI Module bugs:

&#x09;+ Graphic Raycaster

&#x09;+ Canvas spawn size



## [1.0.0] - 2026-07-18

Initial extraction from SiPVLib monolith.

