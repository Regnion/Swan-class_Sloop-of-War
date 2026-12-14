# Swan features

Everything Swan does, for players. Release 1.0, by Regnion.

## About Swan

Swan is a late-18th-century sloop of war for Sailwind, with two or three masts, about 34 m long overall and 8 m wide. She is built to sail and work like a real ship of her day: you can refit almost everything in any shipyard, arm her, row her boat out to kedge, and live aboard her.

- **Size:** a 21-tonne ship that rides 0.6 m high when empty and settles to her design waterline with a usual cargo.
- **Install:** a BepInEx plugin. Unzip it into `BepInEx\plugins`.
- **By:** Original model by Denis Rakaric (no original assets included in mod, only derivative). This mod, Regnion, made with Claude (Anthropic AI). Guns by Dixiecapt.

## Buying her

- **Where:** she lies for sale nearby **Aestra Abbey** (not at the docks), moored taut between two mooring post, with a for-sale sign on her mainmast.
- **How she's offered:** a new game always offers the same ship: a ketch with the Cargo Hull, Plain Trim, a flush foredeck, a berth deck and the Swan figurehead, her sails furled. The ensign comes fitted; you can take it off in the shipyard.
- **After you buy her:** she is yours to refit, and a save keeps her build exactly as you left it.

## Shipyard refits

Every shipyard can refit her. Her own tabs replace the Brig's, and the yard greys out or refuses any order that can't be built, saying why.

| Option | Choices | Limits |
| --- | --- | --- |
| Hull | **Cargo Hull**: no gun ports, all trade |  |
|  | **Merchantman Hull**: 6 gun ports and room for trade |  |
|  | **Sloop-of-war Hull**: 16 gun ports | No cargo hold, no Plain Trim |
| Stern | **Plain Trim**, **Fine Trim** or **Grand Trim**, each with its own windows and carving; a stern balcony where the stern allows it |  |
| Bow | **Raised forecastle** or **flush foredeck** |  |
| Below decks | **Berth deck**: cabins, storerooms, galley and gun room |  |
|  | **Cargo hold**: one large open hold |  |
| Bottom | **Bare** or **coppered** |  |
| Figurehead | **Swan**, **Siren** or **Stallion** |  |
| Boats | None, the jolly boat (deck cradles, skid beams or stern davits), and a second boat mounting for other boat mods | Skid beams need the raised forecastle |
| Ensign | Fitted or removed |  |
| Bilge pump | One midship pump |  |

- The yard won't remove a gun port that still has a gun mounted.
- Her sails carry across when you change the bow: the forecastle adapts to the rig, not the other way round.
- Coppering cuts her drag through the water by about a quarter, for about 10% more top speed.

## Rigs

She has three rigs, each with its own masts, yards, stays and running rigging. Each mast can then be changed on its own.

**Ship rig (three masts)**

| Mast | Choices |
| --- | --- |
| Fore | Square Fore, Gaff Fore or Polacre Fore |
| Main | Square Main, Gaff Main, Topsail Gaff Main or Polacre Main |
| Mizzen | Gaff Mizzen (with a square topsail), Topsail Gaff Mizzen (a barque) or Lateen Mizzen |
| Royals | With or without |

**Brig rig (two masts)**

| Mast | Choices |
| --- | --- |
| Fore | Square Fore or Gaff Fore |
| Main | Brig Main, Snow Main, Gaff Main or Topsail Gaff Main |
| Royals | With or without |

These cover a brig, a snow, a brigantine, a half-brig and topsail schooners.

**Ketch rig (two masts)**

| Mast | Choices |
| --- | --- |
| Main | Square Main, Gaff Main or Topsail Gaff Main |
| Mizzen | Gaff Mizzen or Topsail Gaff Mizzen |
| Royals | With or without |

**What goes together.** Rig rules follow period practice, and the shipyard greys out pairs that don't work:

