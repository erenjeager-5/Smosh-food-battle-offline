"""Generate the Space & Time mod's level scenes from the base game's levels.

For every level in LEVELS this copies the source scene into Assets/Mods/SpaceTime/<id>/, then
  * swaps every environment material for a copy whose textures are recoloured to the level's theme,
  * swaps enemy materials for tinted copies and renames the enemies,
  * replaces the level's dialogue with new lines,
and writes the mod manifest (mod.json) with all the new text.

Space decorations (stars, planets) and the AssetBundles are added afterwards by the Unity editor
script FBModBuilder (Assets/Editor/FBModBuilder.cs).

usage: python make_levels.py [level id ...]
"""
import glob
import hashlib
import json
import os
import pickle
import re
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from themes import calm1, recolor, theme_color, tint  # noqa: E402

PORT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ASSETS = os.path.join(PORT, "ripped", "ExportedProject", "Assets")
OUT = os.path.join(ASSETS, "Mods", "SpaceTime")
BUILD = os.path.join(PORT, "mod_src", "build", "spacetime")
MOD_ID = "spacetime"

# ------------------------------------------------------------------ content

from content import LEVELS, LOOKS, STRINGS, WORLDS  # noqa: E402

# ------------------------------------------------------------------ helpers

_guids = None


def guid_map():
    global _guids
    if _guids is None:
        cache = os.path.join(PORT, "mod_src", "build", "guids.pkl")
        if os.path.exists(cache) and os.path.getmtime(cache) > os.path.getmtime(os.path.join(ASSETS, "Scenes")):
            _guids = pickle.load(open(cache, "rb"))
        else:
            _guids = {}
            for m in glob.glob(os.path.join(ASSETS, "**", "*.meta"), recursive=True):
                if os.sep + "Mods" + os.sep in m:
                    continue
                with open(m, encoding="utf-8", errors="ignore") as f:
                    for line in f:
                        if line.startswith("guid:"):
                            _guids[line.split()[1]] = m[:-5]
                            break
            os.makedirs(os.path.dirname(cache), exist_ok=True)
            pickle.dump(_guids, open(cache, "wb"))
    return _guids


def new_guid(key):
    return hashlib.md5(("fbmod:" + key).encode()).hexdigest()


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def copy_meta(src_asset, dst_asset, guid):
    meta = open(src_asset + ".meta", encoding="utf-8").read()
    meta = re.sub(r"^guid: [0-9a-f]+", "guid: " + guid, meta, flags=re.M)
    meta = re.sub(r"assetBundleName: .*", "assetBundleName: ", meta)
    write(dst_asset + ".meta", meta)


def recoloured_texture(tex_guid, kind, arg):
    """Recoloured copy of a texture; returns the copy's guid (cached by key)."""
    src = guid_map()[tex_guid]
    key = "%s:%s:%s" % (kind, arg, tex_guid)
    g = new_guid(key)
    folder = os.path.join(OUT, "Textures", kind + "_" + str(arg))
    dst = os.path.join(folder, os.path.basename(src))
    if not os.path.exists(dst):
        im = Image.open(src)
        im = recolor(im, arg) if kind == "theme" else tint(im, *LOOKS[arg])
        os.makedirs(folder, exist_ok=True)
        im.save(dst)
        copy_meta(src, dst, g)
    return g


SKIP_TEXTURES = ("toon_ramp", "Mask_", "VertOff", "GridBox")


