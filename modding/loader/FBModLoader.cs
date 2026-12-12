using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Food Battle mod loader (2.1+).
//
// A mod is a separate, code-free Android app (an "add-on APK") whose manifest carries
// <meta-data android:name="foodbattle.mod" android:value="1"/>. Its assets/ folder holds
// mod.json (what the mod adds) and Unity AssetBundles (the levels), stored uncompressed so
// they can be read straight out of the installed APK without copying.
// Mods can also ship inside the game's own APK, in assets/mods/<id>/ (from 2.2.0 Space & Time does).
//
// Mods only ADD content: their levels are recorded in the normal save under their own quest
// IDs ("mod:<modId>:<levelId>"), coins and items go to the normal wallet, and removing a mod
// never touches existing progress.
public static class FBModLoader
{
    public const int LoaderVersion = 3;   // 2: quests and enemy moves (game 2.1.2)

    [Serializable] public class Manifest { public string id, name, version, description; public int loaderVersion; public World[] worlds; public ModString[] strings; }
    [Serializable] public class ModString { public string id, text; }
    [Serializable] public class World { public string id, name, description, theme; public Level[] levels; }
    [Serializable] public class Level
    {
        public string id, name, scene, bundle, requires, era, description, baseLevel;
        public float gravityScale = 1f;
        public bool isFinale;
    }

    public class InstalledMod
    {
        public Manifest manifest;
        public string apkPath;                                    // file the bundles live in
        public string root = "assets/";                           // folder inside that file
        public Dictionary<string, long> bundleOffsets = new Dictionary<string, long>(); // asset name -> data offset
    }

