using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The in-game entry point for mods: a portal button on the village screen (only shown when at
// least one mod is installed) that opens a list of the mods' worlds and levels.
public class FBModMenu : MonoBehaviour
{
    static FBModMenu instance;

    Canvas canvas;
    GameObject portalButton, saveButton, panel;
    Transform listRoot;
    Text statusText;
    Font font;
    readonly List<Behaviour> disabledInput = new List<Behaviour>();

    // The game's own touch handling (NGUI/EasyTouch) keeps uGUI's EventSystem from seeing taps on
    // some setups, so the menu reads touches itself: tap = press and release without dragging,
    // dragging scrolls the list.
    readonly List<KeyValuePair<RectTransform, UnityEngine.Events.UnityAction>> tapTargets =
        new List<KeyValuePair<RectTransform, UnityEngine.Events.UnityAction>>();
    ScrollRect scroll;
    Vector2 pressPos, lastPos;
    bool pressed, dragging;

    static readonly Color Ink = new Color(0.16f, 0.05f, 0.25f);
    static readonly Color Pink = new Color(0.86f, 0.24f, 0.55f);
    static readonly Color Teal = new Color(0.10f, 0.62f, 0.78f);
    static readonly Color Done = new Color(0.36f, 0.72f, 0.25f);
    static readonly Color Locked = new Color(0.45f, 0.45f, 0.5f);

    public static void Run(System.Collections.IEnumerator routine)
    {
        if (instance != null) instance.StartCoroutine(routine);
    }

    public static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("FBModMenu");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FBModMenu>();
    }

    void Start()
    {
        foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
            if (f.name.StartsWith("Grandstander")) { font = f; break; }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 1f;
        gameObject.AddComponent<GraphicRaycaster>();

        portalButton = MakeButton(transform, "Portal", Teal, OpenMenu);
        var prt = portalButton.GetComponent<RectTransform>();
        prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
        prt.pivot = new Vector2(0f, 1f);
        prt.anchoredPosition = new Vector2(18f, -120f);
        prt.sizeDelta = new Vector2(150f, 64f);
        portalButton.SetActive(false);

        saveButton = MakeButton(transform, "Save", Pink, OpenSaveMenu);
        var srt = saveButton.GetComponent<RectTransform>();
        srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f);
        srt.pivot = new Vector2(0f, 1f);
        srt.anchoredPosition = new Vector2(18f, -200f);
        srt.sizeDelta = new Vector2(150f, 64f);
        saveButton.SetActive(false);
    }

    void Update()
    {
        HandlePointer();
        UpdateBanner();
        UpdateArrow();
        bool inVillage = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "village"
            && ScreenManager.Instance != null && ScreenManager.Instance.GetTopScreen() is VillageBaseScreen
            && !FBModLoader.InModLevel;
        bool show = inVillage && panel == null && FBModLoader.Mods.Count > 0;
        if (portalButton != null && portalButton.activeSelf != show) portalButton.SetActive(show);
        bool showSave = inVillage && panel == null;
        if (saveButton != null && saveButton.activeSelf != showSave) saveButton.SetActive(showSave);
        if (panel != null && !inVillage) CloseMenu();
        if (saveStatus != null && !importReady)
        {
            string r = FBSaveTransfer.CheckPicked();
            if (r == "") ShowImportReady();
            else if (r != null) saveStatus.text = r;
        }
    }

    // ---------------------------------------------------------------- moving a save

    Text saveStatus;
    bool importReady;
    GameObject exportButton, importButton;

    void OpenSaveMenu()
    {
        if (panel != null) return;
        FBSaveTransfer.SaveNow();
        SetGameInput(false);
        importReady = false;
        panel = MakeImage(transform, "SavePanel", new Color(0.03f, 0.01f, 0.08f, 0.94f)).gameObject;
        Stretch(panel.GetComponent<RectTransform>(), 0f);
        var title = MakeText(panel.transform, "Move your save", 64, Color.white, TextAnchor.UpperCenter);
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(0f, 90f));
        var info = MakeText(panel.transform, "<b>Export</b> saves your progress as PlayerData.dat. Send that file to your new device.\n"
            + "<b>Import</b> loads a PlayerData.dat, from this version or the old 1.x one.", 34, new Color(0.85f, 0.85f, 1f), TextAnchor.UpperCenter);
        Place(info.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -170f), new Vector2(-120f, 150f));
        exportButton = MakeButton(panel.transform, "Export", Teal, () =>
        {
            if (FBSaveTransfer.HasSave) FBSaveTransfer.OpenPicker(true);
            else saveStatus.text = "Nothing to export yet. Play a level first.";
        });
        Middle(exportButton, -190f);
        importButton = MakeButton(panel.transform, "Import", Done, () => FBSaveTransfer.OpenPicker(false));
        Middle(importButton, 190f);
        saveStatus = MakeText(panel.transform, "", 34, new Color(1f, 0.85f, 0.3f), TextAnchor.UpperCenter);
        Place(saveStatus.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 120f), new Vector2(-120f, 130f));
        var close = MakeButton(panel.transform, "Close", Pink, CloseMenu);
        var crt = close.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-24f, -24f);
        crt.sizeDelta = new Vector2(160f, 70f);
    }

    void ShowImportReady()
    {
        importReady = true;
        saveStatus.text = "Save found! It replaces the progress on this device, and the game restarts.";
        Destroy(exportButton); Destroy(importButton);
        Middle(MakeButton(panel.transform, "Use it", Done, FBSaveTransfer.Restart), -190f);
        Middle(MakeButton(panel.transform, "Cancel", Locked, CloseMenu), 190f);
    }

    static void Middle(GameObject b, float x)
    {
        var rt = b.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -40f);
        rt.sizeDelta = new Vector2(340f, 110f);
    }

    void HandlePointer()
    {
        bool down, held;
        Vector2 pos;
        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            pos = t.position;
            down = t.phase == TouchPhase.Began;
            held = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
        }
        else
        {
            pos = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
        }
        if (down)
        {
            pressed = true; dragging = false; pressPos = lastPos = pos;
            return;
        }
        if (!pressed) return;
        if (held)
        {
            if ((pos - pressPos).magnitude > Screen.height * 0.03f) dragging = true;
            if (dragging && scroll != null && scroll.content != null)
            {
                float scale = canvas != null ? canvas.scaleFactor : 1f;
                var cp = scroll.content.anchoredPosition;
                float max = Mathf.Max(0f, scroll.content.rect.height - ((RectTransform)scroll.transform).rect.height);
                cp.y = Mathf.Clamp(cp.y + (pos.y - lastPos.y) / scale, 0f, max);
                scroll.content.anchoredPosition = cp;
            }
            lastPos = pos;
            return;
        }
        pressed = false;
        if (dragging) return;
        for (int i = tapTargets.Count - 1; i >= 0; i--)
        {
            var rt = tapTargets[i].Key;
            if (rt == null || !rt.gameObject.activeInHierarchy) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, pos, null))
            {
                tapTargets[i].Value();
                return;
            }
        }
    }

    // ---------------------------------------------------------------- quest banner

    GameObject banner;
    CanvasGroup bannerGroup;
    Text bannerText;
    float bannerUntil, bannerFrom;
    readonly Queue<string> bannerQueue = new Queue<string>();

    // Shows a short message near the top of the screen during mod quests. Messages take turns; when they
    // pile up the older ones are shown more briefly.
    public static void Banner(string text)
    {
        if (instance == null || string.IsNullOrEmpty(text)) return;
        if (instance.bannerText != null && instance.banner.activeSelf && instance.bannerText.text == text) return;
        if (instance.bannerQueue.Contains(text)) return;
        while (instance.bannerQueue.Count > 2) instance.bannerQueue.Dequeue();
        instance.bannerQueue.Enqueue(text);
    }

    void UpdateBanner()
    {
        bool playing = FBModLoader.InModLevel && ScreenManager.Instance != null && ScreenManager.Instance.GetTopScreen() is GameplayHUD;
        if (!FBModLoader.InModLevel) bannerQueue.Clear();
        float now = Time.unscaledTime;
        if (playing && bannerQueue.Count > 0 && now >= bannerUntil - (bannerQueue.Count > 0 ? 1.3f : 0f))
        {
            if (banner == null)
            {
                var img = new GameObject("QuestBanner").AddComponent<Image>();
                img.transform.SetParent(transform, false);
                img.color = new Color(0.10f, 0.03f, 0.18f, 0.72f);
                img.raycastTarget = false;
                banner = img.gameObject;
                bannerGroup = banner.AddComponent<CanvasGroup>();
                bannerGroup.blocksRaycasts = false; bannerGroup.interactable = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -125f);
                bannerText = MakeText(banner.transform, "", 40, new Color(1f, 0.93f, 0.45f), TextAnchor.MiddleCenter);
                bannerText.raycastTarget = false;
                bannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
                var tr = bannerText.rectTransform;
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            }
            bannerText.text = bannerQueue.Dequeue();
            ((RectTransform)banner.transform).sizeDelta = new Vector2(bannerText.preferredWidth + 70f, 66f);
            bannerFrom = now; bannerUntil = now + 2.6f;
        }
        if (banner == null) return;
        bool show = playing && now < bannerUntil;
        if (banner.activeSelf != show) banner.SetActive(show);
        if (show) bannerGroup.alpha = Mathf.Clamp01(Mathf.Min((now - bannerFrom) / 0.15f, (bannerUntil - now) / 0.35f));
    }

    // ---------------------------------------------------------------- objective arrow

    RectTransform arrow;
    Vector3 arrowGoal, arrowNext;
    float arrowPathAt;
    UnityEngine.AI.NavMeshPath arrowPath;

    // Points at the current objective: bobs above it when it's on screen, otherwise sits at the screen edge and
    // points along the walkable path (so it leads you round walls and over the right bridge).
    void UpdateArrow()
    {
        Vector3 goal = Vector3.zero;
        var cam = Camera.main;
        bool show = FBModLoader.InModLevel && cam != null && FBQuest.Current != null && ScreenManager.Instance != null
            && ScreenManager.Instance.GetTopScreen() is GameplayHUD && FBQuest.Current.Marker(out goal);
        if (!show) { if (arrow != null && arrow.gameObject.activeSelf) arrow.gameObject.SetActive(false); return; }
        if (arrow == null) arrow = MakeArrow();
        if (!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);

        Vector3 sp = cam.WorldToScreenPoint(goal + Vector3.up * 2.2f);
        bool onScreen = sp.z > 0f && sp.x > Screen.width * 0.06f && sp.x < Screen.width * 0.94f && sp.y > Screen.height * 0.12f && sp.y < Screen.height * 0.84f;
        if (onScreen)
        {
            arrow.position = new Vector3(sp.x, sp.y + (Mathf.Sin(Time.unscaledTime * 5f) * 0.5f + 0.5f) * Screen.height * 0.025f, 0f);
            arrow.rotation = Quaternion.Euler(0f, 0f, 180f);
            return;
        }
        Vector3 me = FBFx.Player.transform.position;
        if (Time.unscaledTime > arrowPathAt || goal != arrowGoal)
        {
            arrowPathAt = Time.unscaledTime + 0.4f; arrowGoal = goal; arrowNext = goal;
            if (arrowPath == null) arrowPath = new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.CalculatePath(FBFx.Ground(me), FBFx.Ground(goal), UnityEngine.AI.NavMesh.AllAreas, arrowPath))
                foreach (var c in arrowPath.corners) if (FBFx.FlatDist(c, me) > 4f) { arrowNext = c; break; }
        }
        Vector3 d = arrowNext - me; d.y = 0f;
        Vector3 a = cam.WorldToScreenPoint(me), b = cam.WorldToScreenPoint(me + d.normalized * 2f);
        Vector2 dir = new Vector2(b.x - a.x, b.y - a.y).normalized;
        if (dir.sqrMagnitude < 0.5f) dir = Vector2.up;
        arrow.position = new Vector3(a.x, a.y + Screen.height * 0.06f, 0f) + (Vector3)(dir * Screen.height * (0.27f + 0.012f * Mathf.Sin(Time.unscaledTime * 6f)));
        arrow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
    }

    RectTransform MakeArrow()
    {
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // A chunky arrowhead pointing up, yellow with a dark outline.
                float u = Mathf.Abs(x + 0.5f - S / 2f), top = (S - 4 - y) * 0.52f, notch = y - 6 - (S / 2f - u) * 0.35f;
                float inside = Mathf.Min(top - u, notch);
                Color c = inside > 5f ? new Color(1f, 0.85f, 0.2f) : new Color(0.2f, 0.06f, 0.3f);
                c.a = Mathf.Clamp01(inside + 0.5f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        var img = new GameObject("QuestArrow").AddComponent<Image>();
        img.transform.SetParent(transform, false);
        img.sprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = new Vector2(64f, 64f);
        return img.rectTransform;
    }

    // ---------------------------------------------------------------- menu

    void OpenMenu()
    {
        if (panel != null) return;
        FBModLoader.Scan();
        SetGameInput(false);

        panel = MakeImage(transform, "ModPanel", new Color(0.03f, 0.01f, 0.08f, 0.94f)).gameObject;
        Stretch(panel.GetComponent<RectTransform>(), 0f);

        var title = MakeText(panel.transform, "Mods", 64, Color.white, TextAnchor.UpperCenter);
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(0f, 90f));

        var close = MakeButton(panel.transform, "Close", Pink, CloseMenu);
        var crt = close.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-24f, -24f);
        crt.sizeDelta = new Vector2(160f, 70f);

        // Scrollable list of worlds and levels.
        var view = MakeImage(panel.transform, "View", new Color(1f, 1f, 1f, 0.02f));
        Place(view.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        view.rectTransform.offsetMin = new Vector2(40f, 70f);
        view.rectTransform.offsetMax = new Vector2(-40f, -130f);
        view.gameObject.AddComponent<RectMask2D>();
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.enabled = false; // scrolled by HandlePointer

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(view.transform, false);
        var cr = content.GetComponent<RectTransform>();
        cr.anchorMin = new Vector2(0f, 1f); cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(0.5f, 1f);
        cr.sizeDelta = new Vector2(0f, 0f); cr.anchoredPosition = Vector2.zero;
        var layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(10, 10, 0, 10);
        layout.spacing = 14f; layout.childForceExpandHeight = false; layout.childControlHeight = true; layout.childControlWidth = true;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = cr;
        listRoot = content.transform;

        statusText = MakeText(panel.transform, FBModLoader.LastError ?? "", 26, new Color(1f, 0.75f, 0.75f), TextAnchor.LowerCenter);
        Place(statusText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 14f), new Vector2(0f, 50f));

        foreach (var mod in FBModLoader.Mods)
        {
            foreach (var world in mod.manifest.worlds)
            {
                var header = MakeText(listRoot, world.name, 44, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
                if (!string.IsNullOrEmpty(world.description))
                {
                    var d = MakeText(listRoot, world.description, 26, new Color(0.85f, 0.85f, 1f), TextAnchor.MiddleLeft);
                    d.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
                }
                var row = new GameObject("Row", typeof(RectTransform));
                row.transform.SetParent(listRoot, false);
                var grid = row.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(280f, 120f);
                grid.spacing = new Vector2(16f, 16f);
                foreach (var level in world.levels) AddLevelButton(row.transform, mod, level);
                int rows = Mathf.CeilToInt(world.levels.Length / 5f);
                row.AddComponent<LayoutElement>().preferredHeight = rows * 136f;
            }
        }
    }

    void AddLevelButton(Transform parent, FBModLoader.InstalledMod mod, FBModLoader.Level level)
    {
        bool unlocked = FBModLoader.IsUnlocked(mod, level);
        bool done = FBModLoader.IsCompleted(mod, level);
        string label = level.name + (done ? "\n<size=24>Completed</size>" : unlocked ? "\n<size=24>Play</size>" : "\n<size=24>Locked</size>");
        var b = MakeButton(parent, label, done ? Done : unlocked ? (level.isFinale ? Pink : Teal) : Locked, () =>
        {
            if (!unlocked)
            {
                statusText.text = "Finish the previous level first.";
                return;
            }
            CloseMenu();
            if (!FBModLoader.StartLevel(mod, level))
            {
                OpenMenu();
                statusText.text = FBModLoader.LastError;
            }
        });
        b.GetComponentInChildren<Text>().fontSize = 30;
    }

    void CloseMenu()
    {
        if (panel != null) Destroy(panel);
        panel = null;
        scroll = null;
        if (saveStatus != null) FBSaveTransfer.CancelPending();
        saveStatus = null;
        tapTargets.RemoveAll(t => t.Key == null || (t.Key != portalButton.GetComponent<RectTransform>() && t.Key != saveButton.GetComponent<RectTransform>()));
        SetGameInput(true);
    }

    // NGUI keeps reading touches under our overlay, so switch its input off while the menu is open.
    void SetGameInput(bool on)
    {
        if (!on)
        {
            foreach (var cam in FindObjectsByType<UICamera>(FindObjectsSortMode.None))
                if (cam.enabled) { cam.enabled = false; disabledInput.Add(cam); }
        }
        else
        {
            foreach (var b in disabledInput) if (b != null) b.enabled = true;
            disabledInput.Clear();
        }
    }

    // ---------------------------------------------------------------- tiny UI helpers

    GameObject MakeButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var img = MakeImage(parent, "Button", color);
        tapTargets.Add(new KeyValuePair<RectTransform, UnityEngine.Events.UnityAction>(img.rectTransform, onClick));
        var outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink; outline.effectDistance = new Vector2(4f, -4f);
        var t = MakeText(img.transform, label, 36, Color.white, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 8f);
        return img.gameObject;
    }

    Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    Text MakeText(Transform parent, string text, int size, Color color, TextAnchor anchor)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.color = color; t.alignment = anchor; t.text = text;
        t.supportRichText = true; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.6f); sh.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void Place(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = new Vector2(0.5f, min.y);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }
}
