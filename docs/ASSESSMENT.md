# Project inspection and roadmap — 1,000 Years

Inspected 12 November 2026, after the building-records work. Nothing was rewritten for this report.
"Verified" means seen working in a Windows development build (log, save file or screenshot). "Built" means it
compiles and is wired in, but has not been played through.

## How the project is put together

- **Engine:** Unity 6000.3.28f1 with URP, on Windows.
  - One scene. `CityBootstrap` creates every system at runtime.
  - Shared state is held in static classes (`GameState`, `Eras`, `Laws`, `Materials`, `Land`, `History` and others).
- **Code:** 53 scripts, about 11,800 lines, all in `Assets/Scripts`.
  - The largest files are `GameUI.cs` (1,146 lines, IMGUI), `ZoneSystem.cs` (973 lines) and `OwnCivic.cs` (867 lines).
- **How a building is made.** Every building is generated in code each time the town loads.
  1. `ZoneSystem.ShapeBuilding` calls `BuildingFactory.Create(zone, level, seed)` with the global `BuildingFactory.CurrentEra` set.
  2. Eras 0–2 (Norman, medieval, Tudor) all use one generator, `CreateMedieval`.
  3. Georgian and later use `CreateOwn`, `CreateShop` and `CreateOwnIndustrial`. Their look depends on the town district.
  4. Each building has 9 mesh parts. `Bake` merges their tints into shared materials so the SRP Batcher can batch them.
- **Lots:** square cells of 8 m held in `ZoneSystem.plots`.
  - Each lot (`Plot`) stores: zone, level 1–3, seed, style (era + 1), road network, access point and `BuildingRecord`.
- **Saves:** JSON (`SaveSystem`, format version 4). Each save is validated before loading and rolled back if it fails, and new fields are added at the end.

## 1. What is already working (verified)

| Area | Evidence |
|---|---|
| Terrain, river, photo-textured ground, realistic trees | screenshots |
| Roads, junctions, bridges from bank to bank, low crossings that close in floods | dev-build runs |
| Zoning, growth, demand, goods chain, imports and exports | dev-build runs |
| Power, water, sewage and rubbish carried along road networks | dev-build runs |
| Traffic, buses, purposeful trips, pedestrians | dev-build runs (about 40 fps) |
| Day and night, seasons, weather, floods | screenshots |
| Town Chronicle, festivals, photo mode, postcards | screenshots |
| 1,000 Years mode start: eras, calendar, unlocks, £sd prices, map squares | dev-build runs |
| **Building records**: year built, style, materials, purpose, condition, history | test today: 426 of 426 built lots have a record |
| **Architectural persistence**: an upgrade keeps the original style | test today: medieval houses stayed medieval after a jump to 1714 |
| **Renovate** (tool and inspector button): rebuilds a house in the current style and records it | test today: "1714: rebuilt in the georgian style (it had been medieval)" |
| **Records survive save and load** | test today: save → load → save again; all 426 records identical |
| Building inspector (click a building) | screenshot `Promo/screens/persist.png` |
| Era years as in history: 1066, 1200, 1485, 1714, 1837, 1901, 1990 | `Eras.cs` |

## 2. Partially implemented

| Area | What exists | What's missing |
|---|---|---|
| Building history | Records with history as text lines | No structured events. Dates are wrong after skipped years (see 5.1). History is lost on demolition. Public buildings and landmarks have no record. |
| Condition | A number from 0 to 100 that weathers each year | It drops to the minimum of 10 after a few centuries, nothing repairs it, and nothing depends on it (see 5.3) |
| Early building styles | One generator for Norman, medieval and Tudor (`OwnMedieval.cs`) | No real building families. Norman houses have chimneys (`OwnMedieval.cs:83`), which is wrong for 1066. No cruck, longhouse, open hall, Wealden or burgage forms. |
| Extensions | Upgrades are recorded and keep the original style | The building is regenerated larger. Nothing is added to the old one. |
| Dated history events | Plague, Black Death, taxes, cholera, railway, decimalisation | Mostly they only empty houses. The Black Death does not affect wages, labour or farms. The railway arrives on a fixed date. |
| Materials, needs, laws, charters, factions | Coded and shown in the UI | Not played through over a full game |
| Streets by era | Dirt, cobbles and tarmac; streets wear with use | Not verified in play |
| Present and future | The Modern era continues past 2026 | No buildings or events after today |

## 3. Needs improving

1. **The English buildings from 1714 onwards are not English.** `CreateOwn` makes continental buildings: mansard roofs, shutters, pastel plaster. Shop signs are in French, Italian and German.
   - English Georgian buildings had flat brick fronts, sash windows and parapets.
   - English Victorian buildings were brick terraces with bay windows and slate roofs.
