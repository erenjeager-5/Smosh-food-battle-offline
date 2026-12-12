"""Hand-designed quests for every Space & Time level (written to Assets/Mods/SpaceTime/layouts.json).

Each level is a set of floating islands joined by bridges. Units are metres; +z is "up" the screen.

A level is a QUEST: a chain of objectives shown on the HUD (FBQuest). Finishing an objective opens the
links it names, plays its story beat and moves on; Tickputt's portal only appears once every objective
is done. Objective kinds:

  reach     get to an island (or a point)          kill      beat the enemies on islands / a boss
  plates    stand on every switch                  pickups   collect every item
  crystals  smash every crystal                    arena     an island locks you in until its waves are beaten
                                                              (survive=N: hold out for N seconds instead)
  talk      walk up to an NPC and hear them out

Links (bridges between islands):
  gate=""        open from the start
  gate="quest"   shut until an objective opens it (hidden=True: the bridge itself is missing until then)
  side puzzles that open on their own (for the optional star islands):
  gate="plate"   stand on the switch at pts     gate="timed"  switch holds the gate open; `time` s after you leave
  gate="hidden"  switch hidden under grass      gate="crystals" smash the crystals at pts

Enemies get new moves with L.ability(enemy, kind, ...): Dash, Leap, Meteors, Shockwave, Blink, Lasso, Beam,
Summon, Split, Explode, Shield, Slime, Rewind (see FBAbility.cs) and the era moves in FBAbilityEras.cs. Every attack is telegraphed with a red ring.

Run:  python layouts.py   (make_levels.py and FBLevelGen use the JSON)
"""
import json
import os
import zlib

PORT = os.environ.get("FB_PORT") or os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(PORT, "ripped", "ExportedProject", "Assets", "Mods", "SpaceTime", "layouts.json")

KINDS = {"reach": 0, "kill": 1, "plates": 2, "pickups": 3, "crystals": 4, "arena": 5, "talk": 6}
ABILITIES = ["Dash", "Leap", "Meteors", "Shockwave", "Blink", "Lasso", "Beam", "Summon", "Split", "Explode",
             "Shield", "Slime", "Rewind",
             # Donut Time Warp moves (FBAbilityEras.cs)
             "Roll", "Fissure", "Burrow", "Tornado", "Bombs", "Sweep", "Breath", "Clones", "Rally", "TimeSlow"]
TRAPS = ["Roller", "Geyser", "Rain", "Laser"]                                             # FBHazard.Kind
WEAPONS = ["Drumstick", "Baguette", "CandyLance", "Dynamite", "Whisk", "RollingPin"]      # FBWeapon.Kind
COSTUMES = {}


class Level:
    def __init__(self, id, light, hp=1.0, dmg=1.0, seed=0, era=""):
        self.d = {"id": id, "sky": "", "era": era, "light": light, "hp": hp, "dmg": dmg, "seed": seed or zlib.crc32(id.encode()) % 99991,
                  "start": 0, "end": 0, "rooms": [], "links": [], "walls": [], "things": [], "bosses": [],
                  "questName": "", "intro": "", "steps": [], "abilities": [],
                  "variants": [], "hazards": [], "phases": [],
                  "costumes": [{"enemy": k, "kind": v} for k, v in COSTUMES.items()] if era else []}
        self.names = {}

    def room(self, name, x, z, w, d=None, disc=False, enemies=(), wave2=(), wave3=(), wave4=(), wave5=(), lock=False, survive=0, floor=0):
        self.names[name] = len(self.d["rooms"])
        self.d["rooms"].append({"name": name, "x": x, "z": z, "w": w, "d": d or w, "disc": int(disc),
                                "lockIn": int(lock), "survive": survive, "floor": floor, "enemies": list(enemies),
                                "wave2": list(wave2), "wave3": list(wave3),
                                "wave4": list(wave4), "wave5": list(wave5)})
        return self

    def link(self, a, b, gate="", pts=(), time=0, width=4, hidden=False):
        self.d["links"].append({"name": a + ">" + b, "a": self.names[a], "b": self.names[b], "gate": gate,
                                "pts": [float(v) for v in pts], "time": time, "width": width, "hidden": int(hidden),
                                "rooms": []})
        return self

    def wall(self, x1, z1, x2, z2, t=1.4, h=2.4):
        self.d["walls"].append({"x1": x1, "z1": z1, "x2": x2, "z2": z2, "t": t, "h": h})
        return self

    def thing(self, kind, x, z, bit=0, rot=0):
        self.d["things"].append({"kind": kind, "x": x, "z": z, "bit": bit, "rot": rot})
        return self

    def boss(self, id, moves, hp=1.0, dmg=1.0, speed=1.0, armor=0.0):
        self.d["bosses"].append({"id": id, "moves": moves, "hp": hp, "dmg": dmg, "speed": speed, "armor": armor})
        return self

    # A new enemy made out of one the level already has: own name, size, strength, colour and costume.
    def variant(self, id, name, base, costume, tint="", scale=1.0, hp=1.0, dmg=1.0, speed=1.0):
        self.d["variants"].append({"id": id, "name": name, "from": base, "costume": costume, "tint": tint,
                                   "scale": scale, "hp": hp, "dmg": dmg, "speed": speed})
        return self

    # Trap (FBHazard). With boss=... it stays off until that boss drops to two thirds health.
    def trap(self, kind, visual, pts, period=4.0, speed=10.0, radius=1.4, area=8.0, offset=0.0, damage=0.12, boss=""):
        self.d["hazards"].append({"kind": TRAPS.index(kind), "visual": visual, "pts": [float(v) for v in pts], "period": period,
                                  "speed": speed, "radius": radius, "area": area, "offset": offset, "damage": damage, "boss": boss})
        return self

    # Boss health bar, plus what it shouts at two thirds and one third health.
    def phase(self, enemy, title, *shouts):
        self.d["phases"].append({"enemy": enemy, "title": title, "shouts": list(shouts)})
        return self

    def quest(self, name, intro=""):
        self.d["questName"], self.d["intro"] = name, intro
        return self

    def step(self, kind, text, target="", pts=(), radius=0, dlg="", done="", opens=(), weapon="", style=""):
        for o in opens:
            assert any(l["name"] == o for l in self.d["links"]), "%s: no link %s" % (self.d["id"], o)
        for t in target.split(","):
            if t.startswith("room:"):
                assert t[5:] in self.names, "%s: no room %s" % (self.d["id"], t)
        self.d["steps"].append({"kind": KINDS[kind], "text": text, "target": target, "pts": [float(v) for v in pts],
                                "radius": radius, "dlg": dlg, "done": done, "opens": list(opens),
                                "weapon": WEAPONS.index(weapon) if weapon else -1, "style": style})
        return self

    def ability(self, enemy, kind, cooldown=7.0, range=9.0, damage=1.5, radius=2.5, count=3, template="", shout=""):
        assert kind in ABILITIES, kind
        self.d["abilities"].append({"enemy": enemy, "kind": ABILITIES.index(kind), "cooldown": cooldown,
                                    "range": range, "damage": damage, "radius": radius, "count": count,
                                    "template": template, "shout": shout})
        return self

    def ends(self, start, end):
        self.d["start"], self.d["end"] = self.names[start], self.names[end]
        for l in self.d["links"]:
            if l["gate"] == "quest":
                assert any(l["name"] in s["opens"] for s in self.d["steps"]), "%s: %s never opens" % (self.d["id"], l["name"])
        return self.d


LEVELS = []

