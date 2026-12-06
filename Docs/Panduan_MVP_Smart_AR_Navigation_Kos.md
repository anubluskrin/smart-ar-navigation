# Panduan Step by Step: MVP Smart AR Navigation (Demo Kos).

Panduan ini membawa proyek Unity yang sudah kamu siapkan (template AR Mobile, Android + ARCore aktif, repo GitHub terhubung) sampai menjadi **MVP yang bisa didemokan**:

1. Pengguna **menambah ruangan** dengan mengetuk lantai lalu memberi nama.
2. Pengguna **memilih ruangan tujuan** dari daftar.
3. **Garis pemandu** muncul di lantai dari posisi pengguna menuju ruangan.
4. **Penanda segitiga terbalik** melayang di tujuan, dan aplikasi menandai saat pengguna **tiba**.

> **Catatan penting**
> - Panduan ini ditulis tanpa melihat susunan Hierarchy proyekmu. Nama objek bawaan template bisa sedikit berbeda; bagian Pemecahan Masalah (bagian 9) membantu bila ada yang tidak cocok.
> - Kode bersifat **MVP**: sengaja sederhana. Data ruangan hanya bertahan selama aplikasi terbuka (tidak disimpan antar sesi), dan garis pemandu berupa garis lurus. Peningkatan ada di bagian 10.
> - Semua pengujian AR dilakukan di HP yang mendukung ARCore (HP temanmu).

---

## Daftar Isi

