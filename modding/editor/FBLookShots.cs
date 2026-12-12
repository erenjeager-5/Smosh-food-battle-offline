using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pictures of the finished levels from the player's point of view, plus a line-up of each level's enemies.
// Needs graphics: Unity -batchmode -executeMethod FBLevelGen.LookShots (FB_LEVELS limits the levels).
public static partial class FBLevelGen
{
    public static void LookShots()
    {
        string only = Environment.GetEnvironmentVariable("FB_LEVELS");
        var outDir = Path.GetFullPath("../../tools/looks");
        Directory.CreateDirectory(outDir);
        try
        {
            foreach (var line in File.ReadAllLines(ModRoot + "/levels.txt"))
            {
                var parts = line.Split('|');
                if (parts.Length < 2 || (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(parts[0]))) continue;
                EditorSceneManager.OpenScene(ModRoot + "/" + parts[1], OpenSceneMode.Single);
                foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
                    if (t.gameObject.scene.IsValid() && t.name.StartsWith("Env_Gen_Bridge_")) t.gameObject.SetActive(true);
                PrelightLikeTheGame();
                var cam = new GameObject("LookCam").AddComponent<Camera>();
                cam.fieldOfView = 40f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;

                // Line-up: one of each enemy, side by side in front of the camera, far from the level.
                var seen = new Dictionary<string, EnemyController>();
                foreach (var e in Resources.FindObjectsOfTypeAll<EnemyController>().Where(e => e.gameObject.scene.IsValid()))
                    if (!seen.ContainsKey(LocId(e.gameObject))) seen[LocId(e.gameObject)] = e;
                var row = new GameObject("LineUp").transform;
                float x = 0f;
                foreach (var kv in seen.OrderBy(k => k.Key))
                {
                    var c = UnityEngine.Object.Instantiate(kv.Value.gameObject, row);
                    c.SetActive(true);
                    bool boss = c.GetComponent<BossController>() != null || c.GetComponent<FBBoss>() != null;
                    x += boss ? 1.9f : 1.1f;
                    c.transform.position = new Vector3(x, 500f, 0f); c.transform.rotation = Quaternion.Euler(0f, 205f, 0f);
                    x += boss ? 1.9f : 1.1f;
                }
                Debug.Log("[FBLook] " + parts[0] + ": " + string.Join(", ", seen.Keys.OrderBy(k => k)));
                cam.transform.position = new Vector3(x / 2f, 503.2f, -x / 1.45f - 1f);
                cam.transform.LookAt(new Vector3(x / 2f, 500.9f, 0f));
                cam.backgroundColor = new Color(0.45f, 0.5f, 0.55f);
                Shoot(cam, 1800, 640, Path.Combine(outDir, parts[0] + "_lineup.png"));
                UnityEngine.Object.DestroyImmediate(row.gameObject);
                cam.backgroundColor = Color.black;

                // Rooms, from roughly where the game's camera sits.
                int n = 0;
                foreach (var g in FindAll<MeshRenderer>().Where(r => r.name.StartsWith("Env_Gen_Ground_")).OrderBy(r => int.Parse(r.name.Substring(15))))
                {
                    var b = g.bounds;
                    if (Mathf.Max(b.size.x, b.size.z) < 15f) { n++; continue; }
                    cam.transform.position = b.center + new Vector3(0f, 17f, -14f);
                    cam.transform.LookAt(b.center + new Vector3(0f, 0f, 1.5f));
                    Shoot(cam, 960, 600, Path.Combine(outDir, parts[0] + "_room" + n++ + ".png"));
                }
                UnityEngine.Object.DestroyImmediate(cam.gameObject);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("[FBLook] " + e); EditorApplication.Exit(1); }
    }

    // The game lights the level when it starts; without this the pictures show colours nobody ever sees.
    static void PrelightLikeTheGame()
    {
        foreach (var prel in FindAll<MeshPrelighter>(false))
        {
            var mfs = prel.GetComponentsInChildren<MeshFilter>();
            foreach (var mf in mfs) if (mf.sharedMesh != null && mf.sharedMesh.isReadable) mf.sharedMesh = UnityEngine.Object.Instantiate(mf.sharedMesh);
            FBNav.Off = true;   // the light scale of mod levels
            typeof(MeshPrelighter).GetMethod("DoPrelight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(prel, null);
            foreach (var mf in mfs)
                if (mf.sharedMesh != null && mf.sharedMesh.isReadable) mf.sharedMesh.colors32 = mf.sharedMesh.colors.Select(c => (Color32)c).ToArray();
        }
    }

    static void Shoot(Camera cam, int w, int h, string path)
    {
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex); rt.Release();
    }
}