- A Gaff Fore needs a Gaff or Topsail Gaff Main.
- On the ship, a Gaff or Topsail Gaff Main needs the Topsail Gaff Mizzen. On the ketch, only the Topsail Gaff Main does.
- The Polacre Fore and Main are fitted together, with the Lateen or Gaff Mizzen. The Polacre Fore carries a lateen sail.
- The Lateen Mizzen is only for the polacre.
- Royals can't be carried with a Polacre or Topsail Gaff Main, or with the ketch's Topsail Gaff Mizzen.

## Sails and rigging

- **Square sails:** courses, topsails, topgallants and royals.
- **Headsails:** a spritsail under the bowsprit, fore topmast staysail, jib and fore topgallant staysail.
- **Staysails** between the masts, and **gaff and lateen sails** depending on the rig.
- She uses Sailwind's own sails, so you can mix sizes and cuts in the shipyard as on any boat.
- Every sail sets, reefs and furls on its own lines, with its own winches where its ropes come down. Lines belay on pins and timberheads, with the coils hanging there.
- Linked braces turn the yards of a mast together.
- **Going aloft:** climb the ratlines, and click the futtock shrouds to get up onto the tops and back down.
- Small rigging detail fades out with distance, to help performance.

## Paint and flags

**Five paint areas,** each with six period colours, chosen in the shipyard's paint menu:

| Area | Colours |
| --- | --- |
| **Hull** | Red-brown, Umber, Deep green, Prussian blue, Lead colour, Black |
| **Frame** | Red ochre, Yellow ochre, Cream, Natural, Stone, Black |
| **Trim** | Yellow ochre, Cream, Verdigris, French grey, Prussian blue, Black |
| **Cabin** | Fawn, Natural, Pea green, Georgian green, French grey, Stone |
| **Inboard** | Red ochre, Yellow ochre, Natural, Verdigris, Blue-grey, Stone |

**Five patterns** decide where the Hull and Frame colours go on her sides. The **Pattern** button cycles them, and the pattern's name is shown under it.

| Pattern | Look |
| --- | --- |
| **Plain** | One Hull colour from the waterline to the rail |
| **Full sides** | Sides and wale in the Frame colour |
| **Wale band** | Only the wale in the Frame colour |
| **Upper sides** | Upper sides in the Frame colour, with a Hull stripe along the gun ports |
| **Gunport band** | A Frame stripe along the gun ports |

- **Default livery:** the for-sale ship has the Plain pattern with an Umber hull, French grey trim, a Natural frame and inboard, and a Stone cabin.
- That makes 38,880 ways to paint her.
- **Carvings take the Trim colour:** the figurehead, stern carvings, name board and carved decals.
- The jolly boat is painted to match her. Gun carriages take the Inboard colour. The cot's drapes and the stern cushions take the Hull colour.
- **Figurehead changes carry through:** changing it (Swan, Siren or Stallion) also swaps the matching stern, bow and knee carvings and the name on her counter, live.

**Flags**

- By default she flies the Sailwind Trading Company ensign and pennant.
- Alternates are included in `Textures/Flags`: company, quarters, britain, france, spain and us. The folder has a short guide.
- To fly another, copy it over `Textures/ensign.png` or `Textures/pennant.png`. Any picture of your own works the same way: a 2:1 ensign (1024 x 512) or 16:1 pennant (2048 x 128) fits exactly, and any other shape keeps its proportions on a cloth of the flag's shape.
- **Ensign at the gaff:** the ensign flies at the peak of her aftmost gaff, and is struck when that sail is brailed or furled.
- **Flags in the wind:** they stream with the apparent wind, held at the hoist and free along the fly.

## On deck and below

