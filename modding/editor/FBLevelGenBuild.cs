using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Level generator: turns a layout (mod_src/tools/layouts.py -> Assets/Mods/SpaceTime/layouts.json) into a brand-new
// level. Islands, bridges and walls are generated meshes; puzzles are wired from the game's own node scripts
// (SwitchNode pressure plates, ConditionNode kill/hit checks, BranchNode AND-locks, ActionNode gates and bridges).
// The level's existing scene (copied and themed by make_levels.py) only supplies the kit: enemies, plates, gates,
// star cages, chests, NPCs, the end teleporter, lights, music and the gameplay loader.
public static partial class FBLevelGen
{
    [Serializable] public class LayoutFile { public LevelLayout[] levels; }
    [Serializable] public class LevelLayout
    {
        public string id, sky, light, era;
        public float hp = 1f, dmg = 1f;
        public int start, end, seed;
        public Room[] rooms; public Link[] links; public Wall[] walls; public Thing[] things; public BossTune[] bosses;
        public string questName, intro;
        public QStep[] steps; public AbilitySpec[] abilities;
        public Variant[] variants; public CostumeSpec[] costumes; public HazardSpec[] hazards; public PhaseSpec[] phases;
    }
    [Serializable] public class QStep
    {
        public int kind; public string text, target, dlg, done; public float[] pts; public float radius; public string[] opens; public int weapon = -1; public string style;
    }
    [Serializable] public class AbilitySpec
    {
        public string enemy, template, shout; public int kind, count; public float cooldown, range, damage, radius;
    }
    [Serializable] public class Room
    {
        public string name; public float x, z, w, d, survive; public int disc, lockIn, floor;
        public string[] enemies, wave2, wave3, wave4, wave5;
    }
    [Serializable] public class Link
    {
        public string name;
        public int a, b, hidden; public float width = 4f, time;
        public string gate;      // "" open, "quest" (opened by an objective), side puzzles: plate, timed, hidden, crystals
        public float[] pts;      // x,z pairs: plates / targets
        public int[] rooms;      // rooms that must be cleared ("rooms" token)
    }
    [Serializable] public class Wall { public float x1, z1, x2, z2, t = 1.2f, h = 2.4f; }
    [Serializable] public class Thing { public string kind; public float x, z, rot; public int bit; }
    [Serializable] public class BossTune
    {
        public string id, moves; public float hp = 1f, dmg = 1f, speed = 1f, armor;
    }

    const float Rim = 1.6f;          // visual island border beyond the walkable area
    const float RoomDepth = 1.6f;    // island side wall height before the rocky underside

    class Kit
    {
        public Dictionary<string, GameObject> enemies = new Dictionary<string, GameObject>();
        public GameObject plate, gate, chest, rare, grass, target, boulder;
        public Dictionary<int, GameObject> stars = new Dictionary<int, GameObject>();
        public List<GameObject> decorTall = new List<GameObject>(), decorSmall = new List<GameObject>();
        public Material ground, skirt;
        public Transform root;
    }

    static System.Random rng;
    static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