# ------------------------------------------------------------------ GALACTIC GRUB
# 1. Moon Cheese Crater - rescue Ian's Mom from the jelly moon base. Teaches every objective type gently.
L = Level("galactic1", "0.85,0.8,1.0")
L.room("landing", 0, 0, 18, disc=True)
L.room("crater", 0, 28, 22, 18, enemies=["st_alienJelly:4"])
L.room("cheese", 30, 28, 20, disc=True, enemies=["st_moonCheese:1", "st_alienJelly:2", "st_meatball:1"])
L.room("rim", 30, 58, 20, 16, lock=True, enemies=["st_alienJelly:3", "st_meatball:2"],
       wave2=["st_moonCheese:1", "st_alienJelly:2"])
L.room("summit", 0, 58, 16, disc=True)
L.room("starA", -28, 28, 10, disc=True)
L.room("starB", 58, 58, 10, disc=True)
L.link("landing", "crater", "quest", hidden=True)
L.link("crater", "cheese", "quest", hidden=True)
L.link("cheese", "rim", "quest")
L.link("rim", "summit", "quest", hidden=True)
L.link("crater", "starA", "crystals", pts=[-6, 33, -6, 23], hidden=True)
L.link("rim", "starB", "timed", pts=[37, 52], time=8)
L.thing("star", -28, 28, bit=1).thing("star", 58, 58, bit=2)
L.thing("chest", 36, 22).thing("grass", 5, 33).thing("rare", 0, 62)
L.quest("Rescue Ian's Mom", intro="intro")
L.step("plates", "Step on the moon switch to beam in a bridge", pts=[4, 5], opens=["landing>crater"])
L.step("kill", "Clear the crater of Alien Jelly", "room:crater", opens=["crater>cheese"], dlg="jelly")
L.step("pickups", "Collect 3 moon rocks to power the beam", pts=[24, 22, 37, 31, 27, 36], opens=["cheese>rim"])
L.step("arena", "Survive the jelly ambush on the crater rim", "room:rim", dlg="ambush")
L.step("plates", "Power both beacons on the rim", pts=[36, 63, 24, 53], opens=["rim>summit"])
L.step("reach", "Reach the summit and find Ian's Mom", "room:summit", dlg="rescued")
L.ability("st_moonCheese", "Leap", cooldown=8, radius=2.6, shout="Moon Cheese leaps!")
L.ability("st_meatball", "Dash", cooldown=9)
L.ability("st_alienJelly", "Split", count=2)
LEVELS.append(L.ends("landing", "summit"))

# 2. Meatball Mars - airlock races and a dust-bowl siege.
L = Level("galactic2", "1.0,0.72,0.6", hp=1.05)
L.room("base", 0, 0, 16, 16)
L.room("canyon", 0, 26, 12, 22, enemies=["st_meatball:3"])
L.room("bowl", 0, 58, 24, disc=True, lock=True, enemies=["st_meatball:3", "st_comet:2"],
       wave2=["st_moonCheese:2", "st_meatball:2", "st_alienJelly:3"])
L.room("airlock", 30, 58, 16, 12, enemies=["st_alienJelly:3"])
L.room("ridge", 56, 58, 16, 16, enemies=["st_comet:2", "st_meatball:2"])
L.room("summit", 56, 86, 16, disc=True)
L.room("starA", -28, 58, 9, disc=True)
L.room("starB", 56, 32, 9, disc=True)
L.link("base", "canyon", "timed", pts=[0, 4], time=8)
L.link("canyon", "bowl", "quest")
L.link("bowl", "airlock")
L.link("airlock", "ridge", "quest")
L.link("ridge", "summit", "quest", hidden=True)
L.link("bowl", "starA", "timed", pts=[-4, 52], time=7)
L.link("ridge", "starB", "hidden", pts=[61, 63], hidden=True)
L.thing("star", -28, 58, bit=1).thing("star", 56, 32, bit=2)
L.thing("boulder", -6, 64).thing("boulder", 7, 52).thing("chest", 34, 62).thing("rare", 56, 90)
L.quest("The Meatball Menace", intro="intro")
L.step("reach", "Hit the switch and race through the airlock", "room:canyon")
L.step("kill", "Smash the meatballs in the canyon", "room:canyon", opens=["canyon>bowl"])
L.step("arena", "Hold the Dust Bowl against two waves", "room:bowl", dlg="siege")
L.step("crystals", "Smash the 3 meteor rocks jamming the airlock", pts=[25, 55, 35, 61, 30, 62], opens=["airlock>ridge"])
L.step("kill", "Beat the Comet Donuts on the ridge", "room:ridge", opens=["ridge>summit"], dlg="ridge")
L.step("reach", "Climb to the summit", "room:summit")
L.ability("st_meatball", "Dash", cooldown=7)
L.ability("st_comet", "Meteors", cooldown=9, count=3, radius=2.0, shout="Meteor shower!")
L.ability("st_moonCheese", "Leap", cooldown=8)
L.ability("st_alienJelly", "Split", count=2)
LEVELS.append(L.ends("base", "summit"))

# 3. Comet Freeze - heat crystals in an ice maze, a frozen lagoon to survive, thaw switches.
L = Level("galactic3", "0.7,0.88,1.0", hp=1.1)
L.room("start", 0, 0, 16, disc=True)
L.room("maze", 0, 32, 30, 26, enemies=["st_comet:2", "st_spaceJelly:2", "st_alienJelly:2"])
L.wall(-15, 25, 7, 25).wall(-7, 32, 15, 32).wall(-15, 39, 7, 39)
L.room("lagoon", 0, 66, 22, disc=True, lock=True, survive=40, enemies=["st_alienJelly:3", "st_comet:1"],
       wave2=["st_spaceJelly:2", "st_alienJelly:2"], wave3=["st_comet:2", "st_meatball:1"])
L.room("gallery", 32, 66, 16, 20, enemies=["st_starVanilla:1", "st_spaceJelly:2", "st_meatball:2"])
L.room("summit", 32, 96, 16, disc=True)
L.room("starA", -30, 66, 9, disc=True)
L.room("starB", 62, 66, 9, disc=True)
L.link("start", "maze")
L.link("maze", "lagoon", "quest")
L.link("lagoon", "gallery", "quest", hidden=True)
L.link("gallery", "summit", "quest")
L.link("lagoon", "starA", "crystals", pts=[-8, 62, -8, 70], hidden=True)
L.link("gallery", "starB", "timed", pts=[37, 58], time=7)
L.thing("star", -30, 66, bit=1).thing("star", 62, 66, bit=2)
L.thing("chest", 12, 28).thing("chest", -12, 36).thing("rare", 32, 100)
L.quest("Thaw the Comet", intro="intro")
L.step("pickups", "Find 4 heat crystals in the ice maze", pts=[-12, 21, 12, 29, -12, 36, 12, 43], opens=["maze>lagoon"])
L.step("arena", "Survive the frozen lagoon for 40 seconds", "room:lagoon", dlg="lagoon")
L.step("plates", "Press both thaw switches", pts=[5, 60, -5, 72], opens=["lagoon>gallery"])
L.step("kill", "Defeat the Stardust Vanilla and its guards", "room:gallery", opens=["gallery>summit"], dlg="vanilla")
L.step("reach", "Reach the comet's tail", "room:summit")
L.ability("st_comet", "Slime", cooldown=10)
L.ability("st_comet", "Dash", cooldown=8)
L.ability("st_spaceJelly", "Blink", cooldown=8)
L.ability("st_starVanilla", "Beam", cooldown=6, range=12, shout="Stardust Vanilla charges a beam!")
L.ability("st_starVanilla", "Shield", cooldown=11)
L.ability("st_alienJelly", "Split", count=2)
LEVELS.append(L.ends("start", "summit"))

# 4. Nebula Noodles - a nebula ring, power crystals on two side clouds, a reactor core to hold.
L = Level("galactic4", "0.95,0.65,1.0", hp=1.15, dmg=1.05)
L.room("start", 0, 0, 14, disc=True)
L.room("ring", 0, 32, 28, disc=True, enemies=["st_alienJelly:4", "st_spaceJelly:2"],
       wave2=["st_comet:2", "st_meatball:2"])
