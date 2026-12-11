"""Hand-designed layouts for every Space & Time level (written to Assets/Mods/SpaceTime/layouts.json).

Each level is a set of floating islands joined by bridges. Units are metres; +z is "up" the screen.
Every level is built around its own puzzle idea, using the game's node scripts:

  plate    pressure plate (stays pressed)          timed    plate that holds a gate open for `time` seconds
  hidden   plate hidden under breakable grass      lure     plate only an ENEMY can press - lead one onto it
  targets  hit every target within `time` seconds  clear    beat every enemy on the island you're leaving
  rooms    beat every enemy on the listed islands  hidden=1 the bridge itself is missing until solved

Tokens are joined with "+" and ALL must be satisfied (AND-lock). Islands with lock=True slam their gates shut
when you walk in, until every enemy (and every wave) is beaten.

Run:  python layouts.py   (make_levels.py and FBLevelGen use the JSON)
"""
import json
import os
import zlib

PORT = os.environ.get("FB_PORT") or os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(PORT, "ripped", "ExportedProject", "Assets", "Mods", "SpaceTime", "layouts.json")


class Level:
    def __init__(self, id, light, hp=1.0, dmg=1.0, seed=0):
        self.d = {"id": id, "sky": "", "light": light, "hp": hp, "dmg": dmg, "seed": seed or zlib.crc32(id.encode()) % 99991,
                  "start": 0, "end": 0, "rooms": [], "links": [], "walls": [], "things": [], "bosses": []}
        self.names = {}

    def room(self, name, x, z, w, d=None, disc=False, enemies=(), wave2=(), wave3=(), lock=False):
        self.names[name] = len(self.d["rooms"])
        self.d["rooms"].append({"name": name, "x": x, "z": z, "w": w, "d": d or w, "disc": int(disc),
                                "lockIn": int(lock), "enemies": list(enemies), "wave2": list(wave2),
                                "wave3": list(wave3)})
        return self

    def link(self, a, b, gate="", pts=(), time=0, width=4, hidden=False, rooms=()):
        self.d["links"].append({"a": self.names[a], "b": self.names[b], "gate": gate, "pts": [float(v) for v in pts],
                                "time": time, "width": width, "hidden": int(hidden),
                                "rooms": [self.names[r] for r in rooms]})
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

    def ends(self, start, end):
        self.d["start"], self.d["end"] = self.names[start], self.names[end]
        return self.d


LEVELS = []

# ------------------------------------------------------------------ GALACTIC GRUB
# 1. Moon Cheese Crater - "moon bridges": the craters aren't connected until you find the switches that
#    beam bridges in. Teaches plates, hidden plates under moon moss, and a two-switch lock.
L = Level("galactic1", "0.85,0.8,1.0")
L.room("landing", 0, 0, 18, disc=True)
L.room("crater", 0, 28, 22, 18, enemies=["st_alienJelly:4"])
L.room("cheese", 30, 28, 20, disc=True, enemies=["st_moonCheese:1", "st_alienJelly:3", "st_meatball:1"])
L.room("rim", 30, 58, 20, 16, enemies=["st_alienJelly:3", "st_meatball:2"], wave2=["st_moonCheese:1", "st_alienJelly:2"])
L.room("summit", 0, 58, 16, disc=True)
L.room("starA", -28, 28, 10, disc=True)
L.room("starB", 58, 58, 10, disc=True)
L.link("landing", "crater", "plate", pts=[4, 4], hidden=True)
L.link("crater", "cheese", "hidden", pts=[-8, 33], hidden=True)
L.link("crater", "starA", "clear", hidden=True)
L.link("cheese", "rim", "clear")
L.link("rim", "summit", "plate+plate", pts=[36, 64, 24, 52], hidden=True)
L.link("rim", "starB", "timed", pts=[23, 52], time=6)
L.thing("star", -28, 28, bit=1).thing("star", 58, 58, bit=2)
L.thing("chest", 36, 22).thing("grass", 5, 33).thing("grass", -5, 23).thing("rare", 0, 62)
LEVELS.append(L.ends("landing", "summit"))

