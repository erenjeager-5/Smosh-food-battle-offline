using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Arena: closes its doors when you walk in, releases its waves one after another, and opens the doors when
// every enemy is beaten (or, in survive mode, when the timer runs out). Safety timeouts stop it soft-locking.
public class FBArena : MonoBehaviour
{
    public float radius = 10f;
    public FBGate[] doors = new FBGate[0];
    public GameObject[] waves = new GameObject[0];   // wave parents; wave 0 is already active
    public float surviveTime;
    public string startText = "Arena locked!";
    public bool started, cleared;
    public int wave;
    public float SurviveLeft { get; private set; }
    float waveTime, quietTime, strayCheck;
    NavMeshPath path;
    readonly List<EnemyController> current = new List<EnemyController>();

    public bool PlayerInside
    {
        get { var p = FBFx.Player; return p != null && FBFx.FlatDist(p.transform.position, transform.position) < radius - 1.5f; }
    }

    public List<EnemyController> Enemies { get { return current; } }

    public int AliveInWave
    {
        get
        {
            int n = 0;
            foreach (var e in current) if (e != null && e.cc != null && e.cc.IsAlive && e.gameObject.activeInHierarchy) n++;
            return n;
        }
    }

    void Start()
    {
        path = new NavMeshPath();
        for (int i = 1; i < waves.Length; i++) if (waves[i] != null) waves[i].SetActive(false);
    }

    public void Begin()
    {
        if (started) return;
        started = true;
        foreach (var d in doors) if (d != null) d.Close();
        FBFx.Notify(startText);
        SurviveLeft = surviveTime;
        StartWave(0);
    }

    void StartWave(int i)
    {
        wave = i;
        waveTime = 0f; quietTime = 0f;
        current.Clear();
        if (i >= waves.Length || waves[i] == null) return;
        waves[i].SetActive(true);
        current.AddRange(waves[i].GetComponentsInChildren<EnemyController>(true));
        if (i == 0) return;
        FBFx.Notify(i == waves.Length - 1 && waves.Length > 2 ? "Final wave!" : "Wave " + (i + 1) + "!");
        if (FBFxBank.Instance != null)
            foreach (var e in current) if (e != null) FBFx.Vfx(FBFxBank.Instance.poof, e.transform.position, 2f, 1.3f);
    }

    void Update()
    {
        if (cleared) return;
        if (!started) { if (PlayerInside) Begin(); return; }
        waveTime += Time.deltaTime;
        if (doors.Length > 0 && (strayCheck += Time.deltaTime) > 6f) { strayCheck = 0f; BringBack(); }
        if (surviveTime > 0f)
        {
            SurviveLeft -= Time.deltaTime;
            float per = surviveTime / Mathf.Max(1, waves.Length);
            if (wave + 1 < waves.Length && surviveTime - SurviveLeft > per * (wave + 1)) StartWave(wave + 1);
            if (SurviveLeft <= 0f) Finish(true);
            return;
        }
        int alive = AliveInWave + StrayAlive();
        quietTime = alive == 0 ? quietTime + Time.deltaTime : 0f;
        if (waveTime > 180f) { KillStragglers(); waveTime = 0f; }
        if (quietTime > 1.2f)
        {
            if (wave + 1 < waves.Length) StartWave(wave + 1);
            else Finish(false);
        }
    }

    // Summoned / split enemies inside the arena have to be beaten too.
    int StrayAlive()
    {
        if (!Singleton<LevelManager>.Exists) return 0;
        var part = Singleton<LevelManager>.Instance.enemySpatialPartition;
        if (part == null || part.m_allObjects == null) return 0;
        int n = 0;
        foreach (var o in part.m_allObjects)
        {
            var e = o == null ? null : o.m_object as EnemyController;
            if (e == null || current.Contains(e) || e.cc == null || !e.cc.IsAlive || !e.gameObject.activeInHierarchy) continue;
            if (e.GetComponent<FBSpawned>() != null && FBFx.FlatDist(e.transform.position, transform.position) < radius + 2f) n++;
        }
        return n;
    }

    // Enemies lured out before the doors shut are brought back in, so the arena can always be cleared.
    void BringBack()
    {
        foreach (var e in current)
        {
            if (e == null || e.cc == null || !e.cc.IsAlive || !e.gameObject.activeInHierarchy) continue;
            if (FBFx.FlatDist(e.transform.position, transform.position) < radius) continue;
            // Only those really cut off by a closed door (room corners are still connected to the middle).
            if (NavMesh.CalculatePath(FBFx.Ground(e.transform.position), FBFx.Ground(transform.position), NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete) continue;
            var ag = e.mc != null ? e.mc.navAgent : null;
            if (ag != null && ag.enabled) ag.Warp(FBFx.Ground(transform.position));
            else e.transform.position = FBFx.Ground(transform.position);
            if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, e.transform.position, 2f, 1.3f);
        }
    }

    // Safety: enemies that wandered far outside the arena (stuck somewhere) are removed after 3 minutes.
    void KillStragglers()
    {
        foreach (var e in current)
            if (e != null && e.cc != null && e.cc.IsAlive && FBFx.FlatDist(e.transform.position, transform.position) > radius + 3f)
                e.cc.Die(e.cc);
    }

    public void Finish(bool survived)
    {
        if (cleared) return;
        cleared = true;
        if (survived)
            foreach (var w in waves)
                if (w != null)
                    foreach (var e in w.GetComponentsInChildren<EnemyController>())
                        if (e.cc != null && e.cc.IsAlive) e.cc.Die(e.cc);
        foreach (var d in doors) if (d != null) d.Open();
        FBFx.Notify(survived ? "You survived!" : "Arena cleared!");
    }

    // Autoplay/debug: beat every wave instantly.
    public void ForceClear()
    {
        Begin();
        for (int i = 0; i < waves.Length; i++)
        {
            if (waves[i] == null) continue;
            waves[i].SetActive(true);
            foreach (var e in waves[i].GetComponentsInChildren<EnemyController>())
                if (e.cc != null && e.cc.IsAlive) e.cc.Die(e.cc);
        }
        Finish(false);
    }
}
