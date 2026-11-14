# Development progress and roadmap — 1,000 Years

Status words: **done** (verified in a build), **built** (compiles and wired in, not yet played through),
**planned**. Updated 13 November 2026. Full requirement list: `docs/TRACKER.md`.

## Staged roadmap (follows the master prompt's phases)

| Phase | Task | Status |
|---|---|---|
| 1 Architecture | Project assessment (`docs/ASSESSMENT.md`) | done |
| 1 | Era research: Norman, medieval (`docs/research/`) | done (first pass; gaps listed) |
| 1 | Building records + true persistence + era-date fix (Tudor 1485, Georgian 1714, Victorian 1837, 20th c. 1901) | done (medieval houses stay medieval after a jump to 1714; renovation rebuilds one in the new style and records it) |
| 1 | Debug tools: building inspector, Renovate tool, `era.txt` / `eraup.txt` / `inspect.txt` dev hooks | done |
| 1 | Skipped decades report their events together ("While the years passed: …") instead of one pop-up each | built |
| 1 | Stage A: record foundation (event years, structured history, one style value, site ledger, public-building records, condition and repair, record test `Tools/check_records.py`) | done (gate: checker passes on a town jumped 1200 to 1838, after a reload, and on a version-4 save) |
| 2 | Georgian family (`OwnGeorgian.cs`, research `docs/research/04_GEORGIAN.md`): cottage, town house, merchant's house, prestige house, shop, coaching inn, warehouse, refronted house; period business names; terraces on straight streets; CC0 photo materials (`docs/CREDITS.md`) | done (screenshots `Promo/screens/geo2.png`, `geo3.png`; 26–37 fps in the showcase) |
| 2 | Continuity: Repair, Refront, Rebuild, Restore, Convert, Demolish; owners; significance; inspector redesign | built; refront, owners and site ledger tested (checker passes); Restore and Convert not yet clicked in game |
| 2 | Norman, medieval and Tudor families (`OwnEarly.cs`, research `docs/research/03_EARLY_FAMILIES.md`) | done for houses, shops, inns and workshops (screenshots `early0/1/2.png`, `showroom*.png`) |
| 2 | Bridges by era (timber, medieval stone, Georgian ashlar, Victorian girder); deck surfaces by era | done (`bridges_eras.png`) |
| 2 | Performance: LODs, mesh freeing, faster showcase build | done (34–38 fps in every era) |
| 2 | Public buildings by era (`OwnCivicEarly.cs`, research `docs/research/05_CIVIC.md`): Norman, medieval, Tudor and Georgian churches; medieval, Tudor and Georgian market halls; Tudor guildhall; Georgian town hall. Church available from 1066 | done (`Promo/screens/civic.png`) |
| 2 | Restore and Convert tested in game (refront, restore, convert on one building; checker passes) | done |
| 2 | Victorian family (`OwnVictorian.cs`, research `docs/research/06_VICTORIAN.md`): byelaw workers' terraces (two houses to a lot, rear offshots, yards and privies), bay-fronted terraces, Gothic and Italianate villas, plate-glass shops, tiled pubs, mills with engine-house chimneys, north-light works | done (`Promo/screens/vicshow.png`, `victown.png`) |
| 2 | Public services by era (`OwnServicesEra.cs`, research `docs/research/07_SERVICES.md`): Tudor grammar school and lock-up; Georgian charity school, engine house, waterworks, subscription library, pump house; Victorian board schools, police and fire stations, water tower, free library, generating and pumping stations, cottage hospital | done (`Promo/screens/services4.png`, `services23.png`) |
| 2 | Manor house landmark (Norman to Georgian) and farmland by era: ridge-and-furrow strips, Tudor sheep pasture, Georgian hedged fields in a four-course rotation (`OwnManorFarm.cs`, `docs/research/08_MANOR_FARMS.md`) | done (`manors.png`, `farms1.png`, `farms3.png`) |
| 2 | 20th-century and Modern families by year: Edwardian, interwar semis, Art Deco, council cottages, prefabs, council semis, clad terraces, deck-access flats, tower blocks, new-builds, apartments with solar panels (`OwnModern.cs`, `docs/research/09_TWENTIETH_MODERN.md`) | done (`show20.png`, `gateG.png`) |
| 2 | Performance: one material per mesh part (removed redundant draws): Georgian showcase 37 to 73–101 fps | done |
| 3 | Turning points (`Decisions.cs`, `docs/research/10_DECISIONS.md`): Norman settlement, Black Death aftermath and choice (Statute of Labourers, Peasants' Revolt), Dissolution, enclosure, railway by investment (first-train moment), WWI, WWII (air raids on railway towns), NHS, supermarket vs high street, bypass | done (decision screen, railway, war and air raid tested; saves; checker passes) |
| 3 | Heritage: statutory listing from 1947 (Grade II / II* / I by significance, rarity judged against what survives in the town), listed buildings protected from rebuilding, refronting and demolition, tourism income (more in a conservation area), inspector and Chronicle | done (tested: mixed town 301 II, 49 II*, 67 unlisted) |
| 4 | Households (`Households.cs`, `docs/research/11_HOUSEHOLDS.md`): named heads, trades, classes, sizes, owners and tenants with their landlords, generations and inheritance; "Who lived here" in the inspector; Town panel (Families, Heritage); era town diary | done (tested on a 1994 save from before households: 189 households, old families back to 1067) |
| 4 | Time-lapse (`TimeLapse.cs`, History button): any year from 1066, play, then/now, record frames | done (`Promo/screens/tlg_sheet.png`; recording tested, 30 frames) |
| 4 | Street lamps by age, hedgerows (`Roadside.cs`), crofts and burgage-yard fences | done (`med_close.png`, `vic_dusk.png`) |
| 4 | River: weir at the mill, quay, wharf, docks and warehouse flats with cranes and barges, embankment and flood walls, river pollution (`OwnRiver.cs`, `RiverHealth.cs`, `docs/research/12_STREETS_RIVER.md`) | done (`river_c.png`, `room_river2.png`) |
| 4 | Motte and bailey; barns, granaries and pens; coal and steam; 1901–39 public buildings; Victorian refronts; after 2026 (`Future.cs`); UI polish (hover labels, key hints, diary) | done (motte checked in the showroom; future checked at 2051) |
| 4 | Fixed: a crash in the road lookup right after loading a save (stale grid index) | done |
| 6 | Time-lapse: dated roads (with their lamps and hedges), crossings from 1934, recordings saved as a film (.avi); grand tour re-checked | done (`roads_tour.png`, `film_sheet.png`) |
| 5 | Museum; photo filters and camera paths (keyframes, grand tour); category icons; burgage plots running back into open land, split in two | done (`museum.png`, `photo_sheet.png`, `photo_sheet2.png`, `burg.png`) |
| 1 | Stage B: building-family registry with pinned designs (same look) | planned |
| 1 | Stage C: plot-shape prototype (burgage plots, shared walls), decided by you | planned |
| 2 Buildings | Norman families: cruck cottage, longhouse, manor house, Norman church, barn, granary (research brief and approval for each) | planned |
| 2 | Medieval families: hall house, half-Wealden, jettied burgage house, market hall, guildhall, inn | planned |
| 2 | Renovation, extension, conversion actions | partly built (renovation and in-style extension done; conversion planned) |
| 3 Eras | Era progression, unlocks, calendar, after-today | built |
| 3 | Sub-periods and a technology/availability table (e.g. railways before 1840) | planned |
| 3 | Dated events changing the simulation (Black Death wages/labour/farms) | partly built |
| 3 | Reformation and Dissolution decision (1536–41) | planned |
| 4 Economy | Materials and yards | built |
| 4 | Needs and tiers | built |
| 4 | Households, occupations, families across generations | planned |
| 4 | £sd money and period prices | built |
| 5 Town | Laws and factions; town charters | built |
| 5 | Street character by era; streets wearing in with use | partly built |
| 5 | River: weirs, embankments, flood defences | planned (floods, bridges, low crossings done) |
| 5 | Heritage: listing, conservation areas, tourism | planned |
| 6 Present and future | Modern era; continuation after 2026 | partly built |
| 7 Presentation | Time-lapse from 1066 to today at a fixed camera; comparisons; postcards; video | planned (postcards done) |
| — | English Georgian and Victorian building families (replace the continental set) | planned |
| — | Commit the uncommitted work after a play-test | **to do** |