L.room("west", -34, 32, 14, 14, enemies=["st_spaceJelly:2", "st_alienJelly:2"])
L.room("east", 34, 32, 14, 14, enemies=["st_comet:2", "st_moonCheese:1"])
L.room("core", 0, 66, 20, disc=True, lock=True, enemies=["st_starVanilla:2", "st_meatball:2"],
       wave2=["st_spaceJelly:3", "st_alienJelly:3"])
L.room("summit", 0, 94, 14, disc=True)
L.room("starA", -34, 62, 9, disc=True)
L.room("starB", 34, 62, 9, disc=True)
L.link("start", "ring")
L.link("ring", "west", "quest")
L.link("ring", "east", "quest")
L.link("ring", "core", "quest", hidden=True)
L.link("core", "summit", "quest")
L.link("west", "starA", "crystals", pts=[-38, 28, -30, 36], hidden=True)
L.link("east", "starB", "timed", pts=[38, 28], time=7)
L.thing("star", -34, 62, bit=1).thing("star", 34, 62, bit=2)
L.thing("chest", -38, 36).thing("chest", 30, 28).thing("rare", 0, 98)
L.quest("Noodles in the Nebula", intro="intro")
L.step("arena", "Clear the nebula ring", "room:ring", opens=["ring>west", "ring>east"])
L.step("crystals", "Smash the 4 power crystals on the side clouds", pts=[-35, 28, -31, 36, 35, 28, 31, 36],
       opens=["ring>core"], dlg="crystals")
L.step("arena", "Hold the reactor core", "room:core", dlg="core")
L.step("pickups", "Grab the Nebula Core", pts=[0, 70], opens=["core>summit"])
L.step("reach", "Escape to the summit", "room:summit")
L.ability("st_spaceJelly", "Blink", cooldown=7)
L.ability("st_comet", "Meteors", cooldown=9, count=3)
L.ability("st_starVanilla", "Beam", cooldown=6, range=12)
L.ability("st_moonCheese", "Leap", cooldown=7)
L.ability("st_meatball", "Dash", cooldown=7)
L.ability("st_alienJelly", "Split", count=2)
LEVELS.append(L.ends("start", "summit"))

# 5. The Big Cheese - realign three satellite dishes, then the Jelly Queen and the Big Cheese together.
L = Level("galactic5", "0.9,0.85,0.7", hp=1.2, dmg=1.1)
L.room("start", 0, 0, 14, disc=True)
L.room("hub", 0, 30, 18, disc=True, enemies=["st_alienJelly:3", "st_comet:1"])
L.room("satW", -30, 30, 14, disc=True, enemies=["st_meteorBar:1", "st_alienJelly:2"])
L.room("satNW", -26, 58, 14, disc=True, enemies=["st_meatball:2", "st_comet:2"])
L.room("satE", 30, 30, 14, disc=True, enemies=["st_meatball:2", "st_alienJelly:3"], wave2=["st_meteorBar:1"])
L.room("crater", 0, 74, 28, disc=True, lock=True, enemies=["st_jellyQueen:1", "st_bigCheese:1"],
       wave2=["st_meteorBar:1", "st_comet:2", "st_alienJelly:3"])
L.room("summit", 0, 104, 14, disc=True)
L.room("starB", 34, 74, 9, disc=True)
L.link("start", "hub")
L.link("hub", "satW", "quest")
L.link("hub", "satE", "quest")
L.link("satW", "satNW")
L.link("hub", "crater", "quest", hidden=True)
L.link("crater", "summit", "quest")
L.link("satE", "starB", "crystals", pts=[26, 26, 34, 26, 30, 35], hidden=True)
L.thing("star", -26, 62, bit=1).thing("star", 34, 74, bit=2)
L.thing("chest", 30, 34).thing("rare", 0, 108).thing("grass", -4, 34)
L.quest("The Big Cheese", intro="intro")
L.step("kill", "Clear the satellite hub", "room:hub", opens=["hub>satW", "hub>satE"])
L.step("plates", "Realign all 3 satellite dishes", pts=[-33, 26, 33, 26, -26, 62], opens=["hub>crater"], dlg="dishes")
L.step("arena", "Defeat the Jelly Queen and the Big Cheese", "room:crater", dlg="bosses")
L.step("pickups", "Take back the stolen Moon Cheese", pts=[0, 80], opens=["crater>summit"])
L.step("reach", "Reach the summit", "room:summit")
L.ability("st_jellyQueen", "Summon", cooldown=11, count=2, template="st_alienJelly", shout="Jelly Queen: Rise, my jellies!")
L.ability("st_jellyQueen", "Slime", cooldown=8)
L.ability("st_jellyQueen", "Blink", cooldown=9)
L.ability("st_bigCheese", "Leap", cooldown=7, radius=3.5, damage=1.8, shout="The Big Cheese leaps!")
L.ability("st_bigCheese", "Shockwave", cooldown=9, radius=4.0)
L.ability("st_bigCheese", "Rewind", shout="The Big Cheese is melting back together!")
L.ability("st_meteorBar", "Meteors", cooldown=8, count=4)
L.ability("st_comet", "Dash", cooldown=8)
L.ability("st_meatball", "Dash", cooldown=8)
L.ability("st_alienJelly", "Split", count=2)
LEVELS.append(L.ends("start", "summit"))

# ------------------------------------------------------------------ DONUT TIME WARP
# Every era has its own floor, scenery, traps, two new enemies, a weapon to find and a boss with three phases.

# What the donuts wear (costumes are drawn in FBEraArt.cs).
COSTUMES = {
    "st_caveDonut": "bone", "st_mammothBerry": "tusks", "st_rockDonut": "rockcrown",
    "st_scarabHole": "horns", "st_mummyDonut": "wraps", "st_sphinxCream": "nemes", "st_pharaoh": "nemes",
    "st_squireHole": "helmet", "st_royalCream": "crown", "st_jesterJelly": "jester", "st_princessDonut": "conehat",
    "st_royalVanilla": "crown", "st_chocoCrusader": "helmet", "st_knight": "knight",
    "st_lassoHole": "cowboy", "st_sheriffCream": "sheriff", "st_banditDonut": "bandit", "st_outlawChoco": "bandit",
    "st_cowboy": "cowboy", "st_byteHole": "visor", "st_droidDonut": "antenna", "st_chromeBar": "chrome",
    "st_mechaMint": "antenna", "st_plasmaDonut": "visor", "st_cyber": "cyber", "st_outlawBar": "bandit",
}

# 6. Stone Age - grab a stone club, hunt sabertooths, dodge boulders in the maze, cross the lava vents, beat the Rock Donut.
L = Level("era1", "1.0,0.85,0.65", hp=1.2, dmg=1.1, era="stone")
L.variant("st_sabertooth", "Sabertooth Cruller", "st_caveDonut", "sabertooth", tint="1.0,0.72,0.42", scale=1.15, hp=1.2, speed=1.3)
L.variant("st_volcano", "Volcano Donut", "st_mammothBerry", "volcano", tint="0.75,0.42,0.40", scale=1.2, hp=1.5, speed=0.8)
L.room("cave", 0, 0, 14, disc=True)
L.room("hunt", 0, 26, 24, 18, floor=2, enemies=["st_sabertooth:2", "st_pebbleHole:4"])
L.room("maze", 0, 66, 44, 40, enemies=["st_caveDonut:3", "st_pebbleHole:4", "st_tarJelly:2", "st_mammothBerry:1", "st_volcano:1"])
L.wall(-22, 55, 14, 55).wall(-14, 65, 22, 65).wall(-22, 75, 14, 75).wall(-6, 79, -6, 86, t=1.2)
L.room("vents", 0, 104, 12, 22, floor=3, enemies=["st_volcano:1", "st_pebbleHole:3"])
L.room("pit", 0, 136, 26, disc=True, floor=1, lock=True, enemies=["st_rockDonut:1"],
       wave2=["st_sabertooth:2", "st_pebbleHole:4"])
