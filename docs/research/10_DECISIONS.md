# Turning points: historical basis and game effects (`Decisions.cs`)

The game pauses at each turning point and the player chooses. The choice is written into the Town Chronicle and changes the simulation. Turning points more than 40 years in the past (skipped years, or an old save) are recorded as "passed".

**F** = historical basis (well-established; sources below). **G** = what the game does.

| Year | Turning point | Basis (F) | Options and effects (G) |
|---|---|---|---|
| 1068 | The Norman settlement | After 1066 the Normans held England through castles, granted English land to Norman lords, and endowed the church. | Castle (castle at half cost, gentry +) · keep Saxon families (approval +5 until 1200) · grant to knights (+3,000, approval −5) · endow the church (−1,500, Church +15, parish church at half cost) |
| 1348–66 | Black Death aftermath (automatic) | A third or more died; land fell vacant; labour was scarce and wages rose. | Food −25% to 1366, housing demand down to 1361 |
| 1349 | After the Black Death | The Ordinance (1349) and **Statute of Labourers (1351)** tried to hold wages; resentment fed the **Peasants' Revolt (1381)**; much arable was turned to pasture for wool. | Statute: wages held, approval −8 to 1386 and a further −10 at 1381–86 · pay labour: services cost +30% to 1400, people return sooner · sheep: food −20% but industry +25% to 1500 |
| 1536 | Dissolution of the Monasteries | 1536–41: Henry VIII closed the religious houses; lands were sold to the gentry; some buildings became schools or were quarried for stone. | Buy the lands (−6,000, farms +20% for good) · grammar school (schooling met everywhere) · almshouse (−2,000, doctor met) · quarry (+150 stone, +30 lime; Church −15) |
| 1760 | Enclosure | Parliamentary enclosure peaked from about 1750 to 1850; output rose; commoners lost rights. | Enclose (the Enclosure law, farms +50%; approval −5 to 1790) · keep the common (approval +4) |
| 1836 | The railway company | Railway mania in the 1830s and 1840s; lines were built by private companies funded by subscription. Towns that opposed lines were sometimes bypassed. | Subscribe (−8,000; the line comes within 4 years) · leave it to others (about 20 years) · oppose (not until 1901). Cheap slate (`History.Railway`), the station, and the first-train moment in the Chronicle follow the arrival year. |
| 1914 | War | 1914–18: about 880,000 British servicemen died; every town raised a memorial. | Chronicle entry with the numbers who served and fell; approval −6 to 1919 |
| 1940 | Second World War | Rationing; "Dig for Victory"; air raids on industrial and railway towns (the Blitz, 1940–41); evacuees to safer towns. | Dig for victory (food +30% to 1950) · war work (industry +30% to 1946, approval −3). Evacuees: housing demand +0.2. **Air raid in 1941 if the town has a railway:** up to 4 buildings, factories first, destroyed and written into their site's history. |
| 1946–60 | Post-war housing shortage (automatic) | Bomb damage, demobilisation and the baby boom. | Housing demand +0.25 |
| 1948 | The NHS | Began on 5 July 1948. | The nation pays 80% of clinic and hospital upkeep |
| 1995 | Supermarket or high street? | Out-of-town superstores grew in the 1980s–90s; planning policy then turned to "town centres first" (PPG6, 1996). | Approve (+40 a day, approval +3, shops −15%) · protect the high street (shops +10%, approval +2) |
| 2005 | The bypass | Many market towns gained bypasses from the 1970s on, often contested. | Build (−20,000, approval +4) · protect the countryside (approval +3) |

Factions move with the choices too (Church, Guilds, Gentry before 1837; Workers, Industrialists, Reformers after).

## Sources
- [Statute of Labourers 1351 — Wikipedia](https://en.wikipedia.org/wiki/Statute_of_Labourers_1351)
- [Peasants' Revolt — Wikipedia](https://en.wikipedia.org/wiki/Peasants%27_Revolt)
- [Dissolution of the monasteries — Wikipedia](https://en.wikipedia.org/wiki/Dissolution_of_the_monasteries)
- [Enclosure — Wikipedia](https://en.wikipedia.org/wiki/Enclosure)
- [Railway Mania — Wikipedia](https://en.wikipedia.org/wiki/Railway_Mania)
- [British Army casualties of the First World War — Wikipedia](https://en.wikipedia.org/wiki/World_War_I_casualties)
- [Dig for Victory — Wikipedia](https://en.wikipedia.org/wiki/Dig_for_Victory)
- [The Blitz — Wikipedia](https://en.wikipedia.org/wiki/The_Blitz)
- [National Health Service (England) — Wikipedia](https://en.wikipedia.org/wiki/National_Health_Service_(England))
- [Planning Policy Guidance 6 (town centres) — Wikipedia](https://en.wikipedia.org/wiki/Planning_Policy_Guidance_Notes)
