# Households, families and everyday life (`Households.cs`, `TownLife.cs`)

**F** = documented fact (sources below). **G** = what the game does.

## How households are simulated
- **G:** an aggregated simulation, as master prompt §7 asks. Nobody is simulated as a person.
  - Each building's record keeps its occupants (`BuildingRecord.owners`, up to 16).
  - Each occupant is one household: family name, head's first name, trade, rank (labouring, middling, gentry), household size, tenure (owned, rented, council) and landlord, and the generation of the family in the house.
  - Once a year, `ZoneSystem.Weather` passes houses on:
    - about 45% of changes are **inheritances** (the next generation; usually the same trade; 20% chance of rising a rank, 10% of falling);
    - the rest are **sales or new lettings** to another family.
  - Saves from before households had family names only. The rest is filled in when needed, the same way each time (seeded from name and year), so old saves need no conversion.
- **G (display):**
  - The inspector shows the present household ("Home of Thomas Fletcher, weaver · 4th generation here since 1340 · tenants of the Webb family · household of 5") and a "Who lived here" list of every family, one line per unbroken run.
  - The **Town panel** (Families tab) shows:
    - people and households;
    - age groups typical of the era;
    - the share of each class;
    - owners and renters;
    - newcomers in the last 25 years;
    - the commonest trades;
    - the oldest families.
  - The Town Chronicle notes a family reaching 200 years in one house. Plague and cholera entries name the family.

## Household size
- **F:** Peter Laslett found the mean English household size roughly constant at about 4.75 from the late 16th to the early 19th century. Households of 5 or more were common until 1900.
- **F:** the average household was about 4.3 in 1911, 3.1 in 1951 and 2.4 in 2021 (Census).
- **G:** typical sizes by era: 4.5 (Norman, medieval), 4.8 (Tudor, Georgian), 4.6 (Victorian), 3.2 (20th century), 2.4 (Modern). Each household varies around the typical size, and bigger houses hold more.

## Tenure: owners, tenants and landlords
- **F:** in 1918 about three-quarters of English households rented from private landlords; about 23% owned their homes.
- **F:** council housing grew from the 1919 Housing Act (Addison) to about 31% of households in 1979, then fell with Right to Buy (1980).
- **F:** owner-occupation was about 63% in England at the 2021 Census.
- **F:** medieval peasants held land and cottages from the lord of the manor (villeins and cottars owed labour and dues); many townsmen rented from other townsmen.
- **G:**
  - Before 1714, half of small houses are held from the lord of the manor or a townsman.
  - Georgian and Victorian: 85% of small and middling houses are rented from a named landlord family. This covers the "Georgian landlords and tenants" gap.
  - 20th-century council designs (council cottages, prefabs, flats, tower blocks) are let by the council.
  - About two-thirds own their homes after 1945.

## Trades by era (G, drawn from the era research documents)
| Era | Labouring | Middling | Gentry and professions |
|---|---|---|---|
| Norman | cottar, villein, swineherd, ploughman, shepherd | smith, miller, carpenter, potter, freeman farmer | reeve, knight's steward, priest |
| Medieval | labourer, carter, thatcher, shepherd, spinster | weaver, tanner, fuller, dyer, baker, brewer, cordwainer, smith | wool merchant, mercer, guild master, bailiff |
| Tudor | labourer, servant, carter, spinner, husbandman | clothier, joiner, glover, butcher, chandler, innkeeper | yeoman, merchant, lawyer, grammar master, gentleman |
| Georgian | labourer, servant, stocking knitter, ostler, washerwoman | shopkeeper, clockmaker, printer, cabinet maker, schoolmaster, coachman | attorney, surgeon, banker, merchant, clergyman, gentleman |
| Victorian | mill hand, labourer, domestic servant, laundress, navvy | railwayman, clerk, engine fitter, draper, schoolmistress, police constable | mill owner, solicitor, doctor, manufacturer, bank manager |
| 20th century | factory hand, bus conductor, cleaner, labourer, shop assistant | electrician, typist, nurse, teacher, mechanic, postman | company director, doctor, solicitor, headmaster, architect |
| Modern | care worker, delivery driver, retail assistant, warehouse operative, cleaner | nurse, electrician, teacher, software developer, paramedic, plumber | business owner, consultant, GP, barrister, company director |

- Shops and workshops are kept by the keeper of that business.
- The master prompt's example works in game: a family can go from weaver (1248) to merchant to modern business owner as their trade changes with the era and their rank rises.

## First names
- **G:** from the commonest names of each period: William, Robert, Walter, Matilda, Alice (Norman); John, Thomas, Agnes, Joan (medieval and Tudor); George, James, Mary, Sarah (Georgian); Albert, Arthur, Florence, Edith (Victorian); Ernest, Harold, Doris, Joan, then Peter and Susan (20th century); Oliver, Jack, Olivia, Amelia (Modern).
- Women head about one household in six before 1901 (widows mostly), and one in three after.

## Age groups (Town panel)
- **F:** about 35% of the population of England and Wales was under 15 in the mid-19th century, and about 5% was 65 or over.
- **F:** in 2021, 18.6% of England and Wales was 65 or over, and about 17% under 15.
- **G:** era shares of under 15 / 15–64 / 65+: 35/60/5 (Norman to Victorian, with small variations); 24/65/11 (20th century); 18/63/19 (Modern).

## Everyday life (the town diary)
- **G:** before the Modern era the diary tells era-appropriate scenes, using era names and trades. Examples:
  - **Norman and medieval:** the lord's mill and the miller's toll, dues paid to the reeve, pigs fattened on acorns in the wood (pannage), the manor court, church ales.
  - **Tudor:** the English Bible read in church, Sunday archery practice at the butts, which the law required.
  - **Georgian:** newspapers in the coffee house, the mail coach, the assembly rooms, dear tea, turnpike tolls.
  - **Victorian:** excursion trains (once the railway has come), brass bands, Mechanics' Institutes, twelve-hour days, the street pump, Sunday school.
  - **20th century:** ration books (1940–54), the 1953 coronation on a neighbour's television, the pictures, the wireless, the bus into town.
- **F (bases):**
  - the 1363 Act requiring archery practice;
  - pannage rights;
  - manorial courts;
  - mail coaches (from 1784);
  - Mechanics' Institutes (from the 1820s);
  - railway excursions (from the 1840s);
  - rationing in Britain (1940–1954);
  - the coronation broadcast (1953).

## Sources
- [Household — Peter Laslett and the Cambridge Group (Wikipedia: Peter Laslett)](https://en.wikipedia.org/wiki/Peter_Laslett)
- [Families and households in the UK — ONS](https://www.ons.gov.uk/peoplepopulationandcommunity/birthsdeathsandmarriages/families)
- [Owner-occupancy in the United Kingdom — Wikipedia](https://en.wikipedia.org/wiki/Owner-occupancy_in_the_United_Kingdom)
- [Public housing in the United Kingdom — Wikipedia](https://en.wikipedia.org/wiki/Public_housing_in_the_United_Kingdom)
- [Villeinage — Wikipedia](https://en.wikipedia.org/wiki/Villeinage)
- [Pannage — Wikipedia](https://en.wikipedia.org/wiki/Pannage)
- [Rationing in the United Kingdom — Wikipedia](https://en.wikipedia.org/wiki/Rationing_in_the_United_Kingdom)
- [Mechanics' institutes — Wikipedia](https://en.wikipedia.org/wiki/Mechanics%27_institutes)
- [Census 2021: age of the population — ONS](https://www.ons.gov.uk/peoplepopulationandcommunity/populationandmigration/populationestimates)