- **Walk her whole length:** the quarterdeck and cabins, the main deck, the berth deck or hold, and the forecastle.
- **Doors:** the great cabin, coach, forecastle, berth cabins, galley, gun room and storerooms all have doors that open. Double doors open as a pair.
- **Windows and latches:** the stern windows slide up and the cabin shutters swing. Sash pins, bolts, cockspurs, casement stays and door handles move, and you can click them.
- **Gun port lids:** each opens and closes. With the raised forecastle, the two bow windows have lids of their own.
- **Hatches:** the main hatch gratings, forward stair cover, quarterdeck hatch, scuttles to the hold and cargo hatches all open. Hatches under a stowed jolly boat stay shut until she's swung out.
- **Captain's cot:** it hangs from the beams in the great cabin, swings as she rolls, and is the bed for sleeping and passing time.
- **Shelves and stowage:** set things down on the stern lockers and shelves and they stay aboard. Items aboard aren't thrown off as you move between decks.
- **Hanging gear:** lanterns and hanging items sway a little against her roll.
- **Steering:** the wheel, tiller, tiller ropes and rudder all move together.
- **Boarding steps** on both sides, which follow her hull in every refit.
- **Mooring:** four mooring cleats on the rails, with the coiled lines hanging on them, tying up at any dock as usual.
- **Swivel posts** aft, and forward with the raised forecastle (Merchantman and Sloop-of-war Hulls). The posts are on the ship even without Dangerous Waters.
- **Sound by room:** each cabin and space is its own room. The sea and wind are muffled in a closed cabin, and come back when you open a door or window to the outside.
- **Light below:** sunlight and shadows switch cleanly as you go below or come up, with no light leaking through the decks and no flicker on deck.
- **Highlights:** every working part glows when you point at it, including her cot, winches, pins, doors, latches, the bell, capstan bars, oars, hawse holes and the boat's lashings.

## Ship's bell

- Rings the hours by sun time at 6, 12, 18 and 24 o'clock (two strikes by default), even while you're at sea.
- Ring it yourself by clicking the bell or pulling its rope. The bell and its clapper swing when struck, and strikes overlap rather than cut each other off.
- It's quieter below decks, and stays quiet while you sleep.
- Real ships struck the bell every half hour; ringing every six hours is a game simplification.

## Anchor and capstan

- The anchor hangs at her cathead, on 150 m of cable. In the shipyard it's held still there.
- It only bites once there's enough scope, so it doesn't rattle along the bottom.
- The capstan raises and lowers it with real bars, and turns as the cable runs. The twelve bars are stowed in a rack by the quarterdeck breastwork: click the rack to ship them all before you heave, and again to stow them once the capstan is still.
- The capstan stops short rather than drag her bow under. Close the anchor, and it breaks out.
- You can pick the anchor up and throw it. The cable pays out as it flies.

## Jolly boat

Her own 5.5 m rowing boat, bought and fitted in the shipyard.

| Place | Limits |
| --- | --- |
| Deck cradles |  |
| Skid beams over the waist | Needs the raised forecastle |
| Stern davits |  |

- **Launching:** on the cradles or skid beams, click a side's lashings to swing her out to port or starboard. On the davits, click any lashing to lower her. The lashings glow when you point at them.
- **Hoisting in:** bring her alongside and click the hanging falls, or the glowing outline of the boat over her empty mounting.
- **Cover:** a canvas cover goes on when she is stowed with nobody aboard.
- **Rowing:** click the oars to sit and row. Hold Shift to row harder, which makes you thirsty. She's steady to board and holds her place alongside when you aren't rowing.
- She floats as a separate boat, so you can row ashore and leave Swan at anchor. If she turns over with nobody aboard, she rights herself after a few seconds.
- **Swamping:** her hull takes no damage, but she can ship water over her side or from rain, swamp and sink. She drains slowly by herself. Sell and rebuy her at the shipyard to get her back dry and afloat on her mounting.

## Kedging and towing

**Kedging** moves the ship without wind.

1. Carry Swan's anchor down into the boat. While you carry it, its place in her stern sheets glows: click it to stow the anchor there.
2. Row out with the cable paying out behind you, up to the full 150 m. She's eased to a stop at the end of the cable.
3. Pick up the anchor and drop or throw it over the side.
4. Heave Swan up to it with the capstan.

