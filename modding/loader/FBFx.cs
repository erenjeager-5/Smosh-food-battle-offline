using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Shared helpers for mod quests and enemy moves. Everything is distance-based (no physics triggers).
public static class FBFx
{
    static Mesh ringMesh;
    static Material ringMat;
    static readonly Dictionary<Color, Material> tinted = new Dictionary<Color, Material>();

    public static PlayerController Player
    {
        get { return Singleton<LevelManager>.Exists ? Singleton<LevelManager>.Instance.MainPlayer : null; }
    }

    public static bool PlayerAlive
    {
        get { var p = Player; return p != null && p.cc != null && p.cc.IsAlive; }
    }

    public static float FlatDist(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return (a - b).magnitude;
    }

    static bool EnsureRing()
    {
        if (ringMesh != null && ringMat != null) return true;
        var p = Player;
        if (p == null || p.mc == null || p.mc.moveLocator == null) return false;
        var mf = p.mc.moveLocator.GetComponentInChildren<MeshFilter>(true);
        var mr = p.mc.moveLocator.GetComponentInChildren<MeshRenderer>(true);
        if (mf == null || mr == null) return false;
        ringMesh = mf.sharedMesh;
        ringMat = mr.sharedMaterial;
        return ringMesh != null && ringMat != null;
    }

    static Material Tint(Color c)
    {
        Material m;
        if (tinted.TryGetValue(c, out m) && m != null) return m;
        m = new Material(ringMat);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c);
        tinted[c] = m;
        return m;
    }

    // A flat warning ring on the ground (the game's own tap-ring mesh), removed after `life` seconds.
    public static GameObject Ring(Vector3 pos, float radius, Color c, float life)
    {
        if (!EnsureRing()) return null;
        var go = new GameObject("FB_Ring");
        go.AddComponent<MeshFilter>().sharedMesh = ringMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Tint(c);
        float meshR = Mathf.Max(0.01f, ringMesh.bounds.extents.x);
        go.transform.position = Ground(pos) + Vector3.up * 0.06f;
        go.transform.localScale = Vector3.one * (radius / meshR);
        if (life > 0f) Object.Destroy(go, life);
        return go;
    }

    // A dotted line of small rings between two points.
    public static List<GameObject> Line(Vector3 a, Vector3 b, float width, Color c, float life)
    {
        var list = new List<GameObject>();
        float len = FlatDist(a, b);
        int n = Mathf.Max(2, Mathf.CeilToInt(len / Mathf.Max(0.6f, width * 0.9f)));
        for (int i = 0; i <= n; i++)
        {
            var g = Ring(Vector3.Lerp(a, b, i / (float)n), width * 0.5f, c, life);
            if (g != null) list.Add(g);
        }
        return list;
    }

    public static Vector3 Ground(Vector3 p)
    {
        NavMeshHit hit;
        if (NavMesh.SamplePosition(p, out hit, 3f, NavMesh.AllAreas)) return hit.position;
        return p;
    }

    public static void Vfx(GameObject prefab, Vector3 pos, float life = 3f, float scale = 1f)
    {
        if (prefab == null) return;
        var g = Object.Instantiate(prefab, pos, Quaternion.identity);
        g.SetActive(true);
        if (scale != 1f) g.transform.localScale *= scale;
        Object.Destroy(g, life);
    }

    public static void Notify(string text)
    {
        FBModMenu.Banner(text);
    }

    public static void HurtPlayer(CombatController source, float amount)
    {
        var p = Player;
        if (p == null || p.cc == null || !p.cc.IsAlive || p.cc.invulnerableTime > 0f) return;
        if (source != null && source.IsAlive) source.PerformDamage(p.cc, Mathf.Max(0f, amount - source.baseDamage));
        else p.cc.TakeDamage(p.cc, amount);
    }

    public static bool Dead(GameObject g)
    {
        if (g == null) return true;
        var cc = g.GetComponent<CombatController>();
        var bo = g.GetComponent<BreakableObject>();
        if (bo != null) return bo.m_state == BreakableObject.State.Broken || (cc != null && !cc.IsAlive);
        if (cc != null) return !cc.IsAlive;
        return !g.activeInHierarchy;
    }

    // Living enemies within r metres (on the flat).
    public static List<EnemyController> EnemiesNear(Vector3 pos, float r)
    {
        var list = new List<EnemyController>();
        var part = Singleton<LevelManager>.Exists ? Singleton<LevelManager>.Instance.enemySpatialPartition : null;
        if (part == null || part.m_allObjects == null) return list;
        foreach (var o in part.m_allObjects)
        {
            var e = o == null ? null : o.m_object as EnemyController;
            if (e != null && e.cc != null && e.cc.IsAlive && e.gameObject.activeInHierarchy && FlatDist(e.transform.position, pos) < r) list.Add(e);
        }
        return list;
    }

    public static void WarpPlayer(Vector3 pos)
    {
        var p = Player;
        if (p == null) return;
        if (p.mc != null) p.mc.StopMovement();
        p.transform.position = Ground(pos);
    }
}