0. [Kondisi awal dan hasil akhir](#0-kondisi-awal-dan-hasil-akhir)
1. [Siapkan scene demo](#1-siapkan-scene-demo)
2. [Nonaktifkan bagian template yang mengganggu](#2-nonaktifkan-bagian-template-yang-mengganggu)
3. [Buat tiga material](#3-buat-tiga-material)
4. [Buat skrip](#4-buat-skrip)
5. [Pasang skrip di scene](#5-pasang-skrip-di-scene)
6. [Cek di editor](#6-cek-di-editor)
7. [Build APK dan pasang di HP](#7-build-apk-dan-pasang-di-hp)
8. [Uji dan skenario demo](#8-uji-dan-skenario-demo)
9. [Pemecahan masalah](#9-pemecahan-masalah)
10. [Peningkatan setelah MVP](#10-peningkatan-setelah-mvp)
11. [Simpan ke Git](#11-simpan-ke-git)
12. [Checklist MVP](#12-checklist-mvp)

---

## 0. Kondisi awal dan hasil akhir

**Sudah beres:**

- Unity Editor 6000.6.12f1 (versi repo saat ini) dengan Android Build Support
- Proyek dari template AR Mobile (folder `MarkerlessAR`), platform Android, ARCore aktif
- Repo GitHub `smart-ar-navigation` terhubung dengan `.gitignore` Unity

**Arsitektur MVP (versi mini dari arsitektur utama):**

```
DemoUI (UI dibuat lewat kode)
   |            \
   |             \--> PlacementController  (ketuk lantai -> titik lantai)
   v
RoomManager  (daftar ruangan: nama + posisi + penanda)
   |
   v
GuidanceController (garis pemandu + penanda tujuan + deteksi tiba)
```

**Yang kamu buat:** 1 scene, 3 material, 6 skrip C#, 1 objek kosong di scene.

---

## 1. Siapkan scene demo

Cara yang disarankan untuk repo ini: buka menu **Smart AR → Setup Kos MVP Scene**. Editor akan membuat `KosDemo`, material, dan konfigurasi demo dari template. Bagian manual di bawah tetap tersedia bila ingin memahami atau mengulang setup.

1. Buka proyek di Unity Hub dengan editor 6000.6.12f1 (versi yang tercatat di `ProjectVersion.txt`).
2. Di panel **Project**, masuk ke `Assets/Scenes`.
3. Klik kanan **SampleScene**, pilih **Duplicate**, lalu ganti nama salinannya menjadi `KosDemo`.
4. Klik dua kali `KosDemo` untuk membukanya. Jika ditanya menyimpan perubahan scene lama, pilih **Don't Save**.
5. Buka **File, Build Profiles**. Di **Scene List**, klik **Add Open Scenes**. Centang `KosDemo` dan **hilangkan centang** scene lain.
6. Simpan scene dengan **Ctrl+S**.

**Cek:** judul tab scene menampilkan `KosDemo`, dan Scene List hanya berisi `KosDemo` yang tercentang.

---

## 2. Nonaktifkan bagian template yang mengganggu

Template punya mekanisme "ketuk untuk menaruh objek" dan menu sendiri. Itu bentrok dengan alur kita, jadi dinonaktifkan.

1. Di panel **Hierarchy**, cari objek **Object Spawner**. Pilih, lalu hilangkan centang di pojok kiri atas Inspector (nonaktif). Ini mencegah template menaruh kubus saat layar diketuk.
2. **Biarkan** objek-objek ini tetap aktif:
   - `AR Session`
   - `XR Origin (AR Rig)` (atau nama sejenis; berisi kamera AR dan komponen deteksi lantai)
   - `EventSystem` (atau objek yang memuatnya)
   - `Directional Light`
3. Periksa komponen deteksi lantai: pilih `XR Origin`, lalu pastikan di Inspector ada komponen **AR Plane Manager** dan **AR Raycast Manager**. Pada AR Plane Manager, **Detection Mode** sebaiknya berisi **Horizontal**.
4. Menu dan teks bawaan template (tombol di pojok, coaching prompt, dan sejenisnya) boleh dibiarkan dulu. UI kita digambar di lapisan paling atas. Kalau nanti terasa mengganggu saat uji, nonaktifkan canvas bawaan template tersebut (jangan nonaktifkan EventSystem-nya).
5. Cek **Edit, Project Settings, Player, Other Settings, Active Input Handling**. Nilainya harus **Input System Package (New)** (bawaan template). Jangan diubah.

---

## 3. Buat tiga material

Material memberi warna pada garis, penanda tujuan, dan penanda ruangan.

1. Di panel Project, buat folder `Assets/Materials` (klik kanan, **Create, Folder**).
2. Di dalamnya, klik kanan **Create, Material**, lalu buat tiga material dengan nama:

| Nama | Warna (Base Map/Base Color) | Dipakai untuk |
|---|---|---|
| `MatGuideLine` | Cyan, `00E5FF` | Garis pemandu |
| `MatDestination` | Kuning, `FFD600` | Penanda tujuan (segitiga terbalik) |
| `MatRoomMarker` | Hijau, `00C853` | Penanda ruangan |

3. Untuk **setiap** material, pilih lalu atur di Inspector:
   - **Shader:** `Universal Render Pipeline/Unlit`
   - Di **Surface Options**, **Render Face:** `Both` (agar terlihat dari atas maupun bawah, apa pun arah garisnya)
   - **Base Color:** isi sesuai tabel

---

## 4. Buat skrip

1. Buat folder `Assets/Scripts`.
2. Untuk setiap skrip di bawah: klik kanan di folder itu, **Create, MonoBehaviour Script**, beri nama **persis** seperti judulnya (huruf besar kecil harus sama dengan nama class), klik dua kali untuk membuka, **hapus seluruh isi bawaan**, lalu tempel kode di bawah dan simpan.
3. Unity mengompilasi otomatis. Tunggu indikator di pojok kanan bawah selesai dan cek **Console** tidak merah setelah semua skrip selesai.

### 4.1 `Room.cs`

```csharp
using UnityEngine;

// Data satu ruangan.
public class Room
{
    public string Name;
    public Vector3 Position;   // posisi di lantai (koordinat dunia AR)
    public GameObject Marker;  // objek penanda di dunia AR
}
```

### 4.2 `Billboard.cs`

```csharp
using UnityEngine;

// Membuat objek selalu menghadap kamera (dipakai untuk label nama ruangan).
public class Billboard : MonoBehaviour
{
    Camera cam;

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
    }
}
```

### 4.3 `RoomManager.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

// Menyimpan daftar ruangan dan membuat penanda ruangan di dunia AR.
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [SerializeField] Material roomMarkerMaterial;

    public readonly List<Room> Rooms = new List<Room>();
    public Action OnRoomsChanged;

    void Awake()
    {
        Instance = this;
    }

    public Room AddRoom(string roomName, Vector3 position)
    {
        var root = new GameObject("Room_" + roomName);
        root.transform.position = position;

        // Bola kecil sebagai penanda
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(sphere.GetComponent<Collider>());
        sphere.transform.SetParent(root.transform, false);
        sphere.transform.localScale = Vector3.one * 0.15f;
        sphere.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        sphere.GetComponent<Renderer>().material = roomMarkerMaterial;

        // Label nama (selalu menghadap kamera)
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(root.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        var textMesh = labelGo.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textMesh.font = font;
        textMesh.text = roomName;
        textMesh.fontSize = 64;
        textMesh.characterSize = 0.04f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = Color.white;
        labelGo.GetComponent<MeshRenderer>().material = font.material;
        labelGo.AddComponent<Billboard>();

        var room = new Room { Name = roomName, Position = position, Marker = root };
        Rooms.Add(room);
        OnRoomsChanged?.Invoke();
        return room;
    }
}
```

### 4.3 `PlacementController.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Mendeteksi ketukan layar dan mengubahnya menjadi titik di lantai.
public class PlacementController : MonoBehaviour
{
    public static PlacementController Instance { get; private set; }

    public bool AddModeActive;                 // diatur oleh DemoUI
    public Action<Vector3> OnFloorPointPicked; // dipanggil saat lantai diketuk

    ARRaycastManager raycastManager;
    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Awake()
    {
        Instance = this;
        raycastManager = FindFirstObjectByType<ARRaycastManager>();
    }

    void Update()
    {
        if (!AddModeActive || raycastManager == null) return;
        if (!TryGetTap(out Vector2 screenPos)) return;
        if (DemoUI.IsPointerOverUI(screenPos)) return;

        if (raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon))
        {
            foreach (var hit in hits)
            {
                // hanya terima bidang horizontal menghadap atas (lantai)
                if (hit.trackable is ARPlane plane && plane.alignment == PlaneAlignment.HorizontalUp)
                {
                    OnFloorPointPicked?.Invoke(hit.pose.position);
                    return;
                }
            }
        }
    }

    static bool TryGetTap(out Vector2 pos)
    {
        pos = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pos = Mouse.current.position.ReadValue();
            return true;
        }
        return false;
    }
}
```

### 4.4 `GuidanceController.cs`

```csharp
using UnityEngine;

// Menggambar garis pemandu ke ruangan tujuan, menampilkan penanda tujuan,
// dan mendeteksi kedatangan.
public class GuidanceController : MonoBehaviour
{
    public static GuidanceController Instance { get; private set; }

    [SerializeField] Material lineMaterial;
    [SerializeField] Material destinationMaterial;
    [SerializeField] float arrivalDistance = 1.0f; // meter (jarak mendatar)
    [SerializeField] float lineWidth = 0.2f;       // meter

    Room target;
    LineRenderer line;
    GameObject marker;
    Camera cam;

    public bool Active => target != null;
    public bool Arrived { get; private set; }
    public float Distance { get; private set; }
    public string TargetName => target != null ? target.Name : "";

    void Awake()
    {
        Instance = this;
    }

    public void StartGuidance(Room room)
    {
        StopGuidance();
        target = room;
        Arrived = false;

        // Garis pemandu (rata di lantai)
        var lineGo = new GameObject("GuideLine");
        lineGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        line = lineGo.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.alignment = LineAlignment.TransformZ;
        line.widthMultiplier = lineWidth;
        line.material = lineMaterial;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        // Penanda tujuan: segitiga (piramida) terbalik
        marker = new GameObject("DestinationMarker");
        marker.AddComponent<MeshFilter>().mesh = CreateInvertedPyramid(0.18f, 0.35f);
        marker.AddComponent<MeshRenderer>().material = destinationMaterial;
    }

    public void StopGuidance()
    {
        target = null;
        Arrived = false;
        if (line != null) Destroy(line.gameObject);
        if (marker != null) Destroy(marker);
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

        if (!Arrived && Distance < arrivalDistance)
        {
            Arrived = true;
            Handheld.Vibrate();
        }

        line.enabled = !Arrived;
        if (!Arrived)
        {
            float y = t.y + 0.02f; // sedikit di atas lantai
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
        marker.transform.position = t + Vector3.up * (1.2f + bob);
        marker.transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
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
```

### 4.5 `DemoUI.cs`

UI dibuat seluruhnya lewat kode supaya kamu tidak perlu menyusun Canvas manual di editor.

```csharp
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
        planeManager = FindFirstObjectByType<ARPlaneManager>();
        EnsureEventSystem();
        BuildUI();
    }

    void Start()
    {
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
        if (FindFirstObjectByType<EventSystem>() != null) return;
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
```

> Kalau ada error merah setelah menempel semua skrip, baca bagian 9 (Pemecahan masalah) sebelum mengubah kode.

---

## 5. Pasang skrip di scene

1. Di Hierarchy, klik kanan area kosong, pilih **Create Empty**, lalu ganti nama objeknya menjadi `Demo`.
2. Pilih objek `Demo`. Di Inspector, klik **Add Component**, lalu tambahkan **satu per satu**:
   - `RoomManager`
   - `PlacementController`
   - `GuidanceController`
   - `DemoUI`
3. Isi slot material (seret dari `Assets/Materials` ke kolom di Inspector):

| Komponen | Slot | Material |
|---|---|---|
| `RoomManager` | Room Marker Material | `MatRoomMarker` |
| `GuidanceController` | Line Material | `MatGuideLine` |
| `GuidanceController` | Destination Material | `MatDestination` |

4. Pada `GuidanceController`, biarkan **Arrival Distance = 1** dan **Line Width = 0.2** untuk awal. Nilai ini dituning di bagian 8.
5. Simpan scene dengan **Ctrl+S**.

---

## 6. Cek di editor

AR sebenarnya tidak berjalan di editor, jadi ini hanya untuk memastikan kode terkompilasi dan UI muncul.

1. Pastikan **Console** (Window, General, Console) tidak menampilkan error merah.
2. Tekan **Play**. Di **Game view**, kamu seharusnya melihat bar status di atas dan dua tombol di bawah (**Tambah Ruangan** dan **Navigasi**).
3. Klik **Navigasi**. Panel daftar muncul dengan pesan "Belum ada ruangan".
4. Tekan **Play** lagi untuk berhenti.

Kalau tampilan UI sudah muncul, kode sudah tersambung dengan benar. Uji AR yang sesungguhnya dilakukan di HP.

---

## 7. Build APK dan pasang di HP

### 7.1 Build

1. Buka **File, Build Profiles**, pilih **Android**, dan pastikan `KosDemo` satu-satunya scene yang tercentang.
2. Klik **Build** (bukan Build And Run, kalau HP belum tersambung).
3. Buat folder `Builds` di dalam folder proyek, beri nama file `KosDemo.apk`, lalu simpan.
4. Tunggu build selesai. Build pertama paling lama (IL2CPP dan Gradle). Pastikan internet aktif.

Folder `Builds` sudah diabaikan oleh `.gitignore`, jadi APK tidak ikut terunggah.

### 7.2 Pasang di HP temanmu

**Cara A: lewat USB (disarankan)**

1. Di HP teman: aktifkan **Opsi pengembang** (ketuk **Nomor build** 7 kali di Tentang ponsel), lalu aktifkan **Debugging USB**.
2. Sambungkan HP ke komputer dengan kabel USB, lalu izinkan debugging di layar HP.
3. Di Unity, **Build Profiles** akan menampilkan HP di **Run Device**. Pilih HP itu lalu klik **Build And Run**. Atau pasang APK lewat terminal:

```
adb install -r Builds\KosDemo.apk
```

**Cara B: kirim file APK**

1. Kirim `KosDemo.apk` ke HP teman (kabel, Drive, atau aplikasi pesan).
2. Di HP teman, buka file APK, izinkan **Pasang dari sumber ini** bila diminta, lalu instal.

### 7.3 Pertama kali dijalankan

Izinkan akses kamera saat diminta. Pastikan **Google Play Services for AR** terpasang dan terbarui di HP itu.

---

## 8. Uji dan skenario demo

### 8.1 Alur uji dasar

1. Buka aplikasi di kos. Arahkan kamera ke lantai dan gerakkan HP perlahan sampai pesan "Arahkan kamera ke lantai..." hilang (bidang lantai terdeteksi).
2. Tekan **Tambah Ruangan**.
3. Berdiri di depan pintu kamar pertama, **ketuk lantai** di depan pintu. Panel nama muncul. Ketik nama (mis. "Kamar 1") lalu **Simpan**. Bola hijau dengan label muncul.
4. Ulangi untuk 2 sampai 3 ruangan lain (kamar mandi, dapur, kamar lain).
5. Tekan **Navigasi**, pilih ruangan tujuan.
6. Ikuti garis di lantai. Cek jarak yang berkurang di bawah layar.
7. Saat dekat, garis hilang, penanda kuning melayang, dan tulisan **TIBA** muncul. HP bergetar.
8. Tekan **Berhenti** untuk kembali, lalu coba tujuan lain.

### 8.2 Skenario pengujian

| No | Skenario | Hasil yang diharapkan |
|---|---|---|
| 1 | Tambah ruangan di lantai bertekstur | Penanda muncul tepat di titik ketukan |
| 2 | Tambah ruangan tanpa mengisi nama | Nama otomatis "Ruangan N" |
| 3 | Pilih tujuan lalu berjalan mendekat | Jarak berkurang, garis mengikuti |
| 4 | Tiba di tujuan | Garis hilang, tulisan TIBA, getar |
| 5 | Tekan Berhenti lalu pilih tujuan lain | Garis dan penanda berpindah ke tujuan baru |
| 6 | Ketuk tombol saat mode Tambah | Tidak menambah ruangan secara tidak sengaja |
| 7 | Gerakkan HP cepat atau cahaya redup | Pelacakan sempat goyang tapi pulih |
| 8 | Tutup lalu buka lagi aplikasi | Ruangan kosong (sesuai batasan MVP) |

### 8.3 Penyesuaian cepat (tuning)

Ubah di Inspector objek `Demo` lalu build ulang:

| Gejala | Ubah |
|---|---|
| Tiba terdeteksi terlalu cepat atau lambat | `Arrival Distance` pada `GuidanceController` (coba 0,7 sampai 1,5) |
| Garis terlalu tipis atau tebal | `Line Width` (coba 0,15 sampai 0,4) |
| Penanda tujuan terlalu tinggi atau rendah | Angka `1.2f` pada baris `marker.transform.position` di `GuidanceController.cs` |

---

## 9. Pemecahan masalah

| Gejala | Kemungkinan penyebab | Solusi |
|---|---|---|
| Error merah "The name ... does not exist" atau "Type ... not found" | Nama skrip tidak sama dengan nama class, atau skrip belum disimpan | Cek nama file sama persis dengan class (`RoomManager.cs`, dst.), simpan semua |
| Error di `FindFirstObjectByType` | Versi Unity lama | Gunakan Unity 6000.3.x; atau ganti dengan `FindObjectOfType` |
| Error di `trackables.count` | Perbedaan versi AR Foundation | Pastikan AR Foundation 6.x terpasang (Package Manager) |
| Error `ARPlane.alignment` | Versi AR Foundation berbeda | Hapus pengecekan `alignment`, lalu hanya terima `hit.trackable is ARPlane` |
| Objek berwarna merah muda (pink) | Shader tidak cocok dengan URP | Pastikan material memakai `Universal Render Pipeline/Unlit` |
| Garis tidak terlihat | Render Face bukan Both, atau garis tertutup | Atur Render Face = Both; naikkan `Line Width` |
| Label nama tidak terlihat | Teks terlalu kecil atau font belum termuat | Naikkan `characterSize` di `RoomManager.cs` (mis. 0,06); label bersifat opsional, bola penanda tetap jadi acuan |
| Tombol UI tidak merespons | Modul input pada EventSystem tidak cocok | Pilih objek EventSystem, ganti modul input menjadi **Input System UI Input Module** (tombol Replace di Inspector) |
| Mengetuk lantai tidak menambah ruangan | Mode Tambah tidak aktif, atau lantai belum terdeteksi | Tekan Tambah Ruangan; gerakkan HP sampai bidang lantai terdeteksi; pastikan Detection Mode memuat Horizontal |
| Ketukan menaruh kubus bawaan template | Object Spawner masih aktif | Nonaktifkan objek Object Spawner (bagian 2) |
| UI template menumpuk dengan UI kita | Canvas bawaan template aktif | Nonaktifkan canvas bawaan template (bukan EventSystem) |
| Garis melenceng setelah berjalan jauh | Drift pelacakan | Normal untuk MVP; kurangi dengan lantai bertekstur dan cahaya cukup; solusi lanjutan di bagian 10 |
| Build gagal | Modul Android, SDK, atau koneksi | Cek Console build; pastikan Android Build Support dan internet aktif |
| APK tidak bisa dipasang | HP tidak mendukung ARCore atau izin instal belum aktif | Gunakan HP yang mendukung ARCore; izinkan instal dari sumber tidak dikenal |

Kalau ada error yang tidak tercantum, salin teks error dari Console dan kirimkan untuk dianalisis.

---

## 10. Peningkatan setelah MVP

Urut dari yang paling berdampak untuk demo dan proyek kampus:

1. **Titik belok (waypoint) dan graf.** Izinkan pengguna menaruh titik lorong, lalu hubungkan titik dan ruangan sebagai graf. Rute dihitung dengan Dijkstra sehingga garis mengikuti lorong dan tidak menembus dinding. Ini jembatan langsung ke arsitektur kampus.
2. **Garis bergaya racing line.** Pakai tekstur panah yang bergerak (texture scrolling) pada material garis, dan hanya tampilkan beberapa meter di depan pengguna.
3. **Anchor AR.** Tambahkan `ARAnchorManager` pada XR Origin dan pasang `ARAnchor` pada tiap penanda ruangan agar penanda lebih stabil terhadap drift.
4. **Penyimpanan data.** Simpan daftar ruangan ke file JSON (misalnya di `Application.persistentDataPath`) dengan posisi relatif terhadap gambar acuan (ARCore Augmented Images) di pintu, sehingga data bisa dimuat ulang di sesi berikutnya. Ini cikal bakal sistem checkpoint indoor.
5. **Edit dan hapus ruangan**, serta pencarian ruangan lewat kolom teks.
6. **Panah tepi layar** saat tujuan di luar pandangan.
7. **Pindah ke kampus:** tambahkan paket ARCore Extensions untuk AR Foundation (Geospatial) untuk outdoor, dan graf bertingkat outdoor-indoor sesuai dokumen arsitektur.

---

## 11. Simpan ke Git

Setelah MVP berjalan, simpan hasilnya. Buka cmd di folder proyek, lalu:

```
git status
git add .
git commit -m "MVP demo kos: tambah ruangan, garis pemandu, penanda tiba"
git push
```

Pastikan `git status` tidak menampilkan `Library`, `Temp`, `Logs`, atau `Builds`. Beri tag versi bila perlu:

```
git tag mvp-kos-v1
git push origin mvp-kos-v1
```

README repo sudah memuat deskripsi proyek, versi Unity 6000.6.12f1, cara membuka dan menyiapkan scene, cara memakai aplikasi, serta batasan MVP.

---

## 12. Checklist MVP

**Persiapan scene**
- [x] Scene `KosDemo` dibuat dan satu-satunya di daftar scene build
- [x] Object Spawner bawaan template dinonaktifkan
- [x] AR Plane Manager dan AR Raycast Manager ada di XR Origin
- [x] Tiga material dibuat dengan Render Face = Both

**Kode**
- [x] Enam skrip dibuat dan lolos kompilasi C# di Unity
- [x] Objek `Demo` berisi `RoomManager`, `PlacementController`, `GuidanceController`, `DemoUI`
- [x] Semua slot material terisi
- [ ] UI tampil di Game view saat Play

**Build dan uji**
- [x] APK berhasil dibangun ke `Build/SmartARNavigation-KosMVP.apk`
- [ ] APK terpasang dan berjalan di HP yang mendukung ARCore
- [ ] Lantai terdeteksi dan ketukan menambah ruangan
- [ ] Garis pemandu muncul menuju tujuan
- [ ] Penanda tujuan melayang dan deteksi tiba berfungsi
- [ ] Delapan skenario di bagian 8 dicoba dan dicatat hasilnya

**Penutup**
- [ ] Kode di-commit dan di-push ke GitHub
- [ ] README baru ditulis
- [ ] Video demo singkat direkam (tambah ruangan, pilih tujuan, ikuti garis, tiba)
