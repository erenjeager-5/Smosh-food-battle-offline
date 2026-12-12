using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Gameplay half of the level generator: enemies and waves, arenas, gates and bridges, side puzzles, the quest
// (FBQuest objectives with story beats) and the new enemy moves (FBAbility). Everything here is distance based,
// so nothing depends on physics triggers or the old node graph (which could soft-lock a level).
public static partial class FBLevelGen
{
    class RoomPlay
    {
        public List<GameObject> enemies = new List<GameObject>();
        public List<GameObject> waves = new List<GameObject>();
        public FBArena arena;
    }

    static readonly Color CrystalTint = new Color(0.55f, 0.85f, 1f);
    static readonly Color ItemTint = new Color(0.45f, 1f, 0.85f);

    static void BuildGameplay(LevelLayout L, Kit kit, Transform play, Dictionary<int, GameObject> bridges,
                              List<GameObject> npcs, QuestEndTFG tfg)
    {
        var steps = L.steps ?? new QStep[0];
        MakeFxBank(play, L);

        // Rooms an arena objective points at always get an arena, even without a lock or extra waves.
        var arenaRooms = new HashSet<int>();
        foreach (var s in steps) if (s.kind == (int)FBQuest.Kind.Arena) foreach (int r in RoomTargets(L, s.target)) arenaRooms.Add(r);

        var rooms = new List<RoomPlay>();
        for (int i = 0; i < L.rooms.Length; i++) rooms.Add(PlaceEnemies(L, i, kit, play, arenaRooms.Contains(i)));
        foreach (var bt in L.bosses ?? new BossTune[0]) TuneBoss(bt, play);
        for (int i = 0; i < L.rooms.Length; i++)
            if (rooms[i].waves.Count > 0) rooms[i].arena = MakeArena(L, i, rooms[i], kit, play);

        var gates = new Dictionary<string, FBGate>();
        for (int i = 0; i < L.links.Length; i++) BuildLink(L, i, kit, play, bridges[i], gates);

        var templates = MakeTemplates(L, kit, play);
        BuildQuest(L, kit, play, rooms, gates, npcs, tfg);
        AddBossPhases(L, play);   // before AddAbilities, which copies enemies for splitting
        BuildHazards(L, play);
        AddAbilities(L, play, templates);
    }

    static IEnumerable<int> RoomTargets(LevelLayout L, string target)
    {
        foreach (var t in (target ?? "").Split(','))
        {
            if (!t.StartsWith("room:")) continue;
            int idx = Array.FindIndex(L.rooms, r => r.name == t.Substring(5));
            if (idx >= 0) yield return idx;
        }
    }

    // ---------------------------------------------------------------- enemies
    static RoomPlay PlaceEnemies(LevelLayout L, int i, Kit kit, Transform play, bool forceArena)
    {
        var rm = L.rooms[i];
        var rp = new RoomPlay();
        var occupied = new List<Vector3>();
        if (i == L.start) occupied.Add(RoomCenter(rm));
        var waves = new[] { rm.enemies, rm.wave2, rm.wave3, rm.wave4, rm.wave5 };
        bool staged = rm.lockIn != 0 || rm.survive > 0 || forceArena || (rm.wave2 != null && rm.wave2.Length > 0);
        for (int w = 0; w < waves.Length; w++)
        {
            var specs = waves[w];
            if (specs == null || specs.Length == 0) continue;
            Transform parent = play;
            if (staged)
            {
                parent = new GameObject("Wave" + (w + 1) + "_" + rm.name).transform;
                parent.SetParent(play, false);
                parent.position = RoomCenter(rm);
                rp.waves.Add(parent.gameObject);
            }
            foreach (var spec in specs)
            {
                var parts = spec.Split(':');
                string id = parts[0];
                int count = parts.Length > 1 ? int.Parse(parts[1]) : 1;
                if (!kit.enemies.TryGetValue(id, out var tpl))
                {
                    Debug.LogWarning("[FBLevelGen] " + L.id + ": no enemy " + id);
                    continue;
                }
                for (int k = 0; k < count; k++)
                {
                    var pos = FreeSpot(rm, occupied, i == L.start ? 4.5f : 0f);
                    occupied.Add(pos);
                    var e = Spawn(tpl, parent, pos, R(0, 360));
                    Scale(L, e);
                    rp.enemies.Add(e);
                }
            }
            if (staged && rp.waves.Count > 1) parent.gameObject.SetActive(false);
        }
        return rp;
    }