The anchor stays in the boat through a save and reload.

**Towing**

- Make the 30 m tow line fast from the cleat in her stern sheets to one of Swan's four hawse holes, two on each bow, from the deck or inside the forecastle.
- Row away to tow Swan at a creep of under a knot, the way ships' boats did in a calm.
- Pull off to one side to swing Swan's head round when she has almost no way on.
- The line runs out and is cast off if it's overstretched.

## Guns

Two guns are made for her, built to period proportions and sized to match Dangerous Waters' guns.

|  | 6-pounder | 12-pounder carronade |
| --- | --- | --- |
| Type | Long gun on a wheeled carriage | Short gun on a slide |
| Turns | Up to 14° each way | Up to 14° each way |
| Raises | Up to 14° | Up to 14° |
| Lowers | 7° | 10° |

- **Where to buy them:** gun stalls beside the gun merchants at **Fort Aestrin**, **Gold Rock City** and **Dragon Cliffs**. Dragon Cliffs sells the 6-pounder only. The stalls also sell 6 lb round shot, loose or by the crate of 24.
- **Mounting:** carry a gun to any of her gun ports and it sets itself at that port, facing out, its trucks following the camber of her deck, with its breeching rope rigged. Some ports turn less, where the hull is in the way.
- **Run out and haul in:** run a gun out through its port to fire, and haul it in to load.
- **Stowing:** a stowed gun is housed fore-and-aft against her side with the lid closed, clearing the deck. A carronade runs in, dips its muzzle and swings 80° on its fighting bolt, tail aft or forward depending on the port. Stow one gun, or all of them at once.
- Stowed, run-out and hauled-in guns all come back as you left them after a reload or after sailing out of range and back.

**With Dangerous Waters:**

- Aim and fire her guns; they recoil.
- DW's "serve the guns" loads them: the 6-pounder takes her own 6 lb shot, and the carronade takes DW's 12 lb shot.
- DW's 4-pounder can also be mounted at her ports.
- DW's rail swivel guns snap onto the swivel posts on her rails.

**Without Dangerous Waters:** the guns can be bought, mounted, run out and stowed, but they're for show.

## Handling, loading and damage

- **She floats by her load:** she rides high when empty and settles about 0.6 m with a full standard cargo; load more and she sinks lower still. Her heel in the wind stays true to her size.
- She is made to get into the game's normal ports without touching bottom.
- **Pushing off:** her push point fits her own hull, so you can shove her clear of a quay or wall, though she is a lot heavier than the Brig.
- Her hull takes damage and wear, and is repaired with oakum or at the shipyard.
- **Flooding:** she takes water through open gun ports, over the rails and down open hatches in a seaway, with spray and sound to warn you. Flood water below sloshes level with the sea as she rolls. Her full deck keeps out most of the rain. Pump her out at the midship pump.
- **Saves:** her build, paint, guns, boat, anchor and tow line are kept in your save. She uses her own save slots, so she doesn't clash with the game's boats.

## Controls

| To do this | Use |
| --- | --- |
| Open, close, climb, ring, ship capstan bars | Click |
| Throw the anchor | Hold the game's throw key while carrying it, then let go |
| Stow the anchor in the jolly boat | Click its glowing place while carrying it |
| Row | Click the oars, then W, A, S, D |
| Row harder | Hold Shift |
| Leave the oars | Space, or click the oars |
| Aim a gun (Dangerous Waters) | E or right-click |
| House or run out a gun (without Dangerous Waters) | Right-click |
| Stow or run out one gun | Alt+S while looking at it |
| Stow or run out all guns | Alt+S while looking at nothing |

## Her history, and our choices

Swan is a fantasy ship, but she is drawn from a real kind of vessel: the small sloop of war of the 1760s to 1790s. Each note below says how close a feature is to that history. **Grounded** means it was done this way, and a source is given. **Plausible** means it was done, but at a slightly different date or on different ships. **Departure** means a change made for the game, and the note says what real ships did. Bracketed numbers point to the sources at the end of this section.