# 2. Meatball Mars - "airlock races": timed gates that slam shut again, each one shorter than the last,
#    then a dust-bowl ambush that locks you in for two waves.
L = Level("galactic2", "1.0,0.72,0.6", hp=1.05)
L.room("base", 0, 0, 16, 16)
L.room("canyon", 0, 26, 12, 22, enemies=["st_meatball:3"])
L.room("bowl", 0, 58, 24, disc=True, lock=True, enemies=["st_meatball:3", "st_comet:2"],
       wave2=["st_moonCheese:2", "st_meatball:2", "st_alienJelly:3"])
L.room("airlock", 30, 58, 16, 12, enemies=["st_alienJelly:4"])
L.room("ridge", 56, 58, 16, 16, enemies=["st_comet:2", "st_meatball:2"])
L.room("summit", 56, 86, 16, disc=True)
L.room("starA", -28, 58, 9, disc=True)
L.room("starB", 56, 32, 9, disc=True)
L.link("base", "canyon", "timed", pts=[0, 4], time=7)
L.link("canyon", "bowl", "timed", pts=[3, 18], time=5)
L.link("bowl", "airlock", "clear")
L.link("airlock", "ridge", "timed", pts=[25, 54], time=4)
L.link("ridge", "summit", "plate+clear", pts=[62, 52])
L.link("bowl", "starA", "timed", pts=[-3, 51], time=3)
L.link("ridge", "starB", "hidden", pts=[61, 63], hidden=True)
L.thing("star", -28, 58, bit=1).thing("star", 56, 32, bit=2)
L.thing("boulder", -6, 64).thing("boulder", 7, 52).thing("chest", 34, 62).thing("rare", 56, 90)
LEVELS.append(L.ends("base", "summit"))

# 3. Comet Freeze - "lure the comets": an ice maze, then switches that only an enemy can press - lead
#    a Comet Donut over them. The last lock needs a lured enemy AND you on the other plate.
L = Level("galactic3", "0.7,0.88,1.0", hp=1.1)
L.room("start", 0, 0, 16, disc=True)
L.room("maze", 0, 32, 30, 26, enemies=["st_comet:2", "st_spaceJelly:2", "st_alienJelly:3"])
L.wall(-15, 25, 7, 25).wall(-7, 32, 15, 32).wall(-15, 39, 7, 39)
L.room("lagoon", 0, 66, 22, disc=True, enemies=["st_alienJelly:5", "st_comet:2"])
L.room("gallery", 32, 66, 16, 20, enemies=["st_starVanilla:1", "st_spaceJelly:2", "st_meatball:2"])
L.room("summit", 32, 96, 16, disc=True)
L.room("starA", -30, 66, 9, disc=True)
L.room("starB", 62, 66, 9, disc=True)
L.link("start", "maze")
L.link("maze", "lagoon", "lure", pts=[-4, 42])
L.link("lagoon", "gallery", "lure+plate", pts=[6, 58, 5, 73])
L.link("gallery", "summit", "clear")
L.link("lagoon", "starA", "lure", pts=[-8, 66], hidden=True)
L.link("gallery", "starB", "timed", pts=[28, 58], time=4)
L.thing("star", -30, 66, bit=1).thing("star", 62, 66, bit=2)
L.thing("chest", 12, 28).thing("chest", -12, 36).thing("rare", 32, 100)
LEVELS.append(L.ends("start", "summit"))

# 4. Nebula Noodles - "crystal strike": glowing pylons that must all be hit within a few seconds of each
#    other, a ring that spits out a second wave, and a core that needs both side nebulas cleared.
L = Level("galactic4", "0.95,0.65,1.0", hp=1.15, dmg=1.05)
L.room("start", 0, 0, 14, disc=True)
L.room("ring", 0, 32, 28, disc=True, enemies=["st_alienJelly:4", "st_spaceJelly:2"],
       wave2=["st_comet:2", "st_meatball:2"])
L.room("west", -34, 32, 14, 14, enemies=["st_spaceJelly:2", "st_alienJelly:2"])
L.room("east", 34, 32, 14, 14, enemies=["st_comet:2", "st_moonCheese:1"])
L.room("core", 0, 66, 20, disc=True, lock=True, enemies=["st_starVanilla:2", "st_meatball:2"],
       wave2=["st_spaceJelly:3", "st_alienJelly:4"])
