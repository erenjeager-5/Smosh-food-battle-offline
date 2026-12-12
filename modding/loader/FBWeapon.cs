using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Era weapons. Pick one up in a level and it replaces the sword in your hand (your own sword's level still counts, plus
// a bonus) and puts a special attack button on the HUD. They only last for the level, so saves aren't touched.
public class FBWeapon : MonoBehaviour
{
    public enum Kind { Drumstick = 0, Baguette = 1, CandyLance = 2, Dynamite = 3, Whisk = 4, RollingPin = 5 }

    public static readonly string[] Names = { "Boulder Drumstick", "Golden Baguette", "Candy Cane Lance", "Dynamite Churros", "Plasma Whisk", "Time Rolling Pin" };
    public static readonly string[] Specials = { "Quake", "Sunbeam", "Charge", "Kaboom", "Orbital", "Freeze" };
    static readonly float[] Cooldowns = { 7f, 6f, 5f, 8f, 9f, 12f };
    const float Bonus = 1.35f;

    public static FBWeapon Current;
    public Kind kind;
    public float ready;          // seconds until the special can be used again
    PlayerController pc;
    GameObject model;
    MeshRenderer swordMesh;
    bool busy, boosted;

    public bool CanUse { get { return ready <= 0f && !busy && FBFx.PlayerAlive && !pc.KnockedDown; } }

    public static void Give(int kind, GameObject look)
    {
        var p = FBFx.Player;
        if (p == null) return;
        var w = p.GetComponent<FBWeapon>();
        if (w == null) w = p.gameObject.AddComponent<FBWeapon>();
        Current = w;
        w.pc = p;
        w.kind = (Kind)kind;
        w.ready = 0f;
        if (!w.boosted) { p.cc.baseDamage *= Bonus; w.boosted = true; }
        w.Hold(look);
        // Switch to the sword slot so the new weapon is in hand straight away.
        if (p.UsingWeapon != GameConsts.ItemType.CelerySword && p.PlayerWeapons != null && p.PlayerWeapons.ContainsKey(GameConsts.ItemType.CelerySword))
            p.SwapWeapon(GameConsts.ItemType.CelerySword);
        FBFx.Notify(Names[kind] + "! Tap " + Specials[kind] + " for its special attack.");
        Debug.Log("[FBWeapon] got " + Names[kind]);
    }

    void OnDestroy() { if (Current == this) Current = null; }

    // Puts the model where the sword blade is: handle at the hand, pointing the same way and a bit longer.
    void Hold(GameObject look)
    {
        if (model != null) Destroy(model);
        var sword = pc.CelerySword;
        if (sword == null || look == null) return;
        var mf = sword.GetComponent<MeshFilter>();
        swordMesh = sword.GetComponent<MeshRenderer>();
        Vector3 axis = Vector3.up; float len = 1f;
        if (mf != null && mf.sharedMesh != null)
        {
            var b = mf.sharedMesh.bounds;
            int i = b.size.x > b.size.y ? (b.size.x > b.size.z ? 0 : 2) : (b.size.y > b.size.z ? 1 : 2);
            axis = Vector3.zero; axis[i] = b.center[i] >= 0f ? 1f : -1f;
            len = Mathf.Abs(b.center[i]) + b.extents[i];
        }
        model = Instantiate(look, sword.transform);
        model.name = "FB_EraWeapon";
        foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
        model.transform.localPosition = -axis * len * 0.08f;
        model.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
        model.transform.localScale = Vector3.one * (len * 1.2f);   // weapon models are 1 unit long, handle at the bottom
        model.SetActive(true);
    }

    void Update()
    {
        if (ready > 0f) ready -= Time.deltaTime;
        if (swordMesh != null && swordMesh.enabled) swordMesh.enabled = false;
        if (FBQuest.Autoplay && CanUse && FBFx.EnemiesNear(transform.position, 9f).Count > 0) Use();
    }

    public void Use()
    {
        if (!CanUse) return;
        ready = Cooldowns[(int)kind];
        Debug.Log("[FBWeapon] " + Specials[(int)kind]);
        StartCoroutine(Run());
    }

    float Dmg(float mult)
    {
        ItemScriptableObjectBase s = null;
        if (pc.PlayerWeapons != null) pc.PlayerWeapons.TryGetValue(GameConsts.ItemType.CelerySword, out s);
        var w = s as WeaponScriptableObject;
        return (pc.cc.baseDamage + (w != null ? w.itemDamage : 0f)) * mult;
    }

    void Hit(EnemyController e, float mult, float stun)
    {
        if (e == null || e.cc == null || !e.cc.IsAlive) return;
        pc.cc.PerformDamage(e.cc, Dmg(mult) - pc.cc.baseDamage);
        if (stun > 0f && e.cc.IsAlive && e.cc.canBeStunned && e.activeProfile != null)
        {
            e.activeProfile.Stunned = true;
            e.activeProfile.StunnedTime = stun;
            if (e.mc != null) e.mc.StopMovement();
            e.ac.ForceInput("Stun", true);
        }
    }

    // Aims at the closest enemy, or straight ahead when there isn't one.
    Vector3 Aim()
    {
        var near = Nearest(12f, 1);
        Vector3 f = near.Count > 0 ? near[0].transform.position - transform.position
                  : pc.mc.modelTarget != null ? pc.mc.modelTarget.transform.forward : transform.forward;
        f.y = 0f;
        f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
        if (pc.mc.modelTarget != null) pc.mc.modelTarget.transform.rotation = Quaternion.LookRotation(f);
        return f;
    }

    List<EnemyController> Nearest(float r, int max)
    {
        var l = FBFx.EnemiesNear(transform.position, r);
        l.Sort((a, b) => FBFx.FlatDist(a.transform.position, transform.position).CompareTo(FBFx.FlatDist(b.transform.position, transform.position)));
        if (l.Count > max) l.RemoveRange(max, l.Count - max);
        return l;
    }

    static float LineDist(Vector3 p, Vector3 a, Vector3 b)
    {
        p.y = a.y = b.y = 0f;
        var d = b - a;
        return (a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)) - p).magnitude;
    }

    IEnumerator Run()
    {
        busy = true;
        pc.mc.StopMovement();
        pc.cc.invulnerableTime = Mathf.Max(pc.cc.invulnerableTime, 0.6f);
        var bank = FBFxBank.Instance;
        var me = transform.position;
        switch (kind)
        {
            case Kind.Drumstick:     // ground slam: hurts and stuns everything around you
            {
                var gold = new Color(1f, 0.75f, 0.2f);
                FBFx.Ring(me, 5f, gold, 0.5f); FBFx.Ring(me, 2.5f, gold, 0.5f);
                yield return new WaitForSeconds(0.2f);
                if (bank != null) FBFx.Vfx(bank.slam, me, 2.5f, 2f);
                foreach (var e in FBFx.EnemiesNear(me, 5f)) Hit(e, 3f, 2.5f);
                break;
            }
            case Kind.Baguette:      // golden beam through everything in a line
            {
                var f = Aim(); var end = me + f * 14f;
                FBFx.Line(me, end, 1.2f, new Color(1f, 0.9f, 0.3f), 0.5f);
                if (bank != null && bank.beam != null)
                {
                    var g = Instantiate(bank.beam, me + Vector3.up * 0.7f, Quaternion.LookRotation(f));
                    g.transform.localScale = new Vector3(2.4f, 2.4f, 14f); g.SetActive(true); Destroy(g, 0.35f);
                }
                foreach (var e in FBFx.EnemiesNear(me, 15f)) if (LineDist(e.transform.position, me, end) < 1.4f) Hit(e, 3.5f, 0f);
                break;
            }
            case Kind.CandyLance:    // charge straight through
            {
                var f = Aim();
                Vector3 to = me + f * 8f;
                UnityEngine.AI.NavMeshHit nh;
                if (UnityEngine.AI.NavMesh.Raycast(FBFx.Ground(me), to, out nh, UnityEngine.AI.NavMesh.AllAreas)) to = nh.position;
                var done = new HashSet<int>();
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
                {
                    var p = Vector3.Lerp(me, to, t); p.y = me.y;
                    transform.position = p;
                    FBFx.Ring(p, 0.7f, new Color(1f, 0.35f, 0.5f), 0.25f);
                    foreach (var e in FBFx.EnemiesNear(p, 1.6f)) if (done.Add(e.GetInstanceID())) Hit(e, 3f, 1.5f);
                    yield return null;
                }
                if (bank != null) FBFx.Vfx(bank.smash, transform.position, 2f, 1.4f);
                break;
            }
            case Kind.Dynamite:      // three sticks thrown at the closest donuts
            {
                var near = Nearest(13f, 3);
                var f = Aim();
                for (int i = 0; i < 3; i++)
                {
                    var to = i < near.Count && near[i] != null ? near[i].transform.position : me + Quaternion.Euler(0f, (i - 1) * 35f, 0f) * f * 5f;
                    StartCoroutine(Throw(FBFx.Ground(to)));
                    yield return new WaitForSeconds(0.12f);
                }
                break;
            }
            case Kind.Whisk:         // orbital strike on up to six enemies
            {
                var near = Nearest(14f, 6);
                foreach (var e in near) FBFx.Ring(e.transform.position, 1.6f, new Color(0.2f, 0.9f, 1f), 0.6f);
                yield return new WaitForSeconds(0.5f);
                foreach (var e in near)
                {
                    if (e == null) continue;
                    if (bank != null) FBFx.Vfx(bank.bigSmash != null ? bank.bigSmash : bank.smash, e.transform.position, 2f);
                    Hit(e, 3f, 1f);
                    yield return new WaitForSeconds(0.08f);
                }
                break;
            }
            case Kind.RollingPin:    // stops time for every donut nearby
            {
                var purple = new Color(0.75f, 0.4f, 1f);
                FBFx.Ring(me, 12f, purple, 0.8f); FBFx.Ring(me, 8f, purple, 0.7f); FBFx.Ring(me, 4f, purple, 0.6f);
                FBFx.Notify("Time stands still!");
                foreach (var e in FBFx.EnemiesNear(me, 12f))
                {
                    Hit(e, 1.5f, 4f);
                    if (e == null || !e.cc.IsAlive) continue;
                    FBAbility.FrozenUntil[e.GetInstanceID()] = Time.time + 4f;
                    FBFx.Ring(e.transform.position, 1f, purple, 4f);
                    StartCoroutine(FBAbility.ChangeSpeed(e, 0.02f, 4f));
                }
                break;
            }
        }
        busy = false;
    }

    IEnumerator Throw(Vector3 to)
    {
        var bank = FBFxBank.Instance;
        Vector3 from = transform.position + Vector3.up * 1.4f;
        GameObject g = null;
        if (bank != null && bank.bomb != null) { g = Instantiate(bank.bomb, from, Quaternion.identity); g.SetActive(true); }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            if (g != null) { g.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * 8f * t * (1f - t); g.transform.Rotate(500f * Time.deltaTime, 0f, 0f); }
            yield return null;
        }
        if (g != null) Destroy(g);
        if (bank != null) FBFx.Vfx(bank.bigSmash != null ? bank.bigSmash : bank.smash, to, 2f, 1.3f);
        foreach (var e in FBFx.EnemiesNear(to, 2.8f)) Hit(e, 3f, 0.8f);
    }
}
