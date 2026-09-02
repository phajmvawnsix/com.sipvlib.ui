# Changelog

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

