using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Test helper, only active with files/mods/fb_chase: loads every story level (and fb_chasemod: every mod level),
// walks up to enemies, steps back and checks that they really come after the player.
public static class FBWatch
{
    static readonly List<string> bad = new List<string>();
    static readonly HashSet<string> bossActs = new HashSet<string>();

    public static IEnumerator Run()
    {
        while (SceneManager.GetActiveScene().name != "village") yield return new WaitForSeconds(1f);
        yield return new WaitForSeconds(5f);
        FBNav.Off = FBModLoader.DebugFlag("fb_oldnav");
        var lm = Singleton<LevelManager>.Instance;
        if (!FBModLoader.DebugFlag("fb_nostory"))
            for (int i = 0; i < (int)GameConsts.Levels.QUEST_COUNT; i++)
            {
                string n = ((GameConsts.Levels)i).ToString();
                if (Skip(n)) continue;
                lm.SceneOverride = null; lm.CurrentQuestID = n; lm.CurrentQuestLevel = (GameConsts.Levels)i;
                lm.StartCurrentSelectedLevel();
                yield return Level(n);
            }
        if (FBModLoader.DebugFlag("fb_chasemod"))
            foreach (var m in FBModLoader.Mods)
                foreach (var w in m.manifest.worlds)
                    foreach (var l in w.levels)
                        if (!Skip(l.scene) && FBModLoader.StartLevel(m, l)) yield return Level(l.scene);
        Debug.Log("[FBChase] done, levels with stuck enemies: " + bad.Count + " " + string.Join(" ", bad.ToArray()));
    }

    // the Act 4-6 scenes are spelled Act04_Level01, the quest ids Act04_level01
    static bool IsScene(string n) { return string.Equals(SceneManager.GetActiveScene().name, n, System.StringComparison.OrdinalIgnoreCase); }

    // with files/mods/fb_only present, only levels that have a fb_only_<scene> file run
    static bool Skip(string n) { return FBModLoader.DebugFlag("fb_only") && !FBModLoader.DebugFlag("fb_only_" + n); }

    static void SkipDialogue()
    {
        Time.timeScale = 2f;
        var sm = ScreenManager.Instance;
        for (int i = 0; i < 6 && sm != null && sm.GetTopScreen() != null && !(sm.GetTopScreen() is GameplayHUD) && !(sm.GetTopScreen() is IntermissionScreen); i++) sm.PopScreen();
    }

    // Waits in game time and closes dialogues, which pause the game.
    static IEnumerator Wait(float seconds)
    {
        float left = seconds, t0 = Time.realtimeSinceStartup;
        while (left > 0f && Time.realtimeSinceStartup - t0 < 30f) { SkipDialogue(); yield return null; left -= Time.deltaTime; }
    }

