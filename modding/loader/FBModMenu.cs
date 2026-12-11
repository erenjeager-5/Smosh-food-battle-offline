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
    GameObject portalButton, panel;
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
    }

    void Update()
    {
        HandlePointer();
        bool inVillage = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "village"
            && ScreenManager.Instance != null && ScreenManager.Instance.GetTopScreen() is VillageBaseScreen
            && !FBModLoader.InModLevel;
        bool show = inVillage && panel == null && FBModLoader.Mods.Count > 0;
        if (portalButton != null && portalButton.activeSelf != show) portalButton.SetActive(show);
        if (panel != null && !inVillage) CloseMenu();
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
        tapTargets.RemoveAll(t => t.Key == null || t.Key != portalButton.GetComponent<RectTransform>());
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
