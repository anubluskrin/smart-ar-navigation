using UnityEngine;
using UnityEngine.UI;

// Minimap: kamera ortografik melihat denah dari atas dan hasilnya ditampilkan
// sebagai lingkaran di pojok kiri bawah. Panah menunjukkan posisi dan arah pengguna.
public class MinimapController : MonoBehaviour
{
    [Header("Referensi (kosong = dicari otomatis)")]
    [SerializeField] MapGeometryBuilder map;
    [SerializeField] BuildingAligner aligner;

    [Header("Tampilan")]
    [SerializeField] int textureSize = 512;
    [SerializeField] float viewRadius = 12f;        // jari-jari yang terlihat (m)
    [SerializeField] bool headingUp = true;         // denah berputar mengikuti arah hadap
    [SerializeField] bool followUserFloor = true;   // lantai denah mengikuti lantai pengguna
    [SerializeField] bool showLabelsInMinimap = false;
    [SerializeField] float markerScale = 1f;

    [Header("Posisi di layar (acuan 1080 x 1920)")]
    [SerializeField] float size = 340f;
    [SerializeField] float margin = 30f;
    [SerializeField] float bottomOffset = 230f;     // di atas bar tombol navigasi

    [Header("Lantai")]
    [SerializeField] float eyeHeight = 1.4f;        // samakan dengan komponen lain
    [SerializeField] float floorHeight = 3f;

    Camera mapCam;
    RenderTexture rt;
    GameObject marker;
    Text badge, hint;
    Font font;
    float lastYaw;
    public bool Suspended { get; set; }
    public bool ShowLabelsInMinimap => showLabelsInMinimap;
    public GameObject UserMarker => marker;
    public event System.Action Clicked;

    void Start()
    {
        if (map == null) map = FindAnyObjectByType<MapGeometryBuilder>();
        if (aligner == null) aligner = FindAnyObjectByType<BuildingAligner>();
        if (map == null || aligner == null)
        {
            Debug.LogError("MinimapController: MapGeometryBuilder atau BuildingAligner tidak ditemukan.", this);
            enabled = false;
            return;
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CreateCamera();
        CreateMarker();
        BuildUI();
        map.SetLabelsVisible(showLabelsInMinimap);
    }

    void OnDestroy()
    {
        if (rt != null) { rt.Release(); Destroy(rt); }
    }

    void LateUpdate()
    {
        if (mapCam == null || Suspended) return;

        var user = Camera.main;
        bool ready = aligner.IsCalibrated && user != null;
        if (marker.activeSelf != ready) marker.SetActive(ready);
        if (hint.gameObject.activeSelf == ready) hint.gameObject.SetActive(!ready);

        if (!ready)
        {
            // sebelum kalibrasi: tampilkan tengah lobi, arah utara di atas
            Vector3 c = map.GraphToMap(new Vector3(-2.63f, 0f, 2.53f), 0f);
            mapCam.transform.SetPositionAndRotation(c + Vector3.up * 50f, Quaternion.Euler(90f, 0f, 0f));
            badge.text = "Lt " + map.VisibleFloor;
            return;
        }

        // posisi dan arah pengguna dalam koordinat gedung
        Vector3 local = aligner.transform.InverseTransformPoint(user.transform.position);
        Vector3 fwd = aligner.transform.InverseTransformDirection(user.transform.forward);
        if (new Vector2(fwd.x, fwd.z).sqrMagnitude > 0.0004f)
            lastYaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;

        // lantai pengguna
        int floor = Mathf.Clamp(Mathf.RoundToInt((local.y - eyeHeight) / floorHeight) + 1, 1, Mathf.Max(1, map.FloorCount));
        if (followUserFloor && map.VisibleFloor != floor) map.SetFloor(floor);

        // penanda pengguna
        marker.transform.position = map.GraphToMap(local, 3f);
        marker.transform.rotation = Quaternion.Euler(0f, lastYaw, 0f);
        marker.transform.localScale = Vector3.one * markerScale;

        // kamera denah mengikuti pengguna
        Vector3 center = map.GraphToMap(local, 0f);
        mapCam.transform.position = center + Vector3.up * 50f;
        mapCam.transform.rotation = headingUp ? Quaternion.Euler(90f, lastYaw, 0f) : Quaternion.Euler(90f, 0f, 0f);

        badge.text = "Lt " + map.VisibleFloor;
    }

    // ------------------------------------------------------------ kamera dan penanda

    void CreateCamera()
    {
        rt = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;

        var go = new GameObject("MinimapCamera");
        mapCam = go.AddComponent<Camera>();
        mapCam.orthographic = true;
        mapCam.orthographicSize = viewRadius;
        mapCam.clearFlags = CameraClearFlags.SolidColor;
        mapCam.backgroundColor = new Color(0.05f, 0.07f, 0.10f);
        mapCam.nearClipPlane = 0.1f;
        mapCam.farClipPlane = 200f;
        mapCam.depth = -50f;
        mapCam.allowHDR = false;
        mapCam.allowMSAA = false;
        mapCam.targetTexture = rt;
    }

    void CreateMarker()
    {
        marker = new GameObject("MinimapUserMarker");

        var dark = new Color(0.05f, 0.07f, 0.10f);
        var gold = new Color(1f, 0.85f, 0.10f);
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(0f, 0f, 1.9f), new Vector3(1.25f, 0f, -1.25f), new Vector3(-1.25f, 0f, -1.25f),      // garis luar
            new Vector3(0f, 0.05f, 1.5f), new Vector3(0.9f, 0.05f, -0.9f), new Vector3(-0.9f, 0.05f, -0.9f)  // isi
        };
        mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
        mesh.colors = new[] { dark, dark, dark, gold, gold, gold };
        mesh.RecalculateBounds();

        marker.AddComponent<MeshFilter>().sharedMesh = mesh;
        marker.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        marker.SetActive(false);
    }

    // ------------------------------------------------------------ UI

    void BuildUI()
    {
        var canvasGo = new GameObject("MinimapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;                     // di bawah UI navigasi (100) agar panel menutupinya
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

        Sprite circle = CreateCircleSprite(128);

        // cincin tepi
        var ring = new GameObject("Ring", typeof(RectTransform), typeof(Image));
        ring.transform.SetParent(safeGo.transform, false);
        var ringRt = ring.GetComponent<RectTransform>();
        ringRt.anchorMin = ringRt.anchorMax = Vector2.zero;
        ringRt.pivot = Vector2.zero;
        ringRt.anchoredPosition = new Vector2(margin, bottomOffset);
        ringRt.sizeDelta = new Vector2(size, size);
        var ringImg = ring.GetComponent<Image>();
        ringImg.sprite = circle;
        ringImg.color = new Color(0.30f, 0.88f, 0.96f, 0.95f);
        ringImg.raycastTarget = true;
        var ringBtn = ring.AddComponent<Button>();
        ringBtn.targetGraphic = ringImg;
        ringBtn.onClick.AddListener(() => Clicked?.Invoke());

        // topeng lingkaran
        var maskGo = new GameObject("Mask", typeof(RectTransform), typeof(Image), typeof(Mask));
        maskGo.transform.SetParent(ring.transform, false);
        Stretch(maskGo.GetComponent<RectTransform>(), 6f);
        var maskImg = maskGo.GetComponent<Image>();
        maskImg.sprite = circle;
        maskImg.color = Color.white;
        maskImg.raycastTarget = false;
        maskGo.GetComponent<Mask>().showMaskGraphic = false;

        // gambar denah dari kamera
        var rawGo = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        rawGo.transform.SetParent(maskGo.transform, false);
        Stretch(rawGo.GetComponent<RectTransform>(), 0f);
        var raw = rawGo.GetComponent<RawImage>();
        raw.texture = rt;
        raw.raycastTarget = false;

        // lencana lantai
        badge = MakeText(maskGo.transform, "Lt 1", 34, TextAnchor.LowerCenter);
        badge.fontStyle = FontStyle.Bold;
        var badgeRt = badge.rectTransform;
        badgeRt.anchorMin = new Vector2(0f, 0f);
        badgeRt.anchorMax = new Vector2(1f, 0f);
        badgeRt.pivot = new Vector2(0.5f, 0f);
        badgeRt.anchoredPosition = new Vector2(0f, 14f);
        badgeRt.sizeDelta = new Vector2(0f, 50f);

        // petunjuk sebelum kalibrasi
        hint = MakeText(maskGo.transform, "Belum dikalibrasi", 28, TextAnchor.MiddleCenter);
        hint.color = new Color(1f, 1f, 1f, 0.9f);
        Stretch(hint.rectTransform, 30f);
    }

    Text MakeText(Transform parent, string content, int fontSize, TextAnchor anchor)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = fontSize;
        t.alignment = anchor;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static Sprite CreateCircleSprite(int px)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[px * px];
        float r = px * 0.5f;
        for (int y = 0; y < px; y++)
        {
            for (int x = 0; x < px; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * px + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d));
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), 100f);
    }
}