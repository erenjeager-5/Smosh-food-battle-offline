"""Space & Time mod content: worlds, levels, enemy looks/names and dialogue.

Speaker 0 = left portrait, 1 = right portrait (see the source dialogue's LeftSpeaker/RightSpeaker).
"""

# look id -> (hue, saturation x, value x) used to tint enemy textures
LOOKS = {
    "alienjelly": (0.36, 1.25, 1.05),
    "mooncheese": (0.14, 1.10, 1.10),
    "meatball":   (0.05, 0.55, 0.80),
    "comet":      (0.55, 0.70, 1.10),
    "nebula":     (0.86, 1.10, 1.05),
    "void":       (0.74, 0.80, 0.60),
    "meteor":     (0.03, 1.00, 0.95),
    "rock":       (0.08, 0.22, 0.75),
    "pyramid":    (0.11, 0.85, 1.10),
    "mummy":      (0.12, 0.20, 1.10),
    "knight":     (0.60, 0.15, 0.95),
    "royal":      (0.78, 0.85, 0.95),
    "cowboy":     (0.07, 0.75, 0.85),
    "cyber":      (0.50, 1.30, 1.15),
    "rift":       (0.80, 1.20, 1.05),
}

STRINGS = {
    # space
    "st_alienJelly": "Alien Jelly", "st_moonCheese": "Moon Cheese Donut", "st_meatball": "Asteroid Meatball",
    "st_comet": "Comet Donut", "st_spaceJelly": "Nebula Jelly", "st_blackHole": "Black Hole Cream",
    "st_meteorBar": "Meteor Bar", "st_jellyQueen": "Alien Jelly Queen", "st_bigCheese": "The Big Cheese",
    "st_moonMoss": "Moon Moss", "st_spaceCrate": "Space Crate", "st_astronaut": "Astronaut",
    "st_trappedAstronaut": "Trapped Astronaut",
    # time
    "st_pebbleHole": "Pebble Hole", "st_caveDonut": "Cave Donut", "st_mammothBerry": "Mammoth Berry",
    "st_iceAgeDonut": "Ice Age Donut", "st_tarJelly": "Tar Pit Jelly", "st_rockDonut": "Rock Donut",
    "st_scarabHole": "Scarab Hole", "st_mummyDonut": "Mummy Donut", "st_sphinxCream": "Sphinx Cream",
    "st_nileJelly": "Nile Jelly", "st_pharaoh": "Pharaoh Pyramid Donut",
    "st_squireHole": "Squire Hole", "st_royalCream": "Royal Cream", "st_jesterJelly": "Jester Jelly",
    "st_batteringMaple": "Battering Maple", "st_princessDonut": "Princess Donut", "st_knight": "Sir Sprinkles, Knight Donut",
    "st_lassoHole": "Lasso Hole", "st_banditDonut": "Bandit Donut", "st_tumbleBerry": "Tumbleweed Berry",
    "st_sheriffCream": "Sheriff Cream", "st_saloonJelly": "Saloon Jelly", "st_cowboy": "Cowboy Donut",
    "st_byteHole": "Byte Hole", "st_droidDonut": "Droid Donut", "st_laserJelly": "Laser Jelly",
    "st_chromeBar": "Chrome Bar", "st_cyber": "Cyber Donut 3000",
    "st_timeHole": "Time Hole", "st_timeTraveler": "Time Traveler",
    "st_fern": "Giant Fern", "st_papyrus": "Papyrus", "st_hedge": "Castle Hedge", "st_tumbleweed": "Tumbleweed",
    "st_neonGrass": "Neon Grass",
}

SPACE_ENEMIES = {
    "donutHole_enemyID": ("st_alienJelly", "alienjelly"),
    "pinkFrosted_enemyID": ("st_moonCheese", "mooncheese"),
    "berryFrosted_enemyID": ("st_meatball", "meatball"),
    "blueFrosted_enemyID": ("st_comet", "comet"),
    "jellyDonut_enemyID": ("st_spaceJelly", "nebula"),
    "bostonCream_enemyID": ("st_blackHole", "void"),
    "mapleBar_enemyID": ("st_meteorBar", "meteor"),
}
SPACE_NAMES = {"loc_tallgrass_name": "st_moonMoss", "loc_woodenchest_name": "st_spaceCrate",
               "Jim": "st_astronaut", "loc_trappedBystander_name": "st_trappedAstronaut"}


def tfg(line):
    return [(0, line)]


WORLDS = [
    {"id": "galactic", "name": "Galactic Grub", "theme": "space",
     "description": "The donuts blasted off! Moon Cheese, Asteroid Meatballs and Alien Jelly, all in low gravity."},
    {"id": "timewarp", "name": "Donut Time Warp", "theme": "time",
     "description": "A time portal has scattered the donuts across history. Every era has its own donut boss."},
]

LEVELS = [
    # ---------------------------------------------------------------- Galactic Grub
    {
        "id": "galactic1", "world": "galactic", "name": "Moon Cheese Crater",
        "description": "Ian's Mom has been beamed up to the Moon.",
        "source": "Scenes/Levels/Act_I/Act01_level01.unity", "baseLevel": "Act01_level01",
        "scene": "ST_Galactic01", "theme": "moon", "gravityScale": 0.35,
        "enemies": SPACE_ENEMIES, "names": SPACE_NAMES,
        "dialogue": {
            "Q1NPCDialogue": [
                (0, "Houston, we have a problem! The Alien Jelly just beamed Ian's Mom up to their moon base!"),
                (0, "Moon Cheese Donuts are guarding every crater. Gravity is weak up here, so watch the loot float."),
                (1, "Low gravity? Perfect. My punches will fly even further into their faces."),
            ],
            "Q1TFG 1": [
                (0, "Greetings, space cadet! You found Ian's Mom on the dark side of the Moon."),
                (0, "My portal reaches the stars now. Find me at the end of every planet."),
                (1, "Why does your portal smell like freeze-dried ice cream?"),
                (0, "To infinity and Tickputt!"),
            ],
        },
    },
    {
        "id": "galactic2", "world": "galactic", "name": "Meatball Mars",
        "description": "Asteroid Meatballs are raining on the red planet.",
        "source": "Scenes/Levels/Act_I/Act01_level02.unity", "baseLevel": "Act01_level02",
        "scene": "ST_Galactic02", "theme": "mars", "gravityScale": 0.5,
        "enemies": SPACE_ENEMIES, "names": SPACE_NAMES,
        "dialogue": {
            "Q2NPCDialogue": [
                (0, "Welcome to Mars! Everything's red, including my sunburn."),
                (1, "Shouldn't you be wearing a helmet?"),
                (0, "Helmets are for people who don't believe in themselves."),
                (0, "Anyway, you've got two weapons. Tap a weapon button to swap them mid-fight!"),
                (1, "Swap weapons, smash meatballs. Got it."),
                (0, "The meatballs came from that asteroid belt. Nobody knows who cooked them."),
            ],
            "Q1TFG": tfg("Next stop: the comet! Bring a scarf."),
        },
    },
    {
        "id": "galactic3", "world": "galactic", "name": "Comet Freeze",
        "description": "Ride a frozen comet full of Comet Donuts.",
        "source": "Scenes/Levels/Act_II/Act02_level01.unity", "baseLevel": "Act02_level01",
        "scene": "ST_Galactic03", "theme": "ice", "gravityScale": 0.3,
        "enemies": SPACE_ENEMIES, "names": SPACE_NAMES,
        "dialogue": {
            "Q6NPCDialogue": [
                (0, "So... cold... the Comet Donuts froze my sandwich!"),
                (1, "That's the worst thing you could have said."),
                (0, "They glaze everything in ice. Even my feelings."),
                (1, "I'll thaw them out. With violence."),
                (0, "Careful, the gravity out here is basically zero."),
                (0, "One good punch and they'll orbit for a week."),
                (1, "Good. I hope they write."),
            ],
            "Q1TFG": tfg("Hold on to your stomach, we're jumping to the nebula!"),
        },
    },
    {
        "id": "galactic4", "world": "galactic", "name": "Nebula Noodles",
        "description": "A glowing space cloud full of Nebula Jelly.",
        "source": "Scenes/Levels/Act_II/Act02_level02.unity", "baseLevel": "Act02_level02",
        "scene": "ST_Galactic04", "theme": "nebula", "gravityScale": 0.4,
        "enemies": SPACE_ENEMIES, "names": SPACE_NAMES,
        "dialogue": {
            "Q7NPCDialogue": [
                (0, "Did you hear? The Alien Jelly Queen is throwing a party in the next galaxy."),
                (1, "Am I invited?"),
                (0, "Only if you bring a Black Hole Cream. Nobody likes those, so you'll have to fight one."),
                (1, "Sounds like my kind of party."),
            ],
            "Q1TFG": tfg("The Queen's ship is dead ahead. I'll keep the portal running!"),
        },
    },
    {
        "id": "galactic5", "world": "galactic", "name": "The Big Cheese",
        "description": "Boss: the Alien Jelly Queen and The Big Cheese.",
        "source": "Scenes/Levels/Act_VI/Act06_Level04.unity", "baseLevel": "Act06_Level04",
        "scene": "ST_Galactic05", "theme": "moon", "gravityScale": 0.35,
        "enemies": dict(SPACE_ENEMIES, **{"pinkJuggerNut_enemyID": ("st_jellyQueen", "alienjelly"),
                                         "whiteJuggerNut_enemyID": ("st_bigCheese", "mooncheese")}),
        "names": SPACE_NAMES,
        "dialogue": {
            "Q1TFG": tfg("You saved the galaxy! Now... has anyone seen my time portal? It was right here."),
        },
    },
    # ---------------------------------------------------------------- Donut Time Warp
    {
        "id": "era1", "world": "timewarp", "era": "Stone Age", "name": "Stone Age: Rock Donut",
        "description": "Boss: the slow but super tough Rock Donut.",
        "source": "Scenes/Levels/Act_I/Act01_level05.unity", "baseLevel": "Act01_level05",
        "scene": "ST_Era1", "theme": "stone",
        "enemies": {
            "donutHole_enemyID": ("st_pebbleHole", "rock"), "pinkFrosted_enemyID": ("st_caveDonut", "rock"),
            "berryFrosted_enemyID": ("st_mammothBerry", "cowboy"), "blueFrosted_enemyID": ("st_iceAgeDonut", "comet"),
            "jellyDonut_enemyID": ("st_tarJelly", "void"), "whiteJuggerNut_enemyID": ("st_rockDonut", "rock"),
        },
        "names": {"loc_tallgrass_name": "st_fern", "Jim": "st_timeTraveler"},
        "dialogue": {
            "Q5NPCDialogue": [
                (0, "Ooga! The time portal dropped you 10,000 years in the past!"),
                (1, "You speak English?"),
                (0, "Ooga. Also, a giant Rock Donut lives past those ferns. It's slow, but nothing can crack it."),
            ],
            "Q1TFG": tfg("Next stop: Ancient Egypt! Mind the sand, it gets everywhere."),
        },
    },
    {
        "id": "era2", "world": "timewarp", "era": "Ancient Egypt", "name": "Egypt: Pharaoh Donut",
        "description": "Boss: the pyramid-glazed Pharaoh Donut.", "requires": "era1",
        "source": "Scenes/Levels/Act_II/Act02_level05.unity", "baseLevel": "Act02_level05",
        "scene": "ST_Era2", "theme": "egypt",
        "enemies": {
            "donutHole_enemyID": ("st_scarabHole", "pyramid"), "pinkFrosted_enemyID": ("st_mummyDonut", "mummy"),
            "berryFrosted_enemyID": ("st_mummyDonut", "mummy"), "blueFrosted_enemyID": ("st_mummyDonut", "mummy"),
            "bostonCream_enemyID": ("st_sphinxCream", "pyramid"), "jellyDonut_enemyID": ("st_nileJelly", "comet"),
            "jeremy_enemyID": ("st_pharaoh", "pyramid"),
        },
        "names": {"loc_tallgrass_name": "st_papyrus"},
        "dialogue": {
            "Q10NPCDialogue": [
                (1, "Why is everyone wrapped in toilet paper?"),
                (0, "Those are mummies. Mummy Donuts, to be exact."),
                (1, "That's somehow worse."),
                (0, "Their Pharaoh glazed the pyramids himself. He wants to rule the bakery of time."),
                (0, "Beat him and the portal opens again."),
                (0, "Also, please stop touching the hieroglyphs."),
                (1, "No promises."),
            ],
            "Q10NPCDialogue 1": [
                (0, "A huge sandstone block is blocking the tomb."),
                (0, "If only there were a weapon that could blast it out of the way..."),
            ],
            "Q1TFG": tfg("Hop in! The Middle Ages are calling, and they want their knight back."),
        },
    },
    {
        "id": "era3", "world": "timewarp", "era": "Medieval", "name": "Medieval: Knight Donut",
        "description": "Boss: Sir Sprinkles and his sprinkle shield.", "requires": "era2",
        "source": "Scenes/Levels/Act_III/Act03_level05.unity", "baseLevel": "Act03_level05",
        "scene": "ST_Era3", "theme": "medieval",
        "enemies": {
            "donutHole_enemyID": ("st_squireHole", "knight"), "pinkFrosted_enemyID": ("st_princessDonut", "nebula"),
            "bostonCream_enemyID": ("st_royalCream", "royal"), "jellyDonut_enemyID": ("st_jesterJelly", "rift"),
            "mapleBar_enemyID": ("st_batteringMaple", "cowboy"), "greenJuggerNut_enemyID": ("st_knight", "knight"),
        },
        "names": {"loc_tallgrass_name": "st_hedge"},
        "dialogue": {
            "Q15NPCDialogue": [
                (0, "Hark! Sir Sprinkles hath taken the castle!"),
                (1, "Who talks like that?"),
                (0, "Everyone, it's the Middle Ages. His sprinkle shield blocks everything, so strike when he lowers it."),
                (1, "Got it. Wait for an opening, then make it a closing."),
            ],
            "Q1TFG": tfg("Saddle up, partner. We're heading to the Wild West!"),
        },
    },
    {
        "id": "era4", "world": "timewarp", "era": "Wild West", "name": "Wild West: Cowboy Donut",
        "description": "Boss: the Cowboy Donut and his lasso of donut holes.", "requires": "era3",
        "source": "Scenes/Levels/Act_IV/Act04_Level05.unity", "baseLevel": "Act04_Level05",
        "scene": "ST_Era4", "theme": "west",
        "enemies": {
            "donutHole_enemyID": ("st_lassoHole", "cowboy"), "bostonCream_enemyID": ("st_sheriffCream", "pyramid"),
            "jellyDonut_enemyID": ("st_saloonJelly", "meteor"), "mapleBar_enemyID": ("st_banditDonut", "cowboy"),
            "orangeJuggernut_enemyID": ("st_cowboy", "cowboy"),
        },
        "names": {"loc_tallgrass_name": "st_tumbleweed"},
        "dialogue": {
            "Q20NPCDialogue": [
                (0, "This town ain't big enough for the both of us... and the hundred donut holes."),
                (1, "Hundred?"),
                (1, "Who's throwing them?"),
                (0, "The Cowboy Donut. He lassos those Lasso Holes and flings 'em like a rodeo."),
                (1, "Then I'll be the one doing the roping."),
            ],
            "Q1TFG": tfg("Brace yourself. The future is shiny, loud and full of lasers."),
        },
    },
    {
        "id": "era5", "world": "timewarp", "era": "Future", "name": "Future: Cyber Donut 3000",
        "description": "Boss: the laser-glazed Cyber Donut 3000.", "requires": "era4",
        "source": "Scenes/Levels/Act_V/Act05_Level05.unity", "baseLevel": "Act05_Level05",
        "scene": "ST_Era5", "theme": "future", "gravityScale": 0.8,
        "enemies": {
            "donutHole_enemyID": ("st_byteHole", "cyber"), "pinkFrosted_enemyID": ("st_droidDonut", "knight"),
            "bostonCream_enemyID": ("st_droidDonut", "knight"), "jellyDonut_enemyID": ("st_laserJelly", "cyber"),
            "mapleBar_enemyID": ("st_chromeBar", "comet"), "pinkJuggerNut_enemyID": ("st_cyber", "cyber"),
        },
        "names": {"loc_tallgrass_name": "st_neonGrass"},
        "dialogue": {
            "Q25NPCDialogue": [
                (0, "WARNING. WARNING. CYBER DONUT 3000 IS ONLINE."),
                (1, "Why are you talking like a robot?"),
                (0, "Sorry, habit. It's the year 3000, everything beeps."),
                (0, "Its laser glaze can melt steel. Keep moving!"),
                (1, "Moving is my second favourite thing. After punching."),
                (0, "Beat it and the time portal will lead to where all of this started."),
            ],
            "Q25TFG": [
                (0, "Wait, it looks like a dead end."),
                (1, "Not for my portal. It runs on pure donut-powered time energy."),
                (0, "Is that safe?"),
                (1, "Absolutely not."),
                (1, "In you go!"),
                (1, "To the Time Rift!"),
                (0, "Here we go again."),
            ],
            "Q1TFG": tfg("This is it, the Time Rift. Every donut you beat is waiting on the other side."),
        },
    },
    {
        "id": "finale", "world": "timewarp", "era": "Time Rift", "name": "Finale: Donuts of All Time",
        "description": "Every era's donut boss teams up for one last fight.", "requires": "era5", "isFinale": True,
        "source": "Scenes/Levels/Act_VI/Act06_Level02.unity", "baseLevel": "Act06_Level02",
        "scene": "ST_Finale", "theme": "rift",
        "enemies": {
            "greenJuggerNut_enemyID": ("st_knight", "knight"), "jeremy_enemyID": ("st_pharaoh", "pyramid"),
            "whiteJuggerNut_enemyID": ("st_rockDonut", "rock"), "mapleBar_enemyID": ("st_cowboy", "cowboy"),
            "donutHole_enemyID": ("st_byteHole", "cyber"), "berryFrosted_enemyID": ("st_lassoHole", "cowboy"),
            "blueFrosted_enemyID": ("st_timeHole", "rift"),
        },
        "names": {"loc_tallgrass_name": "st_neonGrass"},
        "dialogue": {
            "Q27NPCDialogue": [
                (0, "You beat them one at a time... so now they're coming all at once!"),
                (0, "The Rock Donut, the Pharaoh, Sir Sprinkles and the Cowboy, all in one rift!"),
                (0, "Even the Cyber Donut sent its Byte Holes."),
                (1, "Every donut in history, together? That's a lot of donuts."),
                (0, "Save history, and maybe the present will finally have less sugar."),
            ],
            "Q1TFG": tfg("You did it! Time is safe, history is donut-free, and I need a nap."),
        },
    },
]


