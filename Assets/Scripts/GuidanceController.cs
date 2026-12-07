using UnityEngine;

// Menggambar garis pemandu ke ruangan tujuan, menampilkan penanda tujuan,
// dan mendeteksi kedatangan (dengan memperhatikan lantai/elevasi).
public class GuidanceController : MonoBehaviour
{
    public static GuidanceController Instance { get; private set; }

    [SerializeField] Material lineMaterial;
    [SerializeField] Material destinationMaterial;
    [SerializeField] float arrivalDistance = 1.0f; // meter (jarak mendatar)
    [SerializeField] float lineWidth = 0.2f;       // meter

    [Header("Deteksi lantai")]
    [SerializeField] float eyeHeight = 1.4f;          // perkiraan tinggi kamera dari lantai (m)
    [SerializeField] float sameFloorTolerance = 1.5f; // selisih tinggi maksimal dianggap satu lantai (m)

    Room target;
    LineRenderer line;
    GameObject marker;
    Camera cam;

    public bool Active => target != null;
    public bool Arrived { get; private set; }
    public float Distance { get; private set; }        // jarak mendatar (m)
    public bool SameFloor { get; private set; } = true;
    public float HeightDifference { get; private set; } // positif = tujuan lebih tinggi (m)
    public string TargetName => target != null ? target.Name : "";

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void StartGuidance(Room room)
    {
        if (room == null) return;
        StopGuidance();
        target = room;
        Arrived = false;
        SameFloor = true;
        HeightDifference = 0f;

        // Garis pemandu (rata di lantai)
        var lineGo = new GameObject("GuideLine");
        lineGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        line = lineGo.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.alignment = LineAlignment.TransformZ;
        line.widthMultiplier = lineWidth;
        line.material = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));
        line.startColor = Color.cyan;
        line.endColor = Color.cyan;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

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
        if (line != null) Destroy(line.gameObject);
        if (marker != null) Destroy(marker);
        line = null;
        marker = null;
    }

    void Update()
    {
        if (target == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 c = cam.transform.position;
        Vector3 t = target.Position;

        // jarak mendatar (abaikan tinggi)
        Vector3 flat = new Vector3(t.x - c.x, 0f, t.z - c.z);
        Distance = flat.magnitude;

        // perkiraan lantai pengguna dan selisih tinggi terhadap tujuan
        float userFloorY = c.y - eyeHeight;
        HeightDifference = t.y - userFloorY;
        SameFloor = Mathf.Abs(HeightDifference) <= sameFloorTolerance;

        // tiba hanya bila dekat secara mendatar DAN satu lantai
        if (!Arrived && SameFloor && Distance < arrivalDistance)
        {
            Arrived = true;
            Handheld.Vibrate();
        }

        line.enabled = !Arrived;
        if (!Arrived)
        {
            // satu lantai: garis di tinggi tujuan; beda lantai: garis di tinggi lantai pengguna
            float y = (SameFloor ? t.y : userFloorY) + 0.02f;
            Vector3 start = new Vector3(c.x, y, c.z);
            if (Distance > 0.8f)
            {
                // mulai garis sedikit di depan pengguna
                Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
                if (fwd.sqrMagnitude > 0.001f) start += fwd.normalized * 0.5f;
            }
            line.SetPosition(0, start);
            line.SetPosition(1, new Vector3(t.x, y, t.z));
        }

        // Penanda tujuan melayang, naik turun, dan berputar
        float bob = Mathf.Sin(Time.time * 2f) * 0.06f;
        if (marker != null) marker.transform.position = t + Vector3.up * (1.2f + bob);
        if (marker != null) marker.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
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