    static void Scale(LevelLayout L, GameObject e)
    {
        var ec = e.GetComponent<EnemyController>();
        if (ec) ec.Nodes = new GameObject[0];
        var cc = e.GetComponent<CombatController>();
        if (cc) { cc.MaxHealth *= L.hp; cc.baseDamage *= L.dmg; }
    }

    // Distance from a room's centre to its edge along a direction.
    static float EdgeDist(Room rm, Vector3 dir)
    {
        if (rm.disc != 0) return rm.w * 0.5f;
        float tx = Mathf.Abs(dir.x) > 1e-4f ? rm.w * 0.5f / Mathf.Abs(dir.x) : float.MaxValue;
        float tz = Mathf.Abs(dir.z) > 1e-4f ? rm.d * 0.5f / Mathf.Abs(dir.z) : float.MaxValue;
        return Mathf.Min(tx, tz);
    }

    static Vector3 FreeSpot(Room rm, List<Vector3> occupied, float avoidCenter)
    {
        Vector3 best = RoomCenter(rm);
        for (int tries = 0; tries < 60; tries++)
        {
            Vector3 p;
            if (rm.disc != 0)
            {
                float a = R(0, Mathf.PI * 2), r = Mathf.Sqrt(R(0, 1)) * (rm.w * 0.5f - 2f);
                p = new Vector3(rm.x + Mathf.Cos(a) * r, 0, rm.z + Mathf.Sin(a) * r);
            }
            else p = new Vector3(rm.x + R(-rm.w * 0.5f + 2f, rm.w * 0.5f - 2f), 0, rm.z + R(-rm.d * 0.5f + 2f, rm.d * 0.5f - 2f));
            if (avoidCenter > 0 && (p - RoomCenter(rm)).magnitude < avoidCenter) continue;
            if (occupied.All(o => (o - p).magnitude > 1.8f)) return p;
            best = p;
        }
        return best;
    }

    static void TuneBoss(BossTune bt, Transform play)
    {
        foreach (var ec in play.GetComponentsInChildren<EnemyController>(true))
        {
            string id = LocId(ec.gameObject);
            if (id != bt.id && !bt.id.EndsWith("/" + id)) continue;
            var cc = ec.GetComponent<CombatController>();
            if (cc)
            {
                cc.MaxHealth *= bt.hp; cc.baseDamage *= bt.dmg;
                if (bt.armor > 0) cc.damageReductionPercent = bt.armor;
            }
            var agent = ec.GetComponent<NavMeshAgent>();
            if (agent) agent.speed *= bt.speed;
            var boss = ec.GetComponent<BossController>();
            if (boss != null && !string.IsNullOrEmpty(bt.moves))
            {
                var s = boss.m_bossStateController;
                var m = new HashSet<string>(bt.moves.Split(','));
                s.m_hasMelee = m.Contains("melee");
                s.m_hasRanged = m.Contains("ranged") && ec.projectile != null;
                s.m_hasChargeAttack = m.Contains("charge");
                s.m_hasRadialBlast = m.Contains("radial");
                s.m_hasJumpSmash = m.Contains("jump");
                s.m_hasSummon = m.Contains("summon") && s.summonPrefab != null;
                if (s.m_hasChargeAttack) s.m_chanceToCharge = Mathf.Max(s.m_chanceToCharge, 0.2f);
                if (s.m_hasRadialBlast) s.m_chanceToDoRadialBlast = Mathf.Max(s.m_chanceToDoRadialBlast, 0.18f);
                if (s.m_hasJumpSmash) s.m_chanceToJumpSmash = Mathf.Max(s.m_chanceToJumpSmash, 0.2f);
                if (s.m_hasSummon) s.m_chanceToSummon = Mathf.Max(s.m_chanceToSummon, 0.12f);
                if (s.m_hasRanged) s.m_chanceToDoSpecialRanged = Mathf.Max(s.m_chanceToDoSpecialRanged, 0.2f);
                if (!s.m_hasMelee && !s.m_hasRanged && !s.m_hasChargeAttack) s.m_hasMelee = true;
            }
        }
    }

