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

    static readonly Color BgDark = new Color(0.06f, 0.09f, 0.13f, 0.86f);
    static readonly Color BgCard = new Color(0.08f, 0.12f, 0.17f, 0.94f);
    static readonly Color BorderSoft = new Color(0.22f, 0.82f, 0.90f, 0.35f);
    static readonly Color AccentCyan = new Color(0.05f, 0.62f, 0.78f, 1f);
    static readonly Color AccentGreen = new Color(0.08f, 0.68f, 0.42f, 1f);
    static readonly Color AccentRed = new Color(0.78f, 0.24f, 0.26f, 1f);
    static readonly Color AccentGold = new Color(0.98f, 0.82f, 0.22f, 1f);
    static readonly Color TextMuted = new Color(0.72f, 0.80f, 0.86f, 1f);

    Font font;
    Sprite roundedSprite;
    Text statusText, roomCountText, distanceText, targetTitleText;
    GameObject bottomBar, namePanel, listPanel, hudPanel;
    Image addBtnImg, navBtnImg, graphBtnImg;
    Text addBtnText, navBtnText, graphBtnText;
    InputField nameInput;
    Transform listContent;
    ARPlaneManager planeManager;

    Mode mode = Mode.None;
    bool guiding;
    Vector3 pendingPoint;

    // Lantai acuan (perkiraan): tinggi lantai tempat aplikasi pertama kali mendeteksi bidang.
    const float EyeHeight = 1.4f;    // perkiraan tinggi kamera dari lantai (m)
    const float FloorHeight = 3.0f;  // perkiraan tinggi antar lantai (m)
    float baseFloorY;
    bool baseFloorSet;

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
        roundedSprite = CreateRoundedSprite(64, 18);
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
        RoomManager.Instance.OnRoomsChanged += OnRoomsUpdated;
        OnRoomsUpdated();
        SetMode(Mode.None);
    }

    void OnDestroy()
    {
        blockers.Clear();
        if (PlacementController.Instance != null)
            PlacementController.Instance.OnFloorPointPicked -= OnFloorPicked;
        if (RoomManager.Instance != null)
            RoomManager.Instance.OnRoomsChanged -= OnRoomsUpdated;
    }

    void Update()
    
    {
        CaptureBaseFloor();
        if (guiding)
        {
            var g = GuidanceController.Instance;
            if (g == null) return;
            if (targetTitleText != null)
                targetTitleText.text = g.Arrived ? "TUJUAN TERCAPAI" : "MENUJU: " + g.TargetName.ToUpperInvariant();
            distanceText.text = g.Arrived ? "TIBA!" : g.Distance.ToString("0.0") + " m";
            distanceText.color = g.Arrived ? AccentGreen : AccentGold;
            statusText.text = g.Arrived
                ? "Anda sudah sampai di " + g.TargetName
                : !string.IsNullOrEmpty(g.NextWaypointLabel)
                    ? "Ikuti panah menuju " + g.NextWaypointLabel
                    : "Ikuti garis biru di lantai menuju " + g.TargetName;
            if (!g.Arrived && !g.SameFloor)
            {
                statusText.text = g.HeightDifference > 0f
                    ? "Ruangan ini ada di lantai atas. Cari tangga naik."
                    : "Ruangan ini ada di lantai bawah. Cari tangga turun.";
            }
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
                    ? FloorLabel(pendingPoint.y) + " - masukkan nama lalu tekan Simpan"
                    : "Ketuk area lantai di depan pintu ruangan";
                break;
            case Mode.Navigate:
                statusText.text = "Pilih ruangan tujuan dari daftar di bawah";
                break;
            default:
                statusText.text = "Pilih Tambah Ruangan atau Navigasi";
                break;
        }
    }

    void CaptureBaseFloor()
    {
        if (baseFloorSet) return;
        if (planeManager == null || planeManager.trackables.count == 0) return;
        var cam = Camera.main;
        if (cam == null) return;
        baseFloorY = cam.transform.position.y - EyeHeight;
        baseFloorSet = true;
    }

    // 1 = lantai acuan, 2 = satu lantai di atasnya, 0 = satu lantai di bawahnya, dst.
    int FloorIndexOf(float y)
    {
        return Mathf.RoundToInt((y - baseFloorY) / FloorHeight) + 1;
    }

    string FloorLabel(float y)
    {
        float dy = y - baseFloorY;
        return "Lantai " + FloorIndexOf(y) + " (" + (dy >= 0f ? "+" : "") + dy.ToString("0.0") + " m)";
    }

    void OnRoomsUpdated()
    {
        if (roomCountText != null && RoomManager.Instance != null)
            roomCountText.text = RoomManager.Instance.Rooms.Count + " Ruangan";
        RebuildList();
    }

    void SetMode(Mode m)
    {
        mode = m;
        if (PlacementController.Instance != null)
            PlacementController.Instance.AddModeActive = (m == Mode.Add);
        namePanel.SetActive(false);
        listPanel.SetActive(m == Mode.Navigate);
        if (m == Mode.Navigate) RebuildList();

        if (addBtnImg != null)
            addBtnImg.color = (m == Mode.Add) ? new Color(0.12f, 0.82f, 0.50f, 1f) : AccentGreen;
        if (navBtnImg != null)
            navBtnImg.color = (m == Mode.Navigate) ? new Color(0.12f, 0.76f, 0.94f, 1f) : AccentCyan;
        if (addBtnText != null)
            addBtnText.text = (m == Mode.Add) ? "Ketuk Lantai..." : "+ Tambah";
        if (navBtnText != null)
            navBtnText.text = (m == Mode.Navigate) ? "Tutup Daftar" : "Navigasi";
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
            statusText.text = "Nama ruangan sudah dipakai, gunakan nama lain";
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

    void OnLoadOrAlignPattimura()
    {
        var rm = RoomManager.Instance;
        if (rm == null) return;

        int estFloor = 1;
        if (Camera.main != null && baseFloorSet)
            estFloor = Mathf.Clamp(FloorIndexOf(Camera.main.transform.position.y - EyeHeight), 1, 4);

        if (!rm.IsGraphLoaded)
        {
            rm.LoadBuildingGraph("pattimura_graph.json", estFloor, (ok, msg) =>
            {
                if (statusText != null) statusText.text = msg;
                if (ok && graphBtnText != null) graphBtnText.text = "Kalibrasi";
                if (ok) SetMode(Mode.Navigate);
            });
        }
        else
        {
            rm.AlignBuildingToCamera(estFloor);
            if (statusText != null) statusText.text = "Lobi Lt." + estFloor + " diselaraskan ke posisi Anda";
        }
    }

    void RebuildList()
    {
        if (listContent == null || RoomManager.Instance == null) return;
        foreach (Transform child in listContent) Destroy(child.gameObject);

        var rooms = RoomManager.Instance.Rooms;
        if (rooms.Count == 0)
        {
            var empty = MakeText(listContent, "Belum ada ruangan.\nTekan \"+ Tambah Ruangan\" lalu ketuk lantai.",
                                 34, TextAnchor.MiddleCenter, TextMuted);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 160;
            return;
        }

        foreach (var room in rooms)
        {
            var r = room;
            string flLabel = !string.IsNullOrEmpty(r.NodeId)
                ? (r.Floor == 1 ? "GF" : "Patt " + (r.Floor - 1))
                : "Lt " + FloorIndexOf(r.Position.y);
            var btn = MakeButton(listContent, "→  " + r.Name + "   •   " + flLabel, new Color(0.11f, 0.36f, 0.52f, 1f), () => StartGuidance(r));
            btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 112;
        }
    }

    void EnsureEventSystem()
    {
        var existing = FindAnyObjectByType<EventSystem>();
        if (existing != null)
        {
            if (existing.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() != null ||
                (existing.GetComponent<BaseInputModule>() != null && existing.GetComponent<StandaloneInputModule>() == null))
                return;

            var oldModule = existing.GetComponent<StandaloneInputModule>();
            if (oldModule != null) Destroy(oldModule);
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

        // SafeArea container agar tidak menabrak punch-hole kamera atau navigation bar
        var safeGo = new GameObject("SafeArea", typeof(RectTransform));
        safeGo.transform.SetParent(canvasGo.transform, false);
        var safeRt = safeGo.GetComponent<RectTransform>();
        Rect sa = Screen.safeArea;
        float w = Mathf.Max(1f, Screen.width);
        float h = Mathf.Max(1f, Screen.height);
        safeRt.anchorMin = new Vector2(sa.x / w, sa.y / h);
        safeRt.anchorMax = new Vector2((sa.x + sa.width) / w, (sa.y + sa.height) / h);
        safeRt.offsetMin = Vector2.zero;
        safeRt.offsetMax = Vector2.zero;
        Transform root = safeGo.transform;

        // Top floating status card
        var top = MakeCard(root, "TopBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                           new Vector2(0, -24), new Vector2(-56, 178), BgDark, BorderSoft);
        var headerRow = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        headerRow.transform.SetParent(top, false);
        var hrt = headerRow.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(1, 1);
        hrt.pivot = new Vector2(0.5f, 1);
        hrt.anchoredPosition = new Vector2(0, -18);
        hrt.sizeDelta = new Vector2(-48, 44);
        var titleTxt = MakeText(headerRow.transform, "SMART AR NAVIGATION", 26, TextAnchor.MiddleLeft,
                                new Color(0.30f, 0.88f, 0.96f, 1f), true);
        titleTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        roomCountText = MakeText(headerRow.transform, "0 Ruangan", 26, TextAnchor.MiddleRight, TextMuted, true);
        roomCountText.gameObject.AddComponent<LayoutElement>().preferredWidth = 220f;

        statusText = MakeText(top, "", 35, TextAnchor.MiddleLeft, Color.white);
        statusText.rectTransform.anchorMin = new Vector2(0, 0);
        statusText.rectTransform.anchorMax = new Vector2(1, 1);
        statusText.rectTransform.offsetMin = new Vector2(24, 14);
        statusText.rectTransform.offsetMax = new Vector2(-24, -64);

        // Bottom floating dock
        var bottom = MakeCard(root, "BottomBar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                              new Vector2(0, 28), new Vector2(-56, 172), BgDark, BorderSoft);
        bottomBar = bottom.gameObject;
        var row = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
        SetupGroup(row, 22);
        var addBtn = MakeButton(bottom, "+ Tambah", AccentGreen,
                                () => SetMode(mode == Mode.Add ? Mode.None : Mode.Add), out addBtnText);
        addBtnImg = addBtn.GetComponent<Image>();
        var navBtn = MakeButton(bottom, "Navigasi", AccentCyan,
                                () => SetMode(mode == Mode.Navigate ? Mode.None : Mode.Navigate), out navBtnText);
        navBtnImg = navBtn.GetComponent<Image>();
        var graphBtn = MakeButton(bottom, "Pattimura", new Color(0.45f, 0.32f, 0.78f, 1f),
                                  OnLoadOrAlignPattimura, out graphBtnText);
        graphBtnImg = graphBtn.GetComponent<Image>();

        // Scrollable room list panel
        var list = MakeCard(root, "ListPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                            new Vector2(0, 220), new Vector2(-56, 620), BgCard, BorderSoft);
        listPanel = list.gameObject;
        var listHeader = MakeText(list, "PILIH RUANGAN TUJUAN", 30, TextAnchor.MiddleLeft,
                                  new Color(0.30f, 0.88f, 0.96f, 1f), true);
        listHeader.rectTransform.anchorMin = new Vector2(0, 1);
        listHeader.rectTransform.anchorMax = new Vector2(1, 1);
        listHeader.rectTransform.pivot = new Vector2(0.5f, 1);
        listHeader.rectTransform.anchoredPosition = new Vector2(0, -18);
        listHeader.rectTransform.sizeDelta = new Vector2(-48, 52);

        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
        scrollGo.transform.SetParent(list, false);
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero; scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(20, 20);
        scrollRt.offsetMax = new Vector2(-20, -76);

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(scrollRt, false);
        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0, 1); contentRt.anchorMax = new Vector2(1, 1);
        contentRt.pivot = new Vector2(0.5f, 1);
        contentRt.sizeDelta = Vector2.zero;
        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 16;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = scrollGo.GetComponent<ScrollRect>();
        sr.content = contentRt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        listContent = contentRt;

        // Centered room naming modal
        var name = MakeCard(root, "NamePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                            Vector2.zero, new Vector2(920, 480), BgCard, BorderSoft);
        namePanel = name.gameObject;
        var nameLayout = name.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(nameLayout, 28, forceExpandHeight: false);
        var nameTitle = MakeText(name, "Beri Nama Ruangan", 40, TextAnchor.MiddleCenter, Color.white, true);
        nameTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
        nameInput = MakeInput(name, "mis. Kamar 3 / Dapur");
        nameInput.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
        var btnRow = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        btnRow.transform.SetParent(name, false);
        btnRow.GetComponent<LayoutElement>().preferredHeight = 120;
        SetupGroup(btnRow.GetComponent<HorizontalLayoutGroup>(), 16);
        MakeButton(btnRow.transform, "Simpan", AccentGreen, SaveRoom);
        MakeButton(btnRow.transform, "Batal", AccentRed, CancelRoom);

        // Navigation HUD card
        var hud = MakeCard(root, "HudPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                           new Vector2(0, 28), new Vector2(-56, 260), BgCard, BorderSoft);
        hudPanel = hud.gameObject;
        var hudLayout = hud.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(hudLayout, 20, forceExpandHeight: false);
        targetTitleText = MakeText(hud, "MENUJU TUJUAN", 26, TextAnchor.MiddleCenter,
                                   new Color(0.30f, 0.88f, 0.96f, 1f), true);
        targetTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
        distanceText = MakeText(hud, "0.0 m", 56, TextAnchor.MiddleCenter, AccentGold, true);
        distanceText.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;
        var stop = MakeButton(hud, "Berhenti Navigasi", AccentRed, StopGuidance);
        stop.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
    }

    RectTransform MakeCard(Transform parent, string objName, Vector2 aMin, Vector2 aMax, Vector2 pivot,
                           Vector2 pos, Vector2 size, Color color, Color borderColor)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        var outline = go.GetComponent<Outline>();
        outline.effectColor = borderColor;
        outline.effectDistance = new Vector2(2f, -2f);
        blockers.Add(rt);
        return rt;
    }

    Text MakeText(Transform parent, string content, int size, TextAnchor anchor, Color color, bool bold = false)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = anchor;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick)
    {
        return MakeButton(parent, label, color, onClick, out _);
    }

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick, out Text labelText)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        labelText = MakeText(go.transform, label, 36, TextAnchor.MiddleCenter, Color.white, true);
        Stretch(labelText.rectTransform, 14, 10);
        return btn;
    }

    InputField MakeInput(Transform parent, string placeholder)
    {
        var go = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        img.color = new Color(0.95f, 0.97f, 0.99f, 1f);

        var text = MakeText(go.transform, "", 40, TextAnchor.MiddleLeft, new Color(0.08f, 0.10f, 0.14f, 1f));
        text.raycastTarget = false;
        Stretch(text.rectTransform, 28, 10);

        var ph = MakeText(go.transform, placeholder, 38, TextAnchor.MiddleLeft, new Color(0.45f, 0.50f, 0.56f, 1f));
        Stretch(ph.rectTransform, 28, 10);

        var input = go.GetComponent<InputField>();
        input.targetGraphic = img;
        input.textComponent = text;
        input.placeholder = ph;
        return input;
    }

    static Sprite CreateRoundedSprite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x - (size - r - 0.5f)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y - (size - r - 0.5f)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(r - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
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
