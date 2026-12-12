using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// New enemy moves for mod levels. Every attack is telegraphed with a red warning ring or line on the ground
// first, so it can be dodged. Several abilities can sit on one enemy.
public partial class FBAbility : MonoBehaviour
{
    public enum Kind
    {
        Dash = 0,       // charges in a straight line through you
        Leap = 1,       // jumps onto where you're standing and slams
        Meteors = 2,    // calls down several impacts around you
        Shockwave = 3,  // slams the ground around itself
        Blink = 4,      // teleports next to you
        Lasso = 5,      // ropes you in and holds you still
        Beam = 6,       // fires a long laser line
        Summon = 7,     // calls in minions
        Split = 8,      // splits into smaller copies when beaten
        Explode = 9,    // explodes when beaten
        Shield = 10,    // raises a shield that blocks most damage
        Slime = 11,     // leaves sticky puddles that hold you still
        Rewind = 12,    // once, at half health: rewinds time back to full-ish health
        // Donut Time Warp moves (FBAbilityEras.cs)
        Roll = 13,      // curls up and rolls at you several times in a row
        Fissure = 14,   // sends a crack racing along the ground
        Burrow = 15,    // digs under and bursts up beneath you
        Tornado = 16,   // a whirlwind that chases you
        Bombs = 17,     // lobs dynamite with a short fuse
        Sweep = 18,     // swings a laser round in an arc
        Breath = 19,    // breathes a cone of fire
        Clones = 20,    // hides among fake copies of itself
        Rally = 21,     // heals and speeds up nearby donuts
        TimeSlow = 22,  // time bubble that slows you down
    }

    public Kind kind;
    public float cooldown = 7f;
    public float range = 9f;
    public float damage = 1.5f;     // x the enemy's own (level-scaled) attack damage
    public float radius = 2.5f;
    public int count = 3;
    public GameObject template;     // Summon / Split: what to spawn (an inactive copy kept in the level)
    public string shout;            // bosses call out their moves

    static readonly Color Warn = new Color(1f, 0.2f, 0.1f, 1f);
    static readonly Color BeamCol = new Color(1f, 0.1f, 0.8f, 1f);
    static readonly Color ShieldCol = new Color(0.3f, 0.7f, 1f, 1f);

    EnemyController ec;
    CombatController cc;
    Vector3 home;
    bool held;

    float Dmg { get { return (cc != null ? Mathf.Max(1f, cc.baseDamage) : 5f) * damage; } }

    void Start()
    {
        ec = GetComponent<EnemyController>();
        cc = ec != null ? ec.cc : GetComponent<CombatController>();
        home = transform.position;
        if (kind == Kind.Split || kind == Kind.Explode)
        {
            if (cc != null) cc.OnDeath += DeathMove;
            return;
        }
        StartCoroutine(Loop());
    }

    void OnDestroy() { if (cc != null) cc.OnDeath -= DeathMove; }

    // Beaten enemies are removed immediately, so moves that outlive them run on the effects bank.
    static MonoBehaviour Host { get { return FBFxBank.Instance; } }

    void DeathMove(CombatController dead)
    {
        if (Host == null || !Host.isActiveAndEnabled) return;
        Vector3 pos = transform.position;
        if (kind == Kind.Split) Host.StartCoroutine(DoSplit(template, pos, count));
        else Host.StartCoroutine(DoExplode(pos, radius, Dmg));
    }

    bool Ready
    {
        get
        {
            if (cc == null || !cc.IsAlive || !gameObject.activeInHierarchy || !FBFx.PlayerAlive || Frozen) return false;
            if (ec != null && ec.activeProfile != null && ec.activeProfile.Disabled && !held) return false;
            return FBFx.FlatDist(transform.position, FBFx.Player.transform.position) < range;
        }
    }

    Vector3 PlayerPos { get { return FBFx.Player.transform.position; } }