L.room("summit", 0, 94, 14, disc=True)
L.room("starA", -34, 62, 9, disc=True)
L.room("starB", 34, 62, 9, disc=True)
L.link("start", "ring")
L.link("ring", "west", "targets", pts=[-9, 24, -9, 40], time=8)
L.link("ring", "east", "clear")
L.link("ring", "core", "rooms+targets", rooms=["west", "east"], pts=[-5, 40, 5, 40, 0, 44], time=6, hidden=True)
L.link("core", "summit", "clear")
L.link("west", "starA", "targets", pts=[-38, 28, -30, 36], time=4, hidden=True)
L.link("east", "starB", "timed", pts=[38, 26], time=3.5)
L.thing("star", -34, 62, bit=1).thing("star", 34, 62, bit=2)
L.thing("chest", -38, 36).thing("chest", 30, 28).thing("rare", 0, 98)
LEVELS.append(L.ends("start", "summit"))

# 5. The Big Cheese - "satellite gauntlet": three satellites, each opened a different way (plate, hidden
#    switch, lured jelly), must ALL be cleared before the bridge to the crater appears. Then two bosses.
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
L.link("hub", "satW", "plate", pts=[-5, 26])
L.link("hub", "satE", "hidden", pts=[5, 35])
L.link("satW", "satNW", "lure", pts=[-30, 36])
L.link("hub", "crater", "rooms", rooms=["satW", "satNW", "satE"], hidden=True)
L.link("crater", "summit", "clear")
L.link("satE", "starB", "targets", pts=[26, 26, 34, 26, 30, 35], time=5, hidden=True)
L.thing("star", -26, 62, bit=1).thing("star", 34, 74, bit=2)
L.thing("chest", 30, 34).thing("rare", 0, 108).thing("grass", -4, 34)
L.boss("st_jellyQueen", "melee,summon,radial", hp=1.2)
L.boss("st_bigCheese", "melee,jump,charge", hp=1.3, speed=0.9)
LEVELS.append(L.ends("start", "summit"))

# ------------------------------------------------------------------ DONUT TIME WARP
# 6. Stone Age - "boulder maze": one huge plateau of rock walls. Three switches are hidden under giant ferns
#    in the maze's dead ends; all three open the Rock Donut's pit.
L = Level("era1", "1.0,0.85,0.65", hp=1.2, dmg=1.1)
L.room("cave", 0, 0, 14, disc=True)
L.room("maze", 0, 38, 44, 40, enemies=["st_caveDonut:3", "st_pebbleHole:6", "st_tarJelly:2", "st_mammothBerry:1"])
L.wall(-22, 27, 14, 27).wall(-14, 37, 22, 37).wall(-22, 47, 14, 47).wall(-6, 51, -6, 58, t=1.2)
L.room("pit", 0, 82, 24, disc=True, lock=True, enemies=["st_rockDonut:1"],
       wave2=["st_pebbleHole:6", "st_caveDonut:2"])
L.room("exit", 0, 112, 14, disc=True)
L.room("starA", 34, 38, 9, disc=True)
L.link("cave", "maze")
L.link("maze", "pit", "hidden+hidden+hidden", pts=[-18, 22, 18, 32, -18, 52])
L.link("pit", "exit", "clear")
L.link("maze", "starA", "lure", pts=[17, 42], hidden=True)
L.thing("star", 34, 38, bit=1).thing("star", 18, 53, bit=2)
L.thing("chest", 18, 22).thing("chest", -18, 32).thing("rare", 0, 116)
L.thing("grass", -12, 22).thing("grass", 10, 33).thing("grass", -12, 52)
L.boss("st_rockDonut", "melee,jump,radial", hp=2.2, speed=0.6, armor=0.25)
LEVELS.append(L.ends("cave", "exit"))