L.room("exit", 0, 164, 14, disc=True, floor=2)
L.room("starA", 34, 66, 9, disc=True)
L.link("cave", "hunt", "quest", hidden=True)
L.link("hunt", "maze", "quest")
L.link("maze", "vents", "quest", hidden=True)
L.link("vents", "pit", "quest")
L.link("pit", "exit", "quest")
L.link("maze", "starA", "crystals", pts=[18, 68, 18, 72], hidden=True)
L.thing("star", 34, 66, bit=1).thing("star", 18, 81, bit=2)
L.thing("chest", 18, 50).thing("chest", -18, 60).thing("rare", 0, 168)
L.thing("grass", -12, 50).thing("grass", 10, 61).thing("grass", -12, 80)
L.trap("Roller", "boulder", [-20, 60, 20, 60], period=4, speed=10, radius=1.5)
L.trap("Roller", "boulder", [20, 70, -20, 70], period=5, speed=11, radius=1.5, offset=3)
L.trap("Geyser", "lava", [x for z in (97, 101, 105, 109) for x0 in (-3.6, 0, 3.6) for x in (x0, z)], period=1.6, radius=1.3)
L.trap("Rain", "rock", [0, 136], period=4, radius=1.6, area=10, boss="st_rockDonut")
L.quest("Fire and Stone", intro="intro")
L.step("pickups", "Grab the Boulder Drumstick", pts=[0, 4], weapon="Drumstick", opens=["cave>hunt"], done="You're armed! Try its special attack.")
L.step("kill", "Hunt the Sabertooth Crullers", "room:hunt", opens=["hunt>maze"])
L.step("pickups", "Find the 3 fire stones hidden in the maze", pts=[-18, 50, 18, 60, -18, 80], dlg="stones")
L.step("kill", "Hunt down the Mammoth Berry", "boss:st_mammothBerry", opens=["maze>vents"])
L.step("plates", "Light both signal fires on the lava path", pts=[-4, 99, 4, 108], style="beacon", opens=["vents>pit"], dlg="vents")
L.step("arena", "Defeat the Rock Donut", "room:pit", dlg="rock")
L.step("pickups", "Take the Rock Donut's time shard", pts=[0, 140], opens=["pit>exit"])
L.step("reach", "Leave the Stone Age", "room:exit")
L.boss("st_rockDonut", "melee,jump,radial", hp=2.2, speed=0.6, armor=0.25)
L.phase("st_rockDonut", "ROCK DONUT", "Rock Donut: SKY ROCKS! SKY ROCKS!", "Rock Donut: ROCK... AND... ROLL!")
L.ability("st_rockDonut", "Fissure", cooldown=7, range=12, shout="The Rock Donut splits the ground!")
L.ability("st_rockDonut", "Roll", cooldown=11, count=3, damage=1.8, shout="Rock Donut: ROCK AND ROLL!")
L.ability("st_rockDonut", "Meteors", cooldown=10, count=4, radius=2.2)
L.ability("st_rockDonut", "Rewind", shout="The Rock Donut patches itself up with clay!")
L.ability("st_mammothBerry", "Dash", cooldown=6, damage=1.8, shout="The Mammoth Berry stampedes!")
L.ability("st_mammothBerry", "Shockwave", cooldown=9, radius=3.2)
L.ability("st_sabertooth", "Leap", cooldown=6, damage=1.6)
L.ability("st_sabertooth", "Roll", cooldown=10, count=1)
L.ability("st_volcano", "Breath", cooldown=8, range=6.5, shout="The Volcano Donut erupts!")
L.ability("st_volcano", "Fissure", cooldown=11, range=9)
L.ability("st_caveDonut", "Leap", cooldown=9)
L.ability("st_tarJelly", "Slime", cooldown=8)
L.ability("st_pebbleHole", "Explode", radius=1.8, damage=0.8)
LEVELS.append(L.ends("cave", "exit"))

# 7. Ancient Egypt - four cursed tombs, the Hall of Blades, then the Pharaoh.
L = Level("era2", "1.0,0.88,0.6", hp=1.25, dmg=1.15, era="egypt")
L.variant("st_cobra", "Cobra Cruller", "st_mummyDonut", "cobra", tint="0.45,0.95,0.70", scale=1.1, hp=1.2, speed=1.15)
L.variant("st_genie", "Sandstorm Genie", "st_sphinxCream", "genie", tint="0.75,0.70,1.0", scale=1.1, hp=1.4)
L.room("gate", 0, 0, 14, disc=True)
L.room("court", 0, 36, 26, 26, floor=2, enemies=["st_scarabHole:4", "st_mummyDonut:2", "st_cobra:1"])
L.room("nw", -32, 62, 14, disc=True, floor=3, lock=True, enemies=["st_mummyDonut:2", "st_genie:1"])
L.room("ne", 32, 62, 14, disc=True, floor=3, lock=True, enemies=["st_cobra:2", "st_nileJelly:1", "st_scarabHole:2"])
L.room("sw", -32, 10, 14, disc=True, floor=3, lock=True, enemies=["st_sphinxCream:1", "st_scarabHole:3"])
L.room("se", 32, 10, 14, disc=True, floor=3, lock=True, enemies=["st_mummyDonut:2", "st_sandVanilla:1"])
L.room("hall", 0, 67, 10, 24, floor=2)
L.room("sanctum", 0, 98, 26, disc=True, floor=2, lock=True, enemies=["st_pharaoh:1"],
       wave2=["st_mummyDonut:2", "st_cobra:2", "st_scarabHole:3"])
L.room("exit", 0, 127, 14, disc=True)
L.room("starB", 62, 36, 9, disc=True)
L.link("gate", "court")
L.link("court", "nw", "quest").link("court", "ne", "quest").link("court", "sw", "quest").link("court", "se", "quest")
L.link("court", "hall", "quest", hidden=True)
L.link("hall", "sanctum", "quest")
L.link("sanctum", "exit", "quest")
L.link("se", "starB", "crystals", pts=[28, 6, 36, 6], hidden=True)
L.thing("star", 30, 58, bit=1).thing("star", 62, 36, bit=2)
L.thing("chest", -30, 14).thing("rare", 0, 131)
L.trap("Geyser", "spikes", [x for z in (59, 63, 67, 71) for x0 in (-3.2, 0, 3.2) for x in (x0, z)], period=1.2, radius=1.3)
L.trap("Geyser", "spikes", [-7, 98, 0, 105, 7, 98, 0, 91], period=2.5, radius=1.5, boss="st_pharaoh")
L.quest("Curse of the Pharaoh", intro="intro")
L.step("kill", "Clear the temple courtyard", "room:court")
L.step("pickups", "Take the Golden Baguette from the altar", pts=[0, 36], weapon="Baguette",
       opens=["court>nw", "court>ne", "court>sw", "court>se"], done="The tombs are open!")
L.step("plates", "Light the sun brazier in all 4 tombs", pts=[-35, 63, 35, 63, -35, 7, 35, 7], style="beacon",
       opens=["court>hall"], dlg="seals")