# ---- 2.1.1: names for enemies the first version left un-renamed, and the difficulty curve ----
STRINGS.update({
    "st_starVanilla": "Stardust Vanilla", "st_sandVanilla": "Sandstorm Vanilla", "st_royalVanilla": "Royal Vanilla",
    "st_chocoCrusader": "Choco Crusader", "st_cactusMint": "Cactus Mint", "st_outlawChoco": "Outlaw Choco",
    "st_plasmaDonut": "Plasma Donut", "st_mechaMint": "Mecha Mint", "st_holoVanilla": "Holo Vanilla",
    "st_outlawBar": "Outlaw Bar", "st_riftMint": "Rift Mint",
})
_EXTRA = {
    "galactic3": {"loc_vanilla_name": ("st_starVanilla", "comet")},
    "galactic4": {"loc_vanilla_name": ("st_starVanilla", "comet")},
    "era2": {"loc_vanilla_name": ("st_sandVanilla", "pyramid")},
    "era3": {"loc_vanilla_name": ("st_royalVanilla", "royal"), "loc_choco_name": ("st_chocoCrusader", "knight")},
    "era4": {"loc_mint_name": ("st_cactusMint", "cowboy"), "loc_choco_name": ("st_outlawChoco", "cowboy")},
    "era5": {"loc_orange_name": ("st_plasmaDonut", "cyber"), "loc_mint_name": ("st_mechaMint", "cyber"),
             "loc_vanilla_name": ("st_holoVanilla", "cyber")},
    "finale": {"mapleBar_enemyID": ("st_outlawBar", "cowboy"), "loc_mint_name": ("st_riftMint", "rift")},
}
# Enemy strength scales with the level number the game thinks it is on (1..30); the finale is maxed out.
_DIFFICULTY = {
    "galactic1": "Act02_level01", "galactic2": "Act02_level03", "galactic3": "Act02_level05",
    "galactic4": "Act03_level02", "galactic5": "Act03_level04", "era1": "Act04_level01", "era2": "Act04_level03",
    "era3": "Act04_level05", "era4": "Act05_level02", "era5": "Act05_level04", "finale": "Act06_level05",
}
for _l in LEVELS:
    _l["enemies"] = dict(_l.get("enemies", {}), **_EXTRA.get(_l["id"], {}))
    _l["baseLevel"] = _DIFFICULTY[_l["id"]]

