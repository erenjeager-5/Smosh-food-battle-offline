using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Runs a mod level as a proper quest: story dialogue, an objective tracker on the HUD, gates/bridges that
// open as objectives are completed, and Tickputt's end portal that only appears once the quest is done.
public class FBQuest : MonoBehaviour
{
    public enum Kind { Reach = 0, Kill = 1, Plates = 2, Pickups = 3, Break = 4, Arena = 5, Talk = 6 }

    [System.Serializable]
    public class Step
    {
        public string text;                                  // objective shown on the HUD
        public int kind;
        public GameObject[] targets = new GameObject[0];
        public Vector3 point;
        public float radius = 3f;
        public DialogueScriptableObject dialogue;            // Talk: on arrival. Arena: when it locks. Else: on start.
        public string doneText;
        public FBGate[] opens = new FBGate[0];
        public GameObject[] reveal = new GameObject[0];
    }

    public static FBQuest Current;
    public static bool Autoplay;

    public string questName;
    public DialogueScriptableObject intro;
    public QuestEndTFG tfg;
    public Step[] steps = new Step[0];
    public int index = -1;
    public bool allDone;

    string hud = "";
    bool dialoguePlaying, stepDialogueDone;
    int lastDone = -1;
    float stallTime, rewardTime;
    readonly Queue<DialogueScriptableObject> talkQueue = new Queue<DialogueScriptableObject>();

    public string HudText { get { return hud; } }

    void Awake() { Current = this; }
    void OnDestroy() { if (Current == this) Current = null; }

    IEnumerator Start()
    {
        foreach (var s in steps) foreach (var r in s.reveal) if (r != null) r.SetActive(false);
        if (tfg != null) tfg.gameObject.SetActive(false);
        hud = questName;
        yield return new WaitForSeconds(2.8f);   // let the "QUEST START" banner play
        if (intro != null && !Autoplay) Say(intro);
        while (dialoguePlaying || talkQueue.Count > 0) yield return null;
        Begin(0);
        if (Autoplay) StartCoroutine(AutoRun());
    }

    // Where the current objective is: the nearest target still to do. False when there is nothing to point at.
    public bool Marker(out Vector3 pos)
    {
        pos = Vector3.zero;
        if (FBFx.Player == null || dialoguePlaying) return false;
        if (allDone) { if (tfg == null) return false; pos = tfg.transform.position; return true; }
        if (index < 0 || index >= steps.Length) return false;
        var s = steps[index];
        if (s.kind == (int)Kind.Reach) { pos = s.point; return true; }
        float best = float.MaxValue;
        foreach (var t in s.targets)
        {
            if (t == null) continue;
            if (s.kind == (int)Kind.Arena)
            {
                var a = t.GetComponent<FBArena>();
                if (a == null) return false;
                if (a.started)
                {
                    // Mid-fight the arrow only helps find the last few enemies.
                    if (a.surviveTime > 0f || a.AliveInWave > 3) return false;
                    foreach (var e in a.Enemies)
                    {
                        if (e == null || e.cc == null || !e.cc.IsAlive) continue;
                        float ed = FBFx.FlatDist(e.transform.position, FBFx.Player.transform.position);
                        if (ed > 7f && ed < best) { best = ed; pos = e.transform.position; }
                    }
                    return best < float.MaxValue;
                }
            }
            else if (s.kind == (int)Kind.Plates) { var p = t.GetComponent<FBPlate>(); if (p == null || p.pressed) continue; }
            else if (s.kind == (int)Kind.Pickups) { var p = t.GetComponent<FBPickup>(); if (p == null || p.collected) continue; }
            else if (s.kind != (int)Kind.Talk && FBFx.Dead(t)) continue;
            float d = FBFx.FlatDist(t.transform.position, FBFx.Player.transform.position);
            if (d < best) { best = d; pos = t.transform.position; }
        }
        return best < float.MaxValue;
    }

    void Say(DialogueScriptableObject d)
    {
        if (d == null || Autoplay) return;
        talkQueue.Enqueue(d);
        if (!dialoguePlaying) StartCoroutine(PlayQueue());
    }

    IEnumerator PlayQueue()
    {
        dialoguePlaying = true;
        while (talkQueue.Count > 0)
        {
            float wait = 0f;
            while (ScreenManager.Instance == null || ScreenManager.Instance.GetTopScreen() is DialogueScreen
                   || (!(ScreenManager.Instance.GetTopScreen() is GameplayHUD) && wait < 5f))
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            var d = talkQueue.Dequeue();
            if (ScreenManager.Instance == null) continue;
            ScreenManager.Instance.PushScreen<DialogueScreen>().Initialize(d);
            yield return null;
            while (ScreenManager.Instance.GetTopScreen() is DialogueScreen) yield return null;
        }
        dialoguePlaying = false;
    }