    static List<InstalledMod> mods;
    public static string LastError;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => OnSceneLoaded(scene.name);
        FBModMenu.Create();
        if (DebugFlag("fb_runall")) FBModMenu.Run(RunAll());
        if (DebugFlag("fb_chase")) FBModMenu.Run(FBWatch.Run());
    }

    // Test tour (files/mods/fb_runall + fb_autoplay): plays every mod level to its results screen, one after another.
    static System.Collections.IEnumerator RunAll()
    {
        while (SceneManager.GetActiveScene().name != "village") yield return new WaitForSeconds(1f);
        yield return new WaitForSeconds(5f);
        foreach (var listed in Mods)
            foreach (var w in listed.manifest.worlds)
                foreach (var l in w.levels)
                {
                    var mod = Mods.Find(m => m.manifest.id == listed.manifest.id);
                    Debug.Log("[FBTour] start " + l.id);
                    float t0 = Time.realtimeSinceStartup;
                    if (!StartLevel(mod, l)) { Debug.Log("[FBTour] FAIL load " + l.id); continue; }
                    bool won = false;
                    while (!won && Time.realtimeSinceStartup - t0 < 420f)
                    {
                        yield return new WaitForSecondsRealtime(0.5f);
                        won = SceneManager.GetActiveScene().name == l.scene && ScreenManager.Instance != null
                            && ScreenManager.Instance.GetTopScreen() is LevelResultsScreen;
                    }
                    Debug.Log("[FBTour] " + (won && IsCompleted(mod, l) ? "PASS " : "FAIL ") + l.id + " " + Mathf.RoundToInt(Time.realtimeSinceStartup - t0) + "s");
                    yield return new WaitForSecondsRealtime(3f);
                    // Go back through the village and reopen the Portal between levels, like a player does.
                    Singleton<LevelManager>.Instance.LevelQuit(false);
                    float t1 = Time.realtimeSinceStartup;
                    while (SceneManager.GetActiveScene().name != "village" && Time.realtimeSinceStartup - t1 < 60f) yield return new WaitForSecondsRealtime(0.5f);
                    if (SceneManager.GetActiveScene().name != "village") Debug.Log("[FBTour] FAIL village after " + l.id);
                    yield return new WaitForSecondsRealtime(4f);
                    Scan();
                }
        Debug.Log("[FBTour] done");
    }

    public static List<InstalledMod> Mods
    {
        get
        {
            if (mods == null) Scan();
            return mods;
        }
    }

    public static string QuestId(InstalledMod mod, Level level)
    {
        return "mod:" + mod.manifest.id + ":" + level.id;
    }

    public static bool IsCompleted(InstalledMod mod, Level level)
    {
        return Singleton<PlayerData>.Exists && Singleton<PlayerData>.Instance.IsQuestCompleted(QuestId(mod, level));
    }

    public static bool IsUnlocked(InstalledMod mod, Level level)
    {
        if (string.IsNullOrEmpty(level.requires) || DebugFlag("fb_unlockall")) return true;
        foreach (var w in mod.manifest.worlds)
            foreach (var l in w.levels)
                if (l.id == level.requires) return IsCompleted(mod, l);
        return true;
    }

    // ---------------------------------------------------------------- discovery

    // Test switches: only active if the file exists in files/mods/ (put there over USB with adb).
    public static bool DebugFlag(string name)
    {
        try { return File.Exists(Path.Combine(Path.Combine(Application.persistentDataPath, "mods"), name)); }
        catch { return false; }
    }

    public static void Scan()
    {
        FBQuest.Autoplay = DebugFlag("fb_autoplay");
        mods = new List<InstalledMod>();
        LastError = null;
        var sources = new List<KeyValuePair<string, string>>();
        foreach (string root in BuiltInRoots()) sources.Add(new KeyValuePair<string, string>(Application.dataPath, root));
        foreach (string file in FindModFiles()) sources.Add(new KeyValuePair<string, string>(file, "assets/"));
        foreach (var source in sources)
        {
            string apk = source.Key;
            try
            {
                var mod = Open(apk, source.Value);
                if (mod == null) continue;
                if (mod.manifest.loaderVersion > LoaderVersion)
                {
                    LastError = mod.manifest.name + " needs a newer version of Food Battle.";
                    continue;
                }
                // The same mod twice (built in and as its own app): keep the newer one, the built-in one if they're equal.
                int same = mods.FindIndex(m => m.manifest.id == mod.manifest.id);
                if (same < 0) mods.Add(mod);
                else if (VersionOf(mod) > VersionOf(mods[same])) mods[same] = mod;
            }
            catch (Exception e)
            {
                LastError = "Could not read mod " + Path.GetFileName(apk) + ": " + e.Message;
                Debug.LogWarning("[FBMod] " + LastError);
            }
        }
        foreach (var m in mods) Debug.Log("[FBMod] using " + m.manifest.id + " " + m.manifest.version + " from " + (m.root == "assets/" ? "add-on " + Path.GetFileName(m.apkPath) : "the game itself"));
        Debug.Log("[FBMod] mods found: " + mods.Count);
    }

    static Version VersionOf(InstalledMod mod)
    {
        string v = mod.manifest.version ?? "";
        if (v.IndexOf('.') < 0) v += ".0";
        return Version.TryParse(v, out Version parsed) ? parsed : new Version(0, 0);
    }

    static List<string> builtInRoots;   // the game's own APK can't change while it runs, so look only once

    static List<string> BuiltInRoots()
    {
        if (builtInRoots != null) return builtInRoots;
        builtInRoots = new List<string>();
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            foreach (string name in ZipIndex(Application.dataPath).Keys)
                if (name.StartsWith("assets/mods/") && name.EndsWith("/mod.json")) builtInRoots.Add(name.Substring(0, name.Length - "mod.json".Length));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[FBMod] built-in mods: " + e.Message);
        }