2. **Lots and streets.** Lots are square 8 m cells, and every building stands alone facing the nearest road. English towns are built on long, narrow burgage plots, with continuous frontages and terraces that share walls. This shapes every era from 1200 to 1900 (see 5.6).
3. **Public buildings look the same in every era.** `CreateService` ignores the era, so a 1066 town gets the same town hall as 1990. Saves store only their type and position.
4. **The showcase town** (development tests) builds every house at once. All 426 houses are "built 1200", so the test town has no spread of ages.
5. **Large files.** `GameUI.cs` and `ZoneSystem.cs` should be split before more is added: an inspector and heritage UI file, and a separate building-records system.

## 4. Missing

- **Building families.** There is no list of building types with their dates, materials and references. Families should be chosen by name, not inferred from era and zone.
- **A site ledger.** No list of what stood on each plot over time. The time-lapse, archaeology ("on this site stood…"), heritage and "then and now" views all need it.
- **Heritage.** No listing, conservation areas or tourism. The Conservation law is the only protection.
- **Households, occupations, families across generations.**
- **Reformation and Dissolution decision; World Wars; NHS; 20th-century sub-periods.**
- **The time-lapse** from 1066 to today.
- **Automated tests.** Everything is checked by hand with scripted dev-build runs.

## 5. Technical problems that will affect future development

Problems 1 to 3 were found in today's save file.

1. **History records the wrong year.**
   - Problem: when years are skipped (an era reached early, or a development jump), the dated events still run, but `BuildingRecord.Note` stamps the current year, not the event's year.
   - Effect: the Black Death (1348) is written into houses as "1485", and the Great Plague (1665) as "1714". One house has two "1714 plague" lines.
   - Fix: pass the event year into `Note`.
2. **Type names drift from the building.** The type ("Cottage", "Hall house") is updated only on the normal upgrade path.
   - Effect: in the test save, 165 three-storey houses are still labelled "Cottage". Plague and flood damage, which lower the level, never update it.
   - Fix: work out the name from the family and level whenever it is needed, instead of storing it.
3. **Condition means nothing.** After a jump of a few centuries, 425 of 433 buildings sit at the minimum of 10, and nothing reads the value. Repairs and their cost need deciding before heritage can use condition.
4. **Two places hold a building's style.** `Plot.style` and `BuildingRecord.era` must agree, and every change has to update both. One should be the real value and the other worked out from it.
5. **A building's look isn't pinned.**
   - Problem: buildings are regenerated from (era, zone, level, seed) every time a town loads.
   - Effect: if a generator is improved, for example by removing Norman chimneys, every Norman house in every old save changes as well. That breaks "the town remembers".
   - Fix: store a family id and a design version in the record. Keep old designs available, or migrate them on purpose.
6. **Square, stand-alone lots** (see 3.2). Changing how lots are shaped later would affect zoning, roads, access, trips and saves. Decide this before building medieval burgage houses and Georgian terraces.
7. **Demolition wipes history.** `Burn` sets `record = null`, so the plot forgets what stood there.
8. **Global build state.** `BuildingFactory.CurrentEra` and `CurrentDistrict` are static values set just before `Create`. That works now, but it gets fragile once families, variants and versions need passing too. A building request object would be safer.
9. **Static state.** Every new static system must reset on a new game. Several have needed fixes for this already.
10. **Housekeeping.**
    - 55 files are uncommitted since the last commit.
    - `Assets/_Recovery` holds stray scenes.
    - There are line-ending (LF/CRLF) warnings, and the repo has no `.gitattributes`.
    - The asset packs (about 180 MB) are why the repo must stay private.
11. **Scale is fine for now.** Saves are about 330 bytes per building (143 KB for 433 lots), and the showcase town runs at about 30 fps. At 5,000+ buildings it will need LODs, or merging distant lots into one mesh.

## 6. Development roadmap

Each stage is small and ends with a test gate. The next stage starts only when that gate passes in a development build. Existing saves must keep loading at every stage.

### Stage A — Make the building-history foundation correct (no new art)

| Step | Change | Files |
|---|---|---|
| A1 | Events carry their own year: `Note(year, text)`; skipped-year events stamp the event year | `BuildingRecord.cs`, `History.cs`, `ZoneSystem.cs` (plague, cholera, flood) |
| A2 | Structured history: `List<BuildingEvent> { year, kind, detail }` (built, extended, renovated, converted, damaged, emptied, repaired, demolished); keep the text list for older saves and build it from the events | `BuildingRecord.cs`, `SaveSystem.cs` (version 5 + migration) |
| A3 | One real style value: `record.era`; `Plot.style` worked out from it (still saved for older versions) | `ZoneSystem.cs`, `SaveSystem.cs` |
| A4 | Type name worked out from family and level, never stored stale | `BuildingRecord.cs`, `GameUI.cs` inspector |
| A5 | **Site ledger**: each plot keeps a short list of past buildings (family, built, demolished, why); demolition writes to it instead of erasing | new `SiteLedger.cs`, `ZoneSystem.Burn`, `SaveSystem.cs` |
| A6 | Records for public buildings and landmarks: year built, rotation, style era; restored on load | `ServiceSystem.cs`, `SaveSystem.ServiceSave` |
| A7 | Condition that matters: yearly upkeep keeps condition up; neglect (unpaid upkeep, floods, plague) lowers it; a decision on what low condition does (shown worn; abandoned below 20) | `ZoneSystem.Weather`, `Money.cs`, `BuildingFactory.Bake` (wear tint) |
| A8 | Showcase and dev towns build over a spread of years, so ages vary | `CityBootstrap.cs` / showcase builder |
| A9 | **Repeatable record test**: a script that runs save → load → save and checks records (counts, years within era bounds, no event dated after "now", type matches level) | new `Tools/check_records.py`; dev hook in `SaveSystem.cs` |