# ---- 2.1.1: a hint for each level's puzzle, spoken in the opening conversation ----
_HINTS = {
    "galactic1": "These craters aren't joined up. Step on the moon switches to beam the bridges in - one's hiding under the moon moss.",
    "galactic2": "The airlocks only stay open for a few seconds once you hit the switch. Run for it!",
    "galactic3": "See the red switches? Only a donut is heavy enough to press them. Lure one on, then get out of the way.",
    "galactic4": "The crystal pylons have to be struck one after another, fast, before they power down.",
    "galactic5": "Clear all three satellites and the bridge to the Big Cheese's crater will appear.",
    "era1": "Three switches are hidden under the giant ferns in this maze. Find all three to open the Rock Donut's pit.",
    "era2": "Every corner tomb has a seal plate inside. Press all four seals to raise the bridge to the Pharaoh.",
    "era3": "Strike the drawbridge winch, take both towers, then sprint through the portcullis before it drops!",
    "era4": "Ring the saloon bell, then lasso a bandit onto the bank's red plate. After that, the canyon gate won't wait.",
    "era5": "Laser gates everywhere. Some need timing, one needs a droid on the red plate, and the reactor pylons need a quick triple strike.",
    "finale": "Five eras, five puzzles, and every boss in history waiting in the rift. This is the big one. Good luck.",
}
for _l in LEVELS:
    _first = next((k for k in _l["dialogue"] if "NPC" in k), None)
    if _first:
        _l["dialogue"][_first].insert(1, (0, _HINTS[_l["id"]]))