### Her hull and rigs

**Her hull and size: Grounded.** Swan is drawn on the lines of a real class of 1760s sloops: 96 ft 7 in on the gun deck, 26 ft 9 in in the beam, about 300 tons. Twenty-five were built between 1766 and 1780, and some served until 1815. They carried fourteen 6-pounders (sixteen from 1780) and a crew of about 125 \[1\]. They were the workhorses of their day: carrying dispatches, escorting convoys, chasing privateers and patrolling coasts.

**"Sloop" means size, not rig: Grounded.** A sloop of war was defined by her size and her captain's rank, not by her masts. Falconer's dictionary of 1769 puts sloops with "armed ships, or bomb-vessels" as ships "under twenty guns", commanded by a commander rather than a post captain \[2\]. Ship-rigged, snow-rigged, brig-rigged and ketch-rigged sloops all served side by side, so any rig on the Sloop-of-war hull is an honest sloop of war.

**Sloop-of-war, Merchantman and Cargo hulls: Grounded.** Navies sold off small warships after every war, and many classes ended their lives this way \[1\]. A merchant buyer usually planked up the gunports and cut the ship down to suit trade. The Merchantman keeps a few ports, as traders in wartime often did against privateers. The Cargo hull is the full conversion.

**Ship, Brig, Snow and Ketch rigs: Grounded.** All four were common in the period. Falconer describes the snow as a brig with a small extra mast just behind the main, on which the big fore-and-aft sail is set with rings. Sloops of war rigged as snows sometimes used a rope "horse" in its place \[3\]. Ketches served as bomb vessels and coasters.

**Gaff Main and Gaff Fore: Plausible.** Falconer describes the brigantine's main course spread by "a gaff above and a boom below" \[4\], and topsail schooners were sailing by the 1760s. A gaff foremast on a hull of 300 tons was rarer than on small schooners, so it is a real rig on an unusual hull.

**Topsail Gaff Mizzen: Grounded.** A square topsail above a gaff mizzen was the normal mizzen of a ship-rigged vessel. Falconer calls a three-master "without a mizen top-sail" a bark \[5\], which shows the topsail was expected.

**Polacre and Lateen Mizzen: Plausible.** Falconer describes the polacre as a Mediterranean and Levant vessel whose masts were "commonly formed of one piece", with no topmasts, the men working from the lower yards \[6\]. Northern navies had mostly replaced the lateen mizzen with the gaff by the middle of the century, so on Swan it is a Mediterranean look rather than a home-waters one.

**Royals: Plausible.** Royals were set above the topgallants on some ships from the 1770s, often "flying" without their own mast, and became common on small cruisers by the 1790s. They are a little ahead of her design date.

**Copper bottom: Grounded.** The navy first sheathed a whole hull, the frigate Alarm, in 1761. After trials it ordered coppering for every ship in 1779, and by 1781 it had coppered 182 unrated vessels like Swan as well as the larger ships. Copper kept off shipworm and weed, so ships stayed fast for longer between dockings \[7\]. On a merchant hull it is rarer: only about 3% of merchant ships were coppered by 1786, mostly slavers and fast traders \[7\].

### Guns

**6-pounder long gun: Grounded.** The 6-pounder was the main armament of her class \[1\].

**12-pounder carronade on a slide: Grounded.** The carronade was designed by the Carron Company in 1778. The navy began mounting it on forecastles and quarterdecks from 1779, where its light weight let small ships carry a heavy short-range punch \[8\]. It was mounted on a slide rather than a wheeled carriage, as Swan's is.

**Guns housed fore-and-aft: Grounded.** At sea in heavy weather, guns were run in and secured along the side with extra lashings, so they could not break loose. This was standard practice throughout the period.