L.step("reach", "Cross the Hall of Blades", pts=[0, 77], radius=2.5, opens=["hall>sanctum"], dlg="blades")
L.step("arena", "Defeat the Pharaoh", "room:sanctum", dlg="pharaoh")
L.step("pickups", "Take the Golden Donut", pts=[0, 102], opens=["sanctum>exit"])
L.step("reach", "Escape the pyramid", "room:exit")
L.boss("st_pharaoh", "melee,summon,radial", hp=1.4)
L.phase("st_pharaoh", "THE PHARAOH", "Pharaoh: Feel the sting of my blades!", "Pharaoh: The desert itself obeys me!")
L.ability("st_pharaoh", "Summon", cooldown=13, count=2, template="st_mummyDonut", shout="Pharaoh: Arise, my mummies!")
L.ability("st_pharaoh", "Sweep", cooldown=9, range=12, damage=1.6, shout="The Pharaoh's gaze sweeps the room...")
L.ability("st_pharaoh", "Tornado", cooldown=10, count=2, shout="Pharaoh: Sands, devour them!")
L.ability("st_pharaoh", "Blink", cooldown=9)
L.ability("st_pharaoh", "Rewind", shout="The Pharaoh rewraps his bandages!")
L.ability("st_cobra", "Burrow", cooldown=8, radius=2.2, damage=1.5)
L.ability("st_cobra", "Slime", cooldown=10)
L.ability("st_genie", "Tornado", cooldown=8, count=1, shout="The Genie grants you... a sandstorm!")
L.ability("st_genie", "Clones", cooldown=14, count=2, template="st_genie")
L.ability("st_mummyDonut", "Lasso", cooldown=10, range=7)
L.ability("st_sphinxCream", "Leap", cooldown=8)
L.ability("st_scarabHole", "Explode", radius=1.8, damage=0.8)
L.ability("st_sandVanilla", "Tornado", cooldown=9, count=1, shout="Sandstorm!")
L.ability("st_nileJelly", "Slime", cooldown=7)
LEVELS.append(L.ends("gate", "exit"))

# 8. Medieval - cross the siege field, storm the castle, slay the Dragon Donut, duel Sir Sprinkles.
L = Level("era3", "0.85,0.95,0.8", hp=1.3, dmg=1.2, era="medieval")
L.variant("st_dragon", "Dragon Donut", "st_chocoCrusader", "dragon", tint="1.0,0.45,0.40", scale=1.7, hp=5.0, dmg=1.3)
L.variant("st_catapult", "Catapult Crumpet", "st_royalCream", "catapult", tint="0.85,0.72,0.50", scale=1.15, hp=1.3, speed=0.7)
L.room("camp", 0, 0, 16, 14, floor=2)
L.room("field", 0, 25, 28, 16, enemies=["st_squireHole:4", "st_catapult:1"])
L.room("yard", 0, 53, 28, 22, floor=1, lock=True, enemies=["st_batteringMaple:1", "st_royalCream:2", "st_jesterJelly:2"],
       wave2=["st_squireHole:4", "st_catapult:2"])
L.wall(-8, 49, -2, 49, t=1.0, h=1.6).wall(2, 58, 8, 58, t=1.0, h=1.6)
L.room("towerW", -30, 53, 12, disc=True, floor=3, enemies=["st_jesterJelly:2", "st_squireHole:2"])
L.room("towerE", 30, 53, 12, disc=True, floor=3, enemies=["st_royalCream:2", "st_chocoCrusader:1"])
L.room("keep", 0, 83, 18, 20, floor=3, enemies=["st_royalVanilla:2", "st_chocoCrusader:1", "st_princessDonut:1"])
L.room("nest", 32, 83, 20, disc=True, lock=True, enemies=["st_dragon:1"])
L.room("throne", 0, 113, 24, disc=True, floor=1, lock=True, enemies=["st_knight:1"],
       wave2=["st_squireHole:4", "st_batteringMaple:1", "st_catapult:1"])
L.room("exit", 0, 141, 12, disc=True, floor=2)
L.room("starB", -30, 83, 9, disc=True)
L.link("camp", "field", "quest")
L.link("field", "yard", "quest", hidden=True)
L.link("yard", "towerW", "quest")
L.link("yard", "towerE", "quest")
L.link("yard", "keep", "quest")
L.link("keep", "nest", "quest", hidden=True)
L.link("keep", "throne", "quest")
L.link("throne", "exit", "quest")
L.link("keep", "starB", "timed", pts=[-6, 87], time=7)
L.thing("star", -30, 49, bit=1).thing("star", -30, 83, bit=2)
L.thing("chest", 30, 50).thing("chest", 38, 83).thing("rare", 0, 145)
L.trap("Rain", "fireball", [0, 25], period=3, radius=1.7, area=10)
L.trap("Rain", "fireball", [0, 113], period=4, radius=1.7, area=9, boss="st_knight")
L.quest("Siege of Castle Sprinkles", intro="intro")
L.step("pickups", "Take the Candy Cane Lance", pts=[0, 4], weapon="CandyLance", opens=["camp>field"], done="Charge!")
L.step("crystals", "Smash the drawbridge winch on the siege field", pts=[10, 25], opens=["field>yard"], dlg="field")
L.step("arena", "Storm the castle courtyard", "room:yard", opens=["yard>towerW", "yard>towerE"], dlg="yard")
L.step("plates", "Raise your banner on both towers", pts=[-30, 54, 30, 54], style="beacon", opens=["yard>keep"])
L.step("kill", "Defeat the Royal Guard in the keep", "room:keep", opens=["keep>nest"], dlg="keep")
L.step("arena", "Slay the Dragon Donut", "room:nest", opens=["keep>throne"], dlg="dragon")
L.step("arena", "Duel Sir Sprinkles", "room:throne", dlg="knight")
L.step("pickups", "Claim the Crown Donut", pts=[0, 117], opens=["throne>exit"])
L.step("reach", "Ride out of the castle", "room:exit")
L.boss("st_knight", "melee,charge", hp=1.3, armor=0.5)
L.phase("st_knight", "SIR SPRINKLES", "Sir Sprinkles: Archers! Catapults! FIRE!", "Sir Sprinkles: For crust and country!")
L.phase("st_dragon", "DRAGON DONUT", "The Dragon Donut is furious!", "The Dragon Donut's glaze is boiling!")
L.ability("st_knight", "Dash", cooldown=6, damage=1.8, shout="Sir Sprinkles lowers his lance!")
L.ability("st_knight", "Shield", cooldown=10)
L.ability("st_knight", "Rally", cooldown=12, range=14, shout="Sir Sprinkles: To me, my squires!")
L.ability("st_knight", "Fissure", cooldown=9, range=11)
L.ability("st_dragon", "Breath", cooldown=5, range=6.5, damage=1.6, shout="The Dragon Donut breathes fire!")
L.ability("st_dragon", "Leap", cooldown=8, radius=3.2, damage=1.7)
L.ability("st_dragon", "Meteors", cooldown=10, count=4, radius=2.0, shout="It's raining fire!")
L.ability("st_catapult", "Bombs", cooldown=7, count=2, radius=2.2, range=13)
L.ability("st_batteringMaple", "Dash", cooldown=7, damage=1.7)
L.ability("st_royalCream", "Shield", cooldown=10)
L.ability("st_jesterJelly", "Blink", cooldown=7)
L.ability("st_jesterJelly", "Clones", cooldown=15, count=1, template="st_jesterJelly")
L.ability("st_chocoCrusader", "Leap", cooldown=8)
L.ability("st_royalVanilla", "Beam", cooldown=7, range=12, shout="Crossbows!")
L.ability("st_princessDonut", "Summon", cooldown=12, count=2, template="st_squireHole", shout="Princess: Guards!")
L.ability("st_princessDonut", "Rally", cooldown=10, range=12)
LEVELS.append(L.ends("camp", "exit"))

# 9. Wild West - street brawl with tumbleweeds, church bells, runaway mine carts, then a showdown at the corral.
L = Level("era4", "1.0,0.8,0.6", hp=1.35, dmg=1.25, era="west")
L.variant("st_dynamiteDan", "Dynamite Dan", "st_sheriffCream", "dynamite", tint="1.0,0.55,0.50", scale=1.1, hp=1.2)
L.variant("st_rattler", "Rattlesnake Roll", "st_banditDonut", "rattle", tint="0.90,0.88,0.55", scale=1.0, hp=1.2, speed=1.2)
L.room("edge", 0, 0, 14, disc=True)
L.room("street", 0, 40, 14, 50, enemies=["st_sheriffCream:2", "st_lassoHole:3", "st_saloonJelly:2", "st_dynamiteDan:1"],
       wave2=["st_banditDonut:2", "st_lassoHole:2", "st_dynamiteDan:1"])
