using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Moves for the Donut Time Warp donuts (see FBAbility for the shared parts). Same rule as the others: every attack
// shows where it will hit first, so it can always be dodged.
public partial class FBAbility
{
    static readonly Color FireCol = new Color(1f, 0.5f, 0.1f, 1f);
    static readonly Color RallyCol = new Color(1f, 0.85f, 0.2f, 1f);
    static readonly Color TimeCol = new Color(0.75f, 0.4f, 1f, 1f);

    // Enemies stopped by the Time Rolling Pin can't use special moves either.
    public static readonly Dictionary<int, float> FrozenUntil = new Dictionary<int, float>();
    bool Frozen
    {
        get { float t; return ec != null && FrozenUntil.TryGetValue(ec.GetInstanceID(), out t) && Time.time < t; }
    }

    Transform body;
    Transform Body
    {
        get
        {
            if (body == null) { var an = GetComponentInChildren<Animator>(); if (an != null && an.transform != transform) body = an.transform; }
            return body;
        }
    }

    static GameObject Bank(System.Func<FBFxBank, GameObject> pick) { return FBFxBank.Instance != null ? pick(FBFxBank.Instance) : null; }

    static GameObject Prop(GameObject src, Vector3 pos, float life)
    {
        if (src == null) return null;
        var g = Instantiate(src, pos, src.transform.rotation);
        g.SetActive(true);
        if (life > 0f) Destroy(g, life);
        return g;
    }

    static void Boom(Vector3 pos, float radius)
    {
        FBFx.Vfx(Bank(b => b.bigSmash != null ? b.bigSmash : b.smash), pos, 2f, radius / 2f);
    }

    IEnumerator DoEraMove()
    {
        switch (kind)
        {
            case Kind.Roll: return DoRoll();
            case Kind.Fissure: return DoFissure();
            case Kind.Burrow: return DoBurrow();
            case Kind.Tornado: return DoTornado();
            case Kind.Bombs: return DoBombs();
            case Kind.Sweep: return DoSweep();
            case Kind.Breath: return DoBreath();
            case Kind.Clones: return DoClones();
            case Kind.Rally: return DoRally();
            case Kind.TimeSlow: return DoTimeSlow();
        }
        return null;
    }

    // Curls up and rolls at you `count` times in a row, turning between runs.
    IEnumerator DoRoll()
    {
        Hold(true);
        var b = Body;
        var rest = b != null ? b.localRotation : Quaternion.identity;
        for (int k = 0; k < Mathf.Max(1, count) && cc != null && cc.IsAlive && FBFx.PlayerAlive; k++)
        {
            var dir = PlayerPos - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            var dest = ClipToNav(transform.position, PlayerPos + dir.normalized * 4f);
            Face(dest);
            FBFx.Line(transform.position, dest, 1.5f, Warn, 0.6f);
            yield return new WaitForSeconds(k == 0 ? 0.7f : 0.45f);
            bool hit = false;
            float spin = 0f;
            yield return Travel(dest, FBFx.FlatDist(transform.position, dest) / 13f, 0.15f, p =>
            {
                spin += Time.deltaTime * 900f;
                if (b != null) b.localRotation = rest * Quaternion.Euler(spin, 0f, 0f);
                if (!hit && FBFx.PlayerAlive && FBFx.FlatDist(p, PlayerPos) < 1.3f) { hit = true; FBFx.HurtPlayer(cc, Dmg); }
            });
            if (b != null) b.localRotation = rest;
            FBFx.Vfx(Bank(f => f.smash), transform.position, 2f);
        }
    }