    public static void Generate()
    {
        int code = 1;
        try
        {
            AssetDatabase.Refresh();
            var file = JsonUtility.FromJson<LayoutFile>(File.ReadAllText(ModRoot + "/layouts.json"));
            var paths = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(ModRoot + "/levels.txt"))
            {
                var p = line.Trim().Split('|');
                if (p.Length >= 2) paths[p[0]] = ModRoot + "/" + p[1];
            }
            string only = Environment.GetEnvironmentVariable("FB_LEVELS");
            foreach (var L in file.levels)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(L.id)) continue;
                GenerateLevel(L, paths);
            }
            code = 0;
        }
        catch (Exception e) { Debug.LogError("[FBLevelGen] " + e); }
        if (Environment.GetEnvironmentVariable("FB_SNAP") == "1") Snapshot();
        if (Environment.GetEnvironmentVariable("FB_GEN_ONLY") == "1") EditorApplication.Exit(code);
    }

    static void GenerateLevel(LevelLayout L, Dictionary<string, string> paths)
    {
        rng = new System.Random(L.seed != 0 ? L.seed : L.id.GetHashCode());
        var scene = EditorSceneManager.OpenScene(paths[L.id], OpenSceneMode.Single);
        string dir = ModRoot + "/" + L.id;

        var kit = new Kit();
        var kitRoot = new GameObject("_kit");
        kitRoot.SetActive(false);
        kit.root = kitRoot.transform;

        // ---- collect the kit from this scene (before anything is deleted) ----
        var groundR = FindAll<MeshRenderer>().FirstOrDefault(r => r.name.Contains("Ground_mdl") && !r.name.Contains("Skirt"))
                      ?? FindAll<MeshRenderer>().FirstOrDefault(r => r.sharedMaterial && r.sharedMaterial.shader.name == "RHI/Terrain");
        var skirtR = FindAll<MeshRenderer>().FirstOrDefault(r => r.name.Contains("Skirt"));
        kit.ground = groundR ? groundR.sharedMaterial : null;
        kit.skirt = skirtR ? skirtR.sharedMaterial : kit.ground;

        foreach (var ec in FindAll<EnemyController>())
        {
            string key = LocId(ec.gameObject);
            if (!kit.enemies.ContainsKey(key)) kit.enemies[key] = Stash(kit, ec.gameObject);
        }
        // Prefer a plate model with a single switch tile (some models hold a grid of tiles).
        var plates = FindAll<SwitchNode>().Where(s => s.name.Contains("PressurePlate")).ToList();
        var sw = plates.FirstOrDefault(s => PlateRoot(s.transform).GetComponentsInChildren<SwitchNode>(true).Length == 1) ?? plates.FirstOrDefault();
        if (sw) kit.plate = Stash(kit, PlateRoot(sw.transform).gameObject);
        var gate = FindAll<Transform>().FirstOrDefault(t => t.name == "largeGate");
        if (gate) kit.gate = Stash(kit, gate.gameObject);
        foreach (var sc in FindAll<StarCage>())
            if (!kit.stars.ContainsKey(sc.ProgressBit)) kit.stars[sc.ProgressBit] = Stash(kit, sc.gameObject);
        var bo = FindAll<BreakableObject>();
        kit.chest = StashFirst(kit, bo.Where(b => b.name.StartsWith("RegularChest")));
        kit.rare = StashFirst(kit, bo.Where(b => b.name.StartsWith("Rare Chest")));
        kit.grass = StashFirst(kit, bo.Where(b => b.name == "tall grass")) ?? StashFirst(kit, bo.Where(b => b.name == "shortGrass"));
        kit.target = StashFirst(kit, bo.Where(b => b.name.Contains("Pole")));
        kit.boulder = StashFirst(kit, bo.Where(b => b.name.Contains("Boulder")));

        // Decor: plain mesh props (rocks, trees, crystals, crates) with no gameplay scripts.
        var seenMesh = new HashSet<string>();
        foreach (var mf in FindAll<MeshFilter>())
        {
            if (mf.sharedMesh == null || seenMesh.Contains(mf.sharedMesh.name)) continue;
            var r = mf.GetComponent<MeshRenderer>();
            if (r == null || r.sharedMaterial == null || !r.enabled) continue;
            if (mf.GetComponentInParent<MonoBehaviour>() is BaseNode) continue;
            if (mf.GetComponentInParent<EntityController>() != null) continue;
            if (mf.gameObject.layer != 0) continue;
            string n = mf.sharedMesh.name;
            if (n.Contains("Ground") || n.Contains("Skirt") || n.Contains("Decal") || n.Contains("Gate") || n.Contains("Plate")
                || n.Contains("Combined") || n.StartsWith("pb") || n.Contains("Wall") && n.Contains("Long")) continue;
            if (r.sharedMaterial.shader.name.Contains("Decal") || r.sharedMaterial.shader.name.Contains("Terrain")) continue;
            var size = r.bounds.size;
            float foot = Mathf.Max(size.x, size.z);
            if (foot > 9f || foot < 0.4f) continue;
            seenMesh.Add(n);
            var copy = new GameObject("decor_" + n);
            copy.transform.SetParent(kit.root, false);
            copy.transform.localScale = mf.transform.lossyScale;
            copy.transform.rotation = mf.transform.rotation;
            copy.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var cr = copy.AddComponent<MeshRenderer>();
            cr.sharedMaterials = r.sharedMaterials;
            if (size.y > 1.3f) kit.decorTall.Add(copy); else if (size.y > 0.25f) kit.decorSmall.Add(copy);
        }

        // Pieces this scene lacks come from the other mod scenes ("level/name" in the layout, or defaults).
        var imports = new List<KeyValuePair<string, string>>();
        foreach (var room in L.rooms)
            foreach (var spec in (room.enemies ?? new string[0]).Concat(room.wave2 ?? new string[0]).Concat(room.wave3 ?? new string[0]).Concat(room.wave4 ?? new string[0]).Concat(room.wave5 ?? new string[0]))
            {
                string id = spec.Split(':')[0];
                if (id.Contains("/") && !kit.enemies.ContainsKey(id)) imports.Add(new KeyValuePair<string, string>(id, id));
            }
        if (!kit.plate) imports.Add(new KeyValuePair<string, string>("@plate", "galactic1/@plate"));
        if (!kit.gate) imports.Add(new KeyValuePair<string, string>("@gate", "galactic1/@gate"));
        if (!kit.stars.ContainsKey(1)) imports.Add(new KeyValuePair<string, string>("@star1", "era1/@star1"));
        if (!kit.stars.ContainsKey(2)) imports.Add(new KeyValuePair<string, string>("@star2", "era1/@star2"));
        if (!kit.target) imports.Add(new KeyValuePair<string, string>("@target", "era2/@target"));
        if (!kit.chest) imports.Add(new KeyValuePair<string, string>("@chest", "galactic1/@chest"));
        if (!kit.grass) imports.Add(new KeyValuePair<string, string>("@grass", "galactic1/@grass"));
        if (!kit.boulder && L.id != "galactic2") imports.Add(new KeyValuePair<string, string>("@boulder", "galactic2/@boulder"));
        // Summon templates that this level's own scene doesn't have.
        foreach (var ab in L.abilities ?? new AbilitySpec[0])
            if (!string.IsNullOrEmpty(ab.template) && ab.template.Contains("/") && !kit.enemies.ContainsKey(ab.template))
                imports.Add(new KeyValuePair<string, string>(ab.template, ab.template));
        Import(kit, imports, paths, scene);
        MakeVariants(L, kit);
        DressEnemies(L, kit);

        // ---- keep the level's plumbing, delete everything else ----
        var keep = new HashSet<GameObject>();
        GameObject envRoot = null;
        foreach (var dls in FindAll<DynamicLightSettings>()) { envRoot = dls.gameObject; break; }
        var spawn = FindAll<PlayerSpawnPoint>().First().gameObject;
        var tfg = FindAll<QuestEndTFG>().First().gameObject;
        var npcs = FindAll<QuestStoryNPC>().Select(n => n.gameObject).Concat(FindAll<LevelNPC>().Select(n => n.gameObject)).ToList();
        foreach (var go in new[] { spawn, tfg }.Concat(npcs)) { go.transform.SetParent(null, true); keep.Add(go); }
        // Keep only the objects carrying these scripts (their roots can hold the whole original level).
        foreach (var t in FindAll<LoadSceneAdditive>().Cast<Component>().Concat(FindAll<SimpleMusicPlay>()).Concat(FindAll<SimpleAmbientSFX>()))
        {
            if (t.GetComponentsInChildren<SwitchNode>(true).Length > 0 || t.GetComponentsInChildren<EnemyController>(true).Length > 0
                || t.GetComponentsInChildren<MeshRenderer>(true).Length > 3)
                for (int i = t.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(t.transform.GetChild(i).gameObject);
            t.transform.SetParent(null, true);
            keep.Add(t.gameObject);
        }
        var dirLights = FindAll<Light>().Where(l => l.type == LightType.Directional).ToList();
        foreach (var l in dirLights) { l.transform.SetParent(null, true); keep.Add(l.gameObject); }
        keep.Add(kitRoot);
        if (envRoot != null)
        {
            envRoot.transform.SetParent(null, true);
            keep.Add(envRoot);
            for (int i = envRoot.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(envRoot.transform.GetChild(i).gameObject);
            var mc = envRoot.GetComponent<RHICommon.MeshCombiner>();
            if (mc) UnityEngine.Object.DestroyImmediate(mc);
            foreach (var c in envRoot.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(c);
        }
        foreach (var go in scene.GetRootGameObjects())
            if (!keep.Contains(go)) UnityEngine.Object.DestroyImmediate(go);
        foreach (var sn in npcs) { var qs = sn.GetComponent<QuestStoryNPC>(); if (qs) qs.TFG = null; }

        if (envRoot == null) { envRoot = new GameObject("Env_Gen"); envRoot.AddComponent<MeshPrelighter>(); }
        // Generated geometry is built in world space, so the environment root must sit at the origin.
        envRoot.transform.position = Vector3.zero; envRoot.transform.rotation = Quaternion.identity; envRoot.transform.localScale = Vector3.one;
        var geo = new GameObject("Env_Gen_Islands").transform;
        geo.SetParent(envRoot.transform, false);
        var play = new GameObject("Gameplay_Gen").transform;

        // ---- geometry ----
        Bounds lb = LevelBounds(L);
        if (IsEra(L)) { float side = Mathf.Max(lb.size.x, lb.size.z); lb.size = new Vector3(side, lb.size.y, side); }   // square, so floor patterns aren't stretched
        Directory.CreateDirectory(dir);
        var groundMat = GroundMaterial(L, kit, lb, dir);
        if (IsEra(L)) kit.skirt = null;   // some eras' own cliffs use a shader our textures don't fit
        var skirtMat = SkirtMaterial(kit, dir);
        if (IsEra(L)) EraGround(L, groundMat, skirtMat, lb.size.x);
        var walk = new List<Mesh>();
        var bridges = new Dictionary<int, GameObject>();

        for (int i = 0; i < L.rooms.Length; i++)
        {
            var rm = L.rooms[i];
            var top = rm.disc != 0 ? DiscTop(rm.x, rm.z, rm.w * 0.5f + Rim, 0f) : RectTop(rm.x, rm.z, rm.w + 2 * Rim, rm.d + 2 * Rim, 0f);
            MakeGround(geo, "Env_Gen_Ground_" + i, top, groundMat, lb, true);
            MakeSkirt(geo, "Env_Gen_Skirt_" + i, top, skirtMat, RoomDepth, Mathf.Max(rm.w, rm.d) * 0.55f + 3f);
            walk.Add(rm.disc != 0 ? Slab(DiscTop(rm.x, rm.z, rm.w * 0.5f, 0f)) : Slab(RectTop(rm.x, rm.z, rm.w, rm.d, 0f)));
        }
        for (int i = 0; i < L.links.Length; i++)
        {
            var lk = L.links[i];
            Vector3 a = RoomCenter(L.rooms[lk.a]), b = RoomCenter(L.rooms[lk.b]);
            var strip = Strip(a, b, lk.width + 1.2f, -0.03f);
            var bridge = new GameObject("Env_Gen_Bridge_" + i);
            bridge.transform.SetParent(geo, false);
            MakeGround(bridge.transform, "Env_Gen_GroundBridge_" + i, strip, groundMat, lb, true);
            MakeSkirt(bridge.transform, "Env_Gen_BridgeSkirt_" + i, strip, skirtMat, 0.9f, 1.6f);
            bridges[i] = bridge;
            walk.Add(Slab(Strip(a, b, lk.width, 0f)));
        }
        if (IsEra(L)) { kit.decorTall.Clear(); kit.decorSmall.Clear(); }   // eras have their own scenery
        foreach (var w in L.walls ?? new Wall[0]) MakeWall(geo, w, skirtMat, kit);

        // Decor around island rims (never on bridges).
        for (int i = 0; i < L.rooms.Length; i++) Decorate(geo, L, i, kit);
        if (IsEra(L)) BuildScenery(L);

        // Lights: one coloured point light per island so the prelighter gives each its own mood.
        Color lc = ParseColor(L.light, new Color(1f, 0.95f, 0.85f));
        foreach (var l in FindAll<Light>()) if (l.type != LightType.Directional) UnityEngine.Object.DestroyImmediate(l.gameObject);
        var lights = new GameObject("Lights_Gen").transform;
        for (int i = 0; i < L.rooms.Length; i++)
        {
            var rm = L.rooms[i];
            var lgo = new GameObject("RoomLight_" + i);
            lgo.transform.SetParent(lights, false);
            lgo.transform.position = new Vector3(rm.x, 7f, rm.z);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = Mathf.Max(rm.w, rm.d) * 0.9f + 6f;
            l.intensity = 0.55f;
            l.color = Color.Lerp(lc, Color.white, (i % 3) * 0.2f);
        }
        var prel = envRoot.GetComponent<MeshPrelighter>();
        if (prel != null) { prel.lightParent = null; }   // FBModBuilder calls BalanceLight last, after it has tinted the lights

        // ---- gameplay ----
        var startR = L.rooms[L.start];
        Vector3 spawnPos = RoomCenter(startR);
        var spawnThing = (L.things ?? new Thing[0]).FirstOrDefault(t => t.kind == "spawn");
        if (spawnThing != null) spawnPos = new Vector3(spawnThing.x, 0f, spawnThing.z);
        spawn.transform.position = spawnPos;
        var firstLink = L.links.FirstOrDefault(k => k.a == L.start || k.b == L.start);
        if (firstLink != null)
        {
            var other = RoomCenter(L.rooms[firstLink.a == L.start ? firstLink.b : firstLink.a]);
            spawn.transform.rotation = Quaternion.LookRotation(Flat(other - spawnPos));
        }
        for (int i = 0; i < npcs.Count; i++)
        {
            var nt = (L.things ?? new Thing[0]).Where(t => t.kind == "npc").ElementAtOrDefault(i);
            Vector3 np = nt != null ? new Vector3(nt.x, 0f, nt.z) : spawnPos + Quaternion.Euler(0, 140 + 80 * i, 0) * spawn.transform.forward * 3.2f;
            npcs[i].transform.position = np;
            npcs[i].transform.rotation = Quaternion.LookRotation(Flat(spawnPos - np) + new Vector3(0.001f, 0, 0));
        }
        var endThing = (L.things ?? new Thing[0]).FirstOrDefault(t => t.kind == "tfg");
        tfg.transform.position = endThing != null ? new Vector3(endThing.x, 0f, endThing.z) : RoomCenter(L.rooms[L.end]);

        BuildGameplay(L, kit, play, bridges, npcs, tfg.GetComponent<QuestEndTFG>());
        foreach (var t in L.things ?? new Thing[0]) PlaceThing(t, kit, play);

        // ---- navmesh ----
        var data = BakeNav(walk, L.walls ?? new Wall[0]);
        string navPath = dir + "/" + L.id + "_NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(data, navPath);
        var navSettings = new SerializedObject(UnityEditor.AI.NavMeshBuilder.navMeshSettingsObject);
        navSettings.FindProperty("m_NavMeshData").objectReferenceValue = data;
        navSettings.ApplyModifiedPropertiesWithoutUndo();

        UnityEngine.Object.DestroyImmediate(kitRoot);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[FBLevelGen] built " + L.id + ": " + L.rooms.Length + " islands, " + L.links.Length + " links, " +
                  FindAll<EnemyController>(true).Length + " enemies, " + (L.steps ?? new QStep[0]).Length + " objectives, " + FindAll<FBAbility>(true).Length + " enemy moves");
    }

    // ---------------------------------------------------------------- kit helpers
    static T[] FindAll<T>(bool includeInactive = true) where T : UnityEngine.Object
    {
        return UnityEngine.Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
    }

    static GameObject Stash(Kit kit, GameObject src)
    {
        var c = UnityEngine.Object.Instantiate(src, kit.root);
        c.name = src.name;
        c.transform.localPosition = Vector3.zero;
        return c;
    }

    static GameObject StashFirst(Kit kit, IEnumerable<BreakableObject> list)
    {
        var b = list.FirstOrDefault();
        return b ? Stash(kit, b.gameObject) : null;
    }

    static Transform PlateRoot(Transform t)
    {
        var root = t;
        while (root.parent != null)
        {
            string n = root.parent.name.ToLowerInvariant();
            if (n.Contains("pressureplate") || n.Contains("trigger") || n.Contains("button")) root = root.parent; else break;
        }
        return root;
    }

    static void Import(Kit kit, List<KeyValuePair<string, string>> imports, Dictionary<string, string> paths, Scene target)
    {
        foreach (var group in imports.GroupBy(kv => kv.Value.Split('/')[0]))
        {
            if (!paths.ContainsKey(group.Key)) { Debug.LogWarning("[FBLevelGen] no scene " + group.Key); continue; }
            var src = EditorSceneManager.OpenScene(paths[group.Key], OpenSceneMode.Additive);
            foreach (var kv in group)
            {
                string what = kv.Value.Substring(kv.Value.IndexOf('/') + 1);
                GameObject found = null;
                var roots = src.GetRootGameObjects();
                Func<IEnumerable<GameObject>> all = () => roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject);
                // Levels generated earlier in this run only have converted plates (tile marked by FBPlate).
                if (what == "@plate" && (found = all().FirstOrDefault(g => g.name == "PressurePlate_Gen")) != null) { }
                else if (what == "@plate") { var s = all().Select(g => g.GetComponent<SwitchNode>()).FirstOrDefault(s2 => s2 && s2.name.Contains("PressurePlate")); if (s) found = PlateRoot(s.transform).gameObject; }
                else if (what == "@gate") found = all().FirstOrDefault(g => g.name == "largeGate");
                else if (what.StartsWith("@star")) found = all().FirstOrDefault(g => g.GetComponent<StarCage>() && g.GetComponent<StarCage>().ProgressBit == int.Parse(what.Substring(5)));
                else if (what == "@target") found = all().FirstOrDefault(g => g.GetComponent<BreakableObject>() && g.name.Contains("Pole"));
                else if (what == "@chest") found = all().FirstOrDefault(g => g.GetComponent<BreakableObject>() && g.name.StartsWith("RegularChest"));
                else if (what == "@grass") found = all().FirstOrDefault(g => g.GetComponent<BreakableObject>() && g.name == "tall grass");
                else if (what == "@boulder") found = all().FirstOrDefault(g => g.GetComponent<BreakableObject>() && g.name.Contains("Boulder"));
                else found = all().FirstOrDefault(g => g.GetComponent<EnemyController>() && LocId(g) == what);
                if (found == null) { Debug.LogWarning("[FBLevelGen] import not found: " + kv.Value); continue; }
                var copy = UnityEngine.Object.Instantiate(found);
                copy.name = found.name;
                // This level's layout says what moves it has, not the level it came from.
                foreach (var mv in copy.GetComponentsInChildren<FBAbility>(true)) UnityEngine.Object.DestroyImmediate(mv);
                foreach (var mv in copy.GetComponentsInChildren<FBBoss>(true)) UnityEngine.Object.DestroyImmediate(mv);
                SceneManager.MoveGameObjectToScene(copy, target);
                copy.transform.SetParent(kit.root, false);
                copy.transform.localPosition = Vector3.zero;
                switch (kv.Key)
                {
                    case "@plate": kit.plate = copy; break;
                    case "@gate": kit.gate = copy; break;
                    case "@star1": kit.stars[1] = copy; break;
                    case "@star2": kit.stars[2] = copy; break;
                    case "@target": kit.target = copy; break;
                    case "@chest": kit.chest = copy; break;
                    case "@grass": kit.grass = copy; break;
                    case "@boulder": kit.boulder = copy; break;
                    default: kit.enemies[kv.Key] = copy; break;
                }
            }
            EditorSceneManager.CloseScene(src, true);
        }
    }

    static GameObject Spawn(GameObject template, Transform parent, Vector3 pos, float yaw)
    {
        var go = UnityEngine.Object.Instantiate(template, parent);
        go.name = template.name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * template.transform.rotation;
        go.SetActive(true);
        return go;
    }

    // ---------------------------------------------------------------- geometry
    static Vector3 RoomCenter(Room r) { return new Vector3(r.x, 0f, r.z); }
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }

    static Bounds LevelBounds(LevelLayout L)
    {
        var b = new Bounds(RoomCenter(L.rooms[0]), Vector3.zero);
        foreach (var r in L.rooms) b.Encapsulate(new Bounds(RoomCenter(r), new Vector3(r.w + 2 * Rim + 4, 1, (r.disc != 0 ? r.w : r.d) + 2 * Rim + 4)));
        return b;
    }

    static List<Vector3> RectTop(float x, float z, float w, float d, float y)
    {
        return new List<Vector3> { new Vector3(x - w / 2, y, z - d / 2), new Vector3(x - w / 2, y, z + d / 2), new Vector3(x + w / 2, y, z + d / 2), new Vector3(x + w / 2, y, z - d / 2) };
    }

    static List<Vector3> DiscTop(float x, float z, float r, float y)
    {
        var pts = new List<Vector3>();
        int n = 36;
        for (int i = 0; i < n; i++)
        {
            float a = -i * Mathf.PI * 2f / n;
            pts.Add(new Vector3(x + Mathf.Cos(a) * r, y, z + Mathf.Sin(a) * r));
        }
        return pts;
    }

    static List<Vector3> Strip(Vector3 a, Vector3 b, float width, float y)
    {
        var dir = Flat(b - a);
        var side = new Vector3(dir.z, 0f, -dir.x) * (width * 0.5f);
        a.y = b.y = y;
        return new List<Vector3> { a - side, b - side, b + side, a + side };
    }

    // Convex polygon (clockwise seen from above) -> fan-triangulated top face.
    static Mesh Polygon(List<Vector3> poly, Bounds lb)
    {
        var verts = new List<Vector3>(poly);
        var c = Vector3.zero;
        foreach (var p in poly) c += p;
        c /= poly.Count;
        verts.Add(c);
        var tris = new List<int>();
        for (int i = 0; i < poly.Count; i++) { tris.Add(poly.Count); tris.Add(i); tris.Add((i + 1) % poly.Count); }
        var uv = verts.Select(v => new Vector2((v.x - lb.min.x) / lb.size.x, (v.z - lb.min.z) / lb.size.z)).ToList();
        var m = new Mesh();
        m.SetVertices(verts); m.SetTriangles(tris, 0); m.SetUVs(0, uv);
        m.SetColors(verts.Select(v => Color.white).ToList());
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static void MakeGround(Transform parent, string name, List<Vector3> poly, Material mat, Bounds lb, bool collide)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("Navigable");
        var mesh = Polygon(poly, lb);
        mesh.name = name;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        SaveMesh(mesh);
    }

    // Island sides: a short cliff band, then a rocky underside tapering to a point far below.
    static void MakeSkirt(Transform parent, string name, List<Vector3> poly, Material mat, float depth, float tail)
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        var c = Vector3.zero; foreach (var p in poly) c += p; c /= poly.Count;
        int n = poly.Count;
        float per = 0f;
        // Densify edges so the underside looks lumpy instead of a clean pyramid.
        var ring = new List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = poly[i], p1 = poly[(i + 1) % n];
            int steps = Mathf.Max(1, Mathf.CeilToInt((p1 - p0).magnitude / 2.5f));
            for (int s = 0; s < steps; s++) ring.Add(Vector3.Lerp(p0, p1, s / (float)steps));
        }
        int m = ring.Count;
        var tip = c + Vector3.down * (depth + tail);
        for (int i = 0; i <= m; i++)
        {
            var p = ring[i % m];
            if (i > 0) per += (p - ring[i - 1]).magnitude;
            float jag = 0.35f + 0.65f * Mathf.PerlinNoise(p.x * 0.31f, p.z * 0.29f);
            var mid = p + Vector3.down * depth;
            var low = Vector3.Lerp(mid, tip, 0.45f) + (p - c).normalized * (0.6f * jag) + Vector3.down * jag;
            verts.Add(p); verts.Add(mid); verts.Add(low); verts.Add(tip);
            float u = per / 4f;
            uvs.Add(new Vector2(u, 1f)); uvs.Add(new Vector2(u, 1f - depth / 4f)); uvs.Add(new Vector2(u, 1f - (depth + tail * 0.45f) / 4f)); uvs.Add(new Vector2(u, 1f - (depth + tail) / 4f));
        }
        for (int i = 0; i < m; i++)
        {
            int a = i * 4, b = (i + 1) * 4;
            for (int k = 0; k < 3; k++)
            {
                tris.Add(a + k); tris.Add(a + k + 1); tris.Add(b + k);
                tris.Add(b + k); tris.Add(a + k + 1); tris.Add(b + k + 1);
            }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.SetColors(verts.Select(v => Color.Lerp(new Color(0.55f, 0.55f, 0.6f), Color.white, Mathf.Clamp01(1f + v.y / 3f))).ToList());
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        SaveMesh(mesh);
    }

    static void MakeWall(Transform parent, Wall w, Material mat, Kit kit)
    {
        Vector3 a = new Vector3(w.x1, 0, w.z1), b = new Vector3(w.x2, 0, w.z2);
        var poly = Strip(a, b, w.t, w.h);
        // a box: top + four sides
        var go = new GameObject("Env_Gen_Wall");
        go.transform.SetParent(parent, false);
        var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        Action<Vector3, Vector3, Vector3, Vector3> quad = (p0, p1, p2, p3) =>
        {
            int s = verts.Count;
            verts.AddRange(new[] { p0, p1, p2, p3 });
            float lu = (p1 - p0).magnitude / 4f, lv = (p3 - p0).magnitude / 4f;
            uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(lu, 0), new Vector2(lu, lv), new Vector2(0, lv) });
            tris.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        };
        var down = Vector3.down * (w.h + 0.2f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p0 = poly[i], p1 = poly[(i + 1) % 4];
            quad(p0 + down, p1 + down, p1, p0);
        }
        quad(poly[0], poly[1], poly[2], poly[3]);
        var mesh = new Mesh { name = "Env_Gen_Wall_" + Mathf.Abs((w.x1 + w.z1 * 7 + w.x2 * 13).GetHashCode()) };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.SetColors(verts.Select(v => Color.white).ToList());
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        SaveMesh(mesh);
        // Props on top so walls read as rock ridges / ruins rather than plain boxes.
        if (kit.decorSmall.Count + kit.decorTall.Count > 0)
        {
            float len = (b - a).magnitude;
            for (float s = 1f; s < len; s += 3f)
            {
                var src = kit.decorTall.Count > 0 && rng.NextDouble() < 0.6 ? kit.decorTall[rng.Next(kit.decorTall.Count)] : kit.decorSmall.Count > 0 ? kit.decorSmall[rng.Next(kit.decorSmall.Count)] : kit.decorTall[0];
                var d = UnityEngine.Object.Instantiate(src, go.transform);
                d.SetActive(true);
                d.transform.position = Vector3.Lerp(a, b, s / len) + Vector3.up * (w.h * 0.55f);
                d.transform.rotation = Quaternion.Euler(0, R(0, 360), 0) * src.transform.rotation;
                d.transform.localScale = src.transform.localScale * R(0.8f, 1.15f);
            }
        }
    }

    static void Decorate(Transform parent, LevelLayout L, int i, Kit kit)
    {
        if (kit.decorTall.Count == 0 && kit.decorSmall.Count == 0) return;
        var rm = L.rooms[i];
        var c = RoomCenter(rm);
        var ring = rm.disc != 0 ? DiscTop(rm.x, rm.z, rm.w * 0.5f + Rim * 0.55f, 0) : RectTop(rm.x, rm.z, rm.w + Rim * 1.1f, rm.d + Rim * 1.1f, 0);
        var segs = new List<Vector3>();
        for (int k = 0; k < ring.Count; k++)
        {
            Vector3 p0 = ring[k], p1 = ring[(k + 1) % ring.Count];
            float len = (p1 - p0).magnitude;
            for (float s = R(0.5f, 1.5f); s < len; s += R(2.2f, 3.6f)) segs.Add(Vector3.Lerp(p0, p1, s / len));
        }
        var holder = new GameObject("Decor_" + i).transform;
        holder.SetParent(parent, false);
        foreach (var p in segs)
        {
            bool nearBridge = false;
            foreach (var lk in L.links)
            {
                if (lk.a != i && lk.b != i) continue;
                var a = RoomCenter(L.rooms[lk.a]); var b = RoomCenter(L.rooms[lk.b]);
                if (DistToSegment(p, a, b) < lk.width * 0.5f + 2.2f) { nearBridge = true; break; }
            }
            if (nearBridge) continue;
            bool tall = kit.decorTall.Count > 0 && (kit.decorSmall.Count == 0 || rng.NextDouble() < 0.55);
            var src = tall ? kit.decorTall[rng.Next(kit.decorTall.Count)] : kit.decorSmall[rng.Next(kit.decorSmall.Count)];
            var d = UnityEngine.Object.Instantiate(src, holder);
            d.SetActive(true);
            d.transform.position = p;
            d.transform.rotation = Quaternion.Euler(0, R(0, 360), 0) * src.transform.rotation;
            d.transform.localScale = src.transform.localScale * R(0.75f, 1.2f);
        }
    }

    static float DistToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = a.y = b.y = 0;
        var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
        return (a + ab * t - p).magnitude;
    }

    static Mesh Slab(List<Vector3> poly)
    {
        // Closed prism so the voxeliser sees solid ground.
        var verts = new List<Vector3>(); var tris = new List<int>();
        int n = poly.Count;
        verts.AddRange(poly); verts.AddRange(poly.Select(p => p + Vector3.down * 0.3f));
        for (int i = 1; i < n - 1; i++) { tris.AddRange(new[] { 0, i, i + 1 }); tris.AddRange(new[] { n, n + i + 1, n + i }); }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            tris.AddRange(new[] { i, n + i, j, j, n + i, n + j });
        }
        var m = new Mesh(); m.SetVertices(verts); m.SetTriangles(tris, 0); m.RecalculateBounds();
        return m;
    }

    static NavMeshData BakeNav(List<Mesh> walk, Wall[] walls)
    {
        var sources = new List<NavMeshBuildSource>();
        Bounds bb = walk[0].bounds;
        foreach (var m in walk)
        {
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = m, transform = Matrix4x4.identity, area = 0 });
            bb.Encapsulate(m.bounds);
        }
        foreach (var w in walls)
        {
            Vector3 a = new Vector3(w.x1, 0, w.z1), b = new Vector3(w.x2, 0, w.z2);
            var mid = (a + b) * 0.5f;
            var rot = Quaternion.LookRotation(Flat(b - a));
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox, area = 1,
                transform = Matrix4x4.TRS(mid, rot, Vector3.one),
                size = new Vector3(w.t + 0.2f, 6f, (b - a).magnitude + 0.2f)
            });
        }
        var st = NavMesh.GetSettingsByID(0);
        st.agentRadius = 0.35f; st.agentHeight = 1f; st.agentClimb = 0.5f; st.agentSlope = 60f;
        st.overrideVoxelSize = true; st.voxelSize = 0.1f; st.overrideTileSize = true; st.tileSize = 256; st.minRegionArea = 0f;
        bb.Expand(new Vector3(2f, 6f, 2f));
        var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(st, sources, bb, Vector3.zero, Quaternion.identity);
        data.name = "FBLevelGen_NavMesh";
        return data;
    }

    static readonly List<Mesh> pendingMeshes = new List<Mesh>();
    static void SaveMesh(Mesh m) { pendingMeshes.Add(m); }

    // ---------------------------------------------------------------- materials
    static Material GroundMaterial(LevelLayout L, Kit kit, Bounds lb, string dir)
    {
        int res = IsEra(L) ? 512 : 256;
        var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        var px = new Color[res * res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                var p = new Vector3(lb.min.x + (x + 0.5f) / res * lb.size.x, 0, lb.min.z + (y + 0.5f) / res * lb.size.z);
                float g = Mathf.SmoothStep(0, 1, Mathf.PerlinNoise(p.x * 0.06f + 11f, p.z * 0.06f + 7f) * 1.6f - 0.45f);
                float rock = 0f;
                // rocky rims
                foreach (var r in L.rooms)
                {
                    float edge = r.disc != 0 ? (r.w * 0.5f + Rim) - new Vector2(p.x - r.x, p.z - r.z).magnitude
                                             : Mathf.Min(r.w * 0.5f + Rim - Mathf.Abs(p.x - r.x), r.d * 0.5f + Rim - Mathf.Abs(p.z - r.z));
                    if (edge > -0.5f) rock = Mathf.Max(rock, Mathf.Clamp01(1f - edge / 2.2f));
                }
                // worn paths between linked islands
                foreach (var lk in L.links)
                {
                    float dd = DistToSegment(p, RoomCenter(L.rooms[lk.a]), RoomCenter(L.rooms[lk.b]));
                    rock = Mathf.Max(rock, Mathf.Clamp01(1f - Mathf.Abs(dd) / (lk.width * 0.45f)) * 0.75f);
                }
                rock *= 0.55f + 0.45f * Mathf.PerlinNoise(p.x * 0.4f, p.z * 0.4f);
                float r1 = (1 - g) * (1 - rock), r2 = g * (1 - rock);
                if (Paved(L, p, out int floor)) { r1 = floor == 1 ? 1f : 0f; r2 = floor == 2 ? 1f : 0f; rock = floor == 3 ? 1f : 0f; }
                px[y * res + x] = new Color(r1, r2, rock, 1f);
            }
        tex.SetPixels(px); tex.Apply();
        string maskPath = dir + "/Gen_Mask.png";
        File.WriteAllBytes(maskPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(maskPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(maskPath);
        imp.wrapMode = TextureWrapMode.Clamp; imp.sRGBTexture = false; imp.mipmapEnabled = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        var mat = kit.ground != null ? new Material(kit.ground) : new Material(Shader.Find("RHI/Terrain"));
        mat.name = "Gen_Ground_" + L.id;
        mat.SetTexture("_Mask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        float tile = Mathf.Max(lb.size.x, lb.size.z);
        mat.SetFloat("_Tex1_Tile", tile / 9f); mat.SetFloat("_Tex2_Tile", tile / 11f); mat.SetFloat("_Tex3_Tile", tile / 7f);
        mat.SetFloat("_Brightness", 1f);
        mat.SetColor("_Color", Color.white);
        string matPath = dir + "/Gen_Ground.mat";
        AssetDatabase.DeleteAsset(matPath);
        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    // The source scenes were lit for other ground textures, so some came out pure white and others nearly black.
    // Works out how bright the ground will end up and scales the lighting into a comfortable range.
    // Light on flat ground near the middle of an island, the way MeshPrelighter adds it up.
    static Color LitColor(MeshPrelighter prel, float p2)
    {
        Color lit = prel.ambientColor, room = Color.black; int rooms = 0;
        foreach (var l in FindAll<Light>(false))
        {
            float k = l.intensity * l.intensity * p2;
            if (l.type == LightType.Directional) lit += l.color * k * Mathf.Max(0f, -l.transform.forward.y);
            else if (l.name.StartsWith("RoomLight_")) { room += l.color * k * 0.7f; rooms++; }
        }
        return rooms > 0 ? lit + room / rooms : lit;
    }

    public static void BalanceLight(string id)
    {
        var prel = FindAll<MeshPrelighter>().FirstOrDefault();
        var gr = FindAll<MeshRenderer>().FirstOrDefault(r => r.name.StartsWith("Env_Gen_Ground"));
        if (prel == null || gr == null || gr.sharedMaterial == null) { Debug.LogWarning("[FBLevelGen] light " + id + ": no prelighter or ground"); return; }
        var ground = gr.sharedMaterial;
        Color tex = Color.black; float weight = 0f;
        for (int i = 1; i <= 3; i++)
        {
            string path = AssetDatabase.GetAssetPath(ground.GetTexture("_Tex" + i));
            var t = new Texture2D(2, 2);
            if (string.IsNullOrEmpty(path) || !File.Exists(path) || !t.LoadImage(File.ReadAllBytes(path))) continue;
            var px = t.GetPixels32();
            Color sum = Color.black; int n = 0;
            for (int k = 0; k < px.Length; k += 37) { sum += (Color)px[k]; n++; }
            float w = i == 3 ? 0.25f : 0.4f;
            tex += sum / n * w; weight += w;
        }
        if (weight <= 0f) return;
        tex /= weight;
        float p2 = prel.intensity * prel.intensity;
        Color lit = LitColor(prel, p2);
        {
            // The lights come from a story level with its own strong tints (Medieval was all blue, Egypt turquoise,
            // island sides hot pink). Give every mod level the same calm set: soft grey, one sun, a light mood tint.
            float mood = id.Contains("Galactic") ? 0.35f : 0.2f;
            float grey = prel.ambientColor.grayscale;
            prel.ambientColor = Color.Lerp(Color.white, prel.ambientColor / Mathf.Max(0.01f, grey), mood) * 0.5f; prel.ambientColor.a = 1f;
            Light sun = null;
            foreach (var l in FindAll<Light>(false))
                if (l.type == LightType.Directional && (sun == null || l.transform.forward.y < sun.transform.forward.y)) sun = l;
            foreach (var l in FindAll<Light>(false))
            {
                float strength = l == sun ? 0.5f : l.type == LightType.Directional ? 0.06f : 0.45f;
                l.intensity = Mathf.Sqrt(strength / Mathf.Max(0.01f, p2));
                l.color = Color.Lerp(Color.white, l.color / Mathf.Max(0.05f, l.color.maxColorComponent), mood);
                EditorUtility.SetDirty(l);
            }
            lit = LitColor(prel, p2);
            Debug.Log("[FBLevelGen] light " + id + ": calm lights, ground light " + lit.ToString("F2"));
        }
        float bright = Mathf.Max(lit.r * tex.r, lit.g * tex.g, lit.b * tex.b);
        float want = Mathf.Clamp(bright, 0.42f, 0.62f);
        float s = want / Mathf.Max(0.01f, bright);
        Debug.Log("[FBLevelGen] light " + id + ": ground brightness " + bright.ToString("F2") + " -> " + want.ToString("F2"));
        prel.intensity *= Mathf.Sqrt(s);
        prel.ambientColor = new Color(prel.ambientColor.r * s, prel.ambientColor.g * s, prel.ambientColor.b * s, 1f);
    }

    static Material SkirtMaterial(Kit kit, string dir)
    {
        string maskPath = dir + "/Gen_SkirtMask.png";
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        tex.SetPixels(Enumerable.Repeat(new Color(1f, 0f, 0f, 1f), 16).ToArray()); tex.Apply();
        File.WriteAllBytes(maskPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(maskPath);
        var mat = kit.skirt != null ? new Material(kit.skirt) : new Material(Shader.Find("RHI/Terrain"));
        mat.name = "Gen_Skirt";
        if (mat.HasProperty("_Mask"))
        {
            mat.SetTexture("_Mask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            mat.SetFloat("_Tex1_Tile", 1f);
            mat.SetColor("_Color", Color.white);
        }
        string matPath = dir + "/Gen_Skirt.mat";
        AssetDatabase.DeleteAsset(matPath);
        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    static Color ParseColor(string s, Color def)
    {
        if (string.IsNullOrEmpty(s)) return def;
        var p = s.Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return new Color(p[0], p[1], p[2]);
    }
}