# 7. Ancient Egypt - "four seals": a courtyard with a tomb chamber in each corner. Every chamber locks you
#    in with mummies; a seal plate waits inside each. Press all four to raise the bridge to the Pharaoh.
L = Level("era2", "1.0,0.88,0.6", hp=1.25, dmg=1.15)
L.room("gate", 0, 0, 14, disc=True)
L.room("court", 0, 36, 26, 26, enemies=["st_scarabHole:4", "st_mummyDonut:2"])
L.room("nw", -32, 62, 14, disc=True, lock=True, enemies=["st_mummyDonut:3", "st_sphinxCream:1"])
L.room("ne", 32, 62, 14, disc=True, lock=True, enemies=["st_mummyDonut:2", "st_nileJelly:1", "st_scarabHole:3"])
L.room("sw", -32, 10, 14, disc=True, lock=True, enemies=["st_sphinxCream:2", "st_scarabHole:3"])
L.room("se", 32, 10, 14, disc=True, lock=True, enemies=["st_mummyDonut:3", "st_sandVanilla:1"])
L.room("sanctum", 0, 80, 22, disc=True, lock=True, enemies=["st_pharaoh:1"],
       wave2=["st_mummyDonut:3", "st_scarabHole:4"])
L.room("exit", 0, 110, 14, disc=True)
L.room("starB", 62, 36, 9, disc=True)
L.link("gate", "court")
L.link("court", "nw").link("court", "ne").link("court", "sw").link("court", "se")
L.link("court", "sanctum", "plate+plate+plate+plate", pts=[-35, 65, 35, 65, -35, 7, 35, 7], hidden=True)
L.link("sanctum", "exit", "clear")
L.link("se", "starB", "targets", pts=[28, 6, 36, 6], time=4, hidden=True)
L.thing("star", 30, 58, bit=1).thing("star", 62, 36, bit=2)
L.thing("chest", -30, 14).thing("rare", 0, 114).thing("pole", -8, 40).thing("pole", 8, 40)
L.boss("st_pharaoh", "melee,summon,radial", hp=1.4)
LEVELS.append(L.ends("gate", "exit"))

# 8. Medieval - "castle siege": strike the winch to drop the drawbridge, storm the courtyard, take both
#    towers, then sprint through the portcullis before it drops. Sir Sprinkles waits in the throne room.
L = Level("era3", "0.85,0.95,0.8", hp=1.3, dmg=1.2)
L.room("camp", 0, 0, 16, 14)
L.room("bank", 0, 22, 26, 10, enemies=["st_squireHole:4"])
L.room("yard", 0, 50, 28, 22, lock=True, enemies=["st_batteringMaple:1", "st_royalCream:2", "st_jesterJelly:2"],
       wave2=["st_squireHole:4", "st_royalCream:1"])
L.wall(-8, 46, -2, 46, t=1.0, h=1.6).wall(2, 55, 8, 55, t=1.0, h=1.6)
L.room("towerW", -30, 50, 12, disc=True, enemies=["st_jesterJelly:2", "st_squireHole:2"])
L.room("towerE", 30, 50, 12, disc=True, enemies=["st_royalCream:2", "st_chocoCrusader:1"])
L.room("keep", 0, 80, 18, 20, enemies=["st_royalVanilla:2", "st_chocoCrusader:1", "st_princessDonut:1"])
L.room("throne", 0, 110, 22, disc=True, lock=True, enemies=["st_knight:1"],
       wave2=["st_squireHole:4", "st_batteringMaple:1"])
L.room("exit", 0, 138, 12, disc=True)
L.room("starB", -30, 80, 9, disc=True)
L.link("camp", "bank")
L.link("bank", "yard", "targets", pts=[9, 22], time=30, hidden=True)
L.link("yard", "towerW", "plate", pts=[-10, 57])
L.link("yard", "towerE", "hidden", pts=[11, 44])
L.link("yard", "keep", "rooms+timed", rooms=["towerW", "towerE"], pts=[-11, 43], time=6)
L.link("keep", "throne", "clear")
L.link("throne", "exit", "clear")
L.link("keep", "starB", "lure", pts=[-6, 84], hidden=True)
L.thing("star", -30, 50, bit=1).thing("star", -30, 80, bit=2)
L.thing("chest", 30, 54).thing("rare", 0, 142)
L.boss("st_knight", "melee,charge", hp=1.3, armor=0.5)
LEVELS.append(L.ends("camp", "exit"))

