using UnityEngine;

// Effects bank the generator places in each mod level (its prefab references get bundled with the level).
public class FBFxBank : MonoBehaviour
{
    public static FBFxBank Instance;
    public GameObject slam, smash, poof, fire, jelly, bigSmash;

    void Awake() { Instance = this; }
}
