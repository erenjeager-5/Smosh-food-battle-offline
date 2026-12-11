using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Builds brand-new level layouts for the Space & Time mod out of the game's own pieces.
public static partial class FBLevelGen
{
    const string ModRoot = "Assets/Mods/SpaceTime";

    public static void Catalog()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var line in File.ReadAllLines(ModRoot + "/levels.txt"))
        {
            var parts = line.Split('|');
            if (parts.Length < 2) continue;
            EditorSceneManager.OpenScene(ModRoot + "/" + parts[1], OpenSceneMode.Single);
            sb.AppendLine("== " + parts[0] + " " + parts[1]);
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var g in enemies.GroupBy(e => LocId(e.gameObject)))
            {
                var e = g.First();
                bool boss = e.GetComponent<BossController>() != null;
                var cc = e.GetComponent<CombatController>();
                sb.AppendLine("  enemy " + g.Key + " x" + g.Count() + (boss ? " BOSS" : "") + " hp=" + (cc ? cc.MaxHealth : 0) + " name=" + e.name);
            }
            foreach (var t in new[] { typeof(SwitchNode), typeof(StarCage), typeof(QuestEndTFG), typeof(QuestStoryNPC), typeof(LevelNPC), typeof(BreakableObject), typeof(PlayerSpawnPoint), typeof(QuestSecret) })
            {
                var objs = UnityEngine.Object.FindObjectsByType(t, FindObjectsInactive.Include, FindObjectsSortMode.None);
                sb.AppendLine("  " + t.Name + " x" + objs.Length + " " + string.Join(",", objs.Select(o => ((Component)o).name).Distinct().Take(8)));
            }
            var gates = UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            sb.AppendLine("  obstacles x" + gates.Length + " " + string.Join(",", gates.Select(o => o.transform.parent ? o.transform.parent.name : o.name).Distinct().Take(10)));
            var meshes = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m.sharedMesh != null && m.GetComponentInParent<EnemyController>() == null)
                .GroupBy(m => m.sharedMesh.name).Select(g => g.Key + ":" + g.Count() + ":" + g.First().GetComponent<Renderer>().bounds.size.ToString("F1"));
            sb.AppendLine("  meshes " + string.Join(" ", meshes.Take(80)));
            sb.AppendLine("  lights " + string.Join(",", UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Select(l => l.type + "/" + l.range.ToString("F0"))));
        }
        File.WriteAllText("../../tools/fblevelgen_catalog.txt", sb.ToString());
        EditorApplication.Exit(0);
    }

    public static string LocId(GameObject go)
    {
        var ec = go.GetComponent<EnemyController>();
        if (ec == null) return go.name;
        var so = new SerializedObject(ec);
        var p = so.FindProperty("LocNameID");
        return p != null ? p.stringValue : go.name;
    }
}
