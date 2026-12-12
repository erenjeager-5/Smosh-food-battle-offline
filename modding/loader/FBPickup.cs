using UnityEngine;

// A glowing quest item: walk into it to collect it.
public class FBPickup : MonoBehaviour
{
    public float radius = 1.4f;
    public bool collected;
    public string pickupText = "Got it!";
    public int weapon = -1;          // FBWeapon.Kind: picking it up puts it in your hand
    public GameObject weaponModel;
    Vector3 basePos;

    void Start() { basePos = transform.position; }

    void Update()
    {
        if (collected) return;
        transform.position = basePos + Vector3.up * (0.35f + 0.15f * Mathf.Sin(Time.time * 3f));
        transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        var p = FBFx.Player;
        if (p != null && FBFx.FlatDist(p.transform.position, basePos) < radius) Collect();
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        if (FBFxBank.Instance != null) FBFx.Vfx(FBFxBank.Instance.poof, transform.position, 2f, 1.5f);
        if (weapon >= 0) FBWeapon.Give(weapon, weaponModel);
        else FBFx.Notify(pickupText);
        gameObject.SetActive(false);
    }
}