    // ---------------------------------------------------------------- arenas, gates, puzzles
    static FBArena MakeArena(LevelLayout L, int i, RoomPlay rp, Kit kit, Transform play)
    {
        var rm = L.rooms[i];
        var go = new GameObject("Arena_" + rm.name);
        go.transform.SetParent(play, false);
        go.transform.position = RoomCenter(rm);
        var a = go.AddComponent<FBArena>();
        a.radius = rm.disc != 0 ? rm.w * 0.5f : Mathf.Min(rm.w, rm.d) * 0.5f + 1f;
        a.surviveTime = rm.survive;
        a.waves = rp.waves.ToArray();
        a.startText = rm.survive > 0 ? "Hold out for " + Mathf.RoundToInt(rm.survive) + " seconds!"
                    : rm.lockIn != 0 ? "Locked in! Beat every enemy!" : "Ambush!";
        var doors = new List<FBGate>();
        if (rm.lockIn != 0)
        {
            foreach (var lk in L.links)
            {
                if (lk.a != i && lk.b != i) continue;
                var me = RoomCenter(rm);
                var dir = Flat(RoomCenter(L.rooms[lk.a == i ? lk.b : lk.a]) - me);
                doors.Add(MakeGate(kit, go.transform, me + dir * (EdgeDist(rm, dir) + Rim * 0.5f + 0.4f), dir, lk.width, "ArenaDoor", true));
            }
        }
        a.doors = doors.ToArray();
        return a;
    }