**Gate:**
- The record test passes on a medieval town jumped to 1837.
- A save from before Stage A still loads.
- The inspector shows correct dates.

### Stage B — Building family registry (same look, new foundation)

| Step | Change | Files |
|---|---|---|
| B1 | `BuildingFamily` data: id (`norman.cruck_cottage`), name, era range, zone, levels, materials, a link to its research document, generator, design version | new `BuildingFamilies.cs` |
| B2 | Wrap today's generators as "legacy" families so nothing looks different | `OwnMedieval.cs`, `OwnBuildings.cs`, `OwnIndustry.cs`, `BuildingFactory.Create` |
| B3 | The record stores `family` + `variant` + `designVersion`; a building is regenerated from its record, not from the current era | `BuildingRecord.cs`, `ZoneSystem.ShapeBuilding` |
| B4 | A building request object instead of the static `CurrentEra` / `CurrentDistrict` | `BuildingFactory.cs` |
| B5 | Old saves get a legacy family from their style | `SaveSystem.cs` |

**Gate:**
- Screenshots of the same save before and after Stage B are identical.
- The record test passes.
- Old saves load.

### Stage C — Decide the plot shape (prototype only)

- Prototype narrow, deep **burgage plots** (one street frontage, 1–2 cells wide and 3–5 deep) as a zoning option.
- Test buildings that share a wall along a frontage.
- Check how this affects access points, trips, utilities and saves.
- **Decision gate:** you choose before any medieval town-house or Georgian terrace family is built.
- Files: `ZoneSystem.cs`, `Access.cs`, `RoadTool.cs`, `SaveSystem.cs`.

### Stage D — Norman building families, one at a time

Each family follows the same steps:

1. A **research brief** in `docs/research/families/` with:
   - real surviving or excavated English examples, with references (Historic England list entries, excavation reports, open-air museums);
   - dates, plan, dimensions, materials and construction;
   - fact separated from gameplay adaptation.
2. **A short design description and a reference sheet for you to approve.**
3. The generator, with its own family id.
4. A dev-build screenshot next to the references.
5. The record test.

Proposed order and the examples to research first:

| Family | Research leads (to confirm) |
|---|---|
| Peasant house, post-hole or cruck-built, open hearth, **no chimney** | Excavated houses at Wharram Percy (North Yorkshire), West Stow and Cowdery's Down; reconstructions at the Weald & Downland Living Museum |
| Longhouse (people and animals under one roof, cross-passage) | Excavated longhouses at Wharram Percy and Hound Tor (Dartmoor) |
| Manor hall (timber, then stone first-floor hall) | Boothby Pagnell manor house (Lincolnshire), Hemingford Grey (Cambridgeshire) |
| Norman parish church (nave + chancel, round arches, later a square tower) | Kilpeck (Herefordshire), Barfreston (Kent), Heath Chapel (Shropshire) |
| Barn and granary | Excavated granaries on raised posts; later timber barns. Leads to confirm. |

### Stage E — Medieval families, same process

Hall house, Wealden and half-Wealden, jettied town house on a burgage plot, market hall, guildhall, inn, stone bridge.
- Leads: Alfriston Clergy House, Bayleaf (Weald & Downland Museum), the Lavenham and Thaxted guildhalls, Tewkesbury's Abbey Cottages.
- Uses the plot shape chosen in Stage C.

### Stage F — Events that change buildings and the economy

- The Black Death changes wages, labour and farm output, and houses stand empty for years.
- The Dissolution decision.
- Fire rebuilding rules (thatch banned, brick fronts).

All of these work through building records. Files: `History.cs`, `ZoneSystem.cs`, `Laws.cs`, `Materials.cs`.

### Stage G and after (in this order)

1. English Tudor, Georgian and Victorian families, replacing the continental set: one family at a time, with research briefs.
2. Public buildings and landmarks by era.
3. Heritage: listing, conservation areas, tourism. This uses records and condition.
4. Time-lapse: replays the site ledger from 1066 at a fixed camera.
5. Households and occupations.
6. 20th century, Modern and after 2026.

## 7. Recommendation

Start with **Stage A**. It touches no art, fixes three real bugs found today, and gives every later feature reliable dates, a site history, a one-place style value and a repeatable test. Stage B pins each building's design, so that improving the Norman houses in Stage D won't silently change existing towns.