L.room("saloon", -28, 40, 14, 14, floor=2, lock=True, enemies=["st_banditDonut:2", "st_saloonJelly:2", "st_cactusMint:1"])
L.room("bank", 28, 54, 14, 12, floor=2, enemies=["st_sheriffCream:2", "st_outlawChoco:1"])
L.room("church", 28, 22, 14, disc=True, enemies=["st_rattler:2"])
L.room("mine", 0, 88, 16, 28, floor=3, enemies=["st_rattler:2", "st_dynamiteDan:1", "st_lassoHole:2"])
L.room("corral", 0, 126, 26, disc=True, lock=True, enemies=["st_cowboy:1"],
       wave2=["st_lassoHole:4", "st_rattler:1", "st_dynamiteDan:1"])
L.room("exit", 0, 155, 12, disc=True)
L.room("starB", -28, 88, 9, disc=True)
L.link("edge", "street")
L.link("street", "saloon", "quest")
L.link("street", "bank", "quest")
L.link("street", "church", "quest")
L.link("street", "mine", "quest")
L.link("mine", "corral", "quest")
L.link("corral", "exit", "quest")
L.link("mine", "starB", "hidden", pts=[-5, 99], hidden=True)
L.thing("star", 28, 57, bit=1).thing("star", -28, 88, bit=2)
L.thing("chest", -28, 44).thing("rare", 0, 159).thing("boulder", 5, 30).thing("boulder", -5, 56)
L.trap("Roller", "tumbleweed", [-3, 63, -3, 17], period=6, speed=9, radius=1.2, damage=0.08)
L.trap("Roller", "tumbleweed", [3, 17, 3, 63], period=7, speed=9, radius=1.2, damage=0.08, offset=4)
L.trap("Roller", "cart", [-7.6, 80, 7.6, 80], period=2.2, speed=9, radius=1.3)
L.trap("Roller", "cart", [7.6, 88, -7.6, 88], period=2.6, speed=10, radius=1.3, offset=1)
L.trap("Roller", "cart", [-7.6, 96, 7.6, 96], period=2.0, speed=11, radius=1.3, offset=2)
L.trap("Roller", "cart", [-11, 126, 11, 126], period=3.5, speed=12, radius=1.3, boss="st_cowboy")
L.quest("Showdown at Donut Gulch", intro="intro")
L.step("arena", "Win the street brawl", "room:street", opens=["street>saloon"])
L.step("pickups", "Swipe the Dynamite Churros from the saloon", pts=[-28, 40], weapon="Dynamite",
       opens=["street>bank", "street>church"], done="Handle with care!")
L.step("pickups", "Recover the 3 stolen gold bags", pts=[-31, 37, 31, 57, 4, 62], dlg="gold")
L.step("plates", "Ring both town bells to open the mine", pts=[30, 22, -3, 24], style="beacon", opens=["street>mine"], dlg="bells")
L.step("kill", "Clear the mine and dodge the carts", "room:mine", opens=["mine>corral"])
L.step("arena", "Showdown with the Cowboy Donut", "room:corral", dlg="cowboy")
L.step("pickups", "Grab the Cowboy's sheriff badge", pts=[0, 131], opens=["corral>exit"])
L.step("reach", "Ride into the sunset", "room:exit")
L.boss("st_cowboy", "ranged,charge,melee", hp=1.3, speed=1.15)
L.phase("st_cowboy", "COWBOY DONUT", "Cowboy Donut: Send in the mine carts!", "Cowboy Donut: This ends at high noon!")
L.ability("st_cowboy", "Lasso", cooldown=8, range=10, shout="Cowboy Donut: Yee-haw!")
L.ability("st_cowboy", "Sweep", cooldown=9, range=12, damage=1.5, shout="Fan the hammer!")
L.ability("st_cowboy", "Bombs", cooldown=8, count=4, radius=2.2, range=13, shout="Cowboy Donut: Fire in the hole!")
L.ability("st_cowboy", "Dash", cooldown=7)
L.ability("st_cowboy", "Rewind", shout="The Cowboy Donut takes a swig of syrup!")
L.ability("st_dynamiteDan", "Bombs", cooldown=6, count=3, radius=2.0, range=12, shout="Dynamite Dan: Catch!")
L.ability("st_rattler", "Burrow", cooldown=8, radius=2.2, damage=1.5)
L.ability("st_rattler", "Roll", cooldown=9, count=2)
L.ability("st_lassoHole", "Lasso", cooldown=11, range=7, damage=1.0)
L.ability("st_banditDonut", "Dash", cooldown=7)
L.ability("st_sheriffCream", "Beam", cooldown=8, range=11)
L.ability("st_saloonJelly", "Slime", cooldown=8)
L.ability("st_cactusMint", "Explode", radius=2.2)
L.ability("st_outlawChoco", "Leap", cooldown=7)
LEVELS.append(L.ends("edge", "exit"))

# 10. Future - hack the servers, survive the reactor, cross the laser hangar, beat Cyber Donut 3000.
L = Level("era5", "0.65,0.95,1.0", hp=1.4, dmg=1.3, era="future")
L.variant("st_drone", "Drone Donut", "st_droidDonut", "drone", tint="0.55,0.75,1.0", scale=0.85, hp=0.9, speed=1.35)
L.variant("st_hologram", "Hologram Donut", "st_mechaMint", "hologram", tint="0.50,1.0,1.0", scale=1.05, hp=1.2)
L.room("entry", 0, 0, 14, 14, floor=3)
L.room("grid", 0, 32, 30, 22, enemies=["st_droidDonut:3", "st_byteHole:3", "st_drone:2"])
L.wall(-15, 28, -3, 28, t=0.8).wall(3, 36, 15, 36, t=0.8).wall(-9, 36, -9, 43, t=0.8)
L.room("serverA", -32, 32, 14, 14, floor=2, enemies=["st_laserJelly:2", "st_hologram:1"])
L.room("serverB", 32, 32, 14, 14, floor=2, enemies=["st_chromeBar:1", "st_drone:2"])
L.room("reactor", 0, 66, 24, disc=True, floor=1, lock=True, survive=45, enemies=["st_chromeBar:1", "st_droidDonut:2"],
       wave2=["st_laserJelly:2", "st_drone:3"], wave3=["st_plasmaDonut:2", "st_hologram:1"])