# ---- 2.1.2: every level is a quest. Hints match the new objectives; Tickputt radios in story beats. ----
_HINTS.update({
    "galactic1": "Follow your objective at the top of the screen. Each one you finish opens the way forward.",
    "galactic2": "The airlock switch only holds the door for a few seconds after you step off. Run for it!",
    "galactic3": "Heat crystals are hidden in the ice maze. Find all four and the lagoon thaws open.",
    "galactic4": "Clear the ring, then smash the power crystals on both side clouds to reach the core.",
    "galactic5": "Realign all three satellite dishes and the bridge to the Big Cheese's crater appears.",
    "era1": "Fire stones are hidden in the maze's dead ends. Find them, then hunt the Mammoth Berry.",
    "era2": "Every corner tomb has a seal inside. Press all four to raise the bridge to the Pharaoh.",
    "era3": "Smash the drawbridge winch, storm the courtyard, take the towers and the keep.",
    "era4": "Bandits stole the town's gold. Win the street brawl, then get those gold bags back.",
    "era5": "Shut down the laser grid, wreck the servers and hold the reactor. Then it's you versus the Cyber Donut.",
    "finale": "Five eras, five time anchors, and every boss in history waiting in the rift. This is the big one.",
})
for _l in LEVELS:
    _first = next((k for k in _l["dialogue"] if "NPC" in k), None)
    if _first:
        _l["dialogue"][_first][1] = (0, _HINTS[_l["id"]])

