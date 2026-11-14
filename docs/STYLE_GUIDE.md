# Visual style guide

The look: **a warm, believable European valley town.** The land, trees, roads and water are realistic (photo-scanned
CC0 textures); the buildings are clean, hand-built shapes with real materials and signs. It should feel like a real place
seen from a gentle aerial view, calm rather than busy.

## Lighting

| Time | Intent | Where it is set |
|---|---|---|
| Day | neutral white sun, soft blue sky ambient, long soft shadows (800 m shadow distance, 4 cascades) | `DayNight`, `Visuals` |
| Golden hour (16:30–18:00) | warm low sun, light that stays bright (square-root daylight curve) | `DayNight` |
| Dusk → night | ambient blends from warm grey to moonlit blue; never pitch black; windows and street lamps glow warm | `DayNight`, `BuildingFactory.SetNightGlow` |
| Rain / fog / snow | grey fog closes in, sun dims (`GameState.weatherDim`), windows light up in daytime gloom | `WeatherSystem` |

Grading (`Visuals`): ACES tonemapping, post exposure +0.25, contrast 7, saturation −3, white balance +1, gentle bloom
(threshold 1.1, intensity 0.3), light vignette. The tilt-shift "miniature" blur is **off by default** (F2 toggles it);
photo mode adds a mild camera-like depth of field instead.

## Palette

- **Ground:** grass and meadow greens from the photo layers, warmed slightly; rock on slopes, sand on riverbanks.
- **Water:** deep green-blue (0.08, 0.17, 0.19), glossy, with moving ripple normals.
- **Façades:** pastel plasters (cream, ochre, soft pink, pale blue, sage, limestone, apricot) and warm brick.
- **Roofs:** terracotta and slate on houses, zinc grey mansards on blocks, dark gravel on flat roofs.
- **Trim:** stone grey (0.86, 0.84, 0.80), not gold.
- **Interface:** cream panels (0.98, 0.95, 0.89) with warm brown edges and dark brown ink; the accent is a terracotta
  orange (0.93, 0.47, 0.30) for the selected tool and active speed.

## Colour language for play

| Meaning | Colour | Also shown by |
|---|---|---|
| Housing zone | green | label "Housing", brush outline |
| Shops zone | blue | label "Shops" |
| Industry zone | yellow | label "Industry" |
| Farmland | ochre | label "Farmland" |
| Connected to a utility | green road overlay | top-bar percentage |
| Not connected / short | red road overlay, red percentage | advisor card with the fix |
| Can't place here | red coverage ring | toast with the reason |

Colour is never the only signal: every state also has words. The colour-blind palette (Options) swaps the zone colours
to blue / orange / pink.

## Interface hierarchy

1. **Top bar:** town name and size, residents, money and daily change, approval, date, time, speed; utilities on the
   right (power, water, sewage, rubbish, services; red when short).
2. **Bottom bar:** five categories (Roads, Zones, Utilities, Services, Bulldoze), the open category's tools above it
   with price and unlock requirement; Undo and Hint beside it.
3. **Context:** the tool panel (what the selected tool does, its cost, and why it can't be placed), advisor cards at
   the top left (max three, most urgent first), hover labels on buildings.
4. **Optional panels:** Budget, Goods, Chronicle, Options (top right). None of them pause or block the game.

Type scale (virtual pixels, scaled with screen height and the UI size option): 21 bold for stats, 15 for labels,
13 for card bodies, 11 for captions.

## Districts

| District | Look |
|---|---|
| Old Town | mansard roofs, shutters, pastel plaster, cafés and pubs |
| Garden Quarter | houses with terracotta roofs, lower blocks, gardens with trees |
| Market Quarter | brick shopfronts, awnings, bakeries and small shops |
| Modern Quarter | limestone and white, flat roofs, glass offices |
| Industry | red brick halls, sawtooth roofs, chimneys, silos, copper brewery tanks, white fuel tanks |
| Farmland | ploughed fields in rows, ochre and green crops |
| Civic | stone town hall with copper spire, domed library, brick high school, sports ground with floodlights |

Growth should read as growth: level 1 houses → level 2 shops with flats above → level 3 apartment blocks and offices.

## Effects

Effects must help you read the town, not cover it: factory smoke on about a third of large works and semi-transparent;
construction rises from the ground with a puff of dust; fire is bright orange with a point light; rain and snow are
light particle curtains around the camera; floods raise the river over the low meadows. Every particle system has a
fixed maximum count.