def material_copy(mat_guid, kind, arg):
    src = guid_map()[mat_guid]
    g = new_guid("mat:%s:%s:%s" % (kind, arg, mat_guid))
    folder = os.path.join(OUT, "Materials", kind + "_" + str(arg))
    dst = os.path.join(folder, os.path.basename(src))
    if not os.path.exists(dst):
        text = open(src, encoding="utf-8").read()

        def swap(m):
            tg = m.group(2)
            p = guid_map().get(tg, "")
            if not p.lower().endswith(".png") or any(s in os.path.basename(p) for s in SKIP_TEXTURES):
                return m.group(0)
            return m.group(1) + recoloured_texture(tg, kind, arg)

        text = re.sub(r"(m_Texture: \{fileID: \d+, guid: )([0-9a-f]{32})", swap, text)
        if kind == "theme" and "Ground" not in os.path.basename(src):
            def col(m):
                r, g, b = (float(x) for x in m.group(2, 3, 4))
                r, g, b = theme_color(r, g, b, arg)
                return "%s{r: %.6f, g: %.6f, b: %.6f, a: %s}" % (m.group(1), r, g, b, m.group(5))
            text = re.sub(r"((?:name: _(?:Color|TintColor)\n\s+second: )|(?:- _(?:Color|TintColor): ))\{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}", col, text)
        if kind == "look":
            # Some donuts get their body colour from _SecondaryColor instead of the texture.
            import colorsys
            hue, sat, val = LOOKS[arg]

            def body(m):
                h, s, v = colorsys.rgb_to_hsv(*(min(1.0, float(x)) for x in m.group(2, 3, 4)))
                r, g2, b = colorsys.hsv_to_rgb(hue, min(1, max(s, 0.6) * min(sat, 1.0)), min(1, max(v, 0.75) * val))
                r, g2, b = calm1(r, g2, b, knee=0.35, slope=0.35, hi=0.86)   # the texture multiplies this again
                return "%s{r: %.6f, g: %.6f, b: %.6f, a: %s}" % (m.group(1), r, g2, b, m.group(5))
            text = re.sub(r"((?:name: _SecondaryColor\n\s+second: )|(?:- _SecondaryColor: ))\{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}", body, text)
        write(dst, text)
        copy_meta(src, dst, g)
    return g


def dialogue_copy(level, src_name, lines, name=None):
    src = os.path.join(ASSETS, "MonoBehaviour", src_name + ".asset")
    name = name or "ST_%s_%s" % (level["id"], src_name.replace(" ", ""))
    text = open(src, encoding="utf-8").read()
    head = text.split("  DialogueCollections:")[0].replace("m_Name: " + src_name, "m_Name: " + name)
    body = ["  DialogueCollections:", "  - Difficulty: 0", "    Dialogue:"]
    strings = {}
    for i, (speaker, line) in enumerate(lines):
        loc = "%sANY%d" % (name, i)
        strings[loc] = line
        body += ["    - Speaker: %d" % speaker, "      DialogueLocID: " + loc, "      DialogueSpeech: " + json.dumps(line)]
    body += ["  needBadging: 0", ""]
    dst = os.path.join(OUT, level["id"], "Dialogue", name + ".asset")
    g = new_guid("dlg:" + name)
    write(dst, head + "\n".join(body))
    copy_meta(src, dst, g)
    return guid_from_path(src), g, strings


def guid_from_path(path):
    for line in open(path + ".meta", encoding="utf-8"):
        if line.startswith("guid:"):
            return line.split()[1]


NL = chr(10)


def split_docs(scene):
    docs = {}
    parts = re.split(r"^(--- !u!(\d+) &(-?\d+).*)$", scene, flags=re.M)
    for i in range(1, len(parts) - 3, 4):
        docs[parts[i + 2]] = {"cls": parts[i + 1], "text": parts[i] + parts[i + 3]}
    return docs


def descendants(docs, go):
    """All GameObject fileIDs under (and including) go."""
    tr_of = {}
    for fid, d in docs.items():
        if d["cls"] in ("4", "224"):
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d["text"])
            if g:
                tr_of[g.group(1)] = fid
    out, stack = [], [go]
    while stack:
        g = stack.pop()
        out.append(g)
        t = docs.get(tr_of.get(g, ""), {}).get("text", "")
        kids = t.split("m_Children:")[1].split("m_Father")[0] if "m_Children:" in t else ""
        for c in re.findall(r"fileID: (-?\d+)", kids):
            cg = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", docs.get(c, {}).get("text", ""))
            if cg:
                stack.append(cg.group(1))
    return out


ENV_PREFIXES = ("Env_",)
SKIP_PREFIXES = ("Chr_", "Hidden_", "VFX_", "Default_", "Wpn_")


