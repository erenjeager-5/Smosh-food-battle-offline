using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Top-down map of every generated level (for checking layouts without playing them).
// Hidden bridges are shown; markers: green=spawn, white=exit, red=plate, magenta=lure plate,
// cyan=target, yellow=gate, orange=enemy, purple=boss, gold=star, blue tint=navmesh.
public static partial class FBLevelGen
{
    public static void Snapshot()
    {
        string only = Environment.GetEnvironmentVariable("FB_LEVELS");
        var outDir = Path.GetFullPath("../../tools/snaps");
        Directory.CreateDirectory(outDir);
        foreach (var line in File.ReadAllLines(ModRoot + "/levels.txt"))
        {
            var parts = line.Split('|');
            if (parts.Length < 2) continue;
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(parts[0])) continue;
            EditorSceneManager.OpenScene(ModRoot + "/" + parts[1], OpenSceneMode.Single);
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                if (t.gameObject.scene.IsValid() && t.name.StartsWith("Env_Gen_Bridge_")) t.gameObject.SetActive(true);
            var space = GameObject.Find("FBMod_Space");
            if (space) space.SetActive(false);

            Bounds b = new Bounds(); bool any = false;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name.StartsWith("Env_Gen_Ground")) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) { Debug.Log("[FBSnap] no generated ground in " + parts[0]); continue; }
            float half = Mathf.Max(b.extents.x, b.extents.z) + 4f;
            const int S = 1024;
            var camGo = new GameObject("SnapCam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = half;
            cam.transform.position = new Vector3(b.center.x, b.max.y + 60f, b.center.z);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.05f, 0.1f);
            cam.farClipPlane = 200f;
            var rt = new RenderTexture(S, S, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, S, S), 0, 0);
            RenderTexture.active = null;

            Func<Vector3, Vector2Int> px = p => new Vector2Int(
                Mathf.RoundToInt((p.x - (b.center.x - half)) / (2 * half) * S),
                Mathf.RoundToInt((p.z - (b.center.z - half)) / (2 * half) * S));
            Action<Vector3, Color, int> dot = (p, c, rad) =>
            {
                var q = px(p);
                for (int y = -rad; y <= rad; y++) for (int x = -rad; x <= rad; x++)
                    if (x * x + y * y <= rad * rad && q.x + x >= 0 && q.x + x < S && q.y + y >= 0 && q.y + y < S)
                        tex.SetPixel(q.x + x, q.y + y, c);
            };
            // navmesh (tinted)
            var tri = NavMesh.CalculateTriangulation();
            var nav = new bool[S * S];
            for (int i = 0; i < tri.indices.Length; i += 3)
            {
                Vector2 a = px(tri.vertices[tri.indices[i]]), c1 = px(tri.vertices[tri.indices[i + 1]]), c2 = px(tri.vertices[tri.indices[i + 2]]);
                int x0 = (int)Mathf.Max(0, Mathf.Min(a.x, c1.x, c2.x)), x1 = (int)Mathf.Min(S - 1, Mathf.Max(a.x, c1.x, c2.x));
                int y0 = (int)Mathf.Max(0, Mathf.Min(a.y, c1.y, c2.y)), y1 = (int)Mathf.Min(S - 1, Mathf.Max(a.y, c1.y, c2.y));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x, y);
                    float d1 = Cross(p, a, c1), d2 = Cross(p, c1, c2), d3 = Cross(p, c2, a);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) nav[y * S + x] = true;
                }
            }
            for (int i = 0; i < S * S; i++)
                if (nav[i]) { int x = i % S, y = i / S; var c = tex.GetPixel(x, y); tex.SetPixel(x, y, Color.Lerp(c, new Color(0.2f, 0.4f, 1f), 0.35f)); }

            foreach (var o in FindAll<NavMeshObstacle>()) if (o.gameObject.activeInHierarchy) dot(o.transform.position, Color.yellow, 5);
            foreach (var s in FindAll<SwitchNode>())
                dot(s.transform.position, s.m_filter.Contains(GameConsts.ObjectTag.ENEMY) ? Color.magenta : Color.red, 7);
            foreach (var e in FindAll<EnemyController>())
                dot(e.transform.position, e.GetComponent<BossController>() ? new Color(0.6f, 0.1f, 0.9f) : new Color(1f, 0.5f, 0f), e.GetComponent<BossController>() ? 9 : 4);
            foreach (var c in FindAll<ConditionNode>())
                if (c.m_conditionType == ConditionNode.ConditionType.OBJECTS_TAKE_DAMAGE)
                    foreach (var t in c.m_objectList) if (t) dot(t.transform.position, Color.cyan, 7);
            foreach (var s in FindAll<StarCage>()) dot(s.transform.position, new Color(1f, 0.85f, 0f), 8);
            foreach (var s in FindAll<PlayerSpawnPoint>()) dot(s.transform.position, Color.green, 9);
            foreach (var s in FindAll<QuestEndTFG>()) dot(s.transform.position, Color.white, 9);
            // Validate: every interactive thing must stand on (or right next to) walkable ground.
            Action<Component, string> check = (c, what) =>
            {
                if (!NavMesh.SamplePosition(c.transform.position, out var hit, 1.5f, NavMesh.AllAreas))
                    Debug.Log("[FBSnap] " + parts[0] + " OFF-NAV " + what + " " + c.name + " at " + c.transform.position.ToString("F1") + " parent=" + (c.transform.parent ? c.transform.parent.name : "-"));
            };
            foreach (var s in FindAll<SwitchNode>()) if (s.name != "ArenaTrigger") check(s, "switch");
            foreach (var e in FindAll<EnemyController>()) check(e, "enemy");
            foreach (var s in FindAll<StarCage>()) check(s, "star");
            foreach (var c in FindAll<ConditionNode>())
                if (c.m_conditionType == ConditionNode.ConditionType.OBJECTS_TAKE_DAMAGE)
                    foreach (var t in c.m_objectList) if (t) check(t.transform, "target");
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, parts[0] + ".png"), tex.EncodeToPNG());
            Debug.Log("[FBSnap] " + parts[0] + " nav tris=" + tri.indices.Length / 3);
            UnityEngine.Object.DestroyImmediate(camGo);
        }
        EditorApplication.Exit(0);
    }

    static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
}