    IEnumerator Loop()
    {
        if (kind == Kind.Rewind)
        {
            while (cc != null && cc.IsAlive && cc.CurrentHealth > cc.MaxHealth * 0.5f) yield return null;
            if (cc != null && cc.IsAlive) yield return DoRewind();
            yield break;
        }
        yield return new WaitForSeconds(Random.Range(1.5f, 3.5f));
        while (cc != null && cc.IsAlive)
        {
            if (Ready)
            {
                if (!string.IsNullOrEmpty(shout)) FBFx.Notify(shout);
                switch (kind)
                {
                    case Kind.Dash: yield return DoDash(); break;
                    case Kind.Leap: yield return DoLeap(); break;
                    case Kind.Meteors: yield return DoMeteors(); break;
                    case Kind.Shockwave: yield return DoShockwave(); break;
                    case Kind.Blink: yield return DoBlink(); break;
                    case Kind.Lasso: yield return DoLasso(); break;
                    case Kind.Beam: yield return DoBeam(); break;
                    case Kind.Summon: yield return DoSummon(); break;
                    case Kind.Shield: yield return DoShield(); break;
                    case Kind.Slime: yield return DoSlime(); break;
                    default: yield return DoEraMove(); break;
                }
                Hold(false);
                yield return new WaitForSeconds(cooldown * Random.Range(0.85f, 1.2f));
            }
            else yield return new WaitForSeconds(0.4f);
        }
        Hold(false);
    }

    void Hold(bool on)
    {
        if (ec == null || ec.activeProfile == null) return;
        if (on)
        {
            ec.activeProfile.Pause();
            if (!ec.activeProfile.Disabled) { ec.activeProfile.Disabled = true; held = true; }
        }
        else if (held)
        {
            ec.activeProfile.Disabled = false;
            held = false;
        }
    }

    NavMeshAgent Agent { get { return ec != null && ec.mc != null ? ec.mc.navAgent : null; } }

    void Face(Vector3 p)
    {
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
    }

