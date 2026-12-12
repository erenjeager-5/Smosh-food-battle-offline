using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The eras fight back: boulders, lava, spikes, catapults, runaway mine carts and laser turrets. Each one shows where
// it will hit first, and they hurt donuts too, so you can lure enemies into them.
public class FBHazard : MonoBehaviour
{
    public enum Kind { Roller = 0, Geyser = 1, Rain = 2, Laser = 3 }

    public Kind kind;
    public Vector3[] spots = new Vector3[0];   // Roller: start and end. Geyser: where it erupts. Rain/Laser: the middle.
    public GameObject visual;
    public float period = 5f, speed = 10f, radius = 1.4f, area = 8f, offset;
    public float damage = 0.12f;               // share of the player's full health
    public bool armed = true;                  // boss traps start switched off

    static readonly Color Warn = new Color(1f, 0.55f, 0.1f, 1f);
    float nextPlayerHit;

    void Start() { if (visual != null) visual.SetActive(false); StartCoroutine(Loop()); }

    bool Near
    {
        get
        {
            if (!armed || visual == null || !FBFx.PlayerAlive || FBQuest.Current == null || FBQuest.Current.allDone) return false;
            foreach (var s in spots) if (FBFx.FlatDist(s, FBFx.Player.transform.position) < 24f) return true;
            return false;
        }
    }

    IEnumerator Loop()
    {
        yield return new WaitForSeconds(2f + offset);
        while (true)
        {
            if (!Near || spots.Length == 0) { yield return new WaitForSeconds(0.5f); continue; }
            switch (kind)
            {
                case Kind.Roller: yield return Roll(); break;
                case Kind.Geyser: yield return Geyser(); break;
                case Kind.Rain: yield return Rain(); break;
                case Kind.Laser: yield return Laser(); break;
            }
            yield return new WaitForSeconds(period);
        }
    }

    void HitAround(Vector3 p, float r, HashSet<int> done)
    {
        if (!FBFx.PlayerAlive) return;
        if (Time.time > nextPlayerHit && FBFx.FlatDist(p, FBFx.Player.transform.position) < r)
        {
            nextPlayerHit = Time.time + 1f;
            FBFx.HurtPlayer(null, FBFx.Player.cc.MaxHealth * damage);
        }
        if (!FBFx.PlayerAlive) return;
        foreach (var e in FBFx.EnemiesNear(p, r))
        {
            if (!done.Add(e.GetInstanceID())) continue;
            // Bosses shrug most of it off.
            e.cc.TakeDamage(FBFx.Player.cc, e.cc.MaxHealth * (e.GetComponent<FBBoss>() != null ? 0.03f : 0.35f));
        }
    }

    IEnumerator Roll()
    {
        if (spots.Length < 2) yield break;
        Vector3 a = spots[0], b = spots[1];
        FBFx.Line(a, b, radius * 1.6f, Warn, 1.3f);
        yield return new WaitForSeconds(1.3f);
        var dir = (b - a).normalized;
        var done = new HashSet<int>();
        visual.SetActive(true);
        visual.transform.rotation = Quaternion.LookRotation(dir);
        bool rolls = !visual.name.Contains("cart");
        float lift = rolls ? radius * 0.8f : 0f;
        for (float s = 0f, len = (b - a).magnitude; s < len; s += speed * Time.deltaTime)
        {
            visual.transform.position = a + dir * s + Vector3.up * lift;
            if (rolls) visual.transform.Rotate(Vector3.Cross(Vector3.up, dir), speed / radius * Mathf.Rad2Deg * Time.deltaTime, Space.World);
            HitAround(a + dir * s, radius, done);
            yield return null;
        }
        visual.SetActive(false);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.smash, b, 2f, 1.5f);
    }

    IEnumerator Geyser()
    {
        // Every second vent goes off at a time, so there's always a safe path.
        int odd = Random.Range(0, 2);
        var on = new List<Vector3>();
        for (int i = 0; i < spots.Length; i++) if (spots.Length == 1 || i % 2 == odd) on.Add(spots[i]);
        foreach (var s in on) FBFx.Ring(s, radius, Warn, 1.2f);
        yield return new WaitForSeconds(1.2f);
        var up = new List<GameObject>();
        foreach (var s in on) { var g = Instantiate(visual, s, visual.transform.rotation, transform); g.SetActive(true); up.Add(g); }
        var done = new HashSet<int>();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
        {
            float h = Mathf.Clamp01(Mathf.Min(t / 0.12f, (1f - t) / 0.3f));
            foreach (var g in up) if (g != null) g.transform.localScale = new Vector3(1f, Mathf.Max(0.02f, h), 1f);
            if (t < 0.7f) foreach (var s in on) HitAround(s, radius * 0.9f, done);
            yield return null;
        }
        foreach (var g in up) if (g != null) Destroy(g);
    }

    IEnumerator Rain()
    {
        for (int i = 0; i < 4; i++)
        {
            if (!FBFx.PlayerAlive) yield break;
            var p = FBFx.Player.transform.position;
            var at = i % 2 == 0 ? p : spots[0] + new Vector3(Random.Range(-area, area), 0f, Random.Range(-area, area));
            if (FBFx.FlatDist(at, spots[0]) < area + 2f) StartCoroutine(Drop(FBFx.Ground(at)));
            yield return new WaitForSeconds(0.45f);
        }
    }

    IEnumerator Drop(Vector3 at)
    {
        FBFx.Ring(at, radius, Warn, 1.25f);
        var g = Instantiate(visual, transform);
        g.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.25f)
        {
            g.transform.position = at + new Vector3(-6f * (1f - t), 16f * (1f - t * t), 5f * (1f - t));
            g.transform.Rotate(260f * Time.deltaTime, 90f * Time.deltaTime, 0f);
            yield return null;
        }
        Destroy(g);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.bigSmash != null ? FBFxBank.Instance.bigSmash : FBFxBank.Instance.smash, at, 2f, radius / 2f);
        HitAround(at, radius, new HashSet<int>());
    }

    IEnumerator Laser()
    {
        // Two arms turning round a pylon, with a break in between.
        Vector3 c = spots[0];
        float ang = Random.Range(0f, 180f);
        var d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
        FBFx.Line(c - d * area, c + d * area, 0.9f, Warn, 1.3f);
        yield return new WaitForSeconds(1.3f);
        visual.SetActive(true);
        visual.transform.position = c + Vector3.up * 0.7f;
        for (float t = 0f; t < 5f; t += Time.deltaTime)
        {
            ang += speed * Time.deltaTime;
            d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
            visual.transform.rotation = Quaternion.LookRotation(d);
            if (FBFx.PlayerAlive && Time.time > nextPlayerHit)
            {
                var q = FBFx.Player.transform.position - c; q.y = 0f;
                float along = Vector3.Dot(q, d);
                if (Mathf.Abs(along) < area && Mathf.Abs(along) > 0.9f && (q - d * along).magnitude < 0.5f)
                {
                    nextPlayerHit = Time.time + 1f;
                    FBFx.HurtPlayer(null, FBFx.Player.cc.MaxHealth * damage);
                }
            }
            yield return null;
        }
        visual.SetActive(false);
    }
}