    static GameObject Gate(Kit kit, Transform parent, Vector3 pos, Vector3 dir, float width, string name)
    {
        var g = UnityEngine.Object.Instantiate(kit.gate, parent);
        g.name = name;
        g.SetActive(true);
        g.transform.rotation = Quaternion.identity;
        g.transform.localScale = Vector3.one;
        g.transform.position = Vector3.zero;
        var rs = g.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.layer != LayerMask.NameToLayer("NavObject")).ToArray();
        float gw = 3.6f;
        if (rs.Length > 0)
        {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            gw = Mathf.Max(1f, b.size.x);
        }
        g.transform.position = pos;
        g.transform.rotation = Quaternion.LookRotation(dir);
        g.transform.localScale = new Vector3((width + 1.2f) / gw, 1f, 1f);
        foreach (var n in g.GetComponentsInChildren<BaseNode>(true)) UnityEngine.Object.DestroyImmediate(n);
        return g;
    }

    static NavMeshObstacle Blocker(Transform parent, Vector3 pos, Vector3 dir, Vector3 size)
    {
        var b = new GameObject("Blocker");
        b.transform.SetParent(parent, false);
        b.layer = LayerMask.NameToLayer("NavObject");
        b.transform.position = pos;
        b.transform.rotation = Quaternion.LookRotation(dir);
        var ob = b.AddComponent<NavMeshObstacle>();
        ob.shape = NavMeshObstacleShape.Box;
        ob.size = size;
        ob.carving = true; ob.carveOnlyStationary = false;
        return ob;
    }

    // A barrier across a bridge (it sinks into the ground when opened).
    static FBGate MakeGate(Kit kit, Transform parent, Vector3 pos, Vector3 dir, float width, string name, bool startOpen)
    {
        var holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        holder.transform.position = pos;
        var model = Gate(kit, holder.transform, pos, dir, width, "largeGate");
        var fg = holder.AddComponent<FBGate>();
        fg.kind = 0; fg.visual = model; fg.startOpen = startOpen;
        fg.blocker = Blocker(holder.transform, pos, dir, new Vector3(width + 2f, 2f, 1.2f));
        return fg;
    }

    // A bridge that doesn't exist until opened; a nav blocker covers the gap in the meantime.
    static FBGate MakeBridgeGate(LevelLayout L, Link lk, Transform parent, GameObject bridge)
    {
        Vector3 a = RoomCenter(L.rooms[lk.a]), b = RoomCenter(L.rooms[lk.b]);
        var dir = Flat(b - a);
        var s0 = a + dir * (EdgeDist(L.rooms[lk.a], dir) + Rim);
        var s1 = b - dir * (EdgeDist(L.rooms[lk.b], -dir) + Rim);
        var holder = new GameObject("BridgeGate");
        holder.transform.SetParent(parent, false);
        holder.transform.position = (s0 + s1) * 0.5f;
        var fg = holder.AddComponent<FBGate>();
        fg.kind = 1; fg.visual = bridge;
        fg.blocker = Blocker(holder.transform, (s0 + s1) * 0.5f, dir, new Vector3(lk.width + 2f, 2f, Mathf.Max(1.5f, (s1 - s0).magnitude * 0.8f)));
        return fg;
    }

    static FBPlate MakePlate(Kit kit, Transform parent, Vector3 pos, float holdTime)
    {
        var go = Spawn(kit.plate, parent, pos, 0f);
        go.name = "PressurePlate_Gen";
        var sw = go.GetComponentInChildren<SwitchNode>(true);
        foreach (var extra in go.GetComponentsInChildren<SwitchNode>(true))
            if (extra != sw) UnityEngine.Object.DestroyImmediate(extra.gameObject);
        var old = go.GetComponentInChildren<FBPlate>(true);
        Transform tile = sw != null ? sw.transform : old != null ? old.transform : go.transform;
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        // Some plate models have their trigger offset from the root: put the tile itself on the spot.
        var off = pos - tile.position; off.y = 0f;
        go.transform.position += off;
        foreach (var n in go.GetComponentsInChildren<BaseNode>(true)) UnityEngine.Object.DestroyImmediate(n);
        var fp = tile.gameObject.AddComponent<FBPlate>();
        fp.holdTime = holdTime;
        return fp;
    }

    static GameObject MakeCrystal(Kit kit, Transform parent, Vector3 pos)
    {
        var src = kit.boulder ?? kit.chest;
        var c = Spawn(src, parent, pos, R(0, 360));
        c.name = "Crystal";
        var bo = c.GetComponent<BreakableObject>();
        if (bo) { bo.LocName = "Crystal"; bo.Rewards = new List<RewardDropInstance>(); }
        Tint(c, CrystalTint);
        return c;
    }

    static GameObject MakePickup(Transform parent, Vector3 pos, string text)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameObject/Secret1.prefab");
        var inst = UnityEngine.Object.Instantiate(prefab);
        var unc = inst.transform.Find("Uncollected") ?? inst.transform;
        unc.SetParent(parent, false);
        if (unc != inst.transform) UnityEngine.Object.DestroyImmediate(inst);
        var go = unc.gameObject;
        go.name = "QuestItem";
        go.SetActive(true);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 1.1f;
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
        Tint(go, ItemTint);
        go.AddComponent<FBPickup>().pickupText = text;
        return go;
    }

    static readonly Dictionary<string, Material> tintCache = new Dictionary<string, Material>();
    static void Tint(GameObject go, Color c)
    {
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                if (m == null || !m.HasProperty("_Color")) return m;
                string key = m.GetInstanceID() + "_" + c;
                if (!tintCache.TryGetValue(key, out var t) || t == null)
                {
                    t = new Material(m) { name = m.name + "_quest" };
                    t.SetColor("_Color", c);
                    tintCache[key] = t;
                }
                return t;
            }).ToArray();
    }

    static void BuildLink(LevelLayout L, int li, Kit kit, Transform play, GameObject bridge, Dictionary<string, FBGate> gates)
    {
        var lk = L.links[li];
        string g = lk.gate ?? "";
        if (g == "") return;
        var holder = new GameObject("Link_" + (lk.name ?? li.ToString()).Replace('>', '_') + "_" + g).transform;
        holder.SetParent(play, false);
        Vector3 a = RoomCenter(L.rooms[lk.a]), b = RoomCenter(L.rooms[lk.b]);
        var dir = Flat(b - a);
        FBGate gate = lk.hidden != 0 ? MakeBridgeGate(L, lk, holder, bridge)
                                     : MakeGate(kit, holder, a + dir * (EdgeDist(L.rooms[lk.a], dir) + Rim + 1.2f), dir, lk.width, "Gate", false);
        gates[lk.name] = gate;

        var pts = new List<Vector3>();
        if (lk.pts != null) for (int k = 0; k + 1 < lk.pts.Length; k += 2) pts.Add(new Vector3(lk.pts[k], 0, lk.pts[k + 1]));
        if (pts.Count == 0) pts.Add(a + dir * 3.5f);
        switch (g)
        {
            case "plate":
            case "hidden":
            case "timed":
            {
                var p = MakePlate(kit, holder, pts[0], g == "timed" ? (lk.time > 0 ? lk.time : 7f) : 0f);
                p.gates = new[] { gate };
                if (g == "hidden" && kit.grass) Spawn(kit.grass, holder, pts[0], R(0, 360));
                break;
            }
            case "crystals":
            {
                var lockGo = new GameObject("CrystalLock");
                lockGo.transform.SetParent(holder, false);
                var lck = lockGo.AddComponent<FBLock>();
                lck.targets = pts.Select(p => MakeCrystal(kit, holder, p)).ToArray();
                lck.gates = new[] { gate };
                lck.doneText = lk.hidden != 0 ? "A secret bridge appeared!" : "A secret gate opened!";
                break;
            }
            case "quest":
                break;
            default:
                Debug.LogWarning("[FBLevelGen] " + L.id + ": unknown gate " + g);
                break;
        }
    }

    // ---------------------------------------------------------------- quest
    static DialogueScriptableObject Beat(LevelLayout L, string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        string path = ModRoot + "/" + L.id + "/Dialogue/ST_" + L.id + "_B_" + key + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<DialogueScriptableObject>(path);
        if (d == null) Debug.LogWarning("[FBLevelGen] " + L.id + ": missing dialogue " + path);
        return d;
    }

    static void BuildQuest(LevelLayout L, Kit kit, Transform play, List<RoomPlay> rooms, Dictionary<string, FBGate> gates,
                           List<GameObject> npcs, QuestEndTFG tfg)
    {
        var steps = L.steps ?? new QStep[0];
        var go = new GameObject("Quest_Gen");
        go.transform.SetParent(play, false);
        var q = go.AddComponent<FBQuest>();
        q.questName = L.questName;
        q.intro = Beat(L, L.intro);
        q.tfg = tfg;
        var outSteps = new List<FBQuest.Step>();
        for (int k = 0; k < steps.Length; k++)
        {
            var s = steps[k];
            var st = new FBQuest.Step
            {
                text = s.text, kind = s.kind, radius = s.radius > 0 ? s.radius : 3f, doneText = s.done,
                dialogue = Beat(L, s.dlg),
                opens = (s.opens ?? new string[0]).Select(n => gates.TryGetValue(n, out var gt) ? gt : null).Where(gt => gt != null).ToArray(),
            };
            var holder = new GameObject("Step" + (k + 1) + "_" + (FBQuest.Kind)s.kind).transform;
            holder.SetParent(go.transform, false);
            var pts = new List<Vector3>();
            if (s.pts != null) for (int i = 0; i + 1 < s.pts.Length; i += 2) pts.Add(new Vector3(s.pts[i], 0, s.pts[i + 1]));
            var targets = new List<GameObject>();
            bool revealLater = false;
            switch ((FBQuest.Kind)s.kind)
            {
                case FBQuest.Kind.Reach:
                {
                    int r = RoomTargets(L, s.target).DefaultIfEmpty(-1).First();
                    if (r >= 0)
                    {
                        var rm = L.rooms[r];
                        st.point = RoomCenter(rm);
                        if (s.radius <= 0) st.radius = Mathf.Max(3f, (rm.disc != 0 ? rm.w : Mathf.Min(rm.w, rm.d)) * 0.3f);
                    }
                    else if (pts.Count > 0) st.point = pts[0];
                    break;
                }
                case FBQuest.Kind.Kill:
                    foreach (var t in (s.target ?? "").Split(','))
                    {
                        if (t.StartsWith("room:"))
                            foreach (int r in RoomTargets(L, t)) targets.AddRange(rooms[r].enemies);
                        else if (t.StartsWith("boss:"))
                        {
                            string id = t.Substring(5);
                            targets.AddRange(rooms.SelectMany(rp => rp.enemies).Where(e => LocId(e) == id || id.EndsWith("/" + LocId(e))));
                        }
                    }
                    break;
                case FBQuest.Kind.Plates:
                    foreach (var p in pts)
                    {
                        var pl = MakePlate(kit, holder, p, 0f);
                        if (s.style == "beacon" && IsEra(L)) AddBeacon(L, pl, PlateRootOrSelf(pl.gameObject).transform);
                        targets.Add(pl.gameObject);
                    }
                    revealLater = true;
                    break;
                case FBQuest.Kind.Pickups:
                    foreach (var p in pts) targets.Add(s.weapon >= 0 ? MakeWeaponPickup(holder, p, s.weapon) : MakePickup(holder, p, PickupText(s.text)));
                    revealLater = true;
                    break;
                case FBQuest.Kind.Break:
                    foreach (var p in pts) targets.Add(MakeCrystal(kit, holder, p));
                    revealLater = true;
                    break;
                case FBQuest.Kind.Arena:
                    foreach (int r in RoomTargets(L, s.target))
                        if (rooms[r].arena != null) targets.Add(rooms[r].arena.gameObject);
                    break;
                case FBQuest.Kind.Talk:
                    if ((s.target ?? "").StartsWith("npc:") && int.TryParse(s.target.Substring(4), out int ni) && ni < npcs.Count)
                        targets.Add(npcs[ni]);
                    break;
            }
            if (targets.Count == 0 && s.kind != (int)FBQuest.Kind.Reach)
                Debug.LogWarning("[FBLevelGen] " + L.id + " objective " + (k + 1) + " has no targets: " + s.text);
            st.targets = targets.ToArray();
            // Items for later objectives appear when the objective before them is done.
            if (revealLater && k > 0)
                outSteps[k - 1].reveal = outSteps[k - 1].reveal.Concat(targets.Select(t => PlateRootOrSelf(t))).ToArray();
            outSteps.Add(st);
        }
        q.steps = outSteps.ToArray();
    }

    static GameObject PlateRootOrSelf(GameObject t)
    {
        // A plate's FBPlate sits on its tile; reveal the whole plate model.
        for (var tr = t.transform; tr != null; tr = tr.parent) if (tr.name == "PressurePlate_Gen") return tr.gameObject;
        return t;
    }

    static string PickupText(string objective)
    {
        string t = objective.ToLowerInvariant();
        foreach (var w in new[] { "moon rock", "heat crystal", "fire stone", "gold bag", "core", "badge", "donut", "shard", "cheese", "drive" })
            if (t.Contains(w)) return "Got the " + w + "!";
        return "Got it!";
    }

    // ---------------------------------------------------------------- enemy moves
    static Dictionary<string, GameObject> MakeTemplates(LevelLayout L, Kit kit, Transform play)
    {
        var map = new Dictionary<string, GameObject>();
        var abilities = L.abilities ?? new AbilitySpec[0];
        var root = new GameObject("_SpawnTemplates");
        root.transform.SetParent(play, false);
        foreach (var ab in abilities)
        {
            if (string.IsNullOrEmpty(ab.template) || map.ContainsKey(ab.template)) continue;
            if (!kit.enemies.TryGetValue(ab.template, out var src)) { Debug.LogWarning("[FBLevelGen] " + L.id + ": no template " + ab.template); continue; }
            var t = Spawn(src, root.transform, new Vector3(0, -50, 0), 0f);
            Scale(L, t);
            map[ab.template] = t;
        }
        root.SetActive(false);
        return map;
    }

    static void AddAbilities(LevelLayout L, Transform play, Dictionary<string, GameObject> templates)
    {
        var abilities = L.abilities ?? new AbilitySpec[0];
        if (abilities.Length == 0) return;
        foreach (var ec in play.GetComponentsInChildren<EnemyController>(true))
        {
            string id = LocId(ec.gameObject);
            foreach (var ab in abilities)
            {
                if (ab.enemy != id && !ab.enemy.EndsWith("/" + id)) continue;
                var f = ec.gameObject.AddComponent<FBAbility>();
                f.kind = (FBAbility.Kind)ab.kind;
                f.cooldown = ab.cooldown; f.range = ab.range; f.damage = ab.damage; f.radius = ab.radius; f.count = ab.count;
                f.shout = ab.shout;
                if (f.kind == FBAbility.Kind.Split) f.template = ec.gameObject.transform.parent != null && ec.transform.parent.name == "_SpawnTemplates" ? null : SplitTemplate(ec, play);
                else if (!string.IsNullOrEmpty(ab.template)) templates.TryGetValue(ab.template, out f.template);
            }
        }
    }

    // Split copies come from one shared inactive copy of the enemy (without its own Split move).
    static readonly Dictionary<string, GameObject> splitTemplates = new Dictionary<string, GameObject>();
    static GameObject SplitTemplate(EnemyController ec, Transform play)
    {
        string key = play.GetInstanceID() + "_" + LocId(ec.gameObject);
        if (splitTemplates.TryGetValue(key, out var t) && t != null) return t;
        var root = play.Find("_SpawnTemplates");
        bool was = root.gameObject.activeSelf;
        t = UnityEngine.Object.Instantiate(ec.gameObject, root);
        t.name = ec.gameObject.name;
        t.transform.position = new Vector3(0, -50, 0);
        foreach (var ab in t.GetComponents<FBAbility>()) UnityEngine.Object.DestroyImmediate(ab);
        foreach (var bp in t.GetComponents<FBBoss>()) UnityEngine.Object.DestroyImmediate(bp);
        splitTemplates[key] = t;
        return t;
    }

    static void MakeFxBank(Transform play, LevelLayout L)
    {
        var go = new GameObject("FxBank");
        go.transform.SetParent(play, false);
        var fb = go.AddComponent<FBFxBank>();
        Func<string, GameObject> load = n =>
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameObject/" + n + ".prefab");
            if (g == null) Debug.LogWarning("[FBLevelGen] missing fx " + n);
            return g;
        };
        fb.slam = load("vfx_maplebarSlam");
        fb.smash = load("vfx_hit_DonutSmash");
        fb.bigSmash = load("vfx_hit_DonutSmashBoss");
        fb.poof = load("VFX_Airpoof");
        fb.fire = load("vfx_enemyOnFire");
        fb.jelly = load("JellySplat");
        if (IsEra(L)) FillFxBank(L, fb);
    }

    static void PlaceThing(Thing t, Kit kit, Transform play)
    {
        var pos = new Vector3(t.x, 0, t.z);
        GameObject src = null;
        switch (t.kind)
        {
            case "star":
                if (!kit.stars.TryGetValue(t.bit > 0 ? t.bit : 1, out src)) src = kit.stars.Values.FirstOrDefault();
                break;
            case "chest": src = kit.chest; break;
            case "rare": src = kit.rare ?? kit.chest; break;
            case "grass": src = kit.grass; break;
            case "boulder": src = kit.boulder ?? kit.grass; break;
            case "decor": src = kit.decorTall.Count > 0 ? kit.decorTall[rng.Next(kit.decorTall.Count)] : null; break;
            default: return;
        }
        if (src == null) { Debug.LogWarning("[FBLevelGen] no template for " + t.kind); return; }
        var go = Spawn(src, play, pos, t.rot);
        if (t.kind == "star") go.name = "StarCage_" + go.GetComponent<StarCage>().ProgressBit;
    }
}
