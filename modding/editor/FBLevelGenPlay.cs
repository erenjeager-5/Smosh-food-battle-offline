using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Gameplay half of the level generator: enemies, waves, bosses, arena locks and puzzle gates.
public static partial class FBLevelGen
{
    static List<GameObject> PlaceEnemies(LevelLayout L, int i, Kit kit, Transform play)
    {
        var rm = L.rooms[i];
        var all = new List<GameObject>();
        var occupied = new List<Vector3>();
        if (i == L.start) occupied.Add(RoomCenter(rm));
        var waves = new[] { rm.enemies, rm.wave2, rm.wave3 };
        List<GameObject> previous = null;
        for (int w = 0; w < waves.Length; w++)
        {
            var specs = waves[w];
            if (specs == null || specs.Length == 0) continue;
            Transform parent = play;
            if (w > 0)
            {
                parent = new GameObject("Wave" + (w + 1) + "_" + rm.name).transform;
                parent.SetParent(play, false);
            }
            var placed = new List<GameObject>();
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
                    e.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
                    var ec = e.GetComponent<EnemyController>();
                    if (ec) ec.Nodes = new GameObject[0];
                    var cc = e.GetComponent<CombatController>();
                    if (cc) { cc.MaxHealth *= L.hp; cc.baseDamage *= L.dmg; }
                    placed.Add(e);
                }
            }
            if (w > 0)
            {
                parent.gameObject.SetActive(false);
                if (previous != null && previous.Count > 0)
                {
                    var cond = Cond(play, "WaveCheck" + (w + 1) + "_" + rm.name, ConditionNode.ConditionType.ARE_OBJECTS_DEAD, previous, 0f);
                    var show = Act(play, "WaveSpawn" + (w + 1) + "_" + rm.name, ActionNode.ActionType.SetActive, parent.gameObject, true);
                    show.m_actionDelay = 1.2f;
                    cond.m_outputNodes.Add(show);
                }
            }
            all.AddRange(placed);
            if (placed.Count > 0) previous = placed;
        }
        return all;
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
                Debug.Log("[FBLevelGen] boss " + id + " moves=" + bt.moves + " ranged=" + s.m_hasRanged + " summon=" + s.m_hasSummon);
            }
        }
    }

    // ---------------------------------------------------------------- nodes
    static ConditionNode Cond(Transform parent, string name, ConditionNode.ConditionType type, List<GameObject> objs, float timed)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var c = go.AddComponent<ConditionNode>();
        c.m_conditionType = type;
        c.m_objectList = new List<GameObject>(objs);
        c.m_conditionRegion = null;
        c.m_outputNodes = new List<BaseNode>();
        if (timed > 0) { c.m_IsTimed = true; c.m_timeToDeactivate = timed; }
        return c;
    }

    static ActionNode Act(Transform parent, string name, ActionNode.ActionType type, GameObject target, bool once)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<ActionNode>();
        a.m_actionType = type;
        a.m_targetObject = target;
        a.m_activateOnce = once;
        a.m_outputNodes = new List<BaseNode>();
        return a;
    }

    static SwitchNode Plate(Kit kit, Transform parent, Vector3 pos, string name, bool timed, float time, bool enemyOnly)
    {
        var go = Spawn(kit.plate, parent, pos, 0f);
        go.name = name;
        var sw = go.GetComponentInChildren<SwitchNode>(true);
        foreach (var extra in go.GetComponentsInChildren<SwitchNode>(true))
            if (extra != sw) UnityEngine.Object.DestroyImmediate(extra.gameObject);
        // Some plate models have their trigger offset from the root: put the trigger itself on the spot.
        var off = pos - sw.transform.position; off.y = 0f;
        go.transform.position += off;
        sw.m_outputNodes = new List<BaseNode>();
        sw.m_timedSwitch = timed;
        sw.m_activateTime = timed ? time : sw.m_activateTime;
        sw.m_deactivateOnExit = false;
        sw.m_requiresNode = null;
        sw.m_filter = new List<GameConsts.ObjectTag> { enemyOnly ? GameConsts.ObjectTag.ENEMY : GameConsts.ObjectTag.PLAYER };
        if (enemyOnly)
        {
            // Lure plates glow red so players can tell them apart.
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials.Select(m =>
                {
                    if (m == null) return m;
                    var c = new Material(m) { name = m.name + "_lure" };
                    if (c.HasProperty("_Color")) c.SetColor("_Color", new Color(1f, 0.35f, 0.3f));
                    return c;
                }).ToArray();
                r.sharedMaterials = mats;
            }
        }
        return sw;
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
        return g;
    }

    static void WireRequirements(Transform parent, string name, List<BaseNode> sources, List<ActionNode> effects)
    {
        if (sources.Count == 0) return;
        if (sources.Count == 1)
        {
            sources[0].m_outputNodes.AddRange(effects.Cast<BaseNode>());
            return;
        }
        var go = new GameObject(name + "_AND");
        go.transform.SetParent(parent, false);
        var and = go.AddComponent<BranchNode>();
        and.m_outputNodes = new List<BaseNode>(effects.Cast<BaseNode>());
        foreach (var s in sources) s.m_outputNodes.Add(and);
    }

    static void BuildLink(LevelLayout L, int li, Kit kit, Transform play, GameObject bridge, List<List<GameObject>> roomEnemies)
    {
        var lk = L.links[li];
        string gate = lk.gate ?? "";
        var tokens = gate.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        if (tokens.Count == 0 && lk.hidden == 0) return;
        var holder = new GameObject("Link_" + li + "_" + gate.Replace('+', '_')).transform;
        holder.SetParent(play, false);
        Vector3 a = RoomCenter(L.rooms[lk.a]), b = RoomCenter(L.rooms[lk.b]);
        var dir = Flat(b - a);
        bool timed = tokens.Contains("timed");
        bool once = !timed;

        // Points for plates / targets, in order. Missing points are placed around room a's centre.
        var pts = new Queue<Vector3>();
        if (lk.pts != null) for (int k = 0; k + 1 < lk.pts.Length; k += 2) pts.Enqueue(new Vector3(lk.pts[k], 0, lk.pts[k + 1]));
        Func<Vector3> nextPt = () => pts.Count > 0 ? pts.Dequeue() : a + Quaternion.Euler(0, R(-60, 60), 0) * dir * 3.5f;

        var sources = new List<BaseNode>();
        foreach (var tok in tokens)
        {
            switch (tok)
            {
                case "plate":
                case "timed":
                    sources.Add(Plate(kit, holder, nextPt(), "Plate", tok == "timed", lk.time > 0 ? lk.time : 6f, false));
                    break;
                case "hidden":
                {
                    var p = nextPt();
                    sources.Add(Plate(kit, holder, p, "HiddenPlate", false, 0, false));
                    if (kit.grass) Spawn(kit.grass, holder, p, R(0, 360));
                    break;
                }
                case "lure":
                    sources.Add(Plate(kit, holder, nextPt(), "LurePlate", false, 0, true));
                    break;
                case "targets":
                {
                    var tgts = new List<BaseNode>();
                    while (pts.Count > 0)
                    {
                        var t = Spawn(kit.target, holder, pts.Dequeue(), R(0, 360));
                        t.name = "Target";
                        var cc = t.GetComponent<CombatController>();
                        if (cc) cc.MaxHealth = 1e6f;
                        foreach (var obs in t.GetComponentsInChildren<NavMeshObstacle>(true)) obs.carving = true;
                        tgts.Add(Cond(holder, "TargetHit", ConditionNode.ConditionType.OBJECTS_TAKE_DAMAGE, new List<GameObject> { t }, lk.time > 0 ? lk.time : 6f));
                    }
                    sources.AddRange(tgts);
                    break;
                }
                case "clear":
                    if (roomEnemies[lk.a].Count > 0)
                        sources.Add(Cond(holder, "RoomClear", ConditionNode.ConditionType.ARE_OBJECTS_DEAD, roomEnemies[lk.a], 0));
                    break;
                case "rooms":
                    foreach (int ri in lk.rooms ?? new int[0])
                        if (roomEnemies[ri].Count > 0)
                            sources.Add(Cond(holder, "RoomClear_" + ri, ConditionNode.ConditionType.ARE_OBJECTS_DEAD, roomEnemies[ri], 0));
                    break;
            }
        }

        var effects = new List<ActionNode>();
        if (lk.hidden != 0)
        {
            // The bridge only exists once the puzzle is solved; until then a nav blocker stops anyone crossing.
            // Block the open span between the two islands (never inside either island).
            var s0 = a + dir * (EdgeDist(L.rooms[lk.a], dir) + Rim);
            var s1 = b - dir * (EdgeDist(L.rooms[lk.b], -dir) + Rim);
            var blocker = new GameObject("BridgeBlocker");
            blocker.transform.SetParent(holder, false);
            blocker.layer = LayerMask.NameToLayer("NavObject");
            blocker.transform.position = (s0 + s1) * 0.5f;
            blocker.transform.rotation = Quaternion.LookRotation(dir);
            var ob = blocker.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box;
            ob.size = new Vector3(lk.width + 2f, 2f, Mathf.Max(1.5f, (s1 - s0).magnitude * 0.8f));
            ob.carving = true; ob.carveOnlyStationary = false;
            bridge.SetActive(false);
            effects.Add(Act(holder, "ShowBridge", ActionNode.ActionType.SetActive, bridge, once));
            effects.Add(Act(holder, "Unblock", ActionNode.ActionType.SetInActive, blocker, once));
        }
        else
        {
            // Gate where the bridge leaves room a.
            var gp = a + dir * (EdgeDist(L.rooms[lk.a], dir) + Rim + 1.2f);
            var g = Gate(kit, holder, gp, dir, lk.width, "Gate");
            var marker = new GameObject("GateOpenPos");
            marker.transform.SetParent(holder, false);
            marker.transform.position = gp + Vector3.down * 6f;
            var mv = Act(holder, "OpenGate", ActionNode.ActionType.Move, g, once);
            mv.m_endPoint = marker; mv.m_moveTime = 1.1f;
            effects.Add(mv);
            if (once)
            {
                var hide = Act(holder, "HideGate", ActionNode.ActionType.SetInActive, g, true);
                hide.m_actionDelay = 1.3f;
                effects.Add(hide);
            }
        }
        if (sources.Count == 0)
        {
            Debug.LogWarning("[FBLevelGen] " + L.id + " link " + li + " has no requirement; opened from the start");
            foreach (var e in effects) UnityEngine.Object.DestroyImmediate(e.gameObject);
            if (lk.hidden != 0) bridge.SetActive(true);
            foreach (Transform t in holder) if (t.name == "Gate" || t.name == "BridgeBlocker") UnityEngine.Object.DestroyImmediate(t.gameObject);
            return;
        }
        WireRequirements(holder, "Link_" + li, sources, effects);
    }

    // Arena lock: walking in slams gates on every bridge of the room until it's cleared (or 40 s pass, so
    // an enemy stranded outside can never soft-lock the level).
    static void LockIn(LevelLayout L, int i, List<GameObject> enemies, Kit kit, Transform play)
    {
        if (enemies.Count == 0) return;
        var rm = L.rooms[i];
        var holder = new GameObject("ArenaLock_" + rm.name).transform;
        holder.SetParent(play, false);
        var trig = new GameObject("ArenaTrigger");
        trig.transform.SetParent(holder, false);
        trig.transform.position = RoomCenter(rm);
        var box = trig.AddComponent<BoxCollider>();
        box.isTrigger = true;
        float inner = rm.disc != 0 ? rm.w * 0.6f : rm.w - 5f;
        box.size = new Vector3(Mathf.Max(2f, inner), 3f, Mathf.Max(2f, rm.disc != 0 ? rm.w * 0.6f : rm.d - 5f));
        box.center = new Vector3(0, 1.5f, 0);
        var sw = trig.AddComponent<SwitchNode>();
        sw.m_outputNodes = new List<BaseNode>();
        sw.m_filter = new List<GameConsts.ObjectTag> { GameConsts.ObjectTag.PLAYER };

        var bars = new GameObject("Barriers");
        bars.transform.SetParent(holder, false);
        foreach (var lk in L.links)
        {
            if (lk.a != i && lk.b != i) continue;
            var me = RoomCenter(rm);
            var other = RoomCenter(L.rooms[lk.a == i ? lk.b : lk.a]);
            var dir = Flat(other - me);
            Gate(kit, bars.transform, me + dir * (EdgeDist(rm, dir) + Rim * 0.5f + 0.4f), dir, lk.width, "ArenaGate");
        }
        bars.SetActive(false);
        var close = Act(holder, "CloseArena", ActionNode.ActionType.SetActive, bars, true);
        var safety = Act(holder, "ArenaTimeout", ActionNode.ActionType.Destroy, bars, true);
        safety.m_actionDelay = 40f;
        sw.m_outputNodes.Add(close);
        sw.m_outputNodes.Add(safety);
        var cond = Cond(holder, "ArenaClear", ConditionNode.ConditionType.ARE_OBJECTS_DEAD, enemies, 0);
        cond.m_outputNodes.Add(Act(holder, "OpenArena", ActionNode.ActionType.Destroy, bars, true));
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
            case "pole": src = kit.target; break;
            case "decor": src = kit.decorTall.Count > 0 ? kit.decorTall[rng.Next(kit.decorTall.Count)] : null; break;
            default: return;
        }
        if (src == null) { Debug.LogWarning("[FBLevelGen] no template for " + t.kind); return; }
        var go = Spawn(src, play, pos, t.rot);
        if (t.kind == "star") go.name = "StarCage_" + go.GetComponent<StarCage>().ProgressBit;
    }
}