# 9. Wild West - "showdown town": ring the saloon bell, lasso a bandit onto the bank's pressure plate, then
#    outrun the canyon gate. The Cowboy Donut fights from range in the corral.
L = Level("era4", "1.0,0.8,0.6", hp=1.35, dmg=1.25)
L.room("edge", 0, 0, 14, disc=True)
L.room("street", 0, 40, 14, 50, enemies=["st_sheriffCream:3", "st_lassoHole:4", "st_saloonJelly:2"],
       wave2=["st_banditDonut:2"])
L.room("saloon", -28, 40, 14, 14, lock=True, enemies=["st_banditDonut:2", "st_saloonJelly:3", "st_cactusMint:1"])
L.room("bank", 28, 52, 14, 12, enemies=["st_sheriffCream:2", "st_outlawChoco:1"])
L.room("canyon", 0, 86, 10, 22, enemies=["st_lassoHole:3"])
L.room("corral", 0, 120, 24, disc=True, lock=True, enemies=["st_cowboy:1"],
       wave2=["st_lassoHole:6", "st_banditDonut:1"])
L.room("exit", 0, 150, 12, disc=True)
L.room("starB", -28, 86, 9, disc=True)
L.link("edge", "street")
L.link("street", "saloon", "targets", pts=[-4, 40], time=30)
L.link("street", "bank", "lure", pts=[4, 50])
L.link("street", "canyon", "rooms", rooms=["saloon", "bank"])
L.link("canyon", "corral", "timed", pts=[0, 77], time=5.5)
L.link("corral", "exit", "clear")
L.link("canyon", "starB", "hidden", pts=[-3, 93], hidden=True)
L.thing("star", 28, 52, bit=1).thing("star", -28, 86, bit=2)
L.thing("chest", -28, 44).thing("rare", 0, 154).thing("boulder", 4, 30).thing("boulder", -4, 56)
L.boss("st_cowboy", "ranged,charge,melee", hp=1.3, speed=1.15)
LEVELS.append(L.ends("edge", "exit"))

# 10. Future - "laser grid": a hall of laser fences, server rooms opened by a timed switch and a lured
#     droid, a three-pylon strike, a three-wave reactor and Cyber Donut 3000.
L = Level("era5", "0.65,0.95,1.0", hp=1.4, dmg=1.3)
L.room("entry", 0, 0, 14, 14)
L.room("grid", 0, 32, 30, 22, enemies=["st_droidDonut:3", "st_byteHole:4"])
L.wall(-15, 28, -3, 28, t=0.8).wall(3, 36, 15, 36, t=0.8).wall(-9, 36, -9, 43, t=0.8)
L.room("serverA", -32, 32, 14, 14, enemies=["st_laserJelly:3"])
L.room("serverB", 32, 32, 14, 14, enemies=["st_chromeBar:1", "st_byteHole:3"])
L.room("reactor", 0, 66, 24, disc=True, lock=True, enemies=["st_chromeBar:2", "st_droidDonut:2"],
       wave2=["st_laserJelly:3", "st_byteHole:4"], wave3=["st_plasmaDonut:2", "st_mechaMint:2"])
L.room("core", 0, 100, 22, disc=True, lock=True, enemies=["st_cyber:1"], wave2=["st_droidDonut:3", "st_byteHole:3"])
L.room("exit", 0, 130, 12, disc=True)
L.room("starB", 34, 66, 9, disc=True)
L.link("entry", "grid")
L.link("grid", "serverA", "timed", pts=[6, 31], time=5.5)
L.link("grid", "serverB", "lure", pts=[9, 40])
L.link("grid", "reactor", "rooms+targets", rooms=["serverA", "serverB"], pts=[-4, 32, 4, 32, 0, 25], time=5,
       hidden=True)
L.link("reactor", "core", "clear")
L.link("core", "exit", "clear")
L.link("reactor", "starB", "timed", pts=[2, 60], time=3.5)
L.thing("star", -32, 32, bit=1).thing("star", 34, 66, bit=2)
L.thing("chest", 32, 36).thing("rare", 0, 134)
L.boss("st_cyber", "ranged,radial,summon,melee", hp=1.4)
LEVELS.append(L.ends("entry", "exit"))