# Story beats (speaker 0 = Tickputt on the radio, 1 = you). Keys are used by layouts.py (intro / dlg=...).
T, U = 0, 1
BEATS = {
    "galactic1": {
        "intro": [(T, "Tickputt here, on the space radio! The Alien Jelly beamed Ian's Mom up to the summit of this crater."),
                  (T, "The bridges are switched off. Find a moon switch to beam one in."), (U, "On it. Where's the snack bar?")],
        "jelly": [(T, "Careful! Some Alien Jelly splits in two when you pop it."), (U, "Twice the jelly, twice the punching.")],
        "ambush": [(T, "It's an ambush! The rim's sealed shut. Beat every last jelly to get out!")],
        "rescued": [(T, "That's her! Ian's Mom is safe. Get to my portal before more jelly shows up!")],
    },
    "galactic2": {
        "intro": [(T, "Meatball Mars! The meatballs have taken the old Mars base."),
                  (T, "Watch out, they roll at you like bowling balls. When you see a red line, jump aside!"),
                  (U, "Red line means move. Got it.")],
        "siege": [(T, "The Dust Bowl just locked down! Two waves are coming, so hold your ground!")],
        "ridge": [(T, "The Comet Donuts on the ridge call down meteor showers. Stay out of the red circles!")],
    },
    "galactic3": {
        "intro": [(T, "Brrr! This whole comet is frozen solid, and so is the bridge."),
                  (T, "Four heat crystals are hidden in the ice maze. Find them and the lagoon thaws."), (U, "Who hides crystals in a maze?"),
                  (T, "Comet Donuts. They're very dramatic.")],
        "lagoon": [(T, "The lagoon's freezing over with you on it! Hang on for 40 seconds until I can warm it up!")],
        "vanilla": [(T, "That Stardust Vanilla fires a laser beam. Wait for the red line, then dodge!")],
    },
    "galactic4": {
        "intro": [(T, "The Nebula Noodle Cloud! The jelly built a reactor in the middle of it."),
                  (T, "Clear the ring first. Then we'll work out how to switch the reactor off."), (U, "Noodles in space. Sure, why not.")],
        "crystals": [(T, "Power crystals on both side clouds are feeding the reactor. Smash all four!")],
        "core": [(T, "The core's sealed you in! Hold it until the last jelly goes down!")],
    },
    "galactic5": {
        "intro": [(T, "This is it, the Big Cheese's moon. He and the Jelly Queen are running everything from the crater."),
                  (T, "Their satellites hide the crater bridge. Clear the hub and we'll knock them out of line."),
                  (U, "Let's go cut the cheese.")],
        "dishes": [(T, "There's a switch in every satellite. Stand on all three dishes to realign them!")],
        "bosses": [(T, "BOTH of them at once! The Queen summons more jelly and the Big Cheese can leap across the crater!"),
                   (U, "I'll take the cheese. Then the queen. Then a nap.")],
    },
    "era1": {
        "intro": [(T, "My time portal dropped you in the Stone Age! The Rock Donut has stolen a time shard."),
                  (T, "Without it we can't jump to the next era. The way to its pit is hidden."), (U, "Hidden how?"),
                  (T, "Fire stones. Three of them, somewhere in that boulder maze.")],
        "stones": [(T, "Watch the Pebble Holes. They explode when you pop them, so step out of the red ring!")],
        "rock": [(T, "The Rock Donut! It drops rocks from the sky and shakes the ground. Watch for red circles!")],
    },
    "era2": {
        "intro": [(T, "Ancient Egypt! The Pharaoh Donut has sealed himself inside his pyramid with a time shard."),
                  (T, "Clear the courtyard, then break the four tomb seals."), (U, "Do mummies count as leftovers?")],
        "seals": [(T, "Every tomb locks behind you. The mummies throw bandages to reel you in, so keep moving!")],
        "pharaoh": [(T, "The Pharaoh! He summons mummies and fires curse beams. And he can rewrap himself once, so don't let up!")],
    },
    "era3": {
        "intro": [(T, "Medieval times! Sir Sprinkles has locked himself in his castle with a time shard."),
                  (T, "First the drawbridge. Smash that winch on the riverbank!"), (U, "Storming a castle. I've always wanted to do this.")],
        "yard": [(T, "The courtyard's slammed shut! Take out the defenders, then the towers will open.")],
        "keep": [(T, "The Royal Guard holds the keep. The Princess will call in more squires, so get her first!")],
        "knight": [(T, "Sir Sprinkles! When he lowers his lance he charges in a straight line. Get out of the way!")],
    },
    "era4": {
        "intro": [(T, "The Wild West! The Cowboy Donut's gang robbed the Donut Gulch bank."),
                  (T, "Win the brawl in the street, then track down the stolen gold."), (U, "This town ain't big enough for the both of us.")],
        "gold": [(T, "Three bags of gold: one in the saloon, one at the bank, one up the street. Lasso Holes will try to rope you!")],
        "cowboy": [(T, "Showdown! The Cowboy Donut ropes you in, then quick-draws. Keep moving and dodge the red lines!")],
    },
    "era5": {
        "intro": [(T, "The far future! Cyber Donut 3000 has taken over the whole station."),
                  (T, "Shut down the laser grid first. Those droids are packing lasers."), (U, "Beep boop. Punch time.")],
        "servers": [(T, "Two server cores are keeping the reactor bridge offline. Wreck them both!")],
        "reactor": [(T, "MELTDOWN! The reactor's locked. Hold on for 45 seconds while I vent it!")],
        "cyber": [(T, "Cyber Donut 3000! Lasers, drones, orbital strikes, shields... and it can reboot itself!"),
                  (U, "Have you tried turning it off and punching it again?")],
    },
    "finale": {
        "intro": [(T, "The Time Rift! Every donut boss in history has joined forces in there."),
                  (T, "Five time anchors are holding the rift open, one in each era island around the hub."),
                  (T, "Smash them all and I can open a bridge into the rift."), (U, "Every boss, at the same time? Cool cool cool.")],
        "anchors": [(T, "Every era island locks you in with its elite donuts. Smash the anchor, then fight your way out!")],
        "final": [(T, "THIS IS IT! Five waves, and they can all rewind time! The Rock Donut, the Pharaoh, Sir Sprinkles, the Cowboy, the Cyber Donut, the Big Cheese AND the Jelly Queen!"),
                  (U, "...I'm going to need a bigger snack.")],
        "sealed": [(T, "You did it! Grab the Time Donut to seal the rift forever!")],
    },
}
# ---- 2.2: new places, weapons, traps and bosses in every era ----
BEATS["era1"].update({
    "intro": [(T, "My time portal dropped you in the Stone Age! The Rock Donut has stolen a time shard."),
              (T, "You can't fight a rock with a vegetable. Grab that Boulder Drumstick!"), (U, "A club made of chicken. History was amazing."),
              (T, "It has a special attack, too. Tap the button on the right when it's ready.")],
    "vents": [(T, "Lava vents! Orange rings show which ones are about to blow. Light both signal fires to open the pit.")],
    "rock": [(T, "The Rock Donut! It cracks the ground, rolls like a boulder, and gets meaner as its health drops!")],
})
BEATS["era2"].update({
    "intro": [(T, "Ancient Egypt! The Pharaoh Donut has sealed himself inside his pyramid with a time shard."),
              (T, "Clear the courtyard, then take the Golden Baguette off the altar."), (U, "Is it cursed?"), (T, "Only slightly stale.")],
    "seals": [(T, "Light the sun brazier in every tomb. Watch for Cobra Crullers, they dig under the sand and pop up beneath you!")],
    "blades": [(T, "The Hall of Blades! Half the spikes pop up at a time. Watch the rings and step through the gaps.")],
    "pharaoh": [(T, "The Pharaoh! He sweeps the room with his gaze and throws sandstorms. And he can rewrap himself once!")],
})
BEATS["era3"].update({
    "intro": [(T, "Medieval times! Sir Sprinkles has locked himself in his castle with a time shard."),
              (T, "Take the Candy Cane Lance. Its special is a full-speed charge!"), (U, "Storming a castle. I've always wanted to do this.")],
    "field": [(T, "They're launching catapults at you! Keep moving, and smash the winch to drop the drawbridge!")],
    "dragon": [(T, "That's a DRAGON DONUT. When you see a cone of rings, get behind it before it breathes!"), (U, "Glazed AND fire-breathing. Unfair.")],
    "knight": [(T, "Sir Sprinkles! He charges, cracks the ground and rallies his squires. Use your lance!")],
})
BEATS["era4"].update({
    "intro": [(T, "The Wild West! The Cowboy Donut's gang robbed the Donut Gulch bank."),
              (T, "Win the brawl, then grab the Dynamite Churros they keep in the saloon."), (U, "This town ain't big enough for the both of us.")],
    "bells": [(T, "The mine's shut. Ring the bell at the church and the one on Main Street to get it open!")],
    "cowboy": [(T, "Showdown! He ropes you in, tosses dynamite and calls in the mine carts. Dodge the red lines!")],
})
BEATS["era5"].update({
    "intro": [(T, "The far future! Cyber Donut 3000 has taken over the whole station."),
              (T, "Shut down the laser grid and I'll beam you a Plasma Whisk."), (U, "Beep boop. Whisk time.")],
    "servers": [(T, "Two server cores are keeping the reactor bridge offline. Wreck them, then hack the terminals!")],
    "hangar": [(T, "Laser turrets! Keep turning with the beam. And if you see four of the same donut, three are holograms!")],
    "cyber": [(T, "Cyber Donut 3000! Sweeping lasers, drones, orbital strikes, and the arena has a laser of its own!"),
              (U, "Have you tried turning it off and punching it again?")],
})
BEATS["finale"].update({
    "intro": [(T, "The Time Rift! Every donut boss in history has joined forces in there."),
              (T, "Take the Time Rolling Pin. It can freeze every donut around you!"),
              (T, "Then smash the five time anchors, one in each era island."), (U, "Every boss, at the same time? Cool cool cool.")],
    "anchors": [(T, "Every era island locks you in with its elite donuts and its traps. Watch out for Time Reapers, they slow you down!")],
})
_HINTS.update({
    "era1": "Pick up the drumstick, hunt the sabertooths, then find the fire stones. Mind the rolling boulders!",
    "era2": "Take the baguette, light a brazier in every tomb, then cross the Hall of Blades to the Pharaoh.",
    "era3": "Grab the lance, smash the winch, raise your banners, slay the dragon. Busy day.",
    "era4": "Win the brawl, steal the dynamite, get the gold back and ring both bells to open the mine.",
    "era5": "Shut down the grid, hack the servers, hold the reactor and get through the laser hangar.",
    "finale": "Five eras, five time anchors, and every boss in history waiting in the rift. This is the big one.",
})
for _l in LEVELS:
    _first = next((k for k in _l["dialogue"] if "NPC" in k), None)
    if _first:
        _l["dialogue"][_first][1] = (0, _HINTS[_l["id"]])
for _l in LEVELS:
    _l["beats"] = BEATS.get(_l["id"], {})
