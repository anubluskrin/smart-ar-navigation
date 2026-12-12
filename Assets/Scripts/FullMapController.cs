using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Denah layar penuh: dibuka dengan mengetuk minimap.
// Geser, cubit untuk zoom, pilih lantai, ikuti pengguna, dan putar denah.
public class FullMapController : MonoBehaviour
{
    [Header("Referensi (kosong = dicari otomatis)")]
    [SerializeField] MapGeometryBuilder map;
    [SerializeField] MinimapController minimap;
    [SerializeField] BuildingAligner aligner;

    [Header("Tampilan")]
    [SerializeField] float startOrtho = 14f;      // setengah tinggi tampilan saat dibuka (m)
    [SerializeField] float minOrtho = 5f;         // zoom terdekat (m)
    [SerializeField] float startYaw = 90f;        // 90 = sayap timur di atas layar

    [Header("Lantai")]
    [SerializeField] float eyeHeight = 1.4f;      // samakan dengan komponen lain
    [SerializeField] float floorHeight = 3f;

    static readonly Color BgColor = new Color(0.04f, 0.06f, 0.09f, 1f);
    static readonly Color BarColor = new Color(0.08f, 0.12f, 0.17f, 0.97f);
    static readonly Color AccentCyan = new Color(0.05f, 0.62f, 0.78f, 1f);
    static readonly Color AccentGreen = new Color(0.08f, 0.68f, 0.42f, 1f);
    static readonly Color AccentRed = new Color(0.78f, 0.24f, 0.26f, 1f);
    static readonly Color ListColor = new Color(0.11f, 0.36f, 0.52f, 1f);

    Camera cam;
    RenderTexture rt;
    GameObject canvasRoot;
    RawImage raw;
    RectTransform rawRt;
    Text infoText;
    Font font;
    readonly List<Image> floorImages = new List<Image>();
    readonly Vector3[] corners = new Vector3[4];

    bool isOpen;
    bool followUser;
    Vector2 center;      // titik tengah tampilan (koordinat gedung: x, z)
    float ortho;
    float yaw;
    float userYaw;

    void Start()
    {
        if (map == null) map = FindAnyObjectByType<MapGeometryBuilder>();
        if (minimap == null) minimap = FindAnyObjectByType<MinimapController>();
        if (aligner == null) aligner = FindAnyObjectByType<BuildingAligner>();
        if (map == null || minimap == null || aligner == null)
        {
            Debug.LogError("FullMapController: MapGeometryBuilder, MinimapController, atau BuildingAligner tidak ditemukan.", this);
            enabled = false;
            return;
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        yaw = startYaw;
        CreateCamera();
        BuildUI();
        minimap.Clicked += Open;
    }

    void OnDestroy()
    {
        if (minimap != null) minimap.Clicked -= Open;
        if (rt != null) { rt.Release(); Destroy(rt); }
    }

    // ------------------------------------------------------------ buka dan tutup

    public void Open()
    {
        if (isOpen || map == null) return;
        isOpen = true;

        minimap.Suspended = true;
        canvasRoot.SetActive(true);
        Canvas.ForceUpdateCanvases();
        EnsureRenderTexture();
        cam.enabled = true;

        map.SetLabelsVisible(true);
        map.SetLabelYaw(yaw);

        TryGetUser(out Vector3 local, out int floor, out bool calibrated);
        followUser = calibrated;
        if (calibrated)
        {
            center = new Vector2(local.x, local.z);
            map.SetFloor(floor);
            ortho = Mathf.Min(startOrtho, FitOrtho());
        }
        else
        {
            Bounds b = map.MapBounds;
            center = new Vector2(b.center.x - map.Origin.x, b.center.z - map.Origin.z);
            ortho = FitOrtho();
        }
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;

        cam.enabled = false;
        canvasRoot.SetActive(false);
        map.SetLabelsVisible(minimap.ShowLabelsInMinimap);
        minimap.Suspended = false;    // minimap kembali mengikuti pengguna
    }

    // ------------------------------------------------------------ per frame

    void Update()
    {
        if (!isOpen) return;

        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Close(); return; }

        HandleInput();
        UpdateView();
    }