    static IEnumerator Level(string scene)
    {
        float t0 = Time.realtimeSinceStartup;
        while ((!IsScene(scene) || FBFx.Player == null) && Time.realtimeSinceStartup - t0 < 90f) yield return new WaitForSecondsRealtime(0.5f);
        if (FBFx.Player == null || !IsScene(scene)) { Debug.Log("[FBChase] " + scene + " DID NOT LOAD"); bad.Add(scene); yield break; }
        yield return Wait(6f);
        int chased = 0, stuck = 0, tested = 0, hidden = 0, away = 0;
        var kinds = new HashSet<string>();
        foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None))   // off-screen enemies are switched off
        {
            if (tested >= 4) break;
            if (e == null || e.cc == null || !e.cc.IsAlive || e.mc == null || e.mc.navAgent == null || !kinds.Add(e.LocNameID)) continue;
            Vector3 home = e.transform.position, near, far;
            if (!Spot(home, 2.6f, out near) || !Spot(home, 4.8f, out far)) continue;
            tested++;
            var p = FBFx.Player;
            SkipDialogue();
            p.cc.MaxHealth = 1e6f; p.cc.CurrentHealth = 1e6f;   // a boss must not kill the test player
            p.cc.invulnerableTime = 0f;
            FBFx.WarpPlayer(near);
            yield return Wait(1.5f);
            SkipDialogue();
            if (e == null || !e.gameObject.activeInHierarchy || !e.cc.IsAlive) { tested--; kinds.Remove(e != null ? e.LocNameID : ""); if (++hidden > 12) break; continue; }
            // Three rounds: step back, touch it and step back, hit it and step back. A working enemy closes in every time.
            string fails = "";
            for (int round = 0; round < 3 && e != null && e.cc.IsAlive; round++)
            {
                Vector3 a = e.transform.position, dest;
                if (round > 0)
                {
                    Vector3 close;
                    if (Spot(a, 1.1f, out close)) FBFx.WarpPlayer(close);
                    if (round == 2) e.cc.TakeDamage(p.cc, 1f);
                    e.cc.CurrentHealth = e.cc.MaxHealth;
                    float t = Time.time + 3f;
                    while (Time.time < t) { SkipDialogue(); p.cc.invulnerableTime = 0f; p.cc.CurrentHealth = p.cc.MaxHealth; yield return null; }
                    if (e == null) break;
                    a = e.transform.position;
                }
                bool shooter = e.Profile.ToString().Contains("Ranged");
                if (!(shooter && Spot(a, Mathf.Min(e.RangedDistance + 2.5f, e.DisengageDistance - 1f), out dest)) && !Spot(a, 4.8f, out dest)) dest = far;
                FBFx.WarpPlayer(dest);
                float begin = FBFx.FlatDist(a, dest), best = begin, start = Time.time; int shots = 0;
                var boss = e.activeProfile as AIBoss; var did = new HashSet<string>();
                while (Time.time < start + (boss != null ? 20f : 14f) && e != null && best > begin - 1.5f && shots < 1)
                {
                    SkipDialogue();
                    p.cc.invulnerableTime = 0f; p.cc.CurrentHealth = p.cc.MaxHealth;
                    best = Mathf.Min(best, FBFx.FlatDist(p.transform.position, e.transform.position));
                    if (boss != null)   // bosses also leap, charge, shoot and summon instead of walking up
                    {
                        did.Add(boss.CurrentAIState.ToString());
                        if (boss.CurrentAIState >= AIBoss.AIState.ATTACKING_RANGED && boss.CurrentAIState != AIBoss.AIState.DEAD) { bossActs.Add(boss.CurrentAIState.ToString()); if (did.Contains("IDLE") && did.Count > 1) shots++; }
                    }
                    if (shooter && Object.FindObjectsByType<JellyProjectile>(FindObjectsSortMode.None).Length > 0) shots++;   // a shot from a distance counts
                    yield return null;
                }
                if (e == null || best <= begin - 1.5f || shots > 0) continue;
                if (!e.gameObject.activeInHierarchy) { away++; continue; }   // the game switches enemies off while they are off screen
                var ag = e.mc.navAgent;
                fails += round;
                Debug.Log("[FBChase] STUCK " + scene + " round " + round + " " + e.name + " profile=" + e.Profile + " state=" + e.mc.currentMoveState + " did=" + string.Join(",", new List<string>(did).ToArray()) + " ai=" + Ai(e) + " playerAlive=" + p.cc.IsAlive + " closed=" + (begin - best).ToString("F2") + " attacking=" + e.AttackingTarget
                          + " active=" + e.gameObject.activeInHierarchy + " onMesh=" + ag.isOnNavMesh + " stopped=" + (ag.isOnNavMesh && ag.isStopped) + " speed=" + ag.speed.ToString("F1")
                          + " path=" + (ag.isOnNavMesh ? ag.pathStatus + "/" + ag.hasPath : "-") + " alert=" + e.AlertnessRadius + " target=" + (e.PlayerTarget != null));
            }
            if (fails == "") chased++; else stuck++;
        }
        if (bossActs.Count > 0) { Debug.Log("[FBChase] " + scene + " boss moves seen: " + string.Join(",", new List<string>(bossActs).ToArray())); bossActs.Clear(); }
        yield return Gates(scene);
        if (stuck > 0) bad.Add(scene);
        Debug.Log("[FBChase] " + scene + " tested=" + tested + " chase=" + chased + " stuck=" + stuck + " hidden=" + hidden + " offscreen=" + away + " resumed=" + FBNav.Resumed + " freed=" + FBNav.Freed);
    }

    // Opens every gate that sinks and lets the real player walk through it.
    static IEnumerator Gates(string scene)
    {
        var spots = new List<KeyValuePair<string, Vector3>>();
        var moved = new HashSet<GameObject>();
        var nodes = new List<ActionNode>();
        foreach (var n in Object.FindObjectsByType<ActionNode>(FindObjectsSortMode.None))
        {
            var g = n.m_targetObject;
            if (n.m_actionType != ActionNode.ActionType.Move || g == null || g.name != "largeGate" || g.transform.position.y < -1.5f || !moved.Add(g)) continue;
            n.OnActivatedStateChanged(true); nodes.Add(n);
            spots.Add(new KeyValuePair<string, Vector3>("largeGate", g.transform.position));
        }
        foreach (var ar in Object.FindObjectsByType<FBArena>(FindObjectsSortMode.None)) ar.enabled = false;   // an arena locks its doors on purpose when you walk in
        if (FBQuest.Current != null) FBQuest.Current.StopAllCoroutines();
        var fbs = Object.FindObjectsByType<FBGate>(FindObjectsSortMode.None);
        foreach (var g in fbs)
        {
            if (g.blocker == null) continue;
            g.Open(); spots.Add(new KeyValuePair<string, Vector3>(g.name + "/kind" + g.kind, g.blocker.transform.position));
        }
        yield return Wait(5f);
        int ok = 0, fail = 0, pushes = 0; var second = new HashSet<int>();
        for (int k = 0; k < spots.Count; k++)
        {
            SkipDialogue();
            if (!FBFx.Player.cc.IsAlive) { Debug.Log("[FBGateWalk] " + scene + " TEST PLAYER DIED"); fail++; break; }
            foreach (var g in fbs) if (g != null && g.blocker != null && !g.IsOpen) { g.Open(); Debug.Log("[FBGateWalk] " + scene + " reopened " + g.name); }
            if (k < nodes.Count && nodes[k].m_targetObject != null && nodes[k].m_targetObject.transform.position.y > -1.5f)
            {
                // some gates have a second switch (one closes, one opens)
                ActionNode other = null;
                if (!second.Contains(k))
                    foreach (var n in Object.FindObjectsByType<ActionNode>(FindObjectsSortMode.None))
                        if (n != nodes[k] && n.m_actionType == ActionNode.ActionType.Move && n.m_targetObject == nodes[k].m_targetObject) other = n;
                if (other != null) { second.Add(k); other.OnActivatedStateChanged(true); yield return Wait(5f); k--; continue; }
                Debug.Log("[FBGateWalk] " + scene + " gate stays up at " + spots[k].Value.ToString("F1") + " now y=" + nodes[k].m_targetObject.transform.position.y.ToString("F2") + " moveTime=" + nodes[k].m_moveTime + " delay=" + nodes[k].m_actionDelay); continue;
            }
            Vector3 c = spots[k].Value, a = c, b = c; if (spots[k].Key != "largeGate") c.y = 0f; bool line = false; NavMeshHit ha, hb, h;
            for (int d = 0; d < 24 && !line; d++)
            {
                Vector3 f = Quaternion.Euler(0f, (d % 8) * 22.5f, 0f) * Vector3.forward * (2f + 0.6f * (d / 8));
                if (!NavMesh.SamplePosition(c + f, out ha, 0.6f, -1) || !NavMesh.SamplePosition(c - f, out hb, 0.6f, -1) || NavMesh.Raycast(ha.position, hb.position, out h, -1)) continue;
                a = ha.position; b = hb.position; line = true;
            }
            if (!line && pushes < 5 && PushNear(c)) { pushes++; k--; yield return Wait(2.5f); continue; }   // a puzzle block stands in front: push it like a player would
            if (pushes > 0) Debug.Log("[FBGateWalk] " + scene + " pushed a block " + pushes + " times at " + c.ToString("F1"));
            pushes = 0;
            if (!line) { fail++; Debug.Log("[FBGateWalk] NO WAY " + scene + " " + spots[k].Key + " at " + c.ToString("F1") + Around(c) + Map(c)); continue; }
            FBFx.WarpPlayer(a);
            yield return Wait(0.3f);
            float until = Time.time + 5f, left = 99f;
            while (Time.time < until && left > 0.8f)
            {
                SkipDialogue();
                FBFx.Player.cc.invulnerableTime = 60f; FBFx.Player.cc.CurrentHealth = FBFx.Player.cc.MaxHealth;
                FBFx.Player.ProcessGameplayAction(GameConsts.GameplayActions.NAV_SURFACE_SELECT, new Hashtable { { "pos", b } });
                left = FBFx.FlatDist(FBFx.Player.transform.position, b);
                yield return null;
            }
            if (left <= 0.8f) ok++;
            else { fail++; Debug.Log("[FBGateWalk] BLOCKED " + scene + " " + spots[k].Key + " at " + c.ToString("F1") + " player stopped at " + FBFx.Player.transform.position.ToString("F1") + " going " + a.ToString("F1") + " to " + b.ToString("F1") + (k < nodes.Count ? " gateY=" + nodes[k].m_targetObject.transform.position.y.ToString("F2") : "") + " pathNow=" + !NavMesh.Raycast(a, b, out h, -1) + Around(c) + Map(c)); }
        }
        if (fail > 0) bad.Add(scene + "(gate)");
        Debug.Log("[FBGateWalk] " + scene + " walked=" + ok + " failed=" + fail);
    }

    static string Ai(EnemyController e)
    {
        var m = e.activeProfile as AIRadiusPatrolMelee; if (m != null) return m.CurrentAIState + (m.Stunned ? "/stunned" : "") + (m.Disabled ? "/disabled" : "");
        var r = e.activeProfile as AIRangedPursuit; if (r != null) return r.CurrentAIState + (r.Stunned ? "/stunned" : "") + (r.Disabled ? "/disabled" : "");
        return "-";
    }

    // A little map of the walkable ground round a gate: G = the gate, . = walkable, # = not, B = a block's place.
    static string Map(Vector3 c)
    {
        var blocks = Object.FindObjectsByType<MovableBlock>(FindObjectsSortMode.None); string t = "";
        for (int z = 6; z >= -6; z--)
        {
            t += "\n[FBMap] ";
            for (int x = -6; x <= 6; x++)
            {
                Vector3 q = c + new Vector3(x, 0f, z) * 0.75f; NavMeshHit h;
                bool walk = NavMesh.SamplePosition(q, out h, 0.6f, -1) && FBFx.FlatDist(h.position, q) < 0.2f, block = false;
                foreach (var b in blocks) if (FBFx.FlatDist(b.transform.position, q) < 0.4f) block = true;
                t += block ? "B" : x == 0 && z == 0 ? (walk ? "G" : "X") : walk ? "." : "#";
            }
        }
        return t;
    }

    static readonly HashSet<LevelGraphNode> pushedTo = new HashSet<LevelGraphNode>();
    static bool PushNear(Vector3 c)
    {
        foreach (var b in Object.FindObjectsByType<MovableBlock>(FindObjectsSortMode.None))
        {
            if (b.m_currentNode == null || FBFx.FlatDist(b.transform.position, c) > 3f) continue;
            Vector3 n = b.m_currentNode.transform.position; MoveTo best = new MoveTo { gain = 0.1f };
            foreach (var to in b.m_currentNode.m_connectionList)
            {
                if (to == null || to.HasOccupant()) continue;
                float gain = FBFx.FlatDist(to.transform.position, c) - FBFx.FlatDist(n, c);
                if (gain > best.gain) best = new MoveTo { gain = gain, pos = to.transform.position };
            }
            pushedTo.Add(b.m_currentNode);
            if (best.gain <= 0.1f)   // the only way is through the gate itself
                foreach (var to in b.m_currentNode.m_connectionList)
                    if (to != null && !to.HasOccupant() && pushedTo.Add(to)) { best = new MoveTo { gain = 1f, pos = to.transform.position }; break; }
            if (best.gain <= 0.1f) continue;
            var from = new GameObject("push"); from.transform.position = n + (n - best.pos).normalized * 2f;
            b.OnPushed(from); Object.Destroy(from);
            if (b.IsMoving) return true;
        }
        return false;
    }
    struct MoveTo { public float gain; public Vector3 pos; }

    // What is in the way: is the gate's own spot walkable, and which blockers still stand near it.
    static string Around(Vector3 c)
    {
        NavMeshHit h; string t = " ownSpotFree=" + (NavMesh.SamplePosition(c, out h, 0.35f, -1) && FBFx.FlatDist(h.position, c) < 0.35f);
        foreach (var o in Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))
        {
            if (!o.carving || !o.enabled) continue;
            Vector3 w = o.transform.TransformPoint(o.center); float top = w.y + o.size.y * 0.5f * Mathf.Abs(o.transform.lossyScale.y);
            if (FBFx.FlatDist(w, c) > 3.5f || top < 0.05f) continue;
            t += " | " + (o.transform.parent != null ? o.transform.parent.name : "-") + "/" + o.name + " " + (w - c).ToString("F1") + " top=" + top.ToString("F2") + " size=" + (o.size.x * o.transform.lossyScale.x).ToString("F1") + "x" + (o.size.z * o.transform.lossyScale.z).ToString("F1");
        }
        return t;
    }

    // A place at distance d that can be reached from pos in a straight line.
    static bool Spot(Vector3 pos, float d, out Vector3 spot)
    {
        spot = pos; NavMeshHit h, s;
        if (!NavMesh.SamplePosition(pos, out s, 1.5f, -1)) return false;
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8f;
            Vector3 q = s.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
            if (NavMesh.Raycast(s.position, q, out h, -1) || !NavMesh.SamplePosition(q, out h, 0.6f, -1)) continue;
            spot = h.position; return true;
        }
        return false;
    }
}