#endif
        return builtInRoots;
    }

    static List<string> FindModFiles()
    {
        var found = new List<string>();
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (var apps = pm.Call<AndroidJavaObject>("getInstalledApplications", 128)) // GET_META_DATA
            {
                int n = apps.Call<int>("size");
                for (int i = 0; i < n; i++)
                {
                    using (var info = apps.Call<AndroidJavaObject>("get", i))
                    using (var meta = info.Get<AndroidJavaObject>("metaData"))
                    {
                        if (meta == null || !meta.Call<bool>("containsKey", "foodbattle.mod")) continue;
                        found.Add(info.Get<string>("sourceDir"));
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[FBMod] package scan failed: " + e.Message);
        }
#endif
        // Also accept mod APKs copied into the game's own folder (desktop testing, or
        // devices that block package visibility).
        string dir = Path.Combine(Application.persistentDataPath, "mods");
        if (Directory.Exists(dir)) found.AddRange(Directory.GetFiles(dir, "*.apk"));
        return found;
    }

    static InstalledMod Open(string apk, string root)
    {
        var entries = ZipIndex(apk);
        if (!entries.TryGetValue(root + "mod.json", out ZipEntry manifestEntry)) return null;
        string json = Encoding.UTF8.GetString(ReadStored(apk, manifestEntry));
        var mod = new InstalledMod { manifest = JsonUtility.FromJson<Manifest>(json), apkPath = apk, root = root };
        foreach (var kv in entries)
        {
            if (!kv.Key.StartsWith(root) || !kv.Key.EndsWith(".bundle")) continue;
            if (kv.Value.method != 0) throw new Exception(kv.Key + " is compressed inside the APK");
            mod.bundleOffsets[kv.Key.Substring(root.Length)] = kv.Value.dataOffset;
        }
        return mod;
    }

    // ---------------------------------------------------------------- playing a level

    static InstalledMod activeMod;
    static Level activeLevel;
    static Vector3 savedGravity;
    public static bool InModLevel { get { return activeLevel != null; } }
    public static Level ActiveLevel { get { return activeLevel; } }

    public static bool StartLevel(InstalledMod mod, Level level)
    {
        try
        {
            LoadBundle(mod, level.bundle);
        }
        catch (Exception e)
        {
            LastError = "Could not load " + level.name + ": " + e.Message;
            Debug.LogError("[FBMod] " + LastError);
            return false;
        }
        ApplyStrings(mod);
        activeMod = mod;
        activeLevel = level;
        var lm = Singleton<LevelManager>.Instance;
        lm.CurrentQuestID = QuestId(mod, level);
        lm.CurrentQuestNameLoc = level.name;
        lm.CurrentQuestNameLocID = QuestId(mod, level);
        if (RHICommon.LocManager.Instance != null)
            RHICommon.LocManager.Instance.AddModStrings(new Dictionary<string, string> { { QuestId(mod, level), level.name } });
        // Pet XP and analytics use the base level this one was made from.
        if (!string.IsNullOrEmpty(level.baseLevel) && Enum.IsDefined(typeof(GameConsts.Levels), level.baseLevel))
            lm.CurrentQuestLevel = (GameConsts.Levels)Enum.Parse(typeof(GameConsts.Levels), level.baseLevel);
        lm.SceneOverride = level.scene;
        lm.StartCurrentSelectedLevel();
        return true;
    }

    // Called by LevelManager whenever a scene finishes loading.
    public static void OnSceneLoaded(string sceneName)
    {
        Debug.Log("[FBMod] scene loaded: " + sceneName);
        if (activeLevel != null && sceneName == activeLevel.scene)
        {
            savedGravity = Physics.gravity;
            FBAbility.ResetStatics();
            Physics.gravity = new Vector3(0f, -9.81f * activeLevel.gravityScale, 0f);
            if (activeLevel.gravityScale < 0.99f) FBModMenu.Run(LowGravity(activeLevel, activeLevel.gravityScale));
            FBModMenu.Run(TrackLateEnemies(activeLevel));
            return;
        }
        if (activeLevel != null && sceneName != "gameplay" && sceneName != "IntermissionScene")
        {
            // Left the mod level (back to the village, map, or another level).
            Physics.gravity = savedGravity == Vector3.zero ? new Vector3(0f, -9.81f, 0f) : savedGravity;
            activeLevel = null;
            activeMod = null;
            if (Singleton<LevelManager>.Exists) Singleton<LevelManager>.Instance.SceneOverride = null;
        }
    }

    static void ApplyStrings(InstalledMod mod)
    {
        if (mod.manifest.strings == null || RHICommon.LocManager.Instance == null) return;
        var d = new Dictionary<string, string>();
        foreach (var e in mod.manifest.strings) if (!string.IsNullOrEmpty(e.id)) d[e.id] = e.text;
        RHICommon.LocManager.Instance.AddModStrings(d);
    }

    // The game's loading-screen transition doesn't always finish (seen when starting from the
    // village), so if it stalls, do the same steps it would: loading scene, save, then the scene.
    public static System.Collections.IEnumerator EnsureSceneLoads(string scene, string from)
    {
        if (string.IsNullOrEmpty(scene) || scene == from) yield break; // restarting the same level: can't tell
        float until = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < until && SceneManager.GetActiveScene().name == from) yield return null;
        if (SceneManager.GetActiveScene().name == from)
        {
            Debug.Log("[FBMod] transition stalled, loading IntermissionScene");
            if (ScreenManager.Instance != null) ScreenManager.Instance.PopAllScreens(true);
            SceneManager.LoadScene("IntermissionScene");
            yield return null;
            yield return null;
        }
        until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until)
        {
            if (SceneManager.GetActiveScene().name == scene) yield break;
            yield return null;
        }
        if (SceneManager.GetActiveScene().name == scene) yield break;
        Debug.Log("[FBMod] loading " + scene);
        Resources.UnloadUnusedAssets();
        if (Singleton<PlayerData>.Exists) Singleton<PlayerData>.Instance.Save();
        SceneManager.LoadScene(scene);
        yield return null;
        if (ScreenManager.Instance != null) ScreenManager.Instance.HideScreenOverlay<IntermissionScreen>();
    }

    // The game moves characters on the navmesh, not with physics, so low gravity is shown by
    // letting the player hover a little and slowing the fall of particle effects (hits, debris).
    static System.Collections.IEnumerator LowGravity(Level level, float scale)
    {
        var seen = new HashSet<int>();
        Transform model = null;
        float baseY = 0f, t = 0f, nextScan = 0f;
        float lift = Mathf.Lerp(0.35f, 0f, scale);
        while (activeLevel == level)
        {
            t += Time.deltaTime;
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.5f;
                foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                {
                    if (!seen.Add(ps.GetInstanceID())) continue;
                    var main = ps.main;
                    main.gravityModifierMultiplier *= scale;
                    main.simulationSpeed *= Mathf.Lerp(0.6f, 1f, scale);
                }
                if (model == null && Singleton<LevelManager>.Exists && Singleton<LevelManager>.Instance.MainPlayer != null)
                {
                    var anim = Singleton<LevelManager>.Instance.MainPlayer.GetComponentInChildren<Animator>();
                    if (anim != null && anim.transform != Singleton<LevelManager>.Instance.MainPlayer.transform)
                    {
                        model = anim.transform;
                        baseY = model.localPosition.y;
                    }
                }
            }
            if (model != null)
            {
                var p = model.localPosition;
                p.y = baseY + lift * (0.75f + 0.25f * Mathf.Sin(t * 2.2f));
                model.localPosition = p;
            }
            yield return null;
        }
    }

    // Mod levels can hold enemy waves that start hidden. The game only registers enemies for combat
    // when the level starts, so register any that appear later (waves, boss summons) as they show up.
    static System.Collections.IEnumerator TrackLateEnemies(Level level)
    {
        LevelManager lm = null;
        while (activeLevel == level && (lm == null || lm.enemySpatialPartition == null || lm.enemySpatialPartition.m_allObjects == null))
        {
            lm = Singleton<LevelManager>.Exists ? Singleton<LevelManager>.Instance : null;
            yield return null;
        }
        var known = new HashSet<int>();
        while (activeLevel == level && lm != null && lm.enemySpatialPartition != null)
        {
            var part = lm.enemySpatialPartition;
            known.Clear();
            foreach (var po in part.m_allObjects)
                if (po != null && po.m_object != null) known.Add(po.m_object.GetInstanceID());
            foreach (var ec in UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            {
                if (known.Contains(ec.GetInstanceID())) continue;
                part.AddObject(new SpatialPartition.PartitionObject(ec, ec.transform, 2f, typeof(EnemyController)));
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    // Open bundles, kept for the whole session. Scan() runs every time the Portal opens and makes new
    // InstalledMod objects, and Unity refuses to open the same bundle twice, so this can't live on the mod.
    static readonly Dictionary<string, AssetBundle> openBundles = new Dictionary<string, AssetBundle>();

    static AssetBundle LoadBundle(InstalledMod mod, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        string prefix = mod.apkPath + "|" + mod.root + "|", key = prefix + name;
        if (openBundles.TryGetValue(key, out AssetBundle b) && b != null) return b;
        // The mod was updated while the game was open: close the old file's bundles first.
        foreach (string old in new List<string>(openBundles.Keys))
        {
            if (old.StartsWith(prefix)) continue;
            if (openBundles[old] != null) openBundles[old].Unload(false);
            openBundles.Remove(old);
        }
        if (!mod.bundleOffsets.TryGetValue(name, out long offset)) throw new Exception("bundle " + name + " missing");
        // A level bundle may depend on the mod's shared bundle.
        if (name != "shared.bundle" && mod.bundleOffsets.ContainsKey("shared.bundle")) LoadBundle(mod, "shared.bundle");
        b = AssetBundle.LoadFromFile(mod.apkPath, 0, (ulong)offset);
        if (b == null) throw new Exception("bundle " + name + " could not be opened");
        openBundles[key] = b;
        return b;
    }

    // ---------------------------------------------------------------- minimal zip reader

    struct ZipEntry { public int method; public long dataOffset; public long size; }

    static Dictionary<string, ZipEntry> ZipIndex(string path)
    {
        var result = new Dictionary<string, ZipEntry>();
        using (var f = File.OpenRead(path))
        using (var r = new BinaryReader(f))
        {
            // End of central directory: search the last 64 KB.
            long scan = Math.Max(0, f.Length - 65557);
            f.Position = scan;
            byte[] tail = r.ReadBytes((int)(f.Length - scan));
            int eocd = -1;
            for (int i = tail.Length - 22; i >= 0; i--)
                if (tail[i] == 0x50 && tail[i + 1] == 0x4b && tail[i + 2] == 5 && tail[i + 3] == 6) { eocd = i; break; }
            if (eocd < 0) throw new Exception("not a zip file");
            int count = BitConverter.ToUInt16(tail, eocd + 10);
            long cdOffset = BitConverter.ToUInt32(tail, eocd + 16);
            f.Position = cdOffset;
            for (int i = 0; i < count; i++)
            {
                if (r.ReadUInt32() != 0x02014b50) throw new Exception("bad central directory");
                f.Position += 6;
                int method = r.ReadUInt16();
                f.Position += 8;
                long compSize = r.ReadUInt32();
                long size = r.ReadUInt32();
                int nameLen = r.ReadUInt16(), extraLen = r.ReadUInt16(), commentLen = r.ReadUInt16();
                f.Position += 8;
                long localOffset = r.ReadUInt32();
                string name = Encoding.UTF8.GetString(r.ReadBytes(nameLen));
                f.Position += extraLen + commentLen;
                long next = f.Position;
                f.Position = localOffset + 26;
                int lName = r.ReadUInt16(), lExtra = r.ReadUInt16();
                result[name] = new ZipEntry { method = method, dataOffset = localOffset + 30 + lName + lExtra, size = method == 0 ? size : compSize };
                f.Position = next;
            }
        }
        return result;
    }

    static byte[] ReadStored(string path, ZipEntry e)
    {
        if (e.method != 0) throw new Exception("mod.json must be stored uncompressed");
        using (var f = File.OpenRead(path))
        {
            f.Position = e.dataOffset;
            var buf = new byte[e.size];
            int read = 0;
            while (read < buf.Length) { int n = f.Read(buf, read, buf.Length - read); if (n <= 0) break; read += n; }
            return buf;
        }
    }
}