    // A crack races along the ground towards you and erupts piece by piece.
    IEnumerator DoFissure()
    {
        Hold(true);
        var dir = PlayerPos - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) yield break;
        Face(PlayerPos);
        dir.Normalize();
        var from = FBFx.Ground(transform.position);
        float len = Mathf.Min(range + 4f, FBFx.FlatDist(from, ClipToNav(from, from + dir * (range + 4f))));
        var spots = new List<Vector3>();
        for (float s = 1.6f; s <= len; s += 1.5f) spots.Add(from + dir * s);
        foreach (var s in spots) FBFx.Ring(s, 0.95f, Warn, 0.8f + 0.09f * spots.Count);
        yield return new WaitForSeconds(0.75f);
        if (Host != null) Host.StartCoroutine(Erupt(spots, cc, Dmg));
        yield return new WaitForSeconds(0.5f);
    }

    static IEnumerator Erupt(List<Vector3> spots, CombatController source, float dmg)
    {
        bool hit = false;
        foreach (var s in spots)
        {
            var g = Prop(Bank(b => b.spike), s, 1.1f);
            if (g != null) g.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            FBFx.Vfx(Bank(b => b.smash), s, 1.5f, 0.8f);
            if (!hit && FBFx.PlayerAlive && FBFx.FlatDist(s, FBFx.Player.transform.position) < 1.15f) { hit = true; FBFx.HurtPlayer(source, dmg); }
            yield return new WaitForSeconds(0.09f);
        }
    }

    // Digs under the ground, follows you as a moving ring, then bursts up.
    IEnumerator DoBurrow()
    {
        Hold(true);
        var b = Body;
        Vector3 rest = b != null ? b.localPosition : Vector3.zero;
        FBFx.Vfx(Bank(f => f.poof), transform.position, 2f, 1.4f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { if (b != null) b.localPosition = rest + Vector3.down * 2.5f * t; yield return null; }
        float old = cc.damageReductionPercent;
        cc.damageReductionPercent = Mathf.Max(old, 0.8f);   // hard to hurt while it's under
        var ag = Agent;
        if (ag != null && ag.enabled) ag.updatePosition = false;
        Vector3 at = FBFx.Ground(transform.position);
        float nextRing = 0f;
        for (float t = 0f; t < 1.9f && cc != null && cc.IsAlive && FBFx.PlayerAlive; t += Time.deltaTime)
        {
            at = ClipToNav(at, Vector3.MoveTowards(at, PlayerPos, 6.5f * Time.deltaTime));
            transform.position = at;
            if (Time.time > nextRing) { nextRing = Time.time + 0.12f; FBFx.Ring(at, 0.8f, Warn, 0.25f); }
            yield return null;
        }
        FBFx.Ring(at, radius, Warn, 0.6f);
        yield return new WaitForSeconds(0.6f);
        if (cc == null) yield break;
        cc.damageReductionPercent = old;
        if (b != null) b.localPosition = rest;
        if (ag != null && ag.enabled) { ag.Warp(at); ag.updatePosition = true; }
        if (!cc.IsAlive) yield break;
        FBFx.Vfx(Bank(f => f.slam), at, 2.5f, radius / 2.5f);
        if (FBFx.PlayerAlive && FBFx.FlatDist(at, PlayerPos) < radius) FBFx.HurtPlayer(cc, Dmg);
        yield return new WaitForSeconds(0.5f);
    }

    // Lets loose a whirlwind that chases you for a few seconds. It's slower than you are.
    IEnumerator DoTornado()
    {
        Hold(true);
        FBFx.Ring(transform.position + transform.forward * 1.5f, 1.3f, Warn, 0.7f);
        yield return new WaitForSeconds(0.7f);
        if (cc == null || !cc.IsAlive) yield break;
        for (int i = 0; i < Mathf.Clamp(count, 1, 3); i++)
            if (Host != null) Host.StartCoroutine(Whirl(FBFx.Ground(transform.position + Quaternion.Euler(0f, (i - 1) * 60f, 0f) * transform.forward * 1.6f), cc, Dmg, 3.4f + i * 0.5f));
    }

    static IEnumerator Whirl(Vector3 at, CombatController source, float dmg, float speed)
    {
        var g = Prop(Bank(b => b.tornado), at, 8f);
        float nextHit = 0f;
        for (float t = 0f; t < 5.5f; t += Time.deltaTime)
        {
            if (!FBFx.PlayerAlive) break;
            var p = FBFx.Player.transform.position;
            at = FBFx.Ground(Vector3.MoveTowards(at, p, speed * Time.deltaTime));
            if (g != null) { g.transform.position = at; g.transform.Rotate(0f, 620f * Time.deltaTime, 0f, Space.World); }
            if (Time.time > nextHit && FBFx.FlatDist(at, p) < 1.2f) { nextHit = Time.time + 1.1f; FBFx.HurtPlayer(source, dmg * 0.6f); }
            yield return null;
        }
        if (g != null) Destroy(g);
        FBFx.Vfx(Bank(b => b.poof), at, 2f, 1.5f);
    }

    // Lobs sticks of dynamite that land around you, fizz, then go off.
    IEnumerator DoBombs()
    {
        Hold(true);
        Face(PlayerPos);
        yield return new WaitForSeconds(0.3f);
        for (int i = 0; i < Mathf.Max(1, count); i++)
        {
            if (cc == null || !cc.IsAlive || !FBFx.PlayerAlive) yield break;
            var off = i == 0 ? Vector3.zero : new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            if (Host != null) Host.StartCoroutine(Bomb(transform.position + Vector3.up * 1.4f, FBFx.Ground(PlayerPos + off), cc, Dmg, radius));
            yield return new WaitForSeconds(0.25f);
        }
        yield return new WaitForSeconds(0.4f);
    }

    static IEnumerator Bomb(Vector3 from, Vector3 to, CombatController source, float dmg, float radius)
    {
        var g = Prop(Bank(b => b.bomb), from, 5f);
        FBFx.Ring(to, radius, Warn, 1.9f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            if (g != null) { g.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * 10f * t * (1f - t); g.transform.Rotate(400f * Time.deltaTime, 90f * Time.deltaTime, 0f); }
            yield return null;
        }
        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            if (g != null) { g.transform.position = to + Vector3.up * 0.25f; g.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Abs(Mathf.Sin(t * (8f + t * 14f)))); }
            yield return null;
        }
        if (g != null) Destroy(g);
        Boom(to, radius);
        if (FBFx.PlayerAlive && FBFx.FlatDist(to, FBFx.Player.transform.position) < radius) FBFx.HurtPlayer(source, dmg);
    }

    // A laser that sweeps round in a big arc. Step in close, outrun it or roll through.
    IEnumerator DoSweep()
    {
        Hold(true);
        Face(PlayerPos);
        float dirSign = Random.value < 0.5f ? -1f : 1f;
        float start = transform.eulerAngles.y - 80f * dirSign, r = range;
        Vector3 me = FBFx.Ground(transform.position);
        FBFx.Line(me, me + Quaternion.Euler(0f, start, 0f) * Vector3.forward * r, 1f, Warn, 1f);
        yield return new WaitForSeconds(1f);
        var g = Prop(Bank(b => b.beam), me + Vector3.up * 0.7f, 4f);
        if (g != null) g.transform.localScale = new Vector3(1f, 1f, r);
        bool hit = false;
        for (float t = 0f; t < 1f && cc != null && cc.IsAlive; t += Time.deltaTime / 1.7f)
        {
            float ang = start + 170f * dirSign * t;
            var d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
            transform.rotation = Quaternion.LookRotation(d);
            if (g != null) g.transform.rotation = transform.rotation;
            if (!hit && FBFx.PlayerAlive)
            {
                var q = PlayerPos - me; q.y = 0f;
                float along = Vector3.Dot(q, d);
                if (along > 0.8f && along < r && (q - d * along).magnitude < 0.65f) { hit = true; FBFx.HurtPlayer(cc, Dmg); }
            }
            yield return null;
        }
        if (g != null) Destroy(g);
    }

    // Breathes a cone of fire.
    IEnumerator DoBreath()
    {
        Hold(true);
        Face(PlayerPos);
        var f = transform.forward; f.y = 0f; f.Normalize();
        float reach = Mathf.Min(range, 6.5f);
        Vector3 me = FBFx.Ground(transform.position);
        for (int row = 1; row <= 4; row++)
            for (int k = -(row / 2); k <= row / 2; k++)
                FBFx.Ring(me + Quaternion.Euler(0f, k * 18f, 0f) * f * (reach * row / 4f), 0.75f, Warn, 0.9f);
        yield return new WaitForSeconds(0.9f);
        float nextHit = 0f;
        for (float t = 0f; t < 1.3f && cc != null && cc.IsAlive; t += 0.1f)
        {
            var at = me + Quaternion.Euler(0f, Random.Range(-26f, 26f), 0f) * f * Random.Range(1.5f, reach);
            FBFx.Vfx(Bank(b => b.fire), at + Vector3.up * 0.4f, 0.8f, 1.2f);
            FBFx.Ring(at, 0.6f, FireCol, 0.3f);
            if (FBFx.PlayerAlive && Time.time > nextHit)
            {
                var q = PlayerPos - me; q.y = 0f;
                if (q.magnitude < reach && Vector3.Angle(q, f) < 30f) { nextHit = Time.time + 0.6f; FBFx.HurtPlayer(cc, Dmg * 0.6f); }
            }
            yield return new WaitForSeconds(0.1f);
        }
    }

    // Makes fake copies of itself. They fall over in one hit, but which one is real?
    IEnumerator DoClones()
    {
        if (template == null) yield break;
        int alive = 0;
        foreach (var s in FindObjectsByType<FBSpawned>(FindObjectsSortMode.None))
        {
            var scc = s.GetComponent<CombatController>();
            if (scc != null && scc.IsAlive) alive++;
        }
        if (alive >= 4) yield break;
        Hold(true);
        FBFx.Vfx(Bank(b => b.poof), transform.position, 2f, 2f);
        yield return new WaitForSeconds(0.25f);
        int n = Mathf.Clamp(count, 1, 3), mine = Random.Range(0, n + 1);
        Vector3 mid = FBFx.Ground(transform.position);
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.PI * 2f * i / (n + 1);
            var pos = ClipToNav(mid, mid + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.6f);
            if (i == mine)
            {
                var ag = Agent;
                if (ag != null && ag.enabled) ag.Warp(pos); else transform.position = pos;
                FBFx.Vfx(Bank(b => b.poof), pos, 2f, 1.3f);
            }
            else Spawn(template, pos, 1f, 0.02f);
        }
        yield return new WaitForSeconds(0.3f);
    }

    // Fires up every donut nearby: heals them a little and makes them faster for a while.
    IEnumerator DoRally()
    {
        Hold(true);
        FBFx.Ring(transform.position, range * 0.6f, RallyCol, 0.8f);
        yield return new WaitForSeconds(0.6f);
        if (cc == null || !cc.IsAlive) yield break;
        foreach (var e in FBFx.EnemiesNear(transform.position, range * 0.6f))
        {
            if (e == ec) continue;
            e.cc.Heal(e.cc.MaxHealth * 0.15f);
            FBFx.Ring(e.transform.position, 1f, RallyCol, 0.8f);
            if (Host != null) Host.StartCoroutine(ChangeSpeed(e, 1.4f, 5f));
        }
    }

    // One speed change at a time per enemy, so a rally and a freeze can't leave it stuck at the wrong speed.
    static readonly HashSet<int> speedChanged = new HashSet<int>();
    public static IEnumerator ChangeSpeed(EnemyController e, float k, float time)
    {
        var ag = e != null && e.mc != null ? e.mc.navAgent : null;
        if (ag == null) yield break;
        int id = ag.GetInstanceID();
        if (!speedChanged.Add(id)) yield break;
        float was = ag.speed, now = was * k;
        ag.speed = now;
        yield return new WaitForSeconds(time);
        if (ag != null && Mathf.Approximately(ag.speed, now)) ag.speed = was;   // bosses set their own speed
        speedChanged.Remove(id);
    }

    // Time bubble: anyone still inside when it closes moves at half speed for a few seconds.
    IEnumerator DoTimeSlow()
    {
        Hold(true);
        var at = FBFx.Ground(PlayerPos);
        FBFx.Ring(at, radius, TimeCol, 1.1f);
        FBFx.Ring(at, radius * 0.6f, TimeCol, 1.1f);
        yield return new WaitForSeconds(1.1f);
        FBFx.Vfx(Bank(b => b.poof), at, 2f, radius);
        if (cc == null || !cc.IsAlive || !FBFx.PlayerAlive || FBFx.FlatDist(at, PlayerPos) > radius) yield break;
        FBFx.HurtPlayer(cc, Dmg * 0.4f);
        if (Host != null) Host.StartCoroutine(SlowPlayer(FBFx.Player, 3f));
    }

    static bool slowed;
    static IEnumerator SlowPlayer(PlayerController p, float time)
    {
        if (p == null || p.mc == null || slowed) yield break;
        slowed = true;
        FBFx.Notify("Time is slowing down!");
        p.mc.moveSpeed *= 0.5f;
        for (float t = 0f; t < time; t += 0.4f)
        {
            if (p == null) break;
            FBFx.Ring(p.transform.position, 1f, TimeCol, 0.4f);
            yield return new WaitForSeconds(0.4f);
        }
        if (p != null && p.mc != null) p.mc.moveSpeed *= 2f;
        slowed = false;
    }

    // Called when a mod level loads: leaving the last one may have cut these short.
    public static void ResetStatics() { slowed = false; speedChanged.Clear(); FrozenUntil.Clear(); }
}