    void Begin(int i)
    {
        index = i;
        stepDialogueDone = false;
        lastDone = -1; stallTime = 0f;
        if (i >= steps.Length) { Finish(); return; }
        var s = steps[i];
        Debug.Log("[FBQuest] step " + i + ": " + s.text);
        FBFx.Notify("New objective: " + s.text);
        if (s.kind != (int)Kind.Talk && s.kind != (int)Kind.Arena && s.dialogue != null) { Say(s.dialogue); stepDialogueDone = true; }
    }

    void Update()
    {
        if (Autoplay)
        {
            if (FBFx.PlayerAlive) { FBFx.Player.cc.Heal(1e6f); FBFx.Player.cc.invulnerableTime = 2f; }
            // "The boss dropped a..." waits for a tap.
            var got = ScreenManager.Instance != null ? ScreenManager.Instance.GetTopScreen() as CookingCompletePresentation : null;
            rewardTime = got != null ? rewardTime + Time.unscaledDeltaTime : 0f;
            if (rewardTime > 3f) { rewardTime = 0f; got.CloseButtonPress(null); }
        }
        if (allDone || index < 0 || index >= steps.Length) return;
        var s = steps[index];
        int done = 0, total = s.targets.Length;
        bool complete = false;
        string extra = "";
        switch ((Kind)s.kind)
        {
            case Kind.Reach:
                complete = FBFx.Player != null && FBFx.FlatDist(FBFx.Player.transform.position, s.point) < s.radius;
                total = 0;
                break;
            case Kind.Kill:
            case Kind.Break:
                foreach (var t in s.targets) if (FBFx.Dead(t)) done++;
                complete = done >= total;
                // Safety: an enemy stuck somewhere unreachable must never block the quest.
                if (done != lastDone) { lastDone = done; stallTime = 0f; }
                else if ((stallTime += Time.deltaTime) > 75f && s.kind == (int)Kind.Kill)
                {
                    stallTime = 0f;
                    foreach (var t in s.targets)
                    {
                        var tcc = t != null ? t.GetComponent<CombatController>() : null;
                        if (tcc != null && tcc.IsAlive && FBFx.Player != null && t.activeInHierarchy
                            && FBFx.FlatDist(t.transform.position, FBFx.Player.transform.position) > 14f) tcc.Die(tcc);
                    }
                }
                break;
            case Kind.Plates:
                foreach (var t in s.targets) { var p = t != null ? t.GetComponent<FBPlate>() : null; if (p == null || p.pressed) done++; }
                complete = done >= total;
                break;
            case Kind.Pickups:
                foreach (var t in s.targets) { var p = t != null ? t.GetComponent<FBPickup>() : null; if (p == null || p.collected) done++; }
                complete = done >= total;
                break;
            case Kind.Arena:
                var a = s.targets.Length > 0 && s.targets[0] != null ? s.targets[0].GetComponent<FBArena>() : null;
                total = 0;
                if (a == null) { complete = true; break; }
                if (a.started && !stepDialogueDone) { stepDialogueDone = true; Say(s.dialogue); }
                if (a.started && !a.cleared)
                    extra = a.surviveTime > 0f ? "  " + Mathf.Max(0, Mathf.CeilToInt(a.SurviveLeft)) + "s"
                          : a.waves.Length > 1 ? "  (wave " + (a.wave + 1) + "/" + a.waves.Length + ")" : "";
                complete = a.cleared;
                break;
            case Kind.Talk:
                total = 0;
                var npc = s.targets.Length > 0 ? s.targets[0] : null;
                if (npc == null) { complete = true; break; }
                if (FBFx.Player != null && FBFx.FlatDist(FBFx.Player.transform.position, npc.transform.position) < s.radius)
                {
                    if (!stepDialogueDone) { stepDialogueDone = true; Say(s.dialogue); }
                    complete = !dialoguePlaying;
                }
                break;
        }
        hud = s.text + (total > 1 ? "  " + done + "/" + total : "") + extra;
        if (complete && !dialoguePlaying) Complete(s);
    }