    // Moves the enemy along a straight line (optionally in an arc), then hands it back to the navmesh.
    IEnumerator Travel(Vector3 dest, float time, float arc, System.Action<Vector3> onStep = null)
    {
        var ag = Agent;
        if (ag != null && ag.enabled) ag.updatePosition = false;
        Vector3 a = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, time))
        {
            if (cc == null || !cc.IsAlive) break;
            var p = Vector3.Lerp(a, dest, t) + Vector3.up * arc * 4f * t * (1f - t);
            transform.position = p;
            if (onStep != null) onStep(p);
            yield return null;
        }
        if (cc != null && cc.IsAlive) transform.position = dest;
        if (ag != null && ag.enabled) { ag.Warp(transform.position); ag.updatePosition = true; }
    }

    Vector3 ClipToNav(Vector3 from, Vector3 to)
    {
        NavMeshHit hit;
        from = FBFx.Ground(from);
        if (NavMesh.Raycast(from, to, out hit, NavMesh.AllAreas)) return hit.position;
        return FBFx.Ground(to);
    }

    IEnumerator DoDash()
    {
        Hold(true);
        var dir = PlayerPos - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) yield break;
        var dest = ClipToNav(transform.position, PlayerPos + dir.normalized * 3f);
        Face(dest);
        FBFx.Line(transform.position, dest, 1.4f, Warn, 0.8f);
        yield return new WaitForSeconds(0.8f);
        bool hit = false;
        yield return Travel(dest, FBFx.FlatDist(transform.position, dest) / 15f, 0f, p =>
        {
            if (!hit && FBFx.PlayerAlive && FBFx.FlatDist(p, PlayerPos) < 1.3f) { hit = true; FBFx.HurtPlayer(cc, Dmg); }
        });
        if (template != null && FBFxBank.Instance != null) FBFx.Vfx(template, transform.position, 6f);
        else if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.smash, transform.position, 2f);
    }

    IEnumerator DoLeap()
    {
        Hold(true);
        var dest = FBFx.Ground(PlayerPos);
        Face(dest);
        FBFx.Ring(dest, radius, Warn, 1.0f);
        yield return new WaitForSeconds(0.45f);
        yield return Travel(dest, 0.55f, 3.5f);
        if (cc == null || !cc.IsAlive) yield break;
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.slam, transform.position, 2.5f, radius / 2.5f);
        if (FBFx.PlayerAlive && FBFx.FlatDist(transform.position, PlayerPos) < radius) FBFx.HurtPlayer(cc, Dmg);
        yield return new WaitForSeconds(0.4f);
    }

    IEnumerator DoMeteors()
    {
        Hold(true);
        var spots = new Vector3[Mathf.Max(1, count)];
        for (int i = 0; i < spots.Length; i++)
        {
            var off = i == 0 ? Vector3.zero : new Vector3(Random.Range(-3.5f, 3.5f), 0f, Random.Range(-3.5f, 3.5f));
            spots[i] = FBFx.Ground(PlayerPos + off);
            FBFx.Ring(spots[i], radius, Warn, 1.3f);
        }
        yield return new WaitForSeconds(1.3f);
        Hold(false);
        foreach (var s in spots)
        {
            if (FBFxBank.Instance != null) FBFx.Vfx((FBFxBank.Instance.bigSmash != null ? FBFxBank.Instance.bigSmash : FBFxBank.Instance.smash), s, 2f, radius / 2f);
            if (FBFx.PlayerAlive && FBFx.FlatDist(s, PlayerPos) < radius) { FBFx.HurtPlayer(cc, Dmg); break; }
        }
    }

    IEnumerator DoShockwave()
    {
        Hold(true);
        FBFx.Ring(transform.position, radius, Warn, 0.9f);
        FBFx.Ring(transform.position, radius * 0.5f, Warn, 0.9f);
        yield return new WaitForSeconds(0.9f);
        if (cc == null || !cc.IsAlive) yield break;
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.slam, transform.position, 2.5f, radius / 2.5f);
        if (FBFx.PlayerAlive && FBFx.FlatDist(transform.position, PlayerPos) < radius) FBFx.HurtPlayer(cc, Dmg);
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator DoBlink()
    {
        Hold(true);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, transform.position, 2f, 1.3f);
        yield return new WaitForSeconds(0.25f);
        var back = -FBFx.Player.transform.forward; back.y = 0f;
        if (back.sqrMagnitude < 0.01f) back = Vector3.back;
        var dest = ClipToNav(PlayerPos, PlayerPos + back.normalized * 2.2f);
        var ag = Agent;
        if (ag != null && ag.enabled) ag.Warp(dest); else transform.position = dest;
        Face(PlayerPos);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, dest, 2f, 1.3f);
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator DoLasso()
    {
        Hold(true);
        Face(PlayerPos);
        FBFx.Line(transform.position, PlayerPos, 0.7f, Warn, 0.6f);
        yield return new WaitForSeconds(0.6f);
        var p = FBFx.Player;
        if (p == null || cc == null || !cc.IsAlive || FBFx.FlatDist(transform.position, p.transform.position) > range) yield break;
        // Yank the player in, then hold them still for a moment.
        p.mc.stuckInJelly = true;
        p.mc.ac.ForceInput("StuckInJelly", true);
        // Let go on a timer that keeps running even if this enemy is beaten while holding on.
        if (Host != null) Host.StartCoroutine(Release(p, 1.5f));
        Vector3 a = p.transform.position;
        var dir = transform.position - a; dir.y = 0f;
        Vector3 dest = FBFx.Ground(transform.position - dir.normalized * 1.8f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            if (p == null) break;
            p.transform.position = Vector3.Lerp(a, dest, t);
            yield return null;
        }
        FBFx.HurtPlayer(cc, Dmg * 0.6f);
        if (Host == null) Free(p); else yield return new WaitForSeconds(1.1f);
    }

    static IEnumerator Release(PlayerController p, float after) { yield return new WaitForSeconds(after); Free(p); }

    static void Free(PlayerController p)
    {
        if (p != null && p.mc != null) { p.mc.stuckInJelly = false; p.mc.ac.ForceInput("StuckInJelly", false); }
    }

    IEnumerator DoBeam()
    {
        Hold(true);
        Face(PlayerPos);
        var dir = PlayerPos - transform.position; dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) yield break;
        var end = ClipToNav(transform.position, transform.position + dir.normalized * range * 1.2f);
        FBFx.Line(transform.position, end, 1.0f, Warn, 1.0f);
        yield return new WaitForSeconds(1.0f);
        if (cc == null || !cc.IsAlive) yield break;
        FBFx.Line(transform.position, end, 0.6f, BeamCol, 0.35f);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.smash, end, 2f);
        if (FBFx.PlayerAlive)
        {
            Vector3 a = transform.position, b = end, q = PlayerPos;
            a.y = b.y = q.y = 0f;
            float t = Mathf.Clamp01(Vector3.Dot(q - a, b - a) / Mathf.Max(0.01f, (b - a).sqrMagnitude));
            if ((a + (b - a) * t - q).magnitude < 1.0f) FBFx.HurtPlayer(cc, Dmg);
        }
        yield return new WaitForSeconds(0.3f);
    }

    IEnumerator DoSummon()
    {
        if (template == null) yield break;
        int alive = 0;
        foreach (var s in FindObjectsByType<FBSpawned>(FindObjectsSortMode.None))
        {
            var scc = s.GetComponent<CombatController>();
            if (scc != null && scc.IsAlive) alive++;
        }
        if (alive >= 5) yield break;
        Hold(true);
        for (int i = 0; i < count; i++)
        {
            var ang = Random.Range(0f, Mathf.PI * 2f);
            var pos = FBFx.Ground(transform.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 2.5f);
            FBFx.Ring(pos, 0.9f, Warn, 0.7f);
            yield return new WaitForSeconds(0.15f);
            Spawn(template, pos, 1f, 1f);
        }
        yield return new WaitForSeconds(0.4f);
    }

    static GameObject Spawn(GameObject template, Vector3 pos, float scale, float hpScale)
    {
        if (template == null) return null;
        var g = Instantiate(template, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        g.name = template.name;
        g.transform.localScale = template.transform.localScale * scale;
        g.AddComponent<FBSpawned>();
        // Copies never split / rewind / explode again (no infinite chains).
        foreach (var ab in g.GetComponents<FBAbility>())
            if (ab.kind == Kind.Split || ab.kind == Kind.Rewind || ab.kind == Kind.Summon || ab.kind == Kind.Clones) DestroyImmediate(ab);
        var gcc = g.GetComponent<CombatController>();
        if (gcc != null && hpScale != 1f) gcc.MaxHealth *= hpScale;
        g.SetActive(true);
        var ag = g.GetComponent<NavMeshAgent>();
        if (ag != null && ag.enabled) ag.Warp(pos);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, pos, 2f);
        return g;
    }

    static IEnumerator DoSplit(GameObject template, Vector3 at, int count)
    {
        yield return new WaitForSeconds(0.3f);
        for (int i = 0; i < Mathf.Max(1, count); i++)
        {
            var ang = Mathf.PI * 2f * i / Mathf.Max(1, count);
            Spawn(template, FBFx.Ground(at + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 1.2f), 0.7f, 0.4f);
        }
    }

    static IEnumerator DoExplode(Vector3 pos, float radius, float damage)
    {
        FBFx.Ring(pos, radius, Warn, 1.0f);
        FBFx.Ring(pos, radius * 0.5f, Warn, 1.0f);
        yield return new WaitForSeconds(1.0f);
        if (FBFxBank.Instance != null) FBFx.Vfx((FBFxBank.Instance.bigSmash != null ? FBFxBank.Instance.bigSmash : FBFxBank.Instance.smash), pos, 2f, radius / 2f);
        if (FBFx.PlayerAlive && FBFx.FlatDist(pos, FBFx.Player.transform.position) < radius) FBFx.HurtPlayer(null, damage);
    }

    IEnumerator DoShield()
    {
        float old = cc.damageReductionPercent;
        cc.damageReductionPercent = Mathf.Max(old, 0.85f);
        for (float t = 0f; t < 3.5f && cc != null && cc.IsAlive; t += 0.5f)
        {
            FBFx.Ring(transform.position, 1.6f, ShieldCol, 0.5f);
            yield return new WaitForSeconds(0.5f);
        }
        if (cc != null) cc.damageReductionPercent = old;
    }

    IEnumerator DoSlime()
    {
        if (FBFxBank.Instance == null || FBFxBank.Instance.jelly == null) yield break;
        var pos = FBFx.Ground(transform.position);
        var g = Instantiate(FBFxBank.Instance.jelly, pos, Quaternion.identity);
        g.SetActive(true);
        Destroy(g, 8f);
        yield return null;
    }

    IEnumerator DoRewind()
    {
        Hold(true);
        if (!string.IsNullOrEmpty(shout)) FBFx.Notify(shout);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, transform.position, 2f, 1.6f);
        yield return new WaitForSeconds(0.3f);
        var ag = Agent;
        var dest = FBFx.Ground(home);
        if (ag != null && ag.enabled) ag.Warp(dest); else transform.position = dest;
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, dest, 2f, 1.6f);
        cc.Heal(cc.MaxHealth * 0.35f);
        yield return new WaitForSeconds(0.5f);
        Hold(false);
    }
}
