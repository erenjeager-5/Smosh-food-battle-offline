using System.Collections.Generic;
using UnityEngine;

// Boss fights in phases: at two thirds and one third health the boss calls out, attacks faster and switches on the
// arena's traps. The closest living boss also gets a big health bar on the HUD (drawn by FBModMenu).
public class FBBoss : MonoBehaviour
{
    public static readonly List<FBBoss> All = new List<FBBoss>();
    public string title;
    public string[] shouts = new string[0];     // one line per phase
    public FBHazard[] hazards = new FBHazard[0];
    public int phase;
    CombatController cc;

    public float Health { get { return cc == null || cc.MaxHealth <= 0f ? 0f : Mathf.Clamp01(cc.CurrentHealth / cc.MaxHealth); } }
    public bool Alive { get { return cc != null && cc.IsAlive && gameObject.activeInHierarchy; } }

    void OnEnable() { cc = GetComponent<CombatController>(); if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); Disarm(); }

    public static FBBoss Current
    {
        get
        {
            if (!FBFx.PlayerAlive) return null;
            FBBoss best = null; float bd = 26f;
            foreach (var b in All)
            {
                if (b == null || !b.Alive) continue;
                float d = FBFx.FlatDist(b.transform.position, FBFx.Player.transform.position);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }
    }

    // Traps stop when the boss that set them off is beaten.
    void Disarm()
    {
        if (phase == 0) return;
        foreach (var h in hazards) if (h != null) h.armed = false;
    }

    void Update()
    {
        if (cc != null && !cc.IsAlive) { Disarm(); return; }
        // Health is only set up once the enemy has started, so ignore a full-empty reading.
        if (!Alive || cc.CurrentHealth <= 0f) return;
        int want = Health < 0.34f ? 2 : Health < 0.67f ? 1 : 0;
        if (want <= phase) return;
        phase = want;
        foreach (var a in GetComponents<FBAbility>()) a.cooldown *= 0.75f;
        foreach (var h in hazards) if (h != null) h.armed = true;
        if (shouts.Length >= phase && !string.IsNullOrEmpty(shouts[phase - 1])) FBFx.Notify(shouts[phase - 1]);
        FBFx.Ring(transform.position, 3f, new Color(1f, 0.2f, 0.1f), 0.8f);
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, transform.position, 2f, 2.5f);
    }
}
