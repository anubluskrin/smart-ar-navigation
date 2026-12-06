using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

public class DemoUI : MonoBehaviour
{
    enum Mode { None, Add, Navigate }

    static readonly List<RectTransform> blockers = new List<RectTransform>();

    Font font;
    Text statusText, distanceText;
    GameObject bottomBar, namePanel, listPanel, hudPanel;
    InputField nameInput;
    Transform listContent;
    ARPlaneManager planeManager;

    Mode mode = Mode.None;
    bool guiding;
    Vector3 pendingPoint;

    // Dipakai PlacementController agar ketukan di tombol tidak dianggap ketukan lantai.
    public static bool IsPointerOverUI(Vector2 screenPos)
    {
        foreach (var rt in blockers)
        {
            if (rt != null && rt.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                return true;
        }
        return false;
    }

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        EnsureEventSystem();
        BuildUI();
    }

    void Start()
    {
        if (PlacementController.Instance == null || RoomManager.Instance == null || GuidanceController.Instance == null)
        {
            Debug.LogError("Demo scene requires RoomManager, PlacementController, and GuidanceController.", this);
            enabled = false;
            return;
        }
        PlacementController.Instance.OnFloorPointPicked += OnFloorPicked;
        RoomManager.Instance.OnRoomsChanged += RebuildList;
        SetMode(Mode.None);
    }

    void OnDestroy()
    {
        blockers.Clear();
        if (PlacementController.Instance != null)
            PlacementController.Instance.OnFloorPointPicked -= OnFloorPicked;
        if (RoomManager.Instance != null)
            RoomManager.Instance.OnRoomsChanged -= RebuildList;
    }

    // ------------------------------------------------------------ logika

    void Update()
    {
        if (guiding)
        {
            var g = GuidanceController.Instance;
            if (g == null) return;
            distanceText.text = g.Arrived
                ? "TIBA di " + g.TargetName + "!"
                : g.TargetName + "  -  " + g.Distance.ToString("0.0") + " m";
            statusText.text = g.Arrived ? "Anda sudah sampai di tujuan" : "Ikuti garis di lantai";
            return;
        }

        if (planeManager != null && planeManager.trackables.count == 0)
        {
            statusText.text = "Arahkan kamera ke lantai dan gerakkan ponsel perlahan";
            return;
        }

        if (statusText == null) return;

        switch (mode)
        {
            case Mode.Add:
                statusText.text = namePanel.activeSelf
                    ? "Beri nama ruangan"
                    : "Ketuk lantai di depan pintu ruangan";
                break;
            case Mode.Navigate:
                statusText.text = "Pilih ruangan tujuan";
                break;
            default:
                statusText.text = "Pilih mode di bawah";
                break;
        }
    }

    void SetMode(Mode m)
    {
        mode = m;
        if (PlacementController.Instance != null)
            PlacementController.Instance.AddModeActive = (m == Mode.Add);
        namePanel.SetActive(false);
        listPanel.SetActive(m == Mode.Navigate);
        if (m == Mode.Navigate) RebuildList();
    }

    void OnFloorPicked(Vector3 point)
    {
        pendingPoint = point;
        PlacementController.Instance.AddModeActive = false;
        nameInput.text = "";
        namePanel.SetActive(true);
    }

    void SaveRoom()
    {
        string n = nameInput.text.Trim();
        if (string.IsNullOrEmpty(n)) n = "Ruangan " + (RoomManager.Instance.Rooms.Count + 1);
        if (RoomManager.Instance.Rooms.Exists(room => string.Equals(room.Name, n, System.StringComparison.OrdinalIgnoreCase)))
        {
            statusText.text = "Nama ruangan sudah dipakai";
            return;
        }
        RoomManager.Instance.AddRoom(n, pendingPoint);
        namePanel.SetActive(false);
        PlacementController.Instance.AddModeActive = (mode == Mode.Add);
    }

    void CancelRoom()
    {
        namePanel.SetActive(false);
        PlacementController.Instance.AddModeActive = (mode == Mode.Add);
    }

    void StartGuidance(Room room)
    {
        guiding = true;
        PlacementController.Instance.AddModeActive = false;
        GuidanceController.Instance.StartGuidance(room);
        bottomBar.SetActive(false);
        listPanel.SetActive(false);
        hudPanel.SetActive(true);
    }

    void StopGuidance()
    {
        guiding = false;
        GuidanceController.Instance.StopGuidance();
        hudPanel.SetActive(false);
        bottomBar.SetActive(true);
        SetMode(Mode.None);
    }

    void RebuildList()
    {
        if (listContent == null) return;
        foreach (Transform child in listContent) Destroy(child.gameObject);

        var title = MakeText(listContent, "Pilih tujuan", 46, TextAnchor.MiddleCenter, Color.white);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 90;

        var rooms = RoomManager.Instance.Rooms;
        if (rooms.Count == 0)
        {
            var empty = MakeText(listContent, "Belum ada ruangan. Tambah dulu lewat mode Tambah.",
                                 38, TextAnchor.MiddleCenter, Color.white);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
            return;
        }

        foreach (var room in rooms)
        {
            var r = room; // salinan untuk closure
            var btn = MakeButton(listContent, r.Name, new Color(0.1f, 0.5f, 0.8f, 1f), () => StartGuidance(r));
            btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 130;
        }
    }

