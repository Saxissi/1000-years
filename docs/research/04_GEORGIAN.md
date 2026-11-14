# Era 4 — Georgian England (1714–1836): research and building catalogue

**F** = documented fact, with its source. **G** = gameplay or art adaptation.

## Part A — Audit: what the game shows for 1714 today

The audit follows the Stage 2 brief, Part 15, points 1–7.

1. **Building models used.** None come from asset packs: every building is generated in code.
   - Houses: `CreateOwn` (`OwnBuildings.cs`).
   - Shops: `CreateShop` (`OwnCivic.cs`), with `Pub`, `Cafe`, `BakeryShop`, `Supermarket`, `PetrolStation` and `OfficeBlock`.
   - Industry: `CreateOwnIndustrial` (`OwnIndustry.cs`).
2. **How variation is chosen.** A per-lot seed plus the district (old town, garden quarter, market quarter, modern quarter) and the level (1–3) set storeys, mansard or flat roof, shutters, wall material and a pastel palette.
3. **How historical styles are assigned.**
   - `BuildingFactory.Create` checks `CurrentEra < Georgian`: older eras go to `CreateMedieval`, which covers Norman, medieval and Tudor.
   - Every later era (Georgian through Modern) uses the same set of generators. **Georgian, Victorian, 20th-century and Modern buildings therefore look the same.**
4. **How renovation changes appearance.** Renovation sets the record's era and regenerates the building with that era's generator. Nothing of the old building survives: no refronting.
5. **How history is stored.** In `BuildingRecord` (events, era, materials, purpose, condition), the site ledger (`SiteLedger`) and saves (version 5).
6. **Visual problems with the current "Georgian" buildings:**
   - Continental forms: mansard roofs with dormers on every side, shutters, iron balconies, pastel plaster in pink, blue, sage and apricot. These read as Paris, Lyon or Vienna, not Bath, Bristol or a Suffolk market town.
   - Height: level-3 homes are 5–7-storey apartment blocks. English Georgian town houses had 3–4 storeys plus a basement, and market towns mostly 2–3.
   - Windows: casements with a centre bar and transom, and shutters. Georgian windows are vertical sliding **sashes**, typically six-over-six, with thin glazing bars and no shutters outside.
   - Anachronistic businesses in 1714:
     - supermarkets, petrol and EV stations, office blocks, and the occasional glass office tower;
     - shop signs in French, Italian and German ("SUPERMARCHÉ", "GELATERIA").
   - No terraces: every building stands alone on its own 6.6 m square, with gaps. Georgian streets were continuous terraces.
   - Every building has four identical façades. Real terrace houses have a designed street front, plain party walls and a simpler back.
   - Brick is the stone-trim texture tinted red. There is no visible brick bond.

## Part B — Research

### Dates and sub-periods
- The Georgian era runs from George I's accession in **1714** to the death of William IV in 1837. **F**
- **Regency** (about 1811–1830s) is a late sub-period: stucco fronts, bow and bay windows, fine iron balconies and verandas. **F** [Historic England list entries; common usage]
- The **window tax** ran from 1696 to 1851, and the **brick tax** from 1784 to 1850. Some householders bricked up windows to avoid the window tax. **F** (already in `History.cs`)

### Town houses: the "rates"
- The **Building Act 1774** sorted London houses into rates by value and size, each with its own rules. **F** [Wikipedia: Building Act 1774]
  - It tied street width to the height of houses, prescribed brick construction and controlled façade decoration.
  - A third-rate house could be four or five storeys. **F** [Cambridge Architecture paper "article3_7"]
- Outside London the same ideas spread by fashion and pattern books, not by law. **G** The game uses the rates as wealth tiers.

### The Georgian front
- **Symmetry and proportion.** A flat front with regularly spaced windows, usually 3 bays (5 for wealthy houses). Windows get shorter with each floor; the first floor (the piano nobile) has the tallest. **F** [Historic England list entries; Jane Austen's World "characteristics of the Georgian town house"]
- **Parapets.** A brick parapet with stone coping above a cornice often hides the roof, so the front looks rectangular. A shared parapet height unifies a terrace. **F** [HE list entries, e.g. 13 Hertford Street; NIAH survey]
- **Sash windows.**
  - Recessed, double-hung, often six panes per sash, with thin glazing bars.
  - Georgian sashes have **no horns** (horns are Victorian, from heavier plate glass).
  - Window heads are **gauged red-brick flat arches**. **F** [Seven Dials study, "doors and windows"; HE list entries]
- **Doors.** A round-arched doorway with a **fanlight** and a six-panelled door. Better houses have a **doorcase**: attached Doric columns or pilasters carrying an entablature, sometimes an open pediment. The door usually opens straight onto the street, with no porch. **F** [HE list entries; janeaustensworld]
- **Brick.** Flemish bond became the fashion; a **stone or stucco band course** often runs between the ground and first floors. **F** [Strutt & Parker brickwork history; HE entries]
- **Railings.** Iron railings guard the basement area in front of better town houses. **F** [HE: "Number 10 and Attached Railings"]

### Refronting: old houses behind Georgian fronts
- Throughout the 18th century, market-town owners gave timber-framed medieval and Tudor houses **new brick fronts**: sometimes only the street wall, sometimes the front rooms, leaving the old timber ranges and steep roofs behind. **F**
  - Henley-on-Thames: one house dendro-dated to 1405 survives behind a later front.
  - Amersham: a Georgian-looking row was refaced and pushed forward about 4 ft in 1807.
  - Shrewsbury: brick side walls disguise jetties.
  - Market Drayton, Southwell, Burford.
  - Sources: [Amersham Museum], [Jane Austen's London], [Nottingham repository], [VCH]
- **G** This is the model for continuity. A Georgian "refront" keeps the old body, steep roof and chimney, and adds a flat brick front with sashes and a parapet. A full rebuild replaces everything.

### Working-class and vernacular houses
- 18th-century cottages:
  - mostly **red brick in Flemish bond**, with **plain-tile** roofs (pantiles in the east);
  - **casement** windows, giving way to sashes by the mid-century, under **segmental (cambered) brick arches**;
  - often one storey and an attic, or two low storeys. **F** [HE list entries; NHER records]
- **G** The level-1 cottage: two low storeys, a central plank door, 2–3 small windows (casements in poorer, sashes in better), a steep tiled roof with a chimney at each gable end.

### Shops
- Georgian shopfronts:
  - **projecting bow windows with small panes** in heavy glazing bars;
  - paired bows flanking a central door were popular from the mid-1740s to the end of the Regency;
  - a classical frame of **pilasters, a fascia carrying the painted name, and a cornice**. **F** [buildingconservation.com "Shopfront designs"; HE webinar "Talking Shop"; Seven Dials study]
- **G** Shops are town houses with a shopfront on the ground floor: bow windows or a flat multi-pane window, pilasters, a fascia and a cornice. Names are in English, by trade.

### Coaching inns
- Typical examples:
  - two or three storeys, often with a later 18th-century brick front on an older inn;
  - a **carriageway through the front range** into the yard behind, with coach houses and stables;
  - a hanging sign. **F** [HE list entries: 18 High Street (carriageway through the front range into the yard); The George Inn, Edington; The French Horn, Ware (coach house in the yard)]
- **G** The pub on a main road in the Georgian era becomes a coaching inn: a wide 3-storey front, a central carriage arch, and a hanging sign on an iron bracket.

### Period names for businesses (gameplay mapping, G)

| Goods kind | Georgian / Regency name | Note |
|---|---|---|
| Supermarket | Grocer's | general provisions |
| Pub | Coaching inn (main road) / Inn | |
| Café | Coffee house | coffee houses were a Georgian institution **F** |
| Bakery | Baker's | |
| Petrol & EV | Coal merchant | sells fuel (coal) |
| Store | Draper's / Ironmonger's / Bookseller's / Apothecary | |
| Office | Bank / Attorney's / Counting house | |

## Part C — Georgian building catalogue (what will be built)

Common to the whole family:
- Front faces the street. Plain party walls, so neighbours read as a terrace.
- Brick (red, orange-red, brown, or yellow-grey London stock) with stone trim.
- Sash windows with glazing bars and flat gauged arches.
- Chimney stacks on the party walls, with pots.
- Roof: Welsh slate (grey-blue) or plain clay tile, behind a parapet or on an eaves cornice.
- Front width fills the lot along a straight street, so rows join up.

| # | Family id | Tier | Storeys | Bays | Front | Roof | Door | Extras | Variations |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `georgian.cottage` | working (level 1) | 2 low | 2–3 | brick; segmental arches | steep plain tile or pantile; gable-end chimneys | plank door, simple hood | rear outshut (lean-to) | casement or sash; brick tint; door colour; 2 or 3 bays; off-centre door |
| 2 | `georgian.townhouse` | standard (level 2) | 3 | 3 | brick; flat arches; stone band | parapet with hidden roof, or eaves cornice with slate | 6-panel door, fanlight, pilasters and entablature | railings; tall first-floor windows | parapet or eaves; brick tint; door colour; stucco ground floor (Regency); dormers |
| 3 | `georgian.merchant` | wealthy (level 3) | 3 + attic | 5 | brick with stone quoins and keystones | hipped slate roof with dormers | columned doorcase with pediment, steps | railings; band and cornice | quoin style; pediment over the centre bay; brick or ashlar |
| 4 | `georgian.prestige` | prestigious (level 3, old town, 1 in 4) | 3 + attic | 5 | stucco or Bath-stone ashlar; rusticated ground floor | parapet and balustrade | columned porch | Regency balcony on the first floor | colour of the stone |
| 5 | `georgian.shop` | shop (commercial 1–2) | 3 | 3 | townhouse above; shopfront below | as townhouse | shop door in the shopfront | bow windows or flat multi-pane; pilasters; fascia with an English trade name | bow or flat; fascia colour; trade |
| 6 | `georgian.inn` | inn (pub kind) | 3 | 5 | brick | slate or tile | inn door | central carriage arch; hanging sign | |
| 7 | `georgian.refront` | an older house refronted | as the old house | 3 | Georgian brick front with parapet | the **old** steep roof behind | fanlight door | timber-framed side walls | |
| 8 | public buildings (assembly rooms, town hall, coaching yard) | — | — | — | — | — | — | — | later, with era-aware civic buildings (S-F) |

## Part D — Scripts, assets and materials to change

- **New `OwnGeorgian.cs`** (part of the `BuildingFactory` partial class): families 1–7, using shared parts (sash, doorcase, parapet, chimney, railings, bow shopfront, carriage arch).
- **`BuildingFactory.Create`:** era 3 (and Victorian until its own family exists) goes to the Georgian family. Era 5+ keeps today's generators.
- **`OwnCivic.CreateShop`:** in eras 3–4, the shop kinds map to Georgian shops and the inn. There are no supermarkets, petrol stations or offices before the 20th century.
- **`Goods.cs`:** period business names (the table above), used in the record's purpose and on signs.
- **`BuildingRecord`:** adds `core` (the era of a surviving older structure, -1 if none), for refronted buildings.
- **`ZoneSystem.ShapeBuilding`:** passes the condition, the core era and whether the lot faces a straight, grid-aligned street (`CurrentAligned`), so terrace houses can fill the frontage.
- **Materials:** a real brick texture (`PBR/RedBrick`) for the Georgian walls. It will be checked in the build; the tinted stone-trim texture stays as the fallback.
- **Tests:**
  - `Tools/check_records.py`;
  - dev-build screenshots of a Georgian street at the default camera, and close up;
  - renovating a medieval house to Georgian (refront and full rebuild).

## Sources
- [Building Act 1774 — Wikipedia](https://en.wikipedia.org/wiki/Building_Act_1774)
- [The London Building Act of 1774 — Regina Jeffers](https://reginajeffers.blog/2023/06/05/the-london-building-act-of-1774/)
- [Characteristics of the Georgian town house — Jane Austen's World](https://janeaustensworld.com/2009/06/03/characteristics-of-the-georgian-town-house)
- [Cambridge Architecture paper (rates)](https://www.arct.cam.ac.uk/system/files/documents/article3_7.pdf)
- [13 Hertford Street — Historic England list entry](https://historicengland.org.uk/listing/the-list/list-entry/1066654)
- [Number 10 and Attached Railings — Historic England](https://historicengland.org.uk/listing/the-list/list-entry/1378735)
- [The Georgian House — Historic England](https://historicengland.org.uk/listing/the-list/list-entry/1314628)
- [Doors and windows — Seven Dials study](https://sevendialscoventgarden.study/specifications/doors-and-windows)
- [7 fine examples of Georgian buildings — Heritage Calling](https://heritagecalling.com/2015/12/04/7-fine-examples-of-georgian-buildings/)
- [Tudor buildings hiding in plain sight — Amersham Museum](https://amershammuseum.org/history/old-town/tudor-buildings/)
- [Timber-framed buildings in Southwell — Nottingham repository](https://nottingham-repository.worktribe.com/OutputFile/2452687)
- [Urban buildings — VCH Explore](https://ihr-archive.github.io/vch-explore/themes/settlement-and-topography/urban-buildings-page=4.html)
- [Shopfront designs — Building Conservation](https://buildingconservation.com/articles/shop/shopfronts.htm)
- [Talking Shop: historic shopfronts — Historic England webinar](https://historicengland.org.uk/education/training-skills/training/webinars/recordings/webinar-on-talking-shop-an-introduction-to-historic-shopfronts)
- [Shopfronts introduction — Seven Dials study](https://sevendialscoventgarden.study/specifications/shopfronts/introduction)
- [18 High Street (carriageway into yard) — Historic England](https://historicengland.org.uk/listing/the-list/list-entry/1174045)
- [The George Inn, Edington — Historic England](https://historicengland.org.uk/listing/the-list/list-entry/1021499)
- [Coach house, French Horn Inn, Ware — British Listed Buildings](https://britishlistedbuildings.co.uk/101275429-coach-house-to-the-rear-of-number-56-the-french-horn-inn-ware)
- [The history of brickwork — Strutt & Parker](https://www.struttandparker.com/knowledge-and-research/the-history-of-brickwork-from-ornate-designs-to-industrial-evolution)
- [Flemish-bond cottage listings — gohistoric.com](https://gohistoric.com/places/614844)