    bool InsideMap(Vector2 screenPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rawRt, screenPos, null);
    }

    void HandleInput()
    {
        bool handled = false;

        var ts = Touchscreen.current;
        if (ts != null)
        {
            int count = 0;
            Vector2 p0 = default, p1 = default, d0 = default, d1 = default;
            foreach (var t in ts.touches)
            {
                if (!t.isInProgress) continue;
                if (count == 0) { p0 = t.position.ReadValue(); d0 = t.delta.ReadValue(); }
                else if (count == 1) { p1 = t.position.ReadValue(); d1 = t.delta.ReadValue(); }
                count++;
            }

            if (count >= 2 && InsideMap(p0) && InsideMap(p1))
            {
                float prev = ((p0 - d0) - (p1 - d1)).magnitude;
                float cur = (p0 - p1).magnitude;
                if (prev > 1f && cur > 1f) Zoom(prev / cur);   // jari melebar = perbesar
                Pan((d0 + d1) * 0.5f);
                handled = true;
            }
            else if (count == 1 && InsideMap(p0))
            {
                Pan(d0);
                handled = true;
            }
        }

        if (!handled)
        {
            var m = Mouse.current;
            if (m != null && InsideMap(m.position.ReadValue()))
            {
                if (m.leftButton.isPressed) Pan(m.delta.ReadValue());
                float sc = m.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > 0.01f) Zoom(sc > 0f ? 0.9f : 1.1f);
            }
        }
    }

    void Pan(Vector2 deltaPx)
    {
        if (deltaPx.sqrMagnitude < 0.01f) return;
        followUser = false;

        float mpp = MetersPerPixel();
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 right = q * Vector3.right;
        Vector3 up = q * Vector3.forward;
        Vector3 d = (right * deltaPx.x + up * deltaPx.y) * mpp;
        center -= new Vector2(d.x, d.z);     // peta bergerak mengikuti jari
    }

    void Zoom(float factor)
    {
        ortho = Mathf.Clamp(ortho * factor, minOrtho, Mathf.Max(minOrtho, FitOrtho()));
    }

    float MetersPerPixel()
    {
        rawRt.GetWorldCorners(corners);
        float hpx = Mathf.Max(1f, corners[1].y - corners[0].y);
        return 2f * ortho / hpx;
    }

    // Setengah tinggi tampilan agar seluruh gedung terlihat.
    float FitOrtho()
    {
        Bounds b = map.MapBounds;
        bool swap = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f;
        float vert = swap ? b.size.x : b.size.z;
        float horiz = swap ? b.size.z : b.size.x;
        float aspect = rt != null ? (float)rt.width / rt.height : 0.6f;
        return Mathf.Max(vert * 0.5f, horiz * 0.5f / aspect) * 1.03f;
    }

    void ClampCenter()
    {
        Vector3 o = map.Origin;
        Bounds b = map.MapBounds;
        center.x = Mathf.Clamp(center.x, b.min.x - o.x, b.max.x - o.x);
        center.y = Mathf.Clamp(center.y, b.min.z - o.z, b.max.z - o.z);
    }

    // Posisi pengguna di koordinat gedung, lantainya, dan apakah sudah dikalibrasi.
    void TryGetUser(out Vector3 local, out int floor, out bool calibrated)
    {
        local = default;
        floor = 1;
        var user = Camera.main;
        calibrated = aligner.IsCalibrated && user != null;
        if (!calibrated) return;

        local = aligner.transform.InverseTransformPoint(user.transform.position);
        floor = Mathf.Clamp(Mathf.RoundToInt((local.y - eyeHeight) / floorHeight) + 1, 1, Mathf.Max(1, map.FloorCount));

        Vector3 fwd = aligner.transform.InverseTransformDirection(user.transform.forward);
        if (new Vector2(fwd.x, fwd.z).sqrMagnitude > 0.0004f)
            userYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
    }

    void UpdateView()
    {
        TryGetUser(out Vector3 local, out int userFloor, out bool calibrated);

        if (followUser && calibrated)
        {
            center = new Vector2(local.x, local.z);
            if (map.VisibleFloor != userFloor) map.SetFloor(userFloor);
        }
        ClampCenter();

        Vector3 c = map.GraphToMap(new Vector3(center.x, 0f, center.y), 0f);
        cam.transform.SetPositionAndRotation(c + Vector3.up * 50f, Quaternion.Euler(90f, yaw, 0f));
        cam.orthographicSize = ortho;

        // penanda pengguna (dipakai bersama dengan minimap)
        var marker = minimap.UserMarker;
        if (marker != null)
        {
            bool show = calibrated && map.VisibleFloor == userFloor;
            if (marker.activeSelf != show) marker.SetActive(show);
            if (show)
            {
                marker.transform.position = map.GraphToMap(local, 3f);
                marker.transform.rotation = Quaternion.Euler(0f, userYaw, 0f);
                marker.transform.localScale = Vector3.one * (ortho / 12f);
            }
        }

        // teks info dan warna tombol lantai
        infoText.text = $"Lantai {map.VisibleFloor} (PATT {map.VisibleFloor - 1})\n" +
                        (calibrated ? $"Anda di lantai {userFloor}" : "Belum dikalibrasi");

        for (int i = 0; i < floorImages.Count; i++)
        {
            int f = i + 1;
            floorImages[i].color = f == map.VisibleFloor ? AccentGreen : (calibrated && f == userFloor ? AccentCyan : ListColor);
        }
    }

    // ------------------------------------------------------------ aksi tombol

    void SetViewFloor(int f)
    {
        followUser = false;
        map.SetFloor(f);
    }

    void FollowMe()
    {
        TryGetUser(out Vector3 local, out int floor, out bool calibrated);
        if (!calibrated) return;
        followUser = true;
        center = new Vector2(local.x, local.z);
        map.SetFloor(floor);
    }

    void Rotate()
    {
        yaw = (yaw + 90f) % 360f;
        map.SetLabelYaw(yaw);
        Zoom(1f);    // sesuaikan batas zoom dengan arah baru
    }

    // ------------------------------------------------------------ kamera dan tekstur

    void CreateCamera()
    {
        var go = new GameObject("FullMapCamera");
        cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.depth = -40f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.enabled = false;
    }

    void EnsureRenderTexture()
    {
        rawRt.GetWorldCorners(corners);
        float wpx = Mathf.Max(64f, corners[2].x - corners[0].x);
        float hpx = Mathf.Max(64f, corners[2].y - corners[0].y);
        float s = Mathf.Min(1f, 2048f / Mathf.Max(wpx, hpx));
        int w = Mathf.Max(64, Mathf.RoundToInt(wpx * s));
        int h = Mathf.Max(64, Mathf.RoundToInt(hpx * s));

        if (rt != null && (rt.width != w || rt.height != h))
        {
            rt.Release();
            Destroy(rt);
            rt = null;
        }
        if (rt == null)
        {
            rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
        }
        cam.targetTexture = rt;
        raw.texture = rt;
    }

    // ------------------------------------------------------------ membangun UI

    void BuildUI()
    {
        var canvasGo = new GameObject("FullMapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;                    // di atas UI navigasi
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot = canvasGo;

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

        // latar (menutup seluruh layar dan menahan sentuhan)
        MakePanel(root, "Bg", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, BgColor);

        // gambar denah
        var rawGo = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        rawGo.transform.SetParent(root, false);
        rawRt = rawGo.GetComponent<RectTransform>();
        rawRt.anchorMin = Vector2.zero;
        rawRt.anchorMax = Vector2.one;
        rawRt.offsetMin = new Vector2(20f, 270f);
        rawRt.offsetMax = new Vector2(-20f, -150f);
        raw = rawGo.GetComponent<RawImage>();
        raw.raycastTarget = false;

        // bar atas
        var top = MakePanel(root, "TopBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                            Vector2.zero, new Vector2(0, 140), BarColor);
        infoText = MakeText(top, "", 32, TextAnchor.MiddleLeft, Color.white);
        infoText.fontStyle = FontStyle.Bold;
        infoText.rectTransform.anchorMin = Vector2.zero;
        infoText.rectTransform.anchorMax = Vector2.one;
        infoText.rectTransform.offsetMin = new Vector2(30f, 10f);
        infoText.rectTransform.offsetMax = new Vector2(-260f, -10f);

        var close = MakeButton(top, "Tutup", AccentRed, Close, 34);
        var closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-24f, 0f);
        closeRt.sizeDelta = new Vector2(210f, 96f);

        // bar bawah: tombol lantai dan tombol aksi
        var bottom = MakePanel(root, "BottomBar", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0),
                               Vector2.zero, new Vector2(0, 260), BarColor);
        var vlg = bottom.gameObject.AddComponent<VerticalLayoutGroup>();
        SetupGroup(vlg, 14, false);

        var floorRow = MakeRow(bottom, 100);
        for (int f = 1; f <= Mathf.Max(1, map.FloorCount); f++)
        {
            int floor = f;
            var fb = MakeButton(floorRow, $"Lt {floor}", ListColor, () => SetViewFloor(floor), 36);
            floorImages.Add(fb.GetComponent<Image>());
        }

        var actionRow = MakeRow(bottom, 100);
        MakeButton(actionRow, "Ikuti saya", AccentCyan, FollowMe, 32);
        MakeButton(actionRow, "Putar", ListColor, Rotate, 32);
        MakeButton(actionRow, "−", ListColor, () => Zoom(1f / 0.7f), 44);
        MakeButton(actionRow, "+", ListColor, () => Zoom(0.7f), 44);

        canvasGo.SetActive(false);
    }

    Transform MakeRow(Transform parent, float height)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = height;
        SetupGroup(go.GetComponent<HorizontalLayoutGroup>(), 10);
        return go.transform;
    }

    RectTransform MakePanel(Transform parent, string objName, Vector2 aMin, Vector2 aMax, Vector2 pivot,
                            Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt2 = go.GetComponent<RectTransform>();
        rt2.anchorMin = aMin; rt2.anchorMax = aMax; rt2.pivot = pivot;
        rt2.anchoredPosition = pos; rt2.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return rt2;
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

    Button MakeButton(Transform parent, string label, Color color, UnityAction onClick, int fontSize)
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
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(10f, 8f);
        t.rectTransform.offsetMax = new Vector2(-10f, -8f);
        return btn;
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