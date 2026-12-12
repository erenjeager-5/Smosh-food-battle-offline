using System;
using System.IO;
using System.Text;
using UnityEngine;

// Moves a save between devices, including from the old 1.x (Unity 4) builds: both versions write the same
// PlayerData.dat. The picked file is checked, parked next to the save, and swapped in on the next launch
// before the game loads anything, so the running game can't overwrite it.
public static class FBSaveTransfer
{
    static string Dir { get { return Application.persistentDataPath; } }
    static string SavePath { get { return Path.Combine(Dir, "PlayerData.dat"); } }
    static string PickedPath { get { return Path.Combine(Dir, "PlayerData.picked"); } }
    static string PendingPath { get { return Path.Combine(Dir, "PlayerData.import"); } }
    static string BackupPath { get { return Path.Combine(Dir, "PlayerData.backup"); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyPending()
    {
        try
        {
            if (File.Exists(PickedPath)) File.Delete(PickedPath);
            if (!File.Exists(PendingPath)) return;
            if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
            File.Copy(PendingPath, SavePath, true);
            File.Delete(PendingPath);
            Debug.Log("[FBSave] imported save applied");
        }
        catch (Exception e) { Debug.LogError("[FBSave] import failed: " + e); }
    }

    public static bool HasSave { get { return File.Exists(SavePath) && new FileInfo(SavePath).Length > 0; } }

    public static void SaveNow()
    {
        if (!Singleton<PlayerData>.Exists) return;
        Singleton<PlayerData>.Instance.Save();
        if (RHICommon.PersistenceManager.Instance != null) RHICommon.PersistenceManager.Instance.SaveCachedData();
    }

    public static void OpenPicker(bool export)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var act = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var cls = new AndroidJavaClass("com.smosh.foodbattle.FBSaveActivity"))
            cls.CallStatic("open", act, export, export ? SavePath : PickedPath);
#endif
    }

    // Returns null while nothing has been picked, "" when the picked save is good to go, otherwise what's wrong.
    public static string CheckPicked()
    {
        if (!File.Exists(PickedPath)) return null;
        try
        {
            string problem = Problem(File.ReadAllText(PickedPath));
            if (problem != "") { File.Delete(PickedPath); return problem; }
            if (File.Exists(PendingPath)) File.Delete(PendingPath);
            File.Move(PickedPath, PendingPath);
            return "";
        }
        catch (Exception e) { Debug.LogError("[FBSave] " + e); return "Couldn't read that file."; }
    }

    static string Problem(string text)
    {
        string json;
        try { json = Encoding.UTF8.GetString(Convert.FromBase64String(text.Trim())); }
        catch (FormatException) { return "That isn't a Food Battle save. Pick PlayerData.dat."; }
        if (json.StartsWith("{") && json.Contains("\"saveObject\"") && json.Contains("\"_softCurrency\"")) return "";
        return "That save is locked to an old online account, so it can't be moved.";
    }

    public static void CancelPending() { if (File.Exists(PendingPath)) File.Delete(PendingPath); }

    public static void Restart()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var act = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var cls = new AndroidJavaClass("com.smosh.foodbattle.FBSaveActivity"))
            cls.CallStatic("restart", act);
#endif
    }
}
