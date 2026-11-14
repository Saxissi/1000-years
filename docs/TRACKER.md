# Requirements tracker — every item from both briefs

Sources:
- `docs/MASTER_PROMPT.md` (**M**): the master development prompt, sections 1–19.
- `docs/STAGE2_VISUAL_BRIEF.md` (**V**): Development Stage 2, parts 1–15.

Status:
- **done**: verified in a development build.
- **built**: compiles and is wired in, but not yet played through.
- **partial**: some of it exists.
- **todo**: not started.

The stage letters (S-A, S-B and so on) are the work order. Each stage ends with a test gate before the next one starts.

## Work order

| Stage | Content | Status |
|---|---|---|
| S-A | Building-history foundation: event years, structured history, one style value, site ledger, public-building records, condition, record test (`Tools/check_records.py`) | **done**: gate passed, including the site ledger (8 demolished buildings recorded and saved) |
| S-G1 | V Stage A audit, Georgian research and catalogue (`docs/research/04_GEORGIAN.md`) | **done** |
| S-G2 | V Stage B: Georgian building family (4 house tiers, shops, coaching inn, period shop names, terrace rows) | **done** (in game: terraces, sashes, parapets, shops with bow windows; CC0 photo materials). Open: Georgian public buildings; the refront visual is not yet checked close up |
| S-G3 | V Stage C: continuity: refronting (an old core behind a new front), minor and major renovation, extension, restoration, conversion, abandonment, demolition; ownership, previous uses, significance | **done**: all eight actions tested in game; checker passes |
| S-G4 | V Stage D: street and environment detail by era (railings, lamps, cobbles, gardens, hedgerows, field edges) | **done**: street lamps by age (none before 1714, Georgian oil, Victorian gas, post-war concrete, modern steel); hedgerows on country roads from 1485 with gate gaps and hedgerow trees (`Roadside.cs`); cottage crofts and wattle-fenced yards before 1714; no modern street furniture before 1901; bridges and cobbles by era (`docs/research/12_STREETS_RIVER.md`) |
| S-G5 | V Stage E: inspector redesign and main UI polish (clipping, scaling, tooltips, notifications) | **done**: inspector redesigned (timeline, households, significance, 6 actions with tooltips); hover labels sized to their text and kept on screen and off the tool bar; key hints shortened to the room beside the tool bar; diary title no longer clipped; the place tag sized to its text; Town and History panels with tooltips. Category icons on the tool bar (`UiIcons.cs`) |
| S-B | Building-family registry with pinned design versions (needed before families change in old saves) | todo, done alongside S-G2 |
| S-C | Burgage-plot prototype (narrow, deep lots; shared walls) | **done**: aligned plots fill the frontage (houses share walls); before 1714, where open land lies behind a street, the yard runs 18 m back, split lengthwise into two narrow strips with their own crofts; elsewhere a short fenced yard. The lots themselves stay on the 8 m grid |
| S-D | Norman families (research brief for each): peasant house without a chimney, longhouse, manor, Norman church, barn, granary, watermill, livestock pens, motte-and-bailey | **partial**: cottage, longhouse, stall and workshop done (`OwnEarly.cs`, `docs/research/03_EARLY_FAMILIES.md`). Norman church, manor house and open-field farmland done. Barn, granary on staddle stones and hurdle pens on open fields, and the earth-and-timber motte and bailey done (`OwnNorman.cs`) |
| S-E | Medieval families: hall house, Wealden, jettied burgage house, workshop trades, inn, market hall, guildhall, stone bridge | **partial**: cruck cottage, Wealden, jettied gable-on town house, stall-board shop, alehouse with ale-stake, inn, workshop, stone arch bridge done. Market hall and guildhall done (`OwnCivicEarly.cs`) |
| S-F | Tudor families, then Victorian, 20th century, Modern (V Stage F) | **partial**: Tudor done (close studding, front gables, oriels, brick stacks, brick crow-stepped houses). Victorian, 20th century (Edwardian, interwar, post-war by year) and Modern done; public services by era to 1900 (`OwnServicesEra.cs`) |
| S-H | Era gameplay: manor system, market charter and guilds, Black Death recovery, Dissolution decision, Georgian property and tax decisions, Victorian industry, cholera and railway investment, municipal 20th century, heritage versus development | **done**: `Decisions.cs` (10 turning points), manor house, landlords and tenants (households), coal and steam (coal burned by fired works and power stations, brought by wharf and railway) |
| S-I | Households and families across generations; occupants on building records | **done**: `Households.cs` (heads, trades, ranks, sizes, tenure, landlords, generations, inheritance, rise and fall), inspector "Who lived here", Town panel Families tab, era-appropriate town diary (`docs/research/11_HOUSEHOLDS.md`); tested on a 1994 save from before households |
| S-J | Heritage: listing, conservation areas, museums, tourism | **done**: listing from 1947 by grade, protection, tourism income, Conservation law; Town panel Heritage tab (grades, visitor income, listed and oldest buildings, click to visit). Museum (Victorian on, one per town, `OwnMuseum.cs`): classical with portico and top-lit lantern; post-war plain gallery; modern glass extension; visitor income |
| S-K | Time-lapse and photo tools: any-date view, before/after, era comparison, video, cinematic paths, filters | **done** for the time-lapse: History view of any year from 1066 (buildings rebuilt from their records and the site ledger, lost buildings back, roads in the surface of the age, lamps and hedges of the year), Play, Then/now comparison, Record writes a film (Motion-JPEG .avi, 12 frames a second, a frame every 4 years; tested: 225 frames, 1280x720, plays in ffprobe). Roads carry the year they were laid (or the year of the oldest building along them, for older saves), so later streets, their lamps and hedges vanish in earlier years; crossings and signals only from 1934. Photo mode (`PhotoTools.cs`): filters (old photograph, black and white, faded print, watercolour, vivid, and "of its age"), camera paths from keyframes (K, L) and a grand tour of the landmarks (T); postcards dated by year |
| S-L | After 2026: future technologies around the historic town | **done**: `Future.cs`, six technologies 2030–2050 with effects, Chronicle entries and the goal card; engineered-timber buildings from 2050 |

