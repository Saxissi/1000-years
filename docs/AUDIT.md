# Audit report

Project: City Builder, Unity 6000.3.28f1, URP 17.3, Windows desktop. Audit done by reading the whole project, then
fixing what is listed under each stage. "Verified" means checked in a real Windows build (development or release).

## Startup and architecture

- One scene (`SampleScene`); `CityBootstrap` builds everything at runtime: terrain, water, highway, then the systems
  as components on one "City" object (trees, roads, zones, UI, services, traffic, junctions, save, citizens, events,
  weather, ambience, music, day/night, miniature look, seasons, floods, challenge, photo mode, story teller,
  chronicle, utilities). Shared state lives in the static `GameState`.
- Kept as it is: the runtime-generated city, the static state, and one MonoBehaviour per system.
- Risk noted, not changed: systems find each other through static `Instance` fields and rely on `Start` order; the
  demo and load paths wait a few frames for that. It works, but it is fragile if systems are added in a different order.

## Findings and what was done

| Area | Finding | Status |
|---|---|---|
| Test shortcuts | 20 test files (`demo.flag`, `hour.txt`, `cam.txt` ...) were read beside the exe in every build | **Fixed**: `DevSettings` only reads them in the Editor and Development Builds. Verified: a release build with the files present opened the normal menu |
| Logs | Traffic logged every 10 s, "Demo placed" logs | **Fixed**: removed; missing-asset warnings kept |
| Saves | version unused, no validation, half-restored city on failure, no safe write | **Fixed**: checks before applying, rollback on failure, temp-file writes; old saves still load. Verified with a newer-version save, a garbage file, a bad zone type and a real old save |
| Asset catalog | build gave no warning when named models were missing | **Fixed**: `Builds/catalog_report.txt` each build (510 models, all named props and cars present) |
| Build | an always-included `GUI/Text Shader` entry broke player builds | **Fixed**: removed |
| Constructor rule | `Debug.isDebugBuild` read from a field initializer threw in DayNight | **Fixed**: cached before scene load |
| Performance | painting zones scanned all 26,000 trees per cell; trees were copied into a buffer every frame; the showcase town froze the game for 40+ s | **Fixed**: spatial buckets for trees, cached draw arrays, demo built over many frames |
| Performance | hover tooltip raycast ran on every GUI event | **Fixed**: once per frame |
| Performance | buildings coloured with MaterialPropertyBlocks, which the SRP Batcher can't batch: the full showcase town ran at ~18 fps, CPU-bound (hiding all trees or post effects barely changed it) | **Fixed**: colours baked into shared tinted materials, shadow cascades 4 → 2. Measured in the development build at 1280×720 with 7,400 residents: **18 → 30 fps** |
| Performance (open) | `GameState.DistToRoad` / `NearestRoadPoint` scan every road sample; called per lot per day and in placement | Not changed; fine at current sizes, first candidate if large towns slow down |
| Traffic | roads ending against the side of another road made cars U-turn | **Fixed**: cars turn onto the road they meet |
| Licences | Asset Store packs (Pandazole, Awbmecreations, LowPolyCityFree, ithappy) must not be redistributed | Repository made private; README explains |

## Feature additions in this round

- Town Chronicle (verified: flood entry recorded, old saves add no fake entries).
- Realistic map: Unity Terrain with four photo-scanned layers, photo-leaf trees and bushes, photo asphalt and paving,
  darker river water (verified in screenshots, day / golden hour / night / rain).
- Lighting: neutral grading, brighter moonlight, dusk blend, golden hour; tilt-shift off by default.
- Utilities through roads: power, water, sewage and rubbish per road network with plant capacity; wind, solar,
  waterworks, sewage works, recycling centre; green/red road overlay; five-value top bar (verified in screenshots).
- UI: tool panel with cost, effect and the reason a service can't be placed; locked tools greyed with their
  requirement; milestone banner; wider menus so labels fit.

## Not verified

- Postcard attachment to chronicle entries, the fire chronicle entry, the milestone banner on screen.
- Layout at exactly 1600×900 (checked at 1280×720 and 1920×1200).
- A full play session from an empty map to a city with the new utilities rules (only the showcase town was checked).
- Frame rate in the release build (only the development build was measured; release builds are normally faster).