    void Complete(Step s)
    {
        Debug.Log("[FBQuest] step " + index + " complete");
        foreach (var g in s.opens) if (g != null) g.Open();
        foreach (var r in s.reveal)
            if (r != null)
            {
                r.SetActive(true);
                if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, r.transform.position, 2f, 1.5f);
            }
        FBFx.Notify(string.IsNullOrEmpty(s.doneText) ? "Objective complete!" : s.doneText);
        Begin(index + 1);
    }

    void Finish()
    {
        allDone = true;
        hud = "Step into Tickputt's portal!";
        Debug.Log("[FBQuest] quest complete");
        if (tfg != null)
        {
            tfg.Teleport(true);
            if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, tfg.transform.position, 3f, 3f);
        }
        FBFx.Notify("Quest complete! Tickputt's portal is open!");
    }

    // ---- Debug autoplay: proves every level can be finished. Turned on by files/mods/fb_autoplay. ----
    // Moves there only after checking a player could really walk it (gates open, bridges up, doors unlocked).
    static bool CanWalk(Vector3 to)
    {
        var path = new UnityEngine.AI.NavMeshPath();
        return UnityEngine.AI.NavMesh.CalculatePath(FBFx.Ground(FBFx.Player.transform.position), FBFx.Ground(to), UnityEngine.AI.NavMesh.AllAreas, path)
            && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
    }

    IEnumerator Go(Vector3 to)
    {
        Vector3 from = FBFx.Player.transform.position;
        // Locked in by an arena on the way: beat it first, like a player has to.
        yield return new WaitForSeconds(0.3f);
        foreach (var ar in FindObjectsByType<FBArena>(FindObjectsSortMode.None))
        {
            float stop = Time.time + 90f;
            while (ar.started && !ar.cleared && Time.time < stop)
            {
                yield return new WaitForSeconds(2f);
                if (ar.surviveTime > 0f) continue;
                foreach (var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                    if (e.cc != null && e.cc.IsAlive && (ar.Enemies.Contains(e) || e.GetComponent<FBSpawned>() != null)) e.cc.Die(FBFx.Player.cc);
            }
        }
        float until = Time.time + 2f;
        while (!CanWalk(to) && Time.time < until) yield return null;
        if (!CanWalk(to))
        {
            // Maybe a timed gate is in the way: use a switch we can walk to, then try again.
            foreach (var pl in FindObjectsByType<FBPlate>(FindObjectsSortMode.None))
            {
                if (pl.holdTime <= 0f || !CanWalk(pl.transform.position)) continue;
                FBFx.WarpPlayer(pl.transform.position);
                yield return new WaitForSeconds(1.5f);
                if (CanWalk(to)) { Debug.Log("[FBQuest] AUTOPLAY used timed switch"); break; }
            }
        }
        if (!CanWalk(to)) Debug.Log("[FBQuest] AUTOPLAY NO PATH step " + index + " from " + from.ToString("F1") + " to " + to.ToString("F1"));
        FBFx.WarpPlayer(to);
    }

    IEnumerator AutoRun()
    {
        Debug.Log("[FBQuest] AUTOPLAY start");
        while (!allDone)
        {
            int i = index;
            var s = steps[i];
            yield return new WaitForSeconds(0.6f);
            switch ((Kind)s.kind)
            {
                case Kind.Reach: yield return Go(s.point); break;
                case Kind.Talk: if (s.targets.Length > 0 && s.targets[0] != null) yield return Go(s.targets[0].transform.position + Vector3.right * 1.2f); break;
                case Kind.Kill:
                case Kind.Break:
                    foreach (var t in s.targets)
                        if (t != null && !FBFx.Dead(t))
                        {
                            yield return Go(t.transform.position + Vector3.right * 1.5f);
                            yield return new WaitForSeconds(0.2f);
                            var tcc = t.GetComponent<CombatController>();
                            if (tcc != null && tcc.IsAlive) tcc.Die(FBFx.Player.cc);
                        }
                    break;
                case Kind.Plates:
                    foreach (var t in s.targets)
                        if (t != null) { yield return Go(t.transform.position); yield return new WaitForSeconds(0.4f); }
                    break;
                case Kind.Pickups:
                    foreach (var t in s.targets)
                        if (t != null) { var p = t.GetComponent<FBPickup>(); yield return Go(t.transform.position); yield return new WaitForSeconds(0.3f); if (p != null) p.Collect(); }
                    break;
                case Kind.Arena:
                    var a = s.targets[0].GetComponent<FBArena>();
                    yield return Go(a.transform.position);
                    float end = Time.time + 150f, next = Time.time + 6f;   // let each wave fight for a while first
                    while (!a.cleared && Time.time < end)
                    {
                        if (Time.time >= next && a.surviveTime <= 0f)
                        {
                            next = Time.time + 6f;
                            foreach (var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                                if (e.cc != null && e.cc.IsAlive && (a.Enemies.Contains(e) || e.GetComponent<FBSpawned>() != null)) e.cc.Die(FBFx.Player.cc);
                        }
                        yield return new WaitForSeconds(0.25f);
                    }
                    if (!a.cleared) Debug.Log("[FBQuest] AUTOPLAY arena never cleared");
                    break;
            }
            float until = Time.time + 15f;
            while (index == i && Time.time < until) yield return null;
            if (index == i) { Debug.Log("[FBQuest] AUTOPLAY STUCK at step " + i + ": " + s.text); yield break; }
        }
        yield return new WaitForSeconds(1.5f);
        if (tfg != null)
        {
            yield return Go(tfg.transform.position + Vector3.right * 1.5f);
            yield return new WaitForSeconds(0.5f);
            tfg.FirstTimeDialogue = null;
            Debug.Log("[FBQuest] AUTOPLAY reached portal");
            tfg.ProcessEndOfLevelAction();
        }
    }
}
