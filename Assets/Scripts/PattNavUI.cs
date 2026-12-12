using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// UI navigasi gedung: kalibrasi (pilih lantai + titik), pilih tujuan, mulai/hentikan panduan rute.
public class PattNavUI : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] TextAsset graphJson;
    [SerializeField] BuildingAligner aligner;
    [SerializeField] RouteGuide guide;

    [Header("Lantai")]
    [SerializeField] float eyeHeight = 1.4f;          // samakan dengan BuildingAligner dan RouteGuide
    [SerializeField] float sameFloorTolerance = 1.5f;

    struct Preset
    {
        public string label;
        public string nodeSuffix;   // tanpa awalan lantai; awalan "L{lantai}_" ditambahkan saat kalibrasi
        public Vector3 facing;
        public Preset(string label, string nodeSuffix, Vector3 facing)
        {
            this.label = label; this.nodeSuffix = nodeSuffix; this.facing = facing;
        }
    }

    static readonly Preset[] Presets =
    {
        new Preset("Lobi: tengah empat pilar, hadap dinding lift", "LB_C", new Vector3(0f, 0f, 1f)),
        new Preset("Ujung sayap Timur 1 (lorong sisi lift), hadap lobi", "T1_END", new Vector3(-1f, 0f, 0f)),
        new Preset("Ujung sayap Timur 2 (lorong sisi tangga utama), hadap lobi", "T2_END", new Vector3(-1f, 0f, 0f)),
        new Preset("Ujung sayap Barat 1 (lorong sisi lift), hadap lobi", "B1_END", new Vector3(1f, 0f, 0f)),
        new Preset("Ujung sayap Barat 2 (lorong sisi tangga utama), hadap lobi", "B2_END", new Vector3(1f, 0f, 0f)),
    };

    static readonly Color BgDark = new Color(0.06f, 0.09f, 0.13f, 0.88f);
    static readonly Color BgCard = new Color(0.08f, 0.12f, 0.17f, 0.95f);
    static readonly Color AccentCyan = new Color(0.05f, 0.62f, 0.78f, 1f);
    static readonly Color AccentGreen = new Color(0.08f, 0.68f, 0.42f, 1f);
    static readonly Color AccentRed = new Color(0.78f, 0.24f, 0.26f, 1f);
    static readonly Color ListColor = new Color(0.11f, 0.36f, 0.52f, 1f);
    static readonly Color TextMuted = new Color(0.72f, 0.80f, 0.86f, 1f);

    CampusData data;
    int maxFloor = 1;
    int calibFloor = 1;          // lantai yang dipilih di panel kalibrasi
    int calibratedFloor = 1;     // lantai saat kalibrasi terakhir yang berhasil
    bool calibrated;
    bool accessibleOnly;
    string flash;
    float flashUntil;

    Font font;
    Text statusText, accessText, floorInfoText;
    Button stopBtn;
    GameObject calibPanel, destPanel;
    InputField filterInput;
    RectTransform destContent;
    readonly List<Image> floorButtons = new List<Image>();

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (aligner == null) aligner = FindAnyObjectByType<BuildingAligner>();
        if (guide == null) guide = FindAnyObjectByType<RouteGuide>();

        if (graphJson != null) data = JsonUtility.FromJson<CampusData>(graphJson.text);
        if (data == null || data.locations == null || data.nodes == null)
        {
            Debug.LogError("PattNavUI: data graf belum bisa dimuat (cek kolom Graph Json).", this);
            enabled = false;
            return;
        }

        foreach (var n in data.nodes)
            if (n != null && n.floor > maxFloor) maxFloor = n.floor;

        EnsureEventSystem();
        BuildUI();
    }

    void Update()
    {
        bool active = guide != null && guide.Active;
        if (stopBtn != null && stopBtn.gameObject.activeSelf != active) stopBtn.gameObject.SetActive(active);

        string s;
        if (Time.time < flashUntil && !string.IsNullOrEmpty(flash)) s = flash;
        else if (active)
            s = guide.Status + (guide.OnRouteFloor && !guide.Arrived ? $"\nSisa {guide.RemainingMeters:0} m" : "");
        else if (!calibrated) s = "Belum dikalibrasi.\nTekan Kalibrasi, pilih lantai tempatmu berdiri.";
        else s = $"Terkalibrasi di lantai {calibratedFloor} (PATT {calibratedFloor - 1}).\nTekan Tujuan untuk memilih ruangan.";
        statusText.text = s;
    }

    // ------------------------------------------------------------ aksi

    void Flash(string message, float seconds = 3f)
    {
        flash = message;
        flashUntil = Time.time + seconds;
    }

    void CloseAll()
    {
        calibPanel.SetActive(false);
        destPanel.SetActive(false);
    }

    void OpenPanel(GameObject p)
    {
        CloseAll();
        p.SetActive(true);
    }

    void OpenDestinations()
    {
        if (!calibrated) { Flash("Kalibrasi dulu sebelum memilih tujuan."); return; }
        filterInput.text = "";
        RebuildDestinations();
        OpenPanel(destPanel);
    }

    void SetCalibFloor(int f)
    {
        calibFloor = Mathf.Clamp(f, 1, maxFloor);
        for (int i = 0; i < floorButtons.Count; i++)
            floorButtons[i].color = (i + 1 == calibFloor) ? AccentGreen : ListColor;
        if (floorInfoText != null)
            floorInfoText.text = $"Saya berdiri di lantai {calibFloor} (PATT {calibFloor - 1})";
    }

    void Calibrate(Preset p)
    {
        if (aligner == null) { Flash("BuildingAligner belum terpasang."); CloseAll(); return; }

        string nodeId = $"L{calibFloor}_{p.nodeSuffix}";
        bool ok = aligner.Calibrate(Camera.main, nodeId, p.facing);
        if (ok)
        {
            calibrated = true;
            calibratedFloor = calibFloor;
            Flash($"Terkalibrasi di lantai {calibFloor}: {p.label}");
        }
        else Flash("Kalibrasi gagal. Arahkan kamera mendatar lalu coba lagi.");
        CloseAll();
    }

    void ToggleAccess()
    {
        accessibleOnly = !accessibleOnly;
        accessText.text = "Ramah akses: " + (accessibleOnly ? "hidup" : "mati");
    }

    void ChooseDestination(LocationData loc)
    {
        if (guide == null) { Flash("RouteGuide belum terpasang."); return; }

        string startId = NearestNode();
        if (startId == null) { Flash("Posisimu di luar jangkauan graf. Kalibrasi ulang."); CloseAll(); return; }

        bool ok = guide.StartRoute(startId, loc.id, accessibleOnly);
        Flash(ok ? "Menuju " + loc.name : guide.Status);
        CloseAll();
    }

    void StopRoute()
    {
        if (guide != null) guide.StopRoute();
        Flash("Rute dihentikan.", 2f);
    }

    // Titik graf terdekat dengan posisi pengguna di lantainya.
    string NearestNode()
    {
        var cam = Camera.main;
        if (cam == null || aligner == null) return null;

        Vector3 p = cam.transform.position;
        Vector3 floorWorld = new Vector3(p.x, p.y - eyeHeight, p.z);
        Vector3 local = aligner.transform.InverseTransformPoint(floorWorld);

        string best = null;
        float bestD = float.MaxValue;
        foreach (var n in data.nodes)
        {
            if (n == null) continue;
            if (Mathf.Abs(n.local.y - local.y) > sameFloorTolerance) continue;
            if (n.type == "STAIRS" || n.type == "LIFT") continue;

            float d = Vector2.Distance(new Vector2(n.local.x, n.local.z), new Vector2(local.x, local.z));
            if (d < bestD) { bestD = d; best = n.id; }
        }
        return best;
    }

    void RebuildDestinations()
    {
        if (destContent == null) return;
        foreach (Transform c in destContent) Destroy(c.gameObject);

        string f = filterInput != null ? filterInput.text.Trim() : "";
        var list = new List<LocationData>();
        foreach (var l in data.locations)
        {
            if (l == null) continue;
            if (f.Length == 0 || l.name.IndexOf(f, System.StringComparison.OrdinalIgnoreCase) >= 0) list.Add(l);
        }
        list.Sort((a, b) => a.floor != b.floor
            ? a.floor.CompareTo(b.floor)
            : string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));

        if (list.Count == 0)
        {
            var empty = MakeText(destContent, "Ruangan tidak ditemukan.", 34, TextAnchor.MiddleCenter, TextMuted);
            empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
            return;
        }

        foreach (var l in list)
        {
            var loc = l;
            var btn = MakeButton(destContent, $"{loc.name}   •   Lt {loc.floor}", ListColor, () => ChooseDestination(loc), 32);
            btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 112;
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

            var old = existing.GetComponent<StandaloneInputModule>();
            if (old != null) Destroy(old);
            existing.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            return;
        }
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("NavCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        var safeGo = new GameObject("SafeArea", typeof(RectTransform));
        safeGo.transform.SetParent(canvasGo.transform, false);
        var safeRt = safeGo.GetComponent<RectTransform>();
        Rect sa = Screen.safeArea;
        float w = Mathf.Max(1f, Screen.width), h = Mathf.Max(1f, Screen.height);
        safeRt.anchorMin = new Vector2(sa.x / w, sa.y / h);
        safeRt.anchorMax = new Vector2((sa.x + sa.width) / w, (sa.y + sa.height) / h);
        safeRt.offsetMin = Vector2.zero;
        safeRt.offsetMax = Vector2.zero;
        Transform root = safeGo.transform;

        // kartu status (atas)
        var top = MakePanel(root, "TopCard", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                            new Vector2(0, -24), new Vector2(-56, 210), BgDark);
        statusText = MakeText(top, "", 36, TextAnchor.MiddleLeft, Color.white);
        Stretch(statusText.rectTransform, 28, 14);

        // bar tombol (bawah)
        var bar = MakePanel(root, "BottomBar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                            new Vector2(0, 28), new Vector2(-56, 170), BgDark);
        SetupGroup(bar.gameObject.AddComponent<HorizontalLayoutGroup>(), 20);
        MakeButton(bar, "Kalibrasi", AccentCyan, () => OpenPanel(calibPanel));
        MakeButton(bar, "Tujuan", AccentGreen, OpenDestinations);
        stopBtn = MakeButton(bar, "Berhenti", AccentRed, StopRoute);
        stopBtn.gameObject.SetActive(false);

        // panel kalibrasi
        var cal = MakePanel(root, "CalibPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                            new Vector2(0, 220), new Vector2(-56, 1330), BgCard);
        calibPanel = cal.gameObject;
        SetupGroup(cal.gameObject.AddComponent<VerticalLayoutGroup>(), 18, false);

        var calInfo = MakeText(cal, "1) Pilih lantai tempatmu berdiri.\n2) Berdiri di titik di bawah, hadap sesuai petunjuk, lalu tekan titik itu.",
                               30, TextAnchor.MiddleLeft, TextMuted);
        calInfo.gameObject.AddComponent<LayoutElement>().preferredHeight = 130;

        floorInfoText = MakeText(cal, "", 34, TextAnchor.MiddleLeft, Color.white);
        floorInfoText.fontStyle = FontStyle.Bold;
        floorInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 60;

        var floorRow = new GameObject("FloorRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        floorRow.transform.SetParent(cal, false);
        floorRow.GetComponent<LayoutElement>().preferredHeight = 100;
        SetupGroup(floorRow.GetComponent<HorizontalLayoutGroup>(), 10);
        for (int f = 1; f <= maxFloor; f++)
        {
            int floor = f;
            var fb = MakeButton(floorRow.transform, $"Lt {floor}", ListColor, () => SetCalibFloor(floor), 34);
            floorButtons.Add(fb.GetComponent<Image>());
        }
        SetCalibFloor(calibFloor);

        foreach (var p in Presets)
        {
            var preset = p;
            var b = MakeButton(cal, preset.label, ListColor, () => Calibrate(preset), 30);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
        }
        var calClose = MakeButton(cal, "Tutup", AccentRed, CloseAll, 32);
        calClose.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
        calibPanel.SetActive(false);

        // panel tujuan
        var dst = MakePanel(root, "DestPanel", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                            new Vector2(0, 220), new Vector2(-56, 1150), BgCard);
        destPanel = dst.gameObject;
        SetupGroup(dst.gameObject.AddComponent<VerticalLayoutGroup>(), 18, false);

        var headerRow = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        headerRow.transform.SetParent(dst, false);
        headerRow.GetComponent<LayoutElement>().preferredHeight = 100;
        SetupGroup(headerRow.GetComponent<HorizontalLayoutGroup>(), 12);
        var accBtn = MakeButton(headerRow.transform, "Ramah akses: mati", new Color(0.3f, 0.3f, 0.35f, 1f), ToggleAccess, 30);
        accessText = accBtn.GetComponentInChildren<Text>();
        MakeButton(headerRow.transform, "Tutup", AccentRed, CloseAll, 30);

        filterInput = MakeInput(dst, "Cari ruangan...");
        filterInput.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;
        filterInput.onValueChanged.AddListener(_ => RebuildDestinations());

        var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D), typeof(LayoutElement));
        scrollGo.transform.SetParent(dst, false);
        scrollGo.GetComponent<LayoutElement>().flexibleHeight = 1f;
        scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var scrollRt = scrollGo.GetComponent<RectTransform>();

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(scrollRt, false);
        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0, 1);
        contentRt.anchorMax = new Vector2(1, 1);
        contentRt.pivot = new Vector2(0.5f, 1);
        contentRt.sizeDelta = Vector2.zero;
        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14;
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
        sr.scrollSensitivity = 30f;
        destContent = contentRt;

        destPanel.SetActive(false);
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

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick, int fontSize = 36)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        var t = MakeText(go.transform, label, fontSize, TextAnchor.MiddleCenter, Color.white);
        t.fontStyle = FontStyle.Bold;
        Stretch(t.rectTransform, 14, 10);
        return btn;
    }

    InputField MakeInput(Transform parent, string placeholder)
    {
        var go = new GameObject("Input", typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.95f, 0.97f, 0.99f, 1f);

        var text = MakeText(go.transform, "", 38, TextAnchor.MiddleLeft, new Color(0.08f, 0.10f, 0.14f, 1f));
        Stretch(text.rectTransform, 28, 10);
        var ph = MakeText(go.transform, placeholder, 36, TextAnchor.MiddleLeft, new Color(0.45f, 0.50f, 0.56f, 1f));
        Stretch(ph.rectTransform, 28, 10);

        var input = go.GetComponent<InputField>();
        input.targetGraphic = img;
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