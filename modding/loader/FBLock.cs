using UnityEngine;

// Opens its gates once every target is destroyed (side puzzles: smash the crystals to raise the bridge).
public class FBLock : MonoBehaviour
{
    public GameObject[] targets = new GameObject[0];
    public FBGate[] gates = new FBGate[0];
    public string doneText = "A bridge appeared!";
    public bool done;

    void Update()
    {
        if (done) return;
        foreach (var t in targets) if (!FBFx.Dead(t)) return;
        done = true;
        foreach (var g in gates) if (g != null) g.Open();
        FBFx.Notify(doneText);
    }
}