L.room("hangar", 0, 98, 16, 26, floor=3, enemies=["st_drone:3", "st_mechaMint:1"])
L.room("core", 0, 132, 26, disc=True, floor=2, lock=True, enemies=["st_cyber:1"], wave2=["st_droidDonut:2", "st_hologram:1", "st_byteHole:3"])
L.room("exit", 0, 161, 12, disc=True)
L.room("starB", 34, 66, 9, disc=True)
L.link("entry", "grid")
L.link("grid", "serverA", "quest")
L.link("grid", "serverB", "quest")
L.link("grid", "reactor", "quest", hidden=True)
L.link("reactor", "hangar", "quest")
L.link("hangar", "core", "quest", hidden=True)
L.link("core", "exit", "quest")
L.link("reactor", "starB", "timed", pts=[8, 60], time=7)
L.thing("star", -36, 36, bit=1).thing("star", 34, 66, bit=2)
L.thing("chest", 36, 36).thing("rare", 0, 165)
L.trap("Laser", "laser", [0, 92], period=2.5, speed=42, area=7.5)
L.trap("Laser", "laser", [0, 104], period=2.5, speed=-50, area=7.5, offset=3)
L.trap("Laser", "laser", [0, 132], period=3, speed=36, area=12, boss="st_cyber")
L.quest("Reboot the Future", intro="intro")
L.step("kill", "Shut down the droids in the laser grid", "room:grid")
L.step("pickups", "Download the Plasma Whisk", pts=[0, 32], weapon="Whisk", opens=["grid>serverA", "grid>serverB"], done="Plasma Whisk online!")
L.step("crystals", "Destroy both server cores", pts=[-32, 36, 32, 36], dlg="servers")
L.step("plates", "Hack both terminals", pts=[-35, 29, 35, 29], style="beacon", opens=["grid>reactor"])
L.step("arena", "Survive the reactor meltdown for 45 seconds", "room:reactor", opens=["reactor>hangar"], dlg="reactor")
L.step("kill", "Fight through the laser hangar", "room:hangar", opens=["hangar>core"], dlg="hangar")
L.step("arena", "Defeat Cyber Donut 3000", "room:core", dlg="cyber")
L.step("pickups", "Download the time-drive", pts=[0, 137], opens=["core>exit"])
L.step("reach", "Get to the exit", "room:exit")
L.phase("st_cyber", "CYBER DONUT 3000", "Cyber Donut: LASER GRID ONLINE.", "Cyber Donut: SAFETY LIMITS... DELETED.")
L.ability("st_cyber", "Sweep", cooldown=7, range=13, damage=1.6, shout="Cyber Donut: SCANNING FOR TARGETS.")
L.ability("st_cyber", "Beam", cooldown=6, range=14, damage=1.6, shout="Cyber Donut: TARGET LOCKED.")
L.ability("st_cyber", "Summon", cooldown=13, count=2, template="st_drone", shout="Cyber Donut: DEPLOYING DRONES.")
L.ability("st_cyber", "Meteors", cooldown=10, count=4, shout="Orbital strike incoming!")
L.ability("st_cyber", "Shield", cooldown=12)
L.ability("st_cyber", "Blink", cooldown=9)
L.ability("st_drone", "Bombs", cooldown=8, count=1, radius=1.8, range=11)
L.ability("st_drone", "Blink", cooldown=9)
L.ability("st_hologram", "Clones", cooldown=11, count=3, template="st_hologram", shout="Which one's real?")
L.ability("st_hologram", "Beam", cooldown=8, range=10)
L.ability("st_droidDonut", "Beam", cooldown=8, range=11)
L.ability("st_laserJelly", "Sweep", cooldown=8, range=8)
L.ability("st_chromeBar", "Dash", cooldown=7)
L.ability("st_chromeBar", "Shield", cooldown=11)
L.ability("st_plasmaDonut", "Meteors", cooldown=9, count=3)
L.ability("st_mechaMint", "Leap", cooldown=7)
L.ability("st_byteHole", "Explode", radius=1.8, damage=0.8)
LEVELS.append(L.ends("entry", "exit"))

# 11. FINALE - "Donuts of All Time". The hardest level in the game: +80% health / +50% damage at max level
#     scaling. Break through the rift hub, shatter an anchor in every era (each island locks you in with
#     its elites and that era's trap), then survive every boss in history in the Time Rift.
L = Level("finale", "0.95,0.7,1.0", hp=2.6, dmg=2.1, era="rift")
L.variant("st_timeReaper", "Time Reaper", "st_riftMint", "reaper", tint="0.70,0.50,1.0", scale=1.4, hp=2.5, dmg=1.2)
L.room("entrance", 0, 0, 16, disc=True, floor=2)
L.room("hub", 0, 36, 26, disc=True, floor=3, enemies=["st_byteHole:4", "st_timeHole:3", "st_lassoHole:3"],
       wave2=["st_riftMint:3", "st_outlawBar:3"], wave3=["st_timeReaper:1", "era4/st_banditDonut:2", "era5/st_droidDonut:2"])
L.room("stone", -42, 36, 20, disc=True, floor=1, lock=True, enemies=["era1/st_caveDonut:3", "era1/st_tarJelly:2"],
       wave2=["era1/st_pebbleHole:5", "era1/st_mammothBerry:2"], wave3=["era1/st_sabertooth:4", "era1/st_volcano:2"])
L.room("egypt", -30, 76, 20, disc=True, floor=1, lock=True, enemies=["era2/st_mummyDonut:4", "era2/st_sphinxCream:2"],
       wave2=["era2/st_scarabHole:8"], wave3=["era2/st_cobra:4", "era2/st_genie:2"])
L.room("medieval", 42, 36, 20, disc=True, floor=1, lock=True, enemies=["era3/st_batteringMaple:2", "era3/st_royalCream:2"],
       wave2=["era3/st_jesterJelly:3", "era3/st_squireHole:4"], wave3=["era3/st_dragon:1", "era3/st_catapult:3"])
L.room("west", 30, 76, 20, disc=True, floor=1, lock=True, enemies=["era4/st_banditDonut:2", "era4/st_sheriffCream:3"],
       wave2=["era4/st_saloonJelly:3", "era4/st_lassoHole:3"], wave3=["era4/st_rattler:3", "era4/st_dynamiteDan:3"])
L.room("future", 0, -34, 20, disc=True, floor=1, lock=True, enemies=["era5/st_chromeBar:2", "era5/st_laserJelly:3"],
       wave2=["era5/st_droidDonut:3", "era5/st_drone:4"], wave3=["era5/st_chromeBar:2", "era5/st_hologram:3"])
L.room("rift", 0, 102, 34, disc=True, floor=2, lock=True,
       enemies=["st_rockDonut:1", "st_pharaoh:1", "st_byteHole:4"],
       wave2=["st_knight:1", "era4/st_cowboy:1", "era4/st_lassoHole:3"],
       wave3=["era5/st_cyber:1", "galactic5/st_bigCheese:1", "galactic5/st_jellyQueen:1", "era5/st_droidDonut:2"],
       wave4=["st_timeReaper:3", "st_outlawBar:3", "st_timeHole:4", "era3/st_dragon:1"],
       wave5=["st_rockDonut:1", "st_pharaoh:1", "st_knight:1", "era4/st_cowboy:1", "era5/st_cyber:1",
              "galactic5/st_bigCheese:1", "galactic5/st_jellyQueen:1"])
L.room("exit", 0, 137, 14, disc=True, floor=2)
L.room("starA", -76, 36, 9, disc=True)
L.room("starB", 76, 36, 9, disc=True)
L.link("entrance", "hub", "quest")
L.link("hub", "stone", "quest")
L.link("hub", "medieval", "quest")
L.link("entrance", "future", "quest")
L.link("stone", "egypt")
L.link("medieval", "west")
L.link("hub", "rift", "quest", hidden=True)
L.link("rift", "exit", "quest")
L.link("stone", "starA", "timed", pts=[-37, 34], time=6)
L.link("medieval", "starB", "crystals", pts=[46, 32, 46, 40], hidden=True)
L.thing("star", -76, 36, bit=1).thing("star", 76, 36, bit=2)
L.thing("rare", 0, 141).thing("chest", -46, 40).thing("chest", 42, 42)
L.trap("Geyser", "lava", [-48, 36, -45, 30, -39, 30, -36, 38, -42, 43, -42, 36], period=2, radius=1.3)
L.trap("Geyser", "spikes", [-36, 76, -33, 71, -27, 71, -24, 76, -30, 83, -30, 74], period=1.8, radius=1.4)
L.trap("Rain", "fireball", [42, 36], period=3, radius=1.7, area=7)
L.trap("Roller", "tumbleweed", [21, 74, 39, 74], period=3, speed=10, radius=1.3)
L.trap("Roller", "cart", [39, 79, 21, 79], period=4, speed=11, radius=1.3, offset=2)
L.trap("Laser", "laser", [0, -34], period=2.5, speed=45, area=9)
L.trap("Laser", "hands", [0, 102], period=4, speed=30, area=16)
L.quest("Donuts of All Time", intro="intro")
L.step("pickups", "Claim the Time Rolling Pin", pts=[0, 4], weapon="RollingPin", opens=["entrance>hub"], done="Time is on your side!")
L.step("arena", "Break through the rift hub", "room:hub", opens=["hub>stone", "hub>medieval", "entrance>future"])
L.step("crystals", "Shatter the time anchor in all 5 eras", pts=[-42, 40, -30, 79, 42, 39, 30, 82, 4, -30],
       opens=["hub>rift"], dlg="anchors")