**Swivel posts on the rails: Grounded.** Small warships of her type carried a dozen or so half-pound swivel guns on posts along the rails and tops, for close work against boats and boarders.

### Paint, carving and flags

**Paint colours: Grounded.** Each colour is a period pigment: black (tar and lampblack), yellow and red ochre, Prussian blue, verdigris green, white lead tinted to stone and cream, and red ochre inboard. Captains often paid for paint themselves, so ships varied widely. The colours are muted so they sit well in the game's light.

**Five paint patterns: Plausible.** Black sides with a yellow ochre band were the most common naval scheme, and blue or green sides appear on many ships. Upper sides and the Wale band follow patterns seen on models and paintings. Full sides in one light colour is closer to a departure, but some navies and many merchants painted bright sides.

**Carvings and the name on her counter: Grounded.** Small warships carried a carved head and a decorated stern. In 1771 the navy ordered every ship's name on the stern, and in 1772 told yards to paint it "as large as the counter would permit". The order was officially dropped around 1782, but large names lasted on many ships into the 1800s \[9\].

**Swan, Stallion and Siren figureheads: Plausible.** From the 1760s, more and more small warships were given a carved figure suited to their name, such as a bird, a beast or a figure from legend. A swan suits a ship called Swan, and the stallion and siren follow the same custom.

**Sailwind Trading Company ensign: Plausible.** Trading companies flew red ensigns with their own canton or stripes. This one adapts the game's own trading company flag, with its anchor and stars.

**Long masthead pennant: Grounded.** Falconer calls the pennant "a sort of long narrow banner, displayed from the mast-head of a ship of war", ending in "two ends or points", just as Swan's splits into two tails \[10\]. Navy pennants were 22 to 32 yards long, depending on the ship's size \[11\]. For Swan that is about two thirds of her deck length.

**Ensign at the peak of the aftmost gaff: Plausible.** In the 1770s Falconer places the ensign on "a long pole over the poop, called the ensign-staff" \[12\]. Flying it from the gaff peak at sea, clear of the boom, became the usual way by the 1790s. Swan flies it in the later fashion.

### Boats, anchor and handling

**Floats high when empty: Grounded.** A ship's light line sat about 2 ft above her load line. Her design waterline is her draught with stores and a normal cargo aboard, so an empty Swan rides high, and an overloaded one sinks below the line.

**Capstan bars and their rack: Grounded.** Falconer describes the bars as long levers "thrust into a number of square holes in the drum-head", pinned in place and numbered to their holes \[13\]. When not in use they were stowed in racks, on the bulwarks or around the masts \[14\].

**Kedging with the jolly boat: Grounded.** Falconer describes the kedge as a small anchor, with an iron stock that comes off for stowing, used to hold a ship steady or to move her "from one part of a harbour to another" \[15\]. The boat carried the kedge out, dropped it, and the crew hove the ship up to it at the capstan.

**Towing with the boat: Grounded.** In a calm, a ship's boats towed her at about a knot. More often they were used to swing her head round, to bring the guns to bear or to catch a breeze, because the rudder does nothing when a ship has no way on.

**Boat on skid beams or cradles: Grounded.** Falconer's sheer draught shows "main skeeds, for hoisting in the boats clear of the ship's side" \[16\]. Boats came aboard on tackles from the yards and stays, and were stowed on beams across the waist.

**Boat under stern davits: Departure.** In Swan's decade the word "davit" meant only the beam used to lift the anchor \[16\]. Davits for boats spread through navies from the 1790s, and on small ships first. On Swan they are a later fitting, offered for convenience.

### Life aboard

**Captain's cot: Grounded.** Falconer describes the cot as a canvas bed, about six feet long and two to three feet wide, on a wooden frame and hung from the beams. It was "more convenient at sea" than a hammock or a fixed bunk \[17\].

**Futtock shrouds: Grounded.** These short shrouds under the edge of the top were the real way up from the lower shrouds into the top, outside the lubber's hole.

