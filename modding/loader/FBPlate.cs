using UnityEngine;

// Pressure plate. holdTime == 0: stays down once pressed. holdTime > 0: holds its gates open while you stand
// on it, then counts down after you step off and closes them again (step back on any time to reopen).
public class FBPlate : MonoBehaviour
{
    public float radius = 1.2f;
    public float holdTime;
    public FBGate[] gates = new FBGate[0];
    public Transform top;
    public GameObject lightUp;       // e.g. the flames of a brazier: shown once pressed
    public bool pressed;
    float timer;
    int lastShown = -1;
    Vector3 topPos;

    void Start() { if (top != null) topPos = top.localPosition; if (lightUp != null) lightUp.SetActive(pressed); }

    public bool PlayerOn
    {
        get
        {
            var p = FBFx.Player;
            return p != null && FBFx.FlatDist(p.transform.position, transform.position) < radius
                && Mathf.Abs(p.transform.position.y - transform.position.y) < 2f;
        }
    }

    bool PlayerAtGate
    {
        get
        {
            var p = FBFx.Player;
            if (p == null) return false;
            foreach (var g in gates)
                if (g != null && g.blocker != null && FBFx.FlatDist(g.blocker.transform.position, p.transform.position) < 2.5f) return true;
            return false;
        }
    }

    void Update()
    {
        bool on = PlayerOn;
        if (lightUp != null && lightUp.activeSelf != pressed) lightUp.SetActive(pressed);
        if (on)
        {
            if (!pressed) { pressed = true; SetGates(true); FBFx.Notify(holdTime > 0f ? "Gate open - run!" : "Click!"); }
            timer = holdTime;
            lastShown = -1;
        }
        else if (pressed && holdTime > 0f && PlayerAtGate)
        {
            // Made it through in time: the gate stays open for good, so nobody gets trapped on the far side.
            holdTime = 0f;
            FBFx.Notify("Made it!");
        }
        else if (pressed && holdTime > 0f)
        {
            timer -= Time.deltaTime;
            int s = Mathf.CeilToInt(timer);
            if (s != lastShown && s > 0 && s <= 5) { lastShown = s; FBFx.Notify("Gate closing: " + s); }
            if (timer <= 0f) { pressed = false; SetGates(false); }
        }
        if (top != null)
            top.localPosition = Vector3.Lerp(top.localPosition, topPos + (pressed ? Vector3.down * 0.07f : Vector3.zero), Time.deltaTime * 10f);
    }

    void SetGates(bool open)
    {
        foreach (var g in gates) if (g != null) { if (open) g.Open(); else g.Close(); }
    }

    public void Press() { if (!pressed) { pressed = true; SetGates(true); } }
}
