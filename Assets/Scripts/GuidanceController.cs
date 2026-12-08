using System.Collections.Generic;
using UnityEngine;

// Garis pemandu berupa deretan panah chevron di lantai dengan efek "bernapas",
// penanda tujuan, dan deteksi kedatangan (memperhatikan lantai/elevasi).
public class GuidanceController : MonoBehaviour
{
    public static GuidanceController Instance { get; private set; }

    [SerializeField] Material lineMaterial;        // cadangan bila shader Sprites/Default tidak ditemukan
    [SerializeField] Material destinationMaterial;
    [SerializeField] float arrivalDistance = 1.0f; // meter (jarak mendatar)

    [Header("Panah pemandu")]
    [SerializeField] float arrowSpacing = 0.2f;     // jarak antar panah (m)
    [SerializeField] float arrowHalfWidth = 0.30f;  // setengah lebar panah (m)
    [SerializeField] float arrowLength = 0.30f;     // panjang ujung panah (m)
    [SerializeField] float arrowThickness = 0.10f;  // ketebalan lengan panah (m)
    [SerializeField] float endOffset = 0.8f;        // panah terdekat dari tujuan (m)
    [SerializeField] float minAhead = 0.7f;         // panah terdekat dari pengguna (m)
    [SerializeField] float maxVisible = 9f;         // panah terjauh yang terlihat (m)
    [SerializeField] Color baseColor = new Color(0.05f, 0.85f, 1f, 1f);
    [SerializeField] Color glowColor = new Color(0.75f, 1f, 1f, 1f);

    [Header("Efek bernapas")]
    [SerializeField] float breathSpeed = 3.0f;      // kecepatan gelombang
    [SerializeField] float wavePhase = 0.7f;        // jeda antar panah (kecil = gelombang lebar)
    [SerializeField] float minAlpha = 0.35f;        // keterangan terendah panah
    [SerializeField] float scaleAmount = 0.2f;      // besar denyut ukuran panah

    [Header("Deteksi lantai")]
    [SerializeField] float eyeHeight = 1.4f;          // perkiraan tinggi kamera dari lantai (m)
    [SerializeField] float sameFloorTolerance = 1.5f; // selisih tinggi maksimal dianggap satu lantai (m)

    class ArrowItem
    {
        public GameObject go;
        public Transform tr;
        public MeshRenderer renderer;
    }

    Room target;
    GameObject marker;
    GameObject arrowRoot;
    readonly List<ArrowItem> pool = new List<ArrowItem>();
    readonly List<GraphNode> activePath = new List<GraphNode>();
    Mesh arrowMesh;
    Material arrowMaterial;
    MaterialPropertyBlock block;
    Camera cam;
    float routeTimer;

    public bool Active => target != null;
    public bool Arrived { get; private set; }
    public float Distance { get; private set; }         // jarak mendatar (m)
    public bool SameFloor { get; private set; } = true;
    public float HeightDifference { get; private set; } // positif = tujuan lebih tinggi (m)
    public string TargetName => target != null ? target.Name : "";
    public string NextWaypointLabel { get; private set; } = "";

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();

        var shader = Shader.Find("Sprites/Default");
        arrowMaterial = shader != null ? new Material(shader) : lineMaterial;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (arrowMesh != null) Destroy(arrowMesh);
        if (arrowMaterial != null && arrowMaterial != lineMaterial) Destroy(arrowMaterial);
    }

    public void StartGuidance(Room room)
    {
        if (room == null) return;
        StopGuidance();
        target = room;
        Arrived = false;
        SameFloor = true;
        HeightDifference = 0f;
        NextWaypointLabel = "";
        activePath.Clear();
        routeTimer = 0f;

        // Kumpulan panah (dibuat bertahap sesuai kebutuhan)
        if (arrowMesh != null) Destroy(arrowMesh);
        arrowMesh = CreateChevronMesh(arrowHalfWidth, arrowLength, arrowThickness);
        arrowRoot = new GameObject("GuideArrows");

        // Penanda tujuan: segitiga (piramida) terbalik
        marker = new GameObject("DestinationMarker");
        marker.AddComponent<MeshFilter>().mesh = CreateInvertedPyramid(0.18f, 0.35f);
        var markerRenderer = marker.AddComponent<MeshRenderer>();
        if (destinationMaterial != null) markerRenderer.sharedMaterial = destinationMaterial;
        else markerRenderer.material.color = new Color(1f, 0.84f, 0f);
    }

    public void StopGuidance()
    {
        target = null;
        Arrived = false;
        SameFloor = true;
        HeightDifference = 0f;
        if (arrowRoot != null) Destroy(arrowRoot);
        if (marker != null) Destroy(marker);
        pool.Clear();
        arrowRoot = null;
        marker = null;
    }

    void Update()
    {
        if (target == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (target.Marker != null)
            target.Position = target.Marker.transform.position;

        Vector3 c = cam.transform.position;
        Vector3 t = target.Position;
        float userFloorY = c.y - eyeHeight;

        Vector3 guideTarget = t;
        if (!string.IsNullOrEmpty(target.NodeId) && RoomManager.Instance != null &&
            RoomManager.Instance.CurrentGraph != null && RoomManager.Instance.BuildingRoot != null)
        {
            guideTarget = ResolveGraphWaypoint(c, userFloorY, t);
        }
        else
        {
            NextWaypointLabel = "";
        }

        // jarak mendatar ke tujuan akhir (atau waypoint aktif bila sedang di rute graf)
        Vector3 flatToFinal = new Vector3(t.x - c.x, 0f, t.z - c.z);
        float finalDistance = flatToFinal.magnitude;

        Vector3 flatToGuide = new Vector3(guideTarget.x - c.x, 0f, guideTarget.z - c.z);
        Distance = flatToGuide.magnitude;

        // perkiraan lantai pengguna dan selisih tinggi terhadap tujuan
        HeightDifference = t.y - userFloorY;
        SameFloor = Mathf.Abs(HeightDifference) <= sameFloorTolerance;

        // tiba hanya bila dekat secara mendatar dengan tujuan akhir DAN satu lantai
        if (!Arrived && SameFloor && finalDistance < arrivalDistance)
        {
            Arrived = true;
            Handheld.Vibrate();
        }

        UpdateArrows(guideTarget, userFloorY);

        // Penanda tujuan melayang, naik turun, dan berputar
        float bob = Mathf.Sin(Time.time * 2f) * 0.06f;
        if (marker != null) marker.transform.position = t + Vector3.up * (1.2f + bob);
        if (marker != null) marker.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
    }

    Vector3 ResolveGraphWaypoint(Vector3 camWorld, float userFloorY, Vector3 fallbackWorld)
    {
        var rm = RoomManager.Instance;
        var graph = rm.CurrentGraph;
        var root = rm.BuildingRoot;

        routeTimer -= Time.deltaTime;
        if (routeTimer <= 0f || activePath.Count == 0)
        {
            routeTimer = 0.4f;
            Vector3 localUser = root.InverseTransformPoint(new Vector3(camWorld.x, userFloorY, camWorld.z));
            int estFloor = Mathf.Clamp(Mathf.RoundToInt(localUser.y / Mathf.Max(1f, graph.floorHeight)) + 1, 1, 4);
            var startNode = RouteService.FindNearestNode(graph, localUser, estFloor);
            if (startNode != null)
            {
                var path = RouteService.ShortestPath(graph, startNode.id, target.NodeId);
                activePath.Clear();
                activePath.AddRange(path);
            }
        }

        if (activePath.Count == 0)
        {
            NextWaypointLabel = "";
            return fallbackWorld;
        }

        int idx = 0;
        while (idx < activePath.Count - 1)
        {
            Vector3 wpWorld = root.TransformPoint(activePath[idx].position);
            Vector2 d = new Vector2(wpWorld.x - camWorld.x, wpWorld.z - camWorld.z);
            bool sameH = Mathf.Abs(wpWorld.y - userFloorY) <= sameFloorTolerance;
            if (sameH && d.magnitude < 1.3f)
                idx++;
            else
                break;
        }

        var nextNode = activePath[idx];
        NextWaypointLabel = nextNode.name;
        return root.TransformPoint(nextNode.position);
    }

        const int MaxArrows = 90;

    void EnsurePool(int needed)
    {
        if (arrowRoot == null) return;
        while (pool.Count < needed)
        {
            var go = new GameObject("Arrow_" + pool.Count);
            go.transform.SetParent(arrowRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = arrowMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            pool.Add(new ArrowItem { go = go, tr = go.transform, renderer = mr });
        }
    }

    void UpdateArrows(Vector3 t, float userFloorY)
    {
        int shown = 0;
        float spacing = Mathf.Max(0.15f, arrowSpacing);

        if (!Arrived && Distance > 0.01f)
        {
            Vector3 c = cam.transform.position;

            // arah dari tujuan ke pengguna (mendatar); panah menghadap sebaliknya
            Vector3 back = new Vector3(c.x - t.x, 0f, c.z - t.z).normalized;
            Quaternion rot = Quaternion.LookRotation(-back, Vector3.up);

            // satu lantai: di tinggi tujuan; beda lantai: di tinggi lantai pengguna
            float y = (SameFloor ? t.y : userFloorY) + 0.02f;
            Vector3 anchor = new Vector3(t.x, y, t.z);

            int kMin = Mathf.Max(0, Mathf.CeilToInt((Distance - maxVisible - endOffset) / spacing));
            int kMax = Mathf.FloorToInt((Distance - minAhead - endOffset) / spacing);

            // batasi jumlah panah; yang dibuang adalah yang paling jauh dari pengguna
            if (kMax - kMin + 1 > MaxArrows) kMin = kMax - MaxArrows + 1;
            EnsurePool(Mathf.Max(0, kMax - kMin + 1));

            for (int k = kMin; k <= kMax && shown < pool.Count; k++)
            {
                float dTarget = endOffset + k * spacing;
                float userDist = Distance - dTarget;

                // memudar di dekat kaki pengguna dan di kejauhan
                float fadeIn = Mathf.Clamp01((userDist - minAhead) / 1.0f);
                float fadeOut = Mathf.Clamp01((maxVisible - userDist) / 3.0f);

                // gelombang merambat ke arah tujuan
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * breathSpeed + k * wavePhase);
                float alpha = Mathf.Lerp(minAlpha, 1f, wave) * fadeIn * fadeOut;

                Color col = Color.Lerp(baseColor, glowColor, wave * wave);
                col.a = alpha;

                var item = pool[shown++];
                if (!item.go.activeSelf) item.go.SetActive(true);

                float s = 1f + scaleAmount * (wave - 0.5f) * 2f;
                item.tr.SetPositionAndRotation(anchor + back * dTarget, rot);
                item.tr.localScale = new Vector3(s, 1f, s);

                block.SetColor("_Color", col);      // Sprites/Default
                block.SetColor("_BaseColor", col);  // cadangan: URP Unlit
                item.renderer.SetPropertyBlock(block);
            }
        }

        // matikan panah yang tidak dipakai
        for (int i = shown; i < pool.Count; i++)
        {
            if (pool[i].go.activeSelf) pool[i].go.SetActive(false);
        }
    }

    // Chevron "^" rata di bidang X-Z, ujung menghadap +Z.
    static Mesh CreateChevronMesh(float halfWidth, float length, float thickness)
    {
        var mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(-halfWidth, 0f, 0f),                 // 0 kiri luar
            new Vector3(0f, 0f, length),                     // 1 ujung luar
            new Vector3(halfWidth, 0f, 0f),                  // 2 kanan luar
            new Vector3(halfWidth, 0f, -thickness),          // 3 kanan dalam
            new Vector3(0f, 0f, length - thickness),         // 4 ujung dalam
            new Vector3(-halfWidth, 0f, -thickness)          // 5 kiri dalam
        };
        mesh.triangles = new[]
        {
            1, 2, 3,   1, 3, 4,   // lengan kanan
            0, 1, 4,   0, 4, 5    // lengan kiri
        };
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
        mesh.triangles = new[]
        {
            0, 1, 2,
            0, 2, 3,
            0, 3, 4,
            0, 4, 1,
            1, 3, 2,
            1, 4, 3
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}