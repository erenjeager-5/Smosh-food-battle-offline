using UnityEngine;
using UnityEngine.AI;

// In Unity 4, giving a stopped NavMeshAgent a new destination made it walk again. Since Unity 5 it stays stopped
// until it's resumed. The game stops enemies all the time (intro, off screen, attacks, stuns), so without this
// they never move again.
public static class FBNav
{
    public static int Resumed, Freed;
    public static bool Off;        // test switch: behave like before the chase fix

    // LevelCleanup makes nav blockers update only after moving half a unit, so the last bit of a sinking gate was
    // missed and an open gate kept blocking the way. Moving gates update all the way down.
    public static void RecarveClosely(GameObject target)
    {
        if (Off || target == null) return;
        foreach (var o in target.GetComponentsInChildren<NavMeshObstacle>(true))
            if (o.carving && o.carvingMoveThreshold > 0.02f) o.carvingMoveThreshold = 0.02f;
    }

    // Unity 5 doubled the light scale and the converted scenes carry the doubled values, but the game's own lighting
    // code still works in the old scale. Mod levels were lit for the new one.
    public static float OldIntensity(Light l)
    {
        return Off || FBModLoader.InModLevel ? l.intensity : l.intensity * 0.5f;
    }

    public static void Resume(NavMeshAgent a)
    {
        if (Off || a == null || !a.isActiveAndEnabled || !a.isOnNavMesh || !a.isStopped) return;
        a.isStopped = false;
        Resumed++;
    }
}