## Master prompt (M)

| § | Requirement | Status / where |
|---|---|---|
| 1 | Inspect, extend rather than replace, saves stay compatible, staged, honest | followed; `ASSESSMENT.md` |
| 2 | Research is mandatory (15 topics) | partial: `docs/research/01–02`; Georgian next |
| 3 | Visual identity: 9-step process per building | process adopted (S-D onward and S-G2) |
| 4.1 | Norman: buildings (10 types); manor system; Conquest decisions; motte-and-bailey moment | partial: castle exists; manor and decisions todo (S-D, S-H) |
| 4.2 | Medieval: buildings (11); market charters and guilds; Black Death changing the simulation; market fair | partial: charters and plague exist; wages, labour, farms and fair todo |
| 4.3 | Tudor: buildings (9); religion and land; Dissolution decision; monastery moment | todo (S-F, S-H) |
| 4.4 | Georgian: buildings (9); landlords, tenants, property values, window and brick tax, enclosure; Georgian-square moment | partial: taxes exist; buildings S-G2; property S-H |
| 4.5 | Victorian: buildings and industries (12); coal, steam, rail; cholera; railway by investment; first-train moment | partial: cholera and station exist; railway on a fixed date (to change) |
| 4.6 | 20th century: Edwardian, interwar, post-war; municipal services; WWI, WWII, rationing, NHS; post-war rebuilding | todo |
| 4.7 | Modern: buildings (11); heritage vs development decisions; thousand-year camera moment | partial |
| 5 | Sub-periods; technology and availability database; no all-at-once unlocks | todo |
| 6 | Materials (11) by geography, production, transport, wealth; clear chains (coal mine to steam) | **built**: 13 materials and yards; coal brought by wharf and railway, burned by works and power stations |
| 7 | Households, families, occupations, generations, inheritance; aggregated simulation | **done** (S-I) |
| 8 | Street character by era; old roads stay | partial: surfaces; layout tools todo (S-G4, S-C) |
| 9 | River: water, mills, fishing, trade; floods, pollution, bridge damage; weirs, embankments, barriers | **done**: floods, bridges, mill with weir, quay, wharf and docks (river trade), embankment and flood walls, river pollution (`RiverHealth.cs`, `OwnRiver.cs`) |
| 10 | £sd, then decimal from 15 Feb 1971; period taxes, wages and prices | built |
| 11 | Chronicle tied to the simulation; buildings, population and economic impact; photos | partial: entries exist; links to buildings todo |
| 12 | Heritage: listed buildings, monuments, conservation, museums, tourism | **done** (S-J) |
| 13 | After 2026, to 2126 and beyond, around the historic town | **done** (S-L) |
| 14 | Photo mode: free camera, paths, filters, any-date time-lapse, comparisons, postcards, video | **done**: time-lapse, comparisons, frame-sequence video, postcards, filters, camera paths and tours (S-K) |
| 15 | Gameplay questions answered for every system | applied per feature |
| 16 | Phase order 1–7 | followed via the work order above |
| 17 | Technical quality: performance, clean code | ongoing: LODs on all generated houses (near and far meshes), meshes freed on rebuild, showcase shaped once (34–38 fps in every era) |
| 18 | Testing: compile, test, interactions, save/load, performance, visual, docs | the record test plus dev-build runs at every gate |
| 19 | First task: assessment, research, roadmap | done (`ASSESSMENT.md`) |

## Stage 2 visual brief (V)

| Part | Requirement | Stage |
|---|---|---|
| 1 | English, layered town; eras recognisable; old buildings stay | all |
| 2 | Architecture by era with a reference library (footprint, height, roof, walls, windows, doors, chimneys, foundations, details, variations, wealth) | `docs/research/` per era; Georgian first |
| 3 | Controlled variation; wealth tiers; modular parts | S-G2 onward |
| 4 | History panel: original vs current style, reconstructions, uses, ownership, significance; 8 actions | S-G3 |
| 5 | Streets by era | S-G4, S-C |
| 6 | Street details by era (never modern street furniture in medieval streets) | S-G4 |
| 7 | Landscape: grass, fields, hedgerows, woodland, footpaths, seasons | S-G4 |
| 8 | River and bridges by era; riverside buildings; water look | S-G4 and S-F |
| 9 | Inspector redesign | S-G5 |
| 10 | Main UI polish, all resolutions | S-G5 |
| 11 | Camera, light, shadows, colour balance | S-G5 |
| 12 | Visual QA (10 checks) per building, in game | every family; tool: `showroom.txt` lays out every family by era at the game camera |
| 13 | Order A–F | as in the work order |
| 14 | Technical restrictions (saves, no duplicate systems, LODs, instancing) | all |
| 15 | First task: audit and Georgian catalogue | S-G1 |
