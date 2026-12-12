using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Donut Time Warp part of the level generator: era floors and scenery, costumes, new enemies made from existing ones,
// traps, weapons, beacons and boss phases. The shapes themselves are in FBEraArt.
public static partial class FBLevelGen
{
    [Serializable] public class Variant { public string id, name, from, tint, costume; public float scale = 1f, hp = 1f, dmg = 1f, speed = 1f; }
    [Serializable] public class CostumeSpec { public string enemy, kind; }
    [Serializable] public class HazardSpec { public int kind; public string visual, boss; public float[] pts; public float period, speed, radius, area, offset, damage; }
    [Serializable] public class PhaseSpec { public string enemy, title; public string[] shouts; }

    const string EraDir = ModRoot + "/Era";
    static readonly HashSet<string> freshMeshes = new HashSet<string>();

    static bool IsEra(LevelLayout L) { return !string.IsNullOrEmpty(L.era); }

    static Material eraMat;
    static Material EraMaterial()
    {
        if (eraMat != null) return eraMat;
        string path = EraDir + "/EraToon.mat";
        eraMat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (eraMat == null)
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(EraDir + "/EraToon.shader");
            if (sh == null) throw new Exception("EraToon.shader is missing");
            eraMat = new Material(sh) { enableInstancing = false };
            AssetDatabase.CreateAsset(eraMat, path);
        }
        return eraMat;
    }

    // A mesh saved once as an asset, so levels can share it.
    static Mesh EraMesh(string name, Action<FBMesh> draw)
    {
        string dir = EraDir + "/Meshes", path = dir + "/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null && freshMeshes.Contains(name)) return old;
        Directory.CreateDirectory(dir);
        var b = new FBMesh();
        draw(b);
        var mesh = b.Make(name);
        freshMeshes.Add(name);
        if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
        EditorUtility.CopySerialized(mesh, old);
        EditorUtility.SetDirty(old);
        return old;
    }

    static GameObject EraObject(string name, Mesh mesh, Transform parent, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = EraMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    // ---------------------------------------------------------------- ground and backdrop
    static Texture2D EraTexture(string name) { return AssetDatabase.LoadAssetAtPath<Texture2D>(EraDir + "/" + name + ".png"); }

    static void EraGround(LevelLayout L, Material ground, Material skirt, float tile)
    {
        for (int i = 1; i <= 3; i++)
        {
            ground.SetTexture("_Tex" + i, EraTexture("G_" + L.era + "_" + i));
            ground.SetFloat("_Tex" + i + "_Tile", tile / 8f);
        }
        if (skirt != null && skirt.HasProperty("_Tex1")) { skirt.SetTexture("_Tex1", EraTexture("G_" + L.era + "_3")); skirt.SetFloat("_Tex1_Tile", 1f); EditorUtility.SetDirty(skirt); }
        EditorUtility.SetDirty(ground);
    }

    // Inside of a room paved with one texture: floor 1..3 picks it; a clean edge 1.5 m in from the rim.
    static bool Paved(LevelLayout L, Vector3 p, out int floor)
    {
        floor = 0;
        foreach (var r in L.rooms)
        {
            if (r.floor == 0) continue;
            float edge = r.disc != 0 ? r.w * 0.5f - new Vector2(p.x - r.x, p.z - r.z).magnitude
                                     : Mathf.Min(r.w * 0.5f - Mathf.Abs(p.x - r.x), r.d * 0.5f - Mathf.Abs(p.z - r.z));
            if (edge > 1.5f) { floor = r.floor; return true; }
        }
        return false;
    }

    // ---------------------------------------------------------------- new enemies and costumes
    static void SetLoc(EnemyController ec, string id, string name)
    {
        var so = new SerializedObject(ec);
        var p = so.FindProperty("LocNameID"); if (p != null) p.stringValue = id;
        p = so.FindProperty("LocName"); if (p != null) p.stringValue = name;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void MakeVariants(LevelLayout L, Kit kit)
    {
        foreach (var v in L.variants ?? new Variant[0])
        {
            if (!kit.enemies.TryGetValue(v.from, out var src)) { Debug.LogWarning("[FBLevelGen] " + L.id + ": no enemy " + v.from + " for " + v.id); continue; }
            var t = UnityEngine.Object.Instantiate(src, kit.root);
            t.name = src.name;
            t.transform.localPosition = Vector3.zero;
            t.transform.localScale *= v.scale;
            SetLoc(t.GetComponent<EnemyController>(), v.id, v.name);
            foreach (var old in t.GetComponentsInChildren<Transform>(true).Where(x => x.name == "FB_Costume").ToArray()) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var cc = t.GetComponent<CombatController>();
            if (cc) { cc.MaxHealth *= v.hp; cc.baseDamage *= v.dmg; }
            var ag = t.GetComponent<NavMeshAgent>();
            if (ag) ag.speed *= v.speed;
            if (!string.IsNullOrEmpty(v.tint)) TintSkin(t, ParseColor(v.tint, Color.white));
            kit.enemies[v.id] = t;
        }
    }

    static void TintSkin(GameObject go, Color c)
    {
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                if (m == null || !m.HasProperty("_Color")) return m;
                string key = m.GetInstanceID() + "_" + c;
                if (!tintCache.TryGetValue(key, out var t) || t == null)
                {
                    t = new Material(m) { name = m.name + "_" + ColorUtility.ToHtmlStringRGB(c) };
                    if (m.HasProperty("_SecondaryColor")) t.SetColor("_SecondaryColor", c);   // body colour
                    else t.SetColor("_Color", m.GetColor("_Color") * c);
                    tintCache[key] = t;
                }
                return t;
            }).ToArray();
    }

    static void DressEnemies(LevelLayout L, Kit kit)
    {
        var map = (L.costumes ?? new CostumeSpec[0]).ToDictionary(c => c.enemy, c => c.kind);
        foreach (var v in L.variants ?? new Variant[0]) if (!string.IsNullOrEmpty(v.costume)) map[v.id] = v.costume;
        if (map.Count == 0) return;
        bool was = kit.root.gameObject.activeSelf;
        kit.root.gameObject.SetActive(true);
        foreach (var kv in kit.enemies)
        {
            string id = LocId(kv.Value);
            if (map.TryGetValue(id, out var kind) && kv.Value.GetComponentsInChildren<Transform>(true).All(t => t.name != "FB_Costume"))
                Dress(kv.Value, kind, L.id + "/" + id);
        }
        kit.root.gameObject.SetActive(was);
    }

    static void Dress(GameObject e, string kind, string label)
    {
        bool was = e.activeSelf;
        e.SetActive(true);
        var rot = e.transform.rotation;
        e.transform.rotation = Quaternion.identity;
        SkinnedMeshRenderer best = null;
        Bounds bb = new Bounds();
        foreach (var smr in e.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh == null || !smr.enabled || smr.sharedMaterial == null || smr.sharedMaterial.name.StartsWith("Hidden_")) continue;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            if (verts.Length == 0) continue;
            var b = new Bounds(smr.transform.TransformPoint(verts[0]), Vector3.zero);
            foreach (var p in verts) b.Encapsulate(smr.transform.TransformPoint(p));
            UnityEngine.Object.DestroyImmediate(baked);
            if (best == null || b.size.sqrMagnitude > bb.size.sqrMagnitude) { best = smr; bb = b; }
        }
        if (best == null) { Debug.LogWarning("[FBLevelGen] can't dress " + label + ": no skinned model"); }
        else
        {
            float h = bb.size.y, w = Mathf.Round(bb.extents.x / h * 20f) / 20f, d = Mathf.Round(bb.extents.z / h * 20f) / 20f;
            // Arms stick out sideways: use the round body instead. Cream donuts have a thin swirl on top, so hats sit lower.
            bool swirl = w > 0.28f && w < 0.4f || w > 0.5f && w < 0.6f;
            if (w > 0.5f) w = swirl ? 0.36f : 0.43f;
            float drop = swirl && FBEraArt.Hats.Contains(kind) ? 0.1f : 0f;
            string name = "Costume_" + kind + "_" + Mathf.RoundToInt(w * 100) + "_" + Mathf.RoundToInt(d * 100);
            var go = EraObject("FB_Costume", EraMesh(name, b => FBEraArt.Costume(b, kind, w, d)), null, new Vector3(bb.center.x, bb.min.y - drop * h, bb.center.z));
            go.layer = best.gameObject.layer;
            go.transform.localScale = Vector3.one * h;
            Transform bone = null;
            var all = e.GetComponentsInChildren<Transform>(true);
            foreach (string n in new[] { "Neck_joint", "SpineB_joint", "SpineC_joint", "SpineA_joint", "CenterRoot_joint" })
                if ((bone = all.FirstOrDefault(t => t.name == n)) != null) break;
            go.transform.SetParent(bone != null ? bone : best.rootBone != null ? best.rootBone : e.transform, true);
            Debug.Log("[FBLevelGen] dressed " + label + " as " + kind + " size " + bb.size.ToString("F2") + " on " + go.transform.parent.name);
        }
        e.transform.rotation = rot;
        e.SetActive(was);
    }

    // ---------------------------------------------------------------- scenery
    static void BuildScenery(LevelLayout L)
    {
        var root = new GameObject("EraProps").transform;
        string[] small = FBEraArt.Small[L.era], tall = FBEraArt.Tall[L.era], land = FBEraArt.Land[L.era];
        int nextLand = rng.Next(land.Length);
        for (int i = 0; i < L.rooms.Length; i++)
        {
            var rm = L.rooms[i];
            var b = new FBMesh();
            // Rim: tall things behind and beside the island, low ones in front so they never hide the fight.
            var ring = rm.disc != 0 ? DiscTop(rm.x, rm.z, rm.w * 0.5f + Rim * 0.6f, 0) : RectTop(rm.x, rm.z, rm.w + Rim * 1.2f, rm.d + Rim * 1.2f, 0);
            float walked = R(0f, 1.5f), next = 0f;
            for (int k = 0; k < ring.Count; k++)
            {
                Vector3 p0 = ring[k], p1 = ring[(k + 1) % ring.Count];
                float len = (p1 - p0).magnitude;
                while (next < walked + len)
                {
                    var p = Vector3.Lerp(p0, p1, (next - walked) / len);
                    next += R(1.9f, 2.9f);
                    if (next - walked < 0f || NearLink(L, i, p, 1.9f)) continue;
                    var dir = Flat(p - RoomCenter(rm));
                    bool front = dir.z < -0.35f;
                    bool big = !front && rng.NextDouble() < 0.62;
                    b.Push(p, front ? R(-30, 30) : R(-25, 25) + Mathf.Atan2(-dir.x, 1.5f) * Mathf.Rad2Deg * -0.5f, big ? R(0.8f, 1.1f) : R(0.75f, 1.05f));
                    FBEraArt.Prop(b, big ? tall[rng.Next(tall.Length)] : small[rng.Next(small.Length)], R);
                    b.Pop();
                }
                walked += len;
            }
            if (b.Count > 0) EraObject("Props_" + rm.name, b.Make("Props_" + L.id + "_" + i), root, Vector3.zero);

            // One or two landmarks on their own little islands.
            int made = 0;
            foreach (float ang in new[] { 45f, 135f, 90f, 10f, 170f })
            {
                if (made >= (rm.w >= 18 ? 2 : 1)) break;
                var dir = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0, Mathf.Sin(ang * Mathf.Deg2Rad));
                var at = RoomCenter(rm) + dir * (EdgeDist(rm, dir) + Rim + 7.5f);
                if (!Clear(L, at, 6.5f) || landmarks.Any(q => (q - at).magnitude < 13f)) continue;
                landmarks.Add(at); made++;
                string kind = land[nextLand++ % land.Length];
                var lm = new FBMesh();
                Color top = L.era == "egypt" ? new Color(0.9f, 0.74f, 0.46f) : L.era == "medieval" ? new Color(0.3f, 0.52f, 0.25f) : L.era == "west" ? new Color(0.84f, 0.6f, 0.38f)
                          : L.era == "future" ? new Color(0.16f, 0.2f, 0.34f) : L.era == "rift" ? new Color(0.36f, 0.2f, 0.52f) : new Color(0.52f, 0.46f, 0.3f);
                lm.Col(top).Cyl(0, -0.5f, 0, 5.4f, 5.8f, 0.5f, 12).Col(top * 0.6f).Cyl(0, -5.5f, 0, 0.6f, 5.4f, 5f, 12);
                lm.Push(Vector3.zero, R(-18f, 18f) + (dir.x > 0.3f ? -16f : dir.x < -0.3f ? 16f : 0f), kind == "mammoth" && dir.x < 0 ? 0.85f : 0.9f);
                FBEraArt.Prop(lm, kind, R);
                lm.Pop();
                EraObject("Landmark_" + kind, lm.Make("Landmark_" + L.id + "_" + i + "_" + made), root, at + Vector3.down * 2.5f);
            }
        }
        landmarks.Clear();
        foreach (var w in L.walls ?? new Wall[0])
        {
            Vector3 a = new Vector3(w.x1, w.h, w.z1), c = new Vector3(w.x2, w.h, w.z2);
            var b = new FBMesh();
            for (float s = 1.2f, len = (c - a).magnitude; s < len - 0.6f; s += R(2.4f, 4f))
            {
                b.Push(Vector3.Lerp(a, c, s / len), R(0, 360), R(0.65f, 0.95f));
                FBEraArt.Prop(b, small[rng.Next(small.Length)], R);
                b.Pop();
            }
            if (b.Count > 0) EraObject("WallProps", b.Make("WallProps_" + L.id), root, Vector3.zero);
        }
    }
    static readonly List<Vector3> landmarks = new List<Vector3>();

    static bool NearLink(LevelLayout L, int room, Vector3 p, float margin)
    {
        foreach (var lk in L.links)
            if ((lk.a == room || lk.b == room) && DistToSegment(p, RoomCenter(L.rooms[lk.a]), RoomCenter(L.rooms[lk.b])) < lk.width * 0.5f + margin) return true;
        return false;
    }

    // Far enough from every room and bridge, and not standing in front (south) of a nearby room.
    static bool Clear(LevelLayout L, Vector3 p, float r)
    {
        foreach (var rm in L.rooms)
        {
            float hx = rm.w * 0.5f + Rim, hz = (rm.disc != 0 ? rm.w : rm.d) * 0.5f + Rim;
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - rm.x) - hx), dz = Mathf.Max(0f, Mathf.Abs(p.z - rm.z) - hz);
            if (dx * dx + dz * dz < r * r) return false;
            if (p.z < rm.z && rm.z - hz - p.z < 15f && Mathf.Abs(p.x - rm.x) < hx + 3f) return false;
        }
        foreach (var lk in L.links) if (DistToSegment(p, RoomCenter(L.rooms[lk.a]), RoomCenter(L.rooms[lk.b])) < r + 2.5f) return false;
        return true;
    }

    // ---------------------------------------------------------------- traps, weapons, beacons, bosses
    static void BuildHazards(LevelLayout L, Transform play)
    {
        var bosses = play.GetComponentsInChildren<EnemyController>(true);
        int n = 0;
        foreach (var h in L.hazards ?? new HazardSpec[0])
        {
            var pts = new List<Vector3>();
            for (int i = 0; i + 1 < h.pts.Length; i += 2) pts.Add(new Vector3(h.pts[i], 0f, h.pts[i + 1]));
            var go = new GameObject("Trap_" + h.visual + "_" + n++);
            go.transform.SetParent(play, false);
            go.transform.position = pts[0];
            var f = go.AddComponent<FBHazard>();
            f.kind = (FBHazard.Kind)h.kind; f.spots = pts.ToArray();
            f.period = h.period; f.speed = h.speed; f.radius = h.radius; f.area = h.area; f.offset = h.offset; f.damage = h.damage;
            float s = h.visual == "boulder" || h.visual == "tumbleweed" ? h.radius * 0.75f : 1f;
            string vis = h.visual;
            f.visual = EraObject(vis, EraMesh("Trap_" + vis + "_" + Mathf.RoundToInt(s * 100), b => { b.Push(Vector3.zero, 0f, s); FBEraArt.Trap(b, vis); b.Pop(); }), go.transform, pts[0]);
            if (f.kind == FBHazard.Kind.Laser) f.visual.transform.localScale = new Vector3(1f, 1f, h.area);
            f.visual.SetActive(false);
            var mark = new FBMesh();
            FBEraArt.TrapMark(mark, f.kind, vis, f.spots, h.radius);
            if (mark.Count > 0) EraObject("TrapMark", mark.Make("TrapMark_" + L.id + "_" + n), go.transform, Vector3.zero);
            if (string.IsNullOrEmpty(h.boss)) continue;
            f.armed = false;
            foreach (var e in bosses)
            {
                var fb = e.GetComponent<FBBoss>();
                if (fb != null && Matches(h.boss, LocId(e.gameObject))) fb.hazards = fb.hazards.Concat(new[] { f }).ToArray();
            }
        }
    }

    static bool Matches(string spec, string id) { return spec == id || spec.EndsWith("/" + id); }

    static void AddBossPhases(LevelLayout L, Transform play)
    {
        foreach (var ph in L.phases ?? new PhaseSpec[0])
        {
            int n = 0;
            foreach (var ec in play.GetComponentsInChildren<EnemyController>(true))
            {
                if (!Matches(ph.enemy, LocId(ec.gameObject))) continue;
                var f = ec.gameObject.AddComponent<FBBoss>();
                f.title = ph.title; f.shouts = ph.shouts ?? new string[0];
                n++;
            }
            if (n == 0) Debug.LogWarning("[FBLevelGen] " + L.id + ": no boss " + ph.enemy);
        }
    }

    static GameObject MakeWeaponPickup(Transform parent, Vector3 pos, int kind)
    {
        var go = new GameObject("WeaponPickup");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var model = EraObject("Model", EraMesh("Weapon_" + FBWeapon.Names[kind].Replace(" ", ""), b => FBEraArt.Weapon(b, kind)), go.transform, pos + Vector3.up * 0.15f);
        model.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);
        model.transform.localScale = Vector3.one * 1.9f;
        var p = go.AddComponent<FBPickup>();
        p.weapon = kind; p.weaponModel = model; p.pickupText = "Got the " + FBWeapon.Names[kind] + "!";
        // A glowing pad so it's easy to spot.
        var pad = EraObject("Pad", EraMesh("WeaponPad", b => b.Col(1f, 0.8f, 0.25f, true).Torus(Vector3.zero, 0.95f, 0.06f, 24, 4).Col(1f, 0.45f, 0.8f, true).Torus(Vector3.zero, 0.7f, 0.04f, 24, 4)), go.transform, pos + Vector3.up * 0.05f);
        pad.name = "Pad";
        return go;
    }

    static void AddBeacon(LevelLayout L, FBPlate plate, Transform root)
    {
        string era = L.era;
        var at = plate.transform.position; at.y = 0f;
        at += new Vector3(0f, 0f, 1.5f);
        var off = EraObject("Beacon", EraMesh("Beacon_" + era, b => FBEraArt.Beacon(b, era, false)), null, at);
        var on = EraObject("BeaconLit", EraMesh("BeaconLit_" + era, b => FBEraArt.Beacon(b, era, true)), null, at);
        off.transform.SetParent(root, true);
        on.transform.SetParent(root, true);
        on.SetActive(false);
        plate.lightUp = on;
    }

    static void FillFxBank(LevelLayout L, FBFxBank fb)
    {
        string era = L.era;
        Func<string, GameObject> make = kind =>
        {
            var g = EraObject("Fx_" + kind, EraMesh("Fx_" + kind + "_" + era, b => FBEraArt.Fx(b, kind, era)), fb.transform, Vector3.zero);
            g.SetActive(false);
            return g;
        };
        fb.spike = make("spike"); fb.bomb = make("bomb"); fb.tornado = make("tornado"); fb.beam = make("beam");
    }
}
