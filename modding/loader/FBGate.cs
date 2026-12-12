using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// A gate that sinks into the ground, a bridge that appears, or a laser fence that switches off.
// Blocks the navmesh while closed.
public class FBGate : MonoBehaviour
{
    public int kind;                // 0 = barrier (sinks), 1 = bridge (appears), 2 = fence (vanishes)
    public GameObject visual;
    public NavMeshObstacle blocker;
    public bool startOpen;
    public bool IsOpen { get; private set; }
    Vector3 closedPos;
    Coroutine anim;

    void Awake()
    {
        if (visual != null) closedPos = visual.transform.localPosition;
        Apply(startOpen, true);
    }

    public void Open() { if (!IsOpen) Apply(true, false); }

    public void Close()
    {
        if (!IsOpen) return;
        // Never close on top of the player.
        if (blocker != null && FBFx.Player != null && FBFx.FlatDist(blocker.transform.position, FBFx.Player.transform.position) < 2.2f) return;
        Apply(false, false);
    }

    void Apply(bool open, bool instant)
    {
        IsOpen = open;
        if (blocker != null) blocker.enabled = !open;
        if (visual == null) return;
        // Some gate models carry their own nav blocker: it must not keep the way shut while the gate sinks.
        foreach (var ob in visual.GetComponentsInChildren<NavMeshObstacle>(true)) ob.enabled = !open;
        if (anim != null) StopCoroutine(anim);
        if (kind == 0 && !instant && gameObject.activeInHierarchy) { visual.SetActive(true); anim = StartCoroutine(Slide(open)); }
        else if (kind == 0)
        {
            visual.transform.localPosition = open ? closedPos + Vector3.down * 5f : closedPos;
            visual.SetActive(!open);
        }
        else
        {
            visual.SetActive(kind == 1 ? open : !open);
            if (!instant && FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, visual.transform.position, 2f, 2f);
        }
    }

    IEnumerator Slide(bool open)
    {
        Vector3 from = visual.transform.localPosition, to = open ? closedPos + Vector3.down * 5f : closedPos;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            visual.transform.localPosition = Vector3.Lerp(from, to, t * t * (3f - 2f * t));
            yield return null;
        }
        visual.transform.localPosition = to;
        if (open) visual.SetActive(false);   // fully sunk: hide it (it would hang below the bridge)
    }
}