    // ------------------------------------------------------------ membangun UI

    void EnsureEventSystem()
    {
        var existing = FindAnyObjectByType<EventSystem>();
        if (existing != null)
        {
            if (existing.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() != null ||
                (existing.GetComponent<BaseInputModule>() != null && existing.GetComponent<StandaloneInputModule>() == null))
                return;

            var oldModule = existing.GetComponent<StandaloneInputModule>();
            if (oldModule != null)
            {
                Destroy(oldModule);
            }
            existing.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            return;
        }
        new GameObject("EventSystem",
            typeof(EventSystem),
            typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("DemoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // Bar status (atas)
        var top = MakePanel(root, "TopBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                            Vector2.zero, new Vector2(0, 200), new Color(0, 0, 0, 0.55f));
        statusText = MakeText(top, "", 42, TextAnchor.MiddleCenter, Color.white);
        Stretch(statusText.rectTransform, 20, 10);

        // Bar tombol mode (bawah)
        var bottom = MakePanel(root, "BottomBar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                               Vector2.zero, new Vector2(0, 240), new Color(0, 0, 0, 0.55f));
        bottomBar = bottom.gameObject;
        var row = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
        SetupGroup(row, 30);
        MakeButton(bottom, "Tambah Ruangan", new Color(0.0f, 0.6f, 0.3f, 1f),
                   () => SetMode(mode == Mode.Add ? Mode.None : Mode.Add));
        MakeButton(bottom, "Navigasi", new Color(0.1f, 0.5f, 0.8f, 1f),
                   () => SetMode(mode == Mode.Navigate ? Mode.None : Mode.Navigate));

        // Panel daftar ruangan (di atas bar bawah)
        var list = MakePanel(root, "ListPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                             new Vector2(0, 260), new Vector2(-60, 760), new Color(0, 0, 0, 0.7f));
        listPanel = list.gameObject;
        var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(listLayout, 20, forceExpandHeight: false);
        listContent = list;

        // Panel nama ruangan (tengah)
        var name = MakePanel(root, "NamePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             Vector2.zero, new Vector2(940, 520), new Color(0.1f, 0.1f, 0.1f, 0.92f));
        namePanel = name.gameObject;
        var nameLayout = name.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(nameLayout, 30, forceExpandHeight: false);
        var nameTitle = MakeText(name, "Nama ruangan", 46, TextAnchor.MiddleCenter, Color.white);
        nameTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 90;
        nameInput = MakeInput(name, "mis. Kamar 3");
        nameInput.gameObject.AddComponent<LayoutElement>().preferredHeight = 130;
        var btnRow = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        btnRow.transform.SetParent(name, false);
        btnRow.GetComponent<LayoutElement>().preferredHeight = 140;
        SetupGroup(btnRow.GetComponent<HorizontalLayoutGroup>(), 20);
        MakeButton(btnRow.transform, "Simpan", new Color(0.0f, 0.6f, 0.3f, 1f), SaveRoom);
        MakeButton(btnRow.transform, "Batal", new Color(0.6f, 0.2f, 0.2f, 1f), CancelRoom);

        // HUD saat navigasi (bawah)
        var hud = MakePanel(root, "HudPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                            Vector2.zero, new Vector2(0, 300), new Color(0, 0, 0, 0.6f));
        hudPanel = hud.gameObject;
        var hudLayout = hud.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(hudLayout, 20, forceExpandHeight: false);
        distanceText = MakeText(hud, "", 52, TextAnchor.MiddleCenter, Color.white);
        distanceText.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;
        var stop = MakeButton(hud, "Berhenti", new Color(0.7f, 0.2f, 0.2f, 1f), StopGuidance);
        stop.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;
    }

    RectTransform MakePanel(Transform parent, string objName, Vector2 aMin, Vector2 aMax, Vector2 pivot,
                            Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        blockers.Add(rt);
        return rt;
    }

    Text MakeText(Transform parent, string content, int size, TextAnchor anchor, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var t = MakeText(go.transform, label, 44, TextAnchor.MiddleCenter, Color.white);
        Stretch(t.rectTransform, 10, 10);
        return btn;
    }

    InputField MakeInput(Transform parent, string placeholder)
    {
        var go = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = Color.white;

        var text = MakeText(go.transform, "", 46, TextAnchor.MiddleLeft, Color.black);
        text.raycastTarget = false;
        Stretch(text.rectTransform, 24, 10);

        var ph = MakeText(go.transform, placeholder, 46, TextAnchor.MiddleLeft, new Color(0.5f, 0.5f, 0.5f));
        Stretch(ph.rectTransform, 24, 10);

        var input = go.GetComponent<InputField>();
        input.targetGraphic = go.GetComponent<Image>();
        input.textComponent = text;
        input.placeholder = ph;
        return input;
    }

    static void Stretch(RectTransform rt, float px, float py)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(px, py);
        rt.offsetMax = new Vector2(-px, -py);
    }

    static void SetupGroup(HorizontalOrVerticalLayoutGroup g, int space, bool forceExpandHeight = true)
    {
        g.padding = new RectOffset(space, space, space, space);
        g.spacing = space;
        g.childControlWidth = true;
        g.childControlHeight = true;
        g.childForceExpandWidth = true;
        g.childForceExpandHeight = forceExpandHeight;
    }
}