# 11. FINALE - "Donuts of All Time". The hardest level in the game: enemies at max level scaling plus
#     +80% health / +50% damage. Five era islands around a rift hub, each sealed by a different puzzle and
#     guarded by two waves of that era's elite donuts. Beat all five to reach the Time Rift, where every
#     donut boss from both worlds teams up across three waves - with the arena locked.
L = Level("finale", "0.95,0.7,1.0", hp=1.8, dmg=1.5)
L.room("entrance", 0, 0, 16, disc=True)
L.room("hub", 0, 36, 26, disc=True, enemies=["st_byteHole:4", "st_timeHole:3", "st_lassoHole:3"],
       wave2=["st_riftMint:2", "st_outlawBar:2"])
L.room("stone", -42, 36, 20, disc=True, lock=True, enemies=["era1/st_caveDonut:3", "era1/st_tarJelly:2"],
       wave2=["era1/st_pebbleHole:5", "era1/st_mammothBerry:2"])
L.room("egypt", -30, 76, 20, disc=True, lock=True, enemies=["era2/st_mummyDonut:4", "era2/st_sphinxCream:2"],
       wave2=["era2/st_scarabHole:6"])
L.room("medieval", 42, 36, 20, disc=True, lock=True, enemies=["era3/st_batteringMaple:2", "era3/st_royalCream:2"],
       wave2=["era3/st_jesterJelly:3", "era3/st_squireHole:4"])
L.room("west", 30, 76, 20, disc=True, lock=True, enemies=["era4/st_banditDonut:2", "era4/st_sheriffCream:3"],
       wave2=["era4/st_saloonJelly:3", "era4/st_lassoHole:3"])
L.room("future", 0, -34, 18, disc=True, lock=True, enemies=["era5/st_chromeBar:2", "era5/st_laserJelly:3"],
       wave2=["era5/st_droidDonut:3", "era5/st_byteHole:4"])
L.room("rift", 0, 100, 32, disc=True, lock=True,
       enemies=["st_rockDonut:1", "st_pharaoh:1", "st_byteHole:4"],
       wave2=["st_knight:1", "era4/st_cowboy:1", "era4/st_lassoHole:3"],
       wave3=["era5/st_cyber:1", "galactic5/st_bigCheese:1", "galactic5/st_jellyQueen:1", "era5/st_droidDonut:2"])
L.room("exit", 0, 134, 14, disc=True)
L.room("starA", -76, 36, 9, disc=True)
L.room("starB", 76, 36, 9, disc=True)
L.link("entrance", "hub")
L.link("hub", "stone", "hidden+hidden", pts=[-10, 42, -6, 28])
L.link("hub", "medieval", "lure+targets", pts=[9, 41, 5, 46, 8, 29], time=5)
L.link("entrance", "future", "timed", pts=[4, 3], time=3.5)
L.link("stone", "egypt", "clear")
L.link("medieval", "west", "clear")
L.link("hub", "rift", "rooms+timed", rooms=["stone", "egypt", "medieval", "west", "future"], pts=[0, 28], time=5,
       hidden=True)
L.link("rift", "exit", "clear")
L.link("stone", "starA", "timed", pts=[-38, 34], time=3.5)
L.link("medieval", "starB", "targets", pts=[38, 32, 46, 32, 42, 39], time=4, hidden=True)
L.thing("star", -76, 36, bit=1).thing("star", 76, 36, bit=2)
L.thing("rare", 0, 138).thing("chest", -42, 40).thing("chest", 42, 40)
L.boss("st_rockDonut", "melee,jump,radial", hp=1.8, speed=0.65, armor=0.25)
L.boss("st_pharaoh", "melee,summon,radial", hp=1.4)
L.boss("st_knight", "melee,charge", hp=1.3, armor=0.5)
L.boss("era4/st_cowboy", "ranged,charge,melee", hp=1.3, speed=1.15)
L.boss("era5/st_cyber", "ranged,radial,summon,melee", hp=1.4)
L.boss("galactic5/st_bigCheese", "melee,jump,charge", hp=1.2)
L.boss("galactic5/st_jellyQueen", "melee,summon,radial", hp=1.2)
LEVELS.append(L.ends("entrance", "exit"))


if __name__ == "__main__":
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump({"levels": LEVELS}, f, indent=1)
    print("wrote", OUT, len(LEVELS), "levels")