**Ship's bell every 6 hours: Departure.** Real ships struck the bell each time the half-hour glass was turned, eight bells to a four-hour watch, all day and night \[18\]. Swan rings every six hours so the bell stays a pleasure rather than a chore.

### Sources

1. Rif Winfield, *British Warships in the Age of Sail 1714–1792* (2007), via [Swan-class ship-sloop](https://en.wikipedia.org/wiki/Swan-class_ship-sloop).
2. William Falconer, *An Universal Dictionary of the Marine* (1769), [COMMAND](https://paulturnbull.org/project/southseas/refs/falc/0358.html).
3. Falconer, [SNOW](https://paulturnbull.org/project/southseas/refs/falc/1233.html).
4. Falconer, [BRIG or BRIGANTINE](https://paulturnbull.org/project/southseas/refs/falc/0214.html).
5. Falconer, [BARK](https://paulturnbull.org/project/southseas/refs/falc/0113.html).
6. Falconer, [POLACRE](https://paulturnbull.org/project/southseas/refs/falc/0971.html).
7. [Copper sheathing](https://en.wikipedia.org/wiki/Copper_sheathing), citing Harris (1966), Knight and McCarthy (2005).
8. [Carronade](https://en.wikipedia.org/wiki/Carronade), citing the Carron Company's 1779 pamphlet and Rodger, *The Command of the Ocean* (2004).
9. [Model Ship World: ship's name, 1700s](https://modelshipworld.com/topic/30021-ships-name-1700s), citing Carr-Laughton and Anderson, *Navy Board Ship Models*.
10. Falconer, [PENDENT](https://paulturnbull.org/project/southseas/refs/falc/0948.html).
11. W. G. Perrin, *British Flags* (1922), quoting Pepys (1674), via [Flags of the World](https://www.crwflags.com/fotw/flags/gb%5E~pen.html).
12. Falconer, [ENSIGN](https://paulturnbull.org/project/southseas/refs/falc/0481.html).
13. Falconer, [CAPSTERN](https://paulturnbull.org/project/southseas/refs/falc/0283.html).
14. Royal Museums Greenwich, capstan bars model [SLR2421](https://www.rmg.co.uk/collections/objects/rmgc-object-68380), and Goodwin, *The Construction and Fitting of the English Man of War*.
15. Falconer, [KEDGE](https://paulturnbull.org/project/southseas/refs/falc/0754.html).
16. Falconer, [DAVIT](https://paulturnbull.org/project/southseas/refs/falc/0408.html), and Lavery, *Nelson's Navy*.
17. Falconer, [COTT](https://paulturnbull.org/project/southseas/refs/falc/0374.html).
18. [Ship's bell](https://en.wikipedia.org/wiki/Ship%27s_bell).

Where no source is given, the note rests on standard histories such as Lavery's *The Arming and Fitting of English Ships of War 1600–1815* and Steel's *Elements and Practice of Rigging and Seamanship* (1794).

## Mods, settings and credits

None of these mods is needed.

| Mod | What it adds |
| --- | --- |
| **Dangerous Waters** | Gun firing, serving and shot, plus DW's 4-pounder and swivel guns aboard |
| **New Beginnings** | She's listed under her own name |
| **Virtual Crew** | Crew can work her hatches |

There is also a set of boat mountings ready for other boat mods to use.

- **Settings:** a clean F1 menu with one entry, \[Support\] Generate error log, which packs a log on your desktop for bug reports. Other settings are in `BepInEx/config/com.swan.ship.cfg` and `com.swan.jollyboat.cfg`, for example the bell's volume and strikes.

**Credits**

- Swan, by Regnion, made with Claude (Anthropic): code, modelling and testing.
- Guns by Dixiecapt, with Claude, used with full permission. Gun firing and serving come from Dangerous Waters, a separate mod.
- Ship's bell sound: "Ship Bell Sound Effect", Sound Library (YouTube), trimmed and levelled.

*Draft: to be checked in game and by the Historian before release.*
