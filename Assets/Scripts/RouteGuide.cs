using System.Collections.Generic;
using UnityEngine;

// Memandu pengguna sepanjang rute di graf gedung: panah chevron di lantai (efek "bernapas"),
// penanda tujuan, penanda pindah lantai (lift/tangga), dan deteksi tiba.
// Pasang di objek yang sama dengan graf (objek ini = akar gedung).
public class RouteGuide : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] TextAsset graphJson;
    [SerializeField] Transform userOverride;       // opsional: pengganti kamera untuk uji di editor (posisi = titik di lantai)
    [SerializeField] float eyeHeight = 1.4f;       // tinggi kamera dari lantai (m)
    [SerializeField] float sameFloorTolerance = 1.5f;

    [Header("Rute untuk uji")]
    [SerializeField] bool autoStart = true;
    [SerializeField] string start = "L1_T1_END";        // id node ATAU nama lokasi
    [SerializeField] string destination = "PATT 1-2D"; // nama lokasi ATAU id node
    [SerializeField] bool accessibleOnly = false;

    [Header("Panah")]
    [SerializeField] float arrowSpacing = 0.6f;
    [SerializeField] float arrowHalfWidth = 0.22f;
    [SerializeField] float arrowLength = 0.22f;
    [SerializeField] float arrowThickness = 0.08f;
    [SerializeField] float minAhead = 0.7f;         // panah terdekat dari pengguna (m)
    [SerializeField] float maxVisible = 10f;        // panah terjauh yang terlihat (m)
    [SerializeField] Color baseColor = new Color(0.05f, 0.85f, 1f, 1f);
    [SerializeField] Color glowColor = new Color(0.75f, 1f, 1f, 1f);

    [Header("Efek bernapas")]
    [SerializeField] float breathSpeed = 3f;
    [SerializeField] float wavePhase = 0.6f;
    [SerializeField] float minAlpha = 0.35f;
    [SerializeField] float scaleAmount = 0.2f;

    [Header("Tiba")]
    [SerializeField] float arrivalDistance = 1.5f;

    // ---- keadaan (dibaca oleh UI) ----
    public bool Active => route.Count >= 2;
    public bool Arrived { get; private set; }
    public bool OnRouteFloor { get; private set; }
    public float RemainingMeters { get; private set; }
    public string DestinationName { get; private set; } = "";
    public string Status { get; private set; } = "";

    class ArrowItem
    {
        public GameObject go;
        public Transform tr;
        public MeshRenderer renderer;
    }

    const int MaxArrows = 90;

    CampusGraph graph;
    int graphHash;
    readonly List<NodeData> route = new List<NodeData>();
    Vector3[] pts = new Vector3[0];
    float[] cum = new float[0];
    bool[] eligible = new bool[0];

    readonly List<ArrowItem> pool = new List<ArrowItem>();
    GameObject arrowRoot, destMarker, transMarker;
    Mesh arrowMesh, pyramidMesh;
    Material arrowMat, destMat, transMat;
    MaterialPropertyBlock block;
    Camera cam;

    void Start()
    {
        if (autoStart && Application.isPlaying) StartFromInspector();
    }

    [ContextMenu("Mulai rute (nilai di Inspector)")]
    void StartFromInspector()
    {
        bool ok = StartRoute(start, destination, accessibleOnly);
        Debug.Log(ok ? $"Rute dimulai ke {DestinationName}" : "Rute gagal: " + Status);
    }

    [ContextMenu("Hentikan rute")]
    void StopFromInspector() { StopRoute(); }

    // ------------------------------------------------------------ memulai dan menghentikan

    public bool StartRoute(string startText, string destText, bool accessible)
    {
        StopRoute();

        if (!LoadGraph()) { Status = "Data graf belum bisa dimuat"; return false; }

        string startId = ResolveNode(startText);
        if (startId == null) { Status = "Titik awal tidak ditemukan: " + startText; return false; }

        List<string> goals;
        string destName;
        if (graph.Nodes.ContainsKey(destText))
        {
            goals = new List<string> { destText };
            destName = destText;
        }
        else
        {
            var loc = graph.FindLocation(destText);
            if (loc == null) { Status = "Tujuan tidak ditemukan: " + destText; return false; }
            goals = graph.GoalNodes(loc);
            destName = loc.name;
        }

        var res = CampusRouteFinder.Find(graph, startId, goals, accessible);
        if (res == null) { Status = "Tidak ada rute"; return false; }

        foreach (var id in res.NodeIds) route.Add(graph.Nodes[id]);

        int n = route.Count;
        pts = new Vector3[n];
        cum = new float[n];
        eligible = new bool[Mathf.Max(0, n - 1)];

        BuildVisuals();
        DestinationName = destName;
        Arrived = false;
        Status = "Rute dimulai";
        return true;
    }

    public void StopRoute()
    {
        route.Clear();
        pool.Clear();
        if (arrowRoot != null) Destroy(arrowRoot);
        if (destMarker != null) Destroy(destMarker);
        if (transMarker != null) Destroy(transMarker);
        arrowRoot = destMarker = transMarker = null;
        Arrived = false;
        OnRouteFloor = false;
        RemainingMeters = 0f;
        DestinationName = "";
        Status = "";
    }

    void OnDestroy()
    {
        if (arrowMesh != null) Destroy(arrowMesh);
        if (pyramidMesh != null) Destroy(pyramidMesh);
        if (arrowMat != null) Destroy(arrowMat);
        if (destMat != null) Destroy(destMat);
        if (transMat != null) Destroy(transMat);
    }

    // ------------------------------------------------------------ data

    bool LoadGraph()
    {
        if (graphJson == null) return false;
        int h = graphJson.text.GetHashCode();
        if (graph != null && h == graphHash) return true;

        var data = JsonUtility.FromJson<CampusData>(graphJson.text);
        if (data == null || data.nodes == null) return false;
        graph = new CampusGraph(data);
        graphHash = h;
        return true;
    }

    string ResolveNode(string text)
    {
        if (graph.Nodes.ContainsKey(text)) return text;
        var loc = graph.FindLocation(text);
        return loc != null ? loc.nodeId : null;
    }

    // ------------------------------------------------------------ tampilan

    void BuildVisuals()
    {
        if (block == null) block = new MaterialPropertyBlock();

        if (arrowMesh != null) Destroy(arrowMesh);
        arrowMesh = CreateChevronMesh(arrowHalfWidth, arrowLength, arrowThickness);
        if (pyramidMesh == null) pyramidMesh = CreateInvertedPyramid(0.18f, 0.35f);

        var shader = Shader.Find("Sprites/Default");
        if (shader == null) Debug.LogWarning("Shader Sprites/Default tidak ditemukan.");
        if (arrowMat == null) arrowMat = new Material(shader);
        if (destMat == null) { destMat = new Material(shader); destMat.color = new Color(1f, 0.84f, 0f); }
        if (transMat == null) { transMat = new Material(shader); transMat.color = new Color(0.75f, 0.35f, 1f); }

        arrowRoot = new GameObject("RouteArrows");
        destMarker = MakeMarker("DestinationMarker", destMat);
        transMarker = MakeMarker("TransitionMarker", transMat);
    }

    GameObject MakeMarker(string objName, Material mat)
    {
        var go = new GameObject(objName);
        go.AddComponent<MeshFilter>().sharedMesh = pyramidMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.SetActive(false);
        return go;
    }

    void EnsurePool(int needed)
    {
        if (arrowRoot == null) return;
        while (pool.Count < needed && pool.Count < MaxArrows)
        {
            var go = new GameObject("Arrow_" + pool.Count);
            go.transform.SetParent(arrowRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = arrowMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            pool.Add(new ArrowItem { go = go, tr = go.transform, renderer = mr });
        }
    }

    // ------------------------------------------------------------ per frame

    bool TryGetUser(out Vector3 pos, out float floorY)
    {
        pos = default;
        floorY = 0f;
        if (userOverride != null)
        {
            pos = userOverride.position;
            floorY = pos.y;
            return true;
        }
        if (cam == null) cam = Camera.main;
        if (cam == null) return false;
        pos = cam.transform.position;
        floorY = pos.y - eyeHeight;
        return true;
    }

    void Update()
    {
        if (route.Count < 2) return;
        if (!TryGetUser(out Vector3 user, out float floorY)) return;

        int n = route.Count;

        // posisi dunia dan panjang kumulatif (mengikuti kalibrasi graf)
        for (int i = 0; i < n; i++) pts[i] = transform.TransformPoint(route[i].local);
        cum[0] = 0f;
        for (int i = 1; i < n; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
        float total = cum[n - 1];

        // segmen rute yang berada di lantai pengguna
        for (int i = 0; i < n - 1; i++)
        {
            bool sameFloor = route[i].floor == route[i + 1].floor;
            float y = 0.5f * (pts[i].y + pts[i + 1].y);
            eligible[i] = sameFloor && Mathf.Abs(y - floorY) <= sameFloorTolerance;
        }

        // titik terdekat pengguna pada rute (hanya segmen di lantainya)
        Vector2 p = new Vector2(user.x, user.z);
        int bestSeg = -1;
        float bestD = float.MaxValue, bestT = 0f;
        for (int i = 0; i < n - 1; i++)
        {
            if (!eligible[i]) continue;
            Vector2 a = new Vector2(pts[i].x, pts[i].z);
            Vector2 b = new Vector2(pts[i + 1].x, pts[i + 1].z);
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2) : 0f;
            float d = (a + ab * t - p).magnitude;
            if (d < bestD) { bestD = d; bestSeg = i; bestT = t; }
        }
        OnRouteFloor = bestSeg >= 0;

        // tiba
        Vector3 end = pts[n - 1];
        bool endSameFloor = Mathf.Abs(end.y - floorY) <= sameFloorTolerance;
        float endDist = Vector2.Distance(p, new Vector2(end.x, end.z));
        if (!Arrived && endSameFloor && endDist < arrivalDistance)
        {
            Arrived = true;
            Handheld.Vibrate();
        }

        // kemajuan di sepanjang rute
        float sUser = 0f;
        if (bestSeg >= 0) sUser = cum[bestSeg] + bestT * (cum[bestSeg + 1] - cum[bestSeg]);
        RemainingMeters = OnRouteFloor ? Mathf.Max(0f, total - sUser) : total;

        // titik pindah lantai berikutnya (lift/tangga)
        int transNode = -1;
        if (bestSeg >= 0)
        {
            int j = bestSeg + 1;
            while (j < n - 1 && eligible[j]) j++;
            if (j < n - 1) transNode = j;
        }

        UpdateStatus(transNode);
        UpdateArrows(bestSeg, sUser, total);
        UpdateMarkers(end, endSameFloor, transNode);
    }

    void UpdateStatus(int transNode)
    {
        if (Arrived) { Status = "Anda sudah sampai di " + DestinationName; return; }
        if (!OnRouteFloor) { Status = "Rute tidak ada di lantai ini. Cari tangga atau lift."; return; }
        if (transNode >= 0)
        {
            string how = route[transNode].type == "LIFT" ? "lift" : "tangga";
            Status = $"Menuju {how} ke lantai {route[transNode + 1].floor}";
            return;
        }
        Status = "Ikuti panah menuju " + DestinationName;
    }

    void UpdateArrows(int bestSeg, float sUser, float total)
    {
        int shown = 0;

        if (!Arrived && bestSeg >= 0)
        {
            float spacing = Mathf.Max(0.15f, arrowSpacing);
            float sFrom = sUser + minAhead;
            float sTo = sUser + maxVisible;

            int kMin = Mathf.CeilToInt(sFrom / spacing);
            int kMax = Mathf.FloorToInt(sTo / spacing);
            if (kMax - kMin + 1 > MaxArrows) kMax = kMin + MaxArrows - 1;
            EnsurePool(Mathf.Max(0, kMax - kMin + 1));

            int seg = bestSeg;
            for (int k = kMin; k <= kMax && shown < pool.Count; k++)
            {
                float s = k * spacing;
                if (s > total) break;

                while (seg < route.Count - 2 && cum[seg + 1] < s) seg++;
                if (!eligible[seg]) break;              // keluar dari bagian rute di lantai ini

                Vector3 a = pts[seg], b = pts[seg + 1];
                Vector3 dir = b - a;
                float segLen = dir.magnitude;
                if (segLen < 1e-4f) continue;
                dir /= segLen;

                Vector3 flat = new Vector3(dir.x, 0f, dir.z);
                if (flat.sqrMagnitude < 1e-4f) continue;

                Vector3 pos = a + dir * (s - cum[seg]);
                pos.y = a.y + 0.02f;

                // memudar di dekat pengguna dan di kejauhan
                float fadeIn = Mathf.Clamp01((s - sUser - minAhead) / 1f);
                float fadeOut = Mathf.Clamp01((sUser + maxVisible - s) / 3f);

                // gelombang merambat ke arah tujuan
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * breathSpeed - k * wavePhase);
                Color col = Color.Lerp(baseColor, glowColor, wave * wave);
                col.a = Mathf.Lerp(minAlpha, 1f, wave) * fadeIn * fadeOut;

                var item = pool[shown++];
                if (!item.go.activeSelf) item.go.SetActive(true);
                float sc = 1f + scaleAmount * (wave - 0.5f) * 2f;
                item.tr.SetPositionAndRotation(pos, Quaternion.LookRotation(flat.normalized, Vector3.up));
                item.tr.localScale = new Vector3(sc, 1f, sc);

                block.SetColor("_Color", col);
                block.SetColor("_BaseColor", col);
                item.renderer.SetPropertyBlock(block);
            }
        }

        for (int i = shown; i < pool.Count; i++)
            if (pool[i].go.activeSelf) pool[i].go.SetActive(false);
    }

    void UpdateMarkers(Vector3 end, bool endSameFloor, int transNode)
    {
        float bob = Mathf.Sin(Time.time * 2f) * 0.06f;
        Quaternion spin = Quaternion.Euler(0f, Time.time * 90f, 0f);

        bool showDest = endSameFloor;
        if (destMarker.activeSelf != showDest) destMarker.SetActive(showDest);
        if (showDest) destMarker.transform.SetPositionAndRotation(end + Vector3.up * (1.2f + bob), spin);

        bool showTrans = !Arrived && transNode >= 0;
        if (transMarker.activeSelf != showTrans) transMarker.SetActive(showTrans);
        if (showTrans) transMarker.transform.SetPositionAndRotation(pts[transNode] + Vector3.up * (1.2f + bob), spin);
    }

    // ------------------------------------------------------------ bentuk

    // Chevron "^" rata di bidang X-Z, ujung menghadap +Z.
    static Mesh CreateChevronMesh(float halfWidth, float length, float thickness)
    {
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(-halfWidth, 0f, 0f),
            new Vector3(0f, 0f, length),
            new Vector3(halfWidth, 0f, 0f),
            new Vector3(halfWidth, 0f, -thickness),
            new Vector3(0f, 0f, length - thickness),
            new Vector3(-halfWidth, 0f, -thickness)
        };
        mesh.triangles = new[] { 1, 2, 3, 1, 3, 4, 0, 1, 4, 0, 4, 5 };
        mesh.normals = new[]
        {
            Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    // Ujung runcing di bawah, alas di atas.
    static Mesh CreateInvertedPyramid(float halfSize, float height)
    {
        var mesh = new Mesh();
        Vector3 apex = Vector3.zero;
        Vector3 a = new Vector3(-halfSize, height, -halfSize);
        Vector3 b = new Vector3(-halfSize, height, halfSize);
        Vector3 c = new Vector3(halfSize, height, halfSize);
        Vector3 d = new Vector3(halfSize, height, -halfSize);
        mesh.vertices = new[] { apex, a, b, c, d };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 1, 3, 2, 1, 4, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}