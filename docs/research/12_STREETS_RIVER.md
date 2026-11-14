# Streets, landscape, the working river and the future

**F** = documented fact (sources below). **G** = what the game does.

## Street lighting (`DayNight.cs`)
- **F:**
  - Medieval streets were unlit, apart from lanterns householders were sometimes ordered to hang.
  - Oil lamps on posts and brackets spread under local Lighting Acts in the 18th century (London's 1736 Act).
  - Gas lighting began in Pall Mall in 1807 and spread to most towns by the 1830s–40s.
  - Electric street lighting came from the 1880s (Godalming, 1881) and replaced gas over the next fifty years.
  - Post-war councils put up concrete columns.
  - From the 2010s, LED lanterns on steel columns.
- **G:**
  - No lamps before 1714.
  - **Georgian:** an oil lantern on a short iron post, every 60 m.
  - **1837–1929:** a cast-iron gas column on a wide base, with a ladder bar and a four-sided lantern.
  - **1930–1989:** concrete column with a swan-neck bracket.
  - **From 1990:** the modern steel column.
  - All lamps come down and go up again when the age of lighting changes.
  - Benches and litter bins only from 1930.
  - The time-lapse shows the lamps of the year on screen.

## Hedgerows (`Roadside.cs`)
- **F:**
  - Medieval open fields had no hedges between strips.
  - Tudor enclosure for sheep pasture hedged some land.
  - Parliamentary enclosure (mostly 1750–1850) hedged most remaining open fields and the lanes between them, with quickset hawthorn and oak or ash standards left as hedgerow trees.
- **G:**
  - No roadside hedges before 1485.
  - **Tudor:** about 40% of country road lengths are hedged.
  - **From 1714:** about 90%.
  - Hedges run 7.6 m either side of a road's centre and keep clear of lots, public buildings, the river, bridges and junctions.
  - Gaps are left for field gates, and a hedgerow tree stands every so often.
  - Hedges are worked out again when lots are zoned or cleared nearby.

## Crofts and burgage plots (`LotDecor.cs`)
- **F:**
  - Medieval town houses stood on burgage plots: narrow frontages with long yards behind, bounded by fences or walls.
  - Cottages had a croft (a vegetable plot) for beans, peas, leeks and cabbages.
- **G:** before 1714, small houses get a vegetable plot behind them with rows of greens, and wattle fences on the yard's sides and back. Where a straight street has open land behind it (no road within 14 m of the far end), the yard runs 18 m back and is split lengthwise into two narrow strips, each with its own croft: halved burgages. The lots themselves stay on the 8 m grid.

## The working river (`OwnRiver.cs`, `RiverHealth.cs`)
- **Weirs.**
  - **F:** Domesday Book (1086) records about 5,600 mills in England, most of them water mills fed by weirs and leats.
  - **G:** a watermill now has its weir across the river beside it: timber to 1714, then stone, then concrete. The water breaks over the sill.
- **Quays, wharves and docks.**
  - **F:**
    - Medieval river towns had timber quays and storehouses; treadwheel cranes survive at Harwich (1667) and Guildford.
    - Georgian river trade moved coal, timber and grain by barge, far cheaper than by road.
    - Victorian docks had tall brick warehouses with lucams (projecting hoist housings) and iron cranes.
    - Railways took much river trade from the 1840s.
    - From the 1980s many warehouses became flats (London Docklands, Gloucester Docks).
  - **G:** a new public building, available from the medieval era, and named by era:
    - **Quay:** a timber-framed storehouse, a treadwheel crane, a timber quay.
    - **Wharf** (Georgian): a brick warehouse with stacked loading doors and a hoist beam, and a stone quay.
    - **Docks** (Victorian and 20th century): a five-storey warehouse with a lucam and "BONDED STORES", and an iron crane.
    - **Waterfront** (Modern): warehouse flats with glazed loading bays and balconies.
  - Every version has a quay wall along the real bank, bollards and a moored barge (tan sails until 1901; a motor barge after).
  - **Effect:** exports +25% and imports −15% until the railway comes, then +12% and −7%. From the Georgian era it also brings coal.
- **Embankments.**
  - **F:**
    - Bazalgette's Victoria Embankment (1865–70) put the river behind a granite wall with cast-iron lamps and a promenade.
    - Many towns built flood walls in the 20th century.
  - **G:**
    - From 1837: a granite river wall along 120 m of bank, with railings and a lamp every 16 m, and a stone lodge.
    - From 1901: a concrete flood wall and a flood-control station.
    - Buildings behind it on that bank never flood.
- **River pollution.**
  - **F:**
    - Industrial rivers became open sewers by the mid-19th century: the "Great Stink" in London, 1858.
    - The Rivers Pollution Prevention Act came in 1876, and towns built sewage works from the 1870s.
    - Rivers recovered in the late 20th century as heavy industry closed and treatment improved.
  - **G:**
    - River health runs from 0 (foul) to 100 (clean).
    - Workshops within 90 m of the river and fired works on its banks foul it, and so does the town's sewage. That load is small before 1700, large after, and small once there are sewage works. Reed beds clean it, and industry pollutes less after 1970.
    - The water turns brown and dull.
    - Approval falls by up to 6.
    - The Chronicle records the first foul summer, and later the return of the fish.
    - The health shows in the Town panel.

## Coal and steam (`Materials.cs`)
- **F:**
  - From the 18th century England's brick kilns, glassworks, lime kilns and foundries were coal-fired.
  - Generating stations raised steam with coal from the 1880s until the "dash for gas" of the 1990s.
  - Towns off the coalfields got coal by water, then by rail. The Bridgewater Canal (1761) halved the price of coal in Manchester.
- **G:**
  - Coal is a new material.
  - From 1714 each fired works burns 3 a day, and the power station burns 10 a day (Victorian to 1989).
  - A wharf brings 8 a day, and the railway's coal yard brings 12.
  - Any shortfall is bought at the import price, which is double before the railway.

## Public buildings 1901–1939
- **F:** Edwardian and interwar fire stations, police stations, libraries (many of them Carnegie libraries) and schools kept the red-brick idiom of the late Victorian ones.
- **G:** public services built 1901–1939 use the Victorian designs; from 1940, the modern ones.

## The Norman castle (`OwnNorman.cs`)
- **F:**
  - The first Norman castles were mostly earth and timber: a steep motte with a timber tower in a palisade, beside a bailey with a bank, a palisade and a timber hall.
  - Many were rebuilt in stone from the 12th century.
- **G:** a castle built in the Norman era is an earth-and-timber motte and bailey; later ones are the stone keep.
- **Medieval farms.** Open-field farm plots sometimes have one of three farm buildings:
  - a small aisled barn;
  - a granary on staddle stones;
  - a wattle hurdle pen with pigs.

## Streets in the time-lapse (`RoadTool.cs`)
- **G:**
  - Each road records the year it was laid.
  - In the History view, a street is shown from the earlier of that year and the year of the oldest building along it: many later streets follow older lanes, and saves from before road dates have only the buildings to go by.
  - The highway through the valley is always there.
  - Zebra crossings and signals appear only from 1934 (Belisha beacons).

## The museum (`OwnMuseum.cs`)
- **F:**
  - The first public museums were the Ashmolean (1683) and the British Museum (opened 1759).
  - The Museums Act 1845 let boroughs build museums; most English towns had one by 1900, typically classical, with a portico and top-lit galleries.
  - Many recent museums are glass extensions beside older buildings.
- **G:**
  - From 1837, one per town.
  - Built in the classical form, or as a plain gallery after 1940; Modern museums get a glass extension.
  - It brings in £15 a day in visitors, plus more for every listed building (up to £40 more).

## Photo filters (`PhotoTools.cs`)
- **F (the looks they imitate):**
  - topographical watercolours before photography;
  - albumen and sepia-toned prints (1850s–1910s);
  - black-and-white press photography;
  - faded colour prints of the 1960s–80s.
- **G:** "Of its age" picks the matching one for the year on screen.

## After 2026 (`Future.cs`)
- **G** (projections, not history). The Modern era continues past 2026, and technologies arrive by year, each announced in the Chronicle:

| Year | Technology | Effect |
|---|---|---|
| 2030 | Autonomous transport | 30% fewer cars; road upkeep −20%; approval +2 |
| 2033 | Advanced renewables | Wind and solar make 50% more power |
| 2036 | AI-managed utilities | Utility upkeep −15% |
| 2040 | Advanced recycling | Recycling centres make glass and steel |
| 2045 | Flood-resistant infrastructure | Floods do half the damage |
| 2050 | Engineered timber | New buildings use timber and glass, little concrete or steel; timber-clad apartments |

- The old town is not replaced: listed buildings stay protected, and the goal card names the next technology to come.

## Sources
- [Street light — history (Wikipedia)](https://en.wikipedia.org/wiki/Street_light)
- [Gas lighting — Wikipedia](https://en.wikipedia.org/wiki/Gas_lighting)
- [Godalming — first public electricity supply, 1881 (Wikipedia)](https://en.wikipedia.org/wiki/Godalming)
- [Enclosure — Wikipedia](https://en.wikipedia.org/wiki/Enclosure)
- [Hedgerow — Wikipedia](https://en.wikipedia.org/wiki/Hedge)
- [Burgage — Wikipedia](https://en.wikipedia.org/wiki/Burgage)
- [Domesday Book — mills (Wikipedia: Watermill)](https://en.wikipedia.org/wiki/Watermill)
- [Treadwheel crane — Wikipedia](https://en.wikipedia.org/wiki/Treadwheel_crane)
- [Warehouse — lucam (Wikipedia)](https://en.wikipedia.org/wiki/Lucam)
- [Victoria Embankment — Wikipedia](https://en.wikipedia.org/wiki/Victoria_Embankment)
- [Great Stink — Wikipedia](https://en.wikipedia.org/wiki/Great_Stink)
- [Rivers Pollution Prevention Act 1876 — Wikipedia](https://en.wikipedia.org/wiki/Rivers_Pollution_Prevention_Act_1876)
- [Bridgewater Canal — Wikipedia](https://en.wikipedia.org/wiki/Bridgewater_Canal)
- [Motte-and-bailey castle — Wikipedia](https://en.wikipedia.org/wiki/Motte-and-bailey_castle)
- [Staddle stones — Wikipedia](https://en.wikipedia.org/wiki/Staddle_stones)
- [Carnegie library — Wikipedia](https://en.wikipedia.org/wiki/Carnegie_library)
- [Museums Act 1845 — Wikipedia](https://en.wikipedia.org/wiki/Museums_Act_1845)
- [Albumen print — Wikipedia](https://en.wikipedia.org/wiki/Albumen_print)