def build_level(level):
    src = os.path.join(ASSETS, level["source"])
    scene = open(src, encoding="utf-8").read()
    strings = {}

    # materials: enemies get their look's tint, everything named Env_* gets the level theme
    docs = split_docs(scene)
    enemy_go_look = {}
    for d in docs.values():
        if d["cls"] != "114":
            continue
        m = re.search(r"^  LocNameID: (\S+)$", d["text"], re.M)
        if m and m.group(1) in level.get("enemies", {}):
            go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d["text"]).group(1)
            enemy_go_look[go] = level["enemies"][m.group(1)][1]
    look_of_go = {}
    for go, look in enemy_go_look.items():
        for child in descendants(docs, go):
            look_of_go[child] = look
    swapped = 0
    for d in docs.values():
        if d["cls"] not in ("23", "137"):
            continue
        go = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", d["text"]).group(1)
        look = look_of_go.get(go)

        def swap(m):
            nonlocal swapped
            g = m.group(2)
            p = guid_map().get(g, "")
            if not p.endswith(".mat"):
                return m.group(0)
            name = os.path.splitext(os.path.basename(p))[0]
            if look and not name.startswith(("Hidden_", "VFX_")):
                swapped += 1
                return m.group(1) + material_copy(g, "look", look)
            if not look and name.startswith(ENV_PREFIXES):
                swapped += 1
                return m.group(1) + material_copy(g, "theme", level["theme"])
            return m.group(0)

        head, sep, rest = d["text"].partition("m_Materials:")
        mats = re.match(r"\n((?:  - \{.*\}\n)+)", rest)
        if not sep or not mats:
            continue
        block = re.sub(r"(  - \{fileID: \d+, guid: )([0-9a-f]{32})", swap, mats.group(1))
        d["new"] = head + sep + NL + block + rest[mats.end():]
    for d in docs.values():
        if "new" in d:
            scene = scene.replace(d["text"], d["new"], 1)
    names = dict(level.get("names", {}))
    names.update({k: v[0] for k, v in level.get("enemies", {}).items()})
    level = dict(level, names=names)

    # names shown above enemies / objects (LocName sits a line or two above LocNameID)
    lines = scene.split(NL)
    for i, line in enumerate(lines):
        m = re.match(r"(\s*LocNameID: )(.*)$", line)
        if m and m.group(2) in level["names"]:
            new = level["names"][m.group(2)]
            lines[i] = m.group(1) + new
            strings[new] = STRINGS[new]
            for j in range(i - 1, max(i - 5, 0), -1):
                n = re.match(r"(\s*LocName: ).*$", lines[j])
                if n:
                    lines[j] = n.group(1) + STRINGS[new]
                    break
    scene = NL.join(lines)

    # dialogue
    for src_name, lines in level["dialogue"].items():
        old, new, s = dialogue_copy(level, src_name, lines)
        scene = scene.replace("guid: " + old, "guid: " + new)
        strings.update(s)

    # quest story beats: new dialogue assets (Tickputt's portrait from the level's portal dialogue)
    tfg_src = next(k for k in level["dialogue"] if "TFG" in k)
    for key, lines in level.get("beats", {}).items():
        _, _, s = dialogue_copy(level, tfg_src, lines, "ST_%s_B_%s" % (level["id"], key))
        strings.update(s)

    dst = os.path.join(OUT, level["id"], level["scene"] + ".unity")
    write(dst, scene)
    write(dst + ".meta", "fileFormatVersion: 2\nguid: %s\nDefaultImporter:\n  externalObjects: {}\n  userData: \n"
                         "  assetBundleName: \n  assetBundleVariant: \n" % new_guid("scene:" + level["id"]))
    print("level", level["id"], "->", os.path.relpath(dst, ASSETS), "renderer materials swapped:", swapped)
    return strings


def main(only):
    strings = {}
    for level in LEVELS:
        if only and level["id"] not in only:
            continue
        strings.update(build_level(level))
    import layouts
    for lay in layouts.LEVELS:
        strings.update({v["id"]: v["name"] for v in lay["variants"]})
    worlds = []
    for w in WORLDS:
        lv = [l for l in LEVELS if l["world"] == w["id"]]
        worlds.append(dict(w, levels=[{
            "id": l["id"], "name": l["name"], "scene": l["scene"], "bundle": l["id"] + ".bundle",
            "requires": lv[i - 1]["id"] if i else "", "era": l.get("era", ""), "description": l["description"],
            "baseLevel": l["baseLevel"], "gravityScale": l.get("gravityScale", 1.0), "isFinale": l.get("isFinale", False),
        } for i, l in enumerate(lv)]))
    manifest = {
        "id": MOD_ID, "name": "Space & Time", "version": "2.2",
        "description": "Galactic Grub and the Donut Time Warp: new worlds for Food Battle.",
        "loaderVersion": 3, "worlds": worlds,
        "strings": [{"id": k, "text": v} for k, v in sorted(strings.items())],
    }
    os.makedirs(BUILD, exist_ok=True)
    write(os.path.join(BUILD, "mod.json"), json.dumps(manifest, indent=1, ensure_ascii=False))
    write(os.path.join(OUT, "levels.txt"), "\n".join("%s|%s/%s.unity|%s" % (l["id"], l["id"], l["scene"], l["theme"]) for l in LEVELS) + "\n")
    print("mod.json:", len(strings), "strings")


if __name__ == "__main__":
    main(sys.argv[1:])