L.step("arena", "THE FINAL BATTLE: beat every boss in history", "room:rift", dlg="final")
L.step("pickups", "Seal the rift with the Time Donut", pts=[0, 108], opens=["rift>exit"], dlg="sealed")
L.step("reach", "Go home", "room:exit")
L.boss("st_rockDonut", "melee,jump,radial", hp=1.8, speed=0.65, armor=0.25)
L.boss("st_pharaoh", "melee,summon,radial", hp=1.4)
L.boss("st_knight", "melee,charge", hp=1.3, armor=0.5)
L.boss("era4/st_cowboy", "ranged,charge,melee", hp=1.3, speed=1.15)
L.boss("era5/st_cyber", "ranged,radial,summon,melee", hp=1.4)
L.boss("galactic5/st_bigCheese", "melee,jump,charge", hp=1.2)
L.boss("galactic5/st_jellyQueen", "melee,summon,radial", hp=1.2)
for b, t in [("st_rockDonut", "ROCK DONUT"), ("st_pharaoh", "THE PHARAOH"), ("st_knight", "SIR SPRINKLES"),
             ("era4/st_cowboy", "COWBOY DONUT"), ("era5/st_cyber", "CYBER DONUT 3000"),
             ("galactic5/st_bigCheese", "THE BIG CHEESE"), ("galactic5/st_jellyQueen", "JELLY QUEEN"),
             ("era3/st_dragon", "DRAGON DONUT"), ("st_timeReaper", "TIME REAPER")]:
    L.phase(b, t)
L.ability("st_rockDonut", "Meteors", cooldown=8, count=4, radius=2.2, shout="Rock Donut: ROCKS FALL!")
L.ability("st_rockDonut", "Fissure", cooldown=8, range=12)
L.ability("st_rockDonut", "Roll", cooldown=12, count=3, damage=1.8, shout="Rock Donut: ROCK AND ROLL!")
L.ability("st_pharaoh", "Sweep", cooldown=9, range=13, damage=1.6)
L.ability("st_pharaoh", "Tornado", cooldown=11, count=2)
L.ability("st_pharaoh", "Blink", cooldown=9)
L.ability("st_knight", "Dash", cooldown=6, damage=1.8, shout="Sir Sprinkles charges!")
L.ability("st_knight", "Shield", cooldown=10)
L.ability("st_knight", "Rally", cooldown=13, range=16, shout="Sir Sprinkles: To me, donuts of history!")
L.ability("era4/st_cowboy", "Lasso", cooldown=8, range=10, shout="Cowboy Donut: Yee-haw!")
L.ability("era4/st_cowboy", "Bombs", cooldown=8, count=4, radius=2.2, range=14)
L.ability("era5/st_cyber", "Meteors", cooldown=8, count=5, shout="Orbital strike incoming!")
L.ability("era5/st_cyber", "Beam", cooldown=6, range=14)
L.ability("era5/st_cyber", "Sweep", cooldown=10, range=14)
L.ability("era5/st_cyber", "Rewind", shout="Cyber Donut: REBOOTING.")
L.ability("galactic5/st_bigCheese", "Leap", cooldown=7, radius=3.5, damage=1.8)
L.ability("galactic5/st_jellyQueen", "Slime", cooldown=7)
L.ability("galactic5/st_jellyQueen", "Blink", cooldown=8)
L.ability("st_timeReaper", "TimeSlow", cooldown=10, range=13, radius=3.0, shout="The Time Reaper stops your clock!")
L.ability("st_timeReaper", "Sweep", cooldown=9, range=9, damage=1.6)
L.ability("st_timeReaper", "Blink", cooldown=8)
L.ability("st_timeHole", "Blink", cooldown=7)
L.ability("st_riftMint", "TimeSlow", cooldown=13, range=11, radius=2.5)
L.ability("st_riftMint", "Meteors", cooldown=10, count=3)
L.ability("st_outlawBar", "Roll", cooldown=8, count=2)
L.ability("st_lassoHole", "Lasso", cooldown=11, range=7, damage=1.0)
L.ability("st_byteHole", "Explode", radius=1.8, damage=0.8)
L.ability("era1/st_mammothBerry", "Dash", cooldown=6, damage=1.8)
L.ability("era1/st_caveDonut", "Leap", cooldown=9)
L.ability("era1/st_sabertooth", "Leap", cooldown=7, damage=1.6)
L.ability("era1/st_volcano", "Breath", cooldown=8, range=6.5)
L.ability("era1/st_tarJelly", "Slime", cooldown=8)
L.ability("era1/st_pebbleHole", "Explode", radius=1.8, damage=0.8)
L.ability("era2/st_mummyDonut", "Lasso", cooldown=10, range=7)
L.ability("era2/st_cobra", "Burrow", cooldown=9, radius=2.2, damage=1.5)
L.ability("era2/st_genie", "Tornado", cooldown=9, count=1)
L.ability("era2/st_scarabHole", "Explode", radius=1.8, damage=0.8)
L.ability("era3/st_batteringMaple", "Dash", cooldown=7)
L.ability("era3/st_jesterJelly", "Blink", cooldown=7)
L.ability("era3/st_dragon", "Breath", cooldown=6, range=6.5, damage=1.6, shout="The Dragon Donut breathes fire!")
L.ability("era3/st_dragon", "Leap", cooldown=9, radius=3.2, damage=1.7)
L.ability("era3/st_catapult", "Bombs", cooldown=8, count=2, radius=2.2, range=13)
L.ability("era4/st_banditDonut", "Dash", cooldown=7)
L.ability("era4/st_sheriffCream", "Beam", cooldown=9, range=11)
L.ability("era4/st_dynamiteDan", "Bombs", cooldown=8, count=2, radius=2.0, range=12)
L.ability("era4/st_rattler", "Burrow", cooldown=9, radius=2.2, damage=1.5)
L.ability("era5/st_laserJelly", "Beam", cooldown=7, range=10)
L.ability("era5/st_droidDonut", "Beam", cooldown=8, range=11)
L.ability("era5/st_drone", "Bombs", cooldown=9, count=1, radius=1.8, range=11)
L.ability("era5/st_hologram", "Clones", cooldown=14, count=2, template="era5/st_hologram")
L.ability("era5/st_chromeBar", "Dash", cooldown=7)
# The hardest level in the game: every boss can rewind time once, and everyone attacks far more often.
for b, s in [("st_rockDonut", "Rock Donut: BACK FROM THE DUST!"), ("st_pharaoh", "Pharaoh: I rise again!"),
             ("st_knight", "Sir Sprinkles: 'Tis but a crumb!"), ("era4/st_cowboy", "Cowboy Donut: Round two, partner!"),
             ("galactic5/st_bigCheese", "The Big Cheese: Extra mature!"), ("galactic5/st_jellyQueen", "Jelly Queen: Re-set!")]:
    L.ability(b, "Rewind", shout=s)
for a in L.d["abilities"]:
    a["cooldown"] = round(a["cooldown"] * 0.6, 1)
LEVELS.append(L.ends("entrance", "exit"))


if __name__ == "__main__":
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump({"levels": LEVELS}, f, indent=1)
    print("wrote", OUT, len(LEVELS), "levels,", sum(len(l["steps"]) for l in LEVELS), "objectives,",
          sum(len(l["abilities"]) for l in LEVELS), "enemy moves")
