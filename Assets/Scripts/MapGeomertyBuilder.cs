using System.Collections.Generic;
using UnityEngine;

// Membangun denah skematik tiap lantai dari data graf.
// Denah berupa objek datar di bidang X-Z, diletakkan jauh dari gedung AR (mapOrigin)
// supaya hanya terlihat oleh kamera denah, tidak oleh kamera AR.
public class MapGeometryBuilder : MonoBehaviour
{
    [SerializeField] TextAsset graphJson;
    [SerializeField] Vector3 mapOrigin = new Vector3(10000f, 0f, 0f);
    [SerializeField, Min(1)] int visibleFloor = 1;
    [SerializeField] bool showLabels = true;

    public int FloorCount { get; private set; }
    public int VisibleFloor => visibleFloor;
    public Bounds MapBounds { get; private set; }
    public Vector3 Origin => mapOrigin;
    public CampusData Data { get; private set; }

    // Pilar dan batas lobi dari denah.
    static readonly Vector2[] Pillars =
    {
        new Vector2(-3.76f, 0f), new Vector2(0f, 0f),
        new Vector2(0f, 3.72f), new Vector2(-3.76f, 3.72f)
    };
    const float LobbyXMin = -8.98f, LobbyXMax = 3.72f, LobbyZMin = -3.87f, LobbyZMax = 8.93f;

    static readonly Color ColLobby = new Color(0.20f, 0.26f, 0.34f);
    static readonly Color ColPillar = new Color(0.08f, 0.10f, 0.14f);
    static readonly Color ColCorridor = new Color(0.56f, 0.66f, 0.76f);
    static readonly Color ColDoorLink = new Color(0.36f, 0.46f, 0.56f);
    static readonly Color ColStairs = new Color(0.90f, 0.25f, 0.25f);
    static readonly Color ColLift = new Color(0.65f, 0.35f, 1.00f);
    static readonly Color ColEntrance = new Color(0.20f, 0.85f, 0.45f);
    static readonly Color ColLabel = new Color(0.95f, 0.97f, 1.00f);

    readonly Dictionary<int, GameObject> floorRoots = new Dictionary<int, GameObject>();
    readonly List<GameObject> labelRoots = new List<GameObject>();
    readonly List<Transform> labelTransforms = new List<Transform>();
    Material meshMaterial;
    Font font;
    int lastFloor = -1;
    bool lastLabels;

    void Awake()
    {
        Build();
    }

    void Update()
    {
        if (floorRoots.Count == 0) return;
        if (visibleFloor != lastFloor) { SetFloor(visibleFloor); }
        if (showLabels != lastLabels) { SetLabelsVisible(showLabels); }
    }

    public void SetFloor(int floor)
    {
        visibleFloor = Mathf.Clamp(floor, 1, Mathf.Max(1, FloorCount));
        lastFloor = visibleFloor;
        foreach (var kv in floorRoots) kv.Value.SetActive(kv.Key == visibleFloor);
    }

    public void SetLabelsVisible(bool on)
    {
        showLabels = on;
        lastLabels = on;
        foreach (var l in labelRoots) if (l != null) l.SetActive(on);
    }

    // Memutar semua label agar arah "atas" tulisan sejajar dengan arah atas layar denah.
    public void SetLabelYaw(float yaw)
    {
        var q = Quaternion.Euler(90f, yaw, 0f);
        foreach (var t in labelTransforms) if (t != null) t.localRotation = q;
    }

    // Titik di koordinat gedung -> titik di dunia denah.
    public Vector3 GraphToMap(Vector3 graphLocal, float height = 0.5f)
    {
        return mapOrigin + new Vector3(graphLocal.x, height, graphLocal.z);
    }

    void Build()
    {
        if (graphJson == null)
        {
            Debug.LogError("MapGeometryBuilder: file JSON graf belum dipasang.", this);
            return;
        }

        Data = JsonUtility.FromJson<CampusData>(graphJson.text);
        if (Data == null || Data.nodes == null || Data.edges == null)
        {
            Debug.LogError("MapGeometryBuilder: data graf tidak terbaca.", this);
            return;
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var shader = Shader.Find("Sprites/Default");
        meshMaterial = new Material(shader);

        var nodes = new Dictionary<string, NodeData>();
        foreach (var n in Data.nodes) if (n != null) nodes[n.id] = n;

        // nama dan kategori ruangan per titik pintu
        var nameByNode = new Dictionary<string, string>();
        var catByNode = new Dictionary<string, string>();
        if (Data.locations != null)
        {
            foreach (var l in Data.locations)
            {
                if (l == null) continue;
                nameByNode[l.nodeId] = l.name;
                catByNode[l.nodeId] = l.category;
                if (l.altNodeIds != null)
                    foreach (var a in l.altNodeIds) catByNode[a] = l.category;   // pintu lain: tanpa label
            }
        }

        // lantai yang ada dan batas denah
        var floors = new SortedSet<int>();
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        foreach (var n in nodes.Values)
        {
            floors.Add(n.floor);
            minX = Mathf.Min(minX, n.local.x); maxX = Mathf.Max(maxX, n.local.x);
            minZ = Mathf.Min(minZ, n.local.z); maxZ = Mathf.Max(maxZ, n.local.z);
        }
        if (floors.Count == 0) { Debug.LogError("MapGeometryBuilder: tidak ada node.", this); return; }

        FloorCount = floors.Max;
        const float margin = 6f;
        MapBounds = new Bounds(
            mapOrigin + new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f),
            new Vector3(maxX - minX + margin * 2f, 1f, maxZ - minZ + margin * 2f));

        foreach (int fl in floors) BuildFloor(fl, nodes, nameByNode, catByNode);

        SetFloor(visibleFloor);
        SetLabelsVisible(showLabels);
    }

    void BuildFloor(int fl, Dictionary<string, NodeData> nodes,
                    Dictionary<string, string> nameByNode, Dictionary<string, string> catByNode)
    {
        var floorGo = new GameObject("Denah_Lt" + fl);
        floorGo.transform.position = mapOrigin;
        floorRoots[fl] = floorGo;

        var buf = new MeshBuf();
        float y = 0.02f;

        // lobi dan pilar
        buf.Rect(LobbyXMin, LobbyXMax, LobbyZMin, LobbyZMax, y, ColLobby);
        foreach (var p in Pillars) buf.Square(new Vector3(p.x, y + 0.01f, p.y), 0.6f, ColPillar);

        // jalur (lorong, pintu, tangga/lift) di lantai ini
        foreach (var e in Data.edges)
        {
            if (e == null) continue;
            if (!nodes.TryGetValue(e.fromId, out var a) || !nodes.TryGetValue(e.toId, out var b)) continue;
            if (a.floor != fl || b.floor != fl) continue;

            bool door = a.type == "ROOM" || b.type == "ROOM";
            bool special = a.type == "STAIRS" || b.type == "STAIRS" || a.type == "LIFT" || b.type == "LIFT";
            float width = door ? 0.5f : (special ? 0.4f : 1.4f);
            Color col = door ? ColDoorLink : ColCorridor;

            buf.Ribbon(new Vector3(a.local.x, y + 0.02f, a.local.z),
                       new Vector3(b.local.x, y + 0.02f, b.local.z), width, col);
        }

        // penanda titik penting
        var labelRoot = new GameObject("Labels");
        labelRoot.transform.SetParent(floorGo.transform, false);
        labelRoots.Add(labelRoot);

        foreach (var n in nodes.Values)
        {
            if (n.floor != fl) continue;
            Vector3 c = new Vector3(n.local.x, y + 0.04f, n.local.z);

            switch (n.type)
            {
                case "ROOM":
                    buf.Square(c, 1.6f, RoomColor(catByNode.TryGetValue(n.id, out var cat) ? cat : ""));
                    if (nameByNode.TryGetValue(n.id, out var nm))
                    {
                        float dz = n.local.z > 4f ? 2.2f : -2.2f;       // label di sisi dalam ruangan
                        MakeLabel(labelRoot.transform, Wrap(nm, 12), new Vector3(n.local.x, y + 0.06f, n.local.z + dz), 0.12f);
                    }
                    break;
                case "STAIRS":
                    buf.Square(c, 2.0f, ColStairs);
                    MakeLabel(labelRoot.transform, "Tangga", new Vector3(n.local.x, y + 0.06f, n.local.z - 1.8f), 0.10f);
                    break;
                case "LIFT":
                    buf.Square(c, 1.8f, ColLift);
                    MakeLabel(labelRoot.transform, "Lift", new Vector3(n.local.x, y + 0.06f, n.local.z + 1.6f), 0.10f);
                    break;
                case "ENTRANCE":
                    buf.Square(c, 2.2f, ColEntrance);
                    MakeLabel(labelRoot.transform, "Pintu masuk", new Vector3(n.local.x, y + 0.06f, n.local.z + 2.2f), 0.10f);
                    break;
            }
        }

        var mf = floorGo.AddComponent<MeshFilter>();
        mf.sharedMesh = buf.ToMesh();
        floorGo.AddComponent<MeshRenderer>().sharedMaterial = meshMaterial;
    }

    static Color RoomColor(string category)
    {
        switch (category)
        {
            case "KELAS": return new Color(0.20f, 0.55f, 0.95f);
            case "LAB": return new Color(0.10f, 0.75f, 0.60f);
            case "SEMINAR": return new Color(0.60f, 0.40f, 0.90f);
            case "KANTOR": return new Color(0.95f, 0.75f, 0.20f);
            default: return new Color(0.60f, 0.62f, 0.66f);
        }
    }

    // Memecah teks menjadi maksimal dua baris pendek.
    static string Wrap(string text, int maxChars)
    {
        if (text.Length <= maxChars) return text;
        var words = text.Split(' ');
        string line1 = "", line2 = "";
        foreach (var w in words)
        {
            if (line2.Length == 0 && (line1.Length + w.Length + 1) <= maxChars)
                line1 += (line1.Length == 0 ? "" : " ") + w;
            else
                line2 += (line2.Length == 0 ? "" : " ") + w;
        }
        if (line2.Length > maxChars) line2 = line2.Substring(0, maxChars - 1) + "…";
        return line2.Length == 0 ? line1 : line1 + "\n" + line2;
    }

    void MakeLabel(Transform parent, string text, Vector3 localPos, float charSize)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        labelTransforms.Add(go.transform);
          // rebah di bidang X-Z, terbaca dari atas

        var tm = go.AddComponent<TextMesh>();
        tm.font = font;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = ColLabel;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    // Penampung sementara untuk membuat satu mesh berwarna.
    class MeshBuf
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();
        readonly List<Color> c = new List<Color>();

        void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            for (int k = 0; k < 4; k++) c.Add(col);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Rect(float x0, float x1, float z0, float z1, float y, Color col)
        {
            Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), col);
        }

        public void Square(Vector3 center, float size, Color col)
        {
            float h = size * 0.5f;
            Rect(center.x - h, center.x + h, center.z - h, center.z + h, center.y, col);
        }

        public void Ribbon(Vector3 p0, Vector3 p1, float width, Color col)
        {
            Vector3 d = p1 - p0;
            d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            d.Normalize();
            Vector3 n = new Vector3(-d.z, 0f, d.x) * (width * 0.5f);
            Quad(p0 - n, p0 + n, p1 + n, p1 - n, col);
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.SetColors(c);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}