# Dokumentasi Proyek: Smart AR Navigation Kampus (Versi Unity)

Aplikasi Android berbasis Augmented Reality (AR) yang memandu pengguna menuju gedung atau ruangan tujuan melalui garis pemandu (*guiding line*) dan penanda tujuan (*destination marker*) yang tampil langsung di kamera.

> **Ini adalah versi pembaruan** dari dokumentasi sebelumnya yang berbasis Kotlin dan SceneView. Proyek kini dikerjakan dengan **Unity + AR Foundation + ARCore**. Konsep, fitur, arsitektur berlapis, dan algoritma tetap sama; yang berubah adalah teknologi, struktur proyek, kode, dan alur pengerjaan. Daftar perubahan ada di [bagian 1.2](#12-perubahan-dari-versi-kotlin).
>
> Potongan kode bersifat **contoh konseptual**; sesuaikan dengan versi paket yang terpasang (cek dokumentasi resmi Unity AR Foundation dan ARCore Extensions).

---

## Daftar Isi

1. [Ringkasan Proyek](#1-ringkasan-proyek)
2. [Fitur](#2-fitur)
3. [Asumsi dan Batasan](#3-asumsi-dan-batasan)
4. [Teknologi dan Instalasi](#4-teknologi-dan-instalasi)
5. [Arsitektur Sistem](#5-arsitektur-sistem)
6. [Struktur Proyek](#6-struktur-proyek)
7. [Model Data](#7-model-data)
8. [Algoritma Inti](#8-algoritma-inti)
9. [Rancangan UI dan Objek AR](#9-rancangan-ui-dan-objek-ar)
10. [Step by Step Pengerjaan](#10-step-by-step-pengerjaan)
11. [Rencana Pengujian](#11-rencana-pengujian)
12. [Risiko dan Mitigasi](#12-risiko-dan-mitigasi)
13. [Timeline dan Checklist](#13-timeline-dan-checklist)
14. [Referensi](#14-referensi)

---

## 1. Ringkasan Proyek

### 1.1 Gambaran

| Item | Isi |
|---|---|
| Nama | Smart AR Navigation Kampus |
| Platform | Android (perangkat yang mendukung ARCore) |
| Engine dan bahasa | Unity 6000.3.24f1 (LTS), C# |
| Kerangka AR | AR Foundation + ARCore XR Plugin; ARCore Extensions untuk Geospatial (outdoor) |
| Jenis AR | Markerless AR (motion tracking, plane detection, Geospatial) dipadu marker checkpoint untuk indoor |
| Cakupan rute | Outdoor dan indoor |
| Repositori | `github.com/anubluskrin/smart-ar-navigation` |

**Pengalaman pengguna**

1. Pengguna mencari nama tempat atau ruangan.
2. Pengguna menyalakan kamera; garis pemandu seperti *racing line* muncul di lantai atau jalan menuju tujuan.
3. Saat tiba, penanda segitiga terbalik melayang (ala GTA San Andreas) muncul di lokasi tujuan.

**Strategi dua tahap**

| Tahap | Lokasi | Tujuan |
|---|---|---|
| Tahap 1: MVP demo | Kos (satu lantai, beberapa ruangan) | Membuktikan alur inti: tambah ruangan, pilih tujuan, garis pemandu, penanda tiba |
| Tahap 2: Kampus | Satu rute outdoor dan satu gedung | Menambah Geospatial (outdoor), marker checkpoint (indoor), dan transisi |

Panduan rinci pengerjaan MVP tahap 1 ada di dokumen terpisah: `Panduan_MVP_Smart_AR_Navigation_Kos.md`.

### 1.2 Perubahan dari versi Kotlin

| Aspek | Versi Kotlin (lama) | Versi Unity (sekarang) |
|---|---|---|
| Bahasa dan IDE | Kotlin, Android Studio | C#, Unity Editor (Visual Studio/Rider/VS Code untuk skrip) |
| Kerangka AR | ARCore SDK langsung | AR Foundation + ARCore XR Plugin |
| Render 3D | SceneView | Render bawaan Unity (URP), `LineRenderer`, mesh dan material |
| UI | Jetpack Compose | uGUI (Canvas) |
| Database lokal | Room (SQLite) | JSON (`JsonUtility`) dan `ScriptableObject` |
| Marker indoor | Augmented Images (ARCore) | `ARTrackedImageManager` (AR Foundation, memakai mesin ARCore yang sama) |
| Geospatial (outdoor) | ARCore Geospatial API | ARCore Extensions for AR Foundation |
| Peta mini | Google Maps SDK/OSM | Kamera ortografik top-down (indoor) atau gambar peta statis (outdoor) |
| Struktur kode | Paket Kotlin per lapisan | Folder `Assets/Scripts` per lapisan, komponen `MonoBehaviour` |
| Build | Gradle lewat Android Studio | Build Profiles Unity (IL2CPP, ARM64) menghasilkan APK |
| Ukuran dan waktu build | Lebih ringan | APK lebih besar dan build lebih lama |

**Alasan beralih ke Unity**

- Proyek AR dasar (deteksi lantai dan penempatan objek) sudah terbukti berjalan di perangkat uji.
- Efek visual inti (garis pemandu, penanda melayang) lebih cepat dibuat dan dituning di Unity.
- Waktu pengerjaan tugas terbatas, sehingga memakai pondasi yang sudah berjalan menekan risiko.

**Yang tidak berubah:** fitur, model graf kampus bertingkat, algoritma pencarian rute, mesin status navigasi, strategi marker checkpoint, rencana pengujian, dan struktur lapisan arsitektur.

---

## 2. Fitur

### 2.1 Fitur inti (MVP, wajib)

| ID | Fitur | Deskripsi | Kriteria selesai |
|---|---|---|---|
| F-01 | Pencarian dan pemilihan lokasi | Cari atau pilih tempat berdasarkan nama atau kategori | Daftar tampil dan tujuan bisa dipilih |
| F-02 | Tambah ruangan (demo kos) | Ketuk lantai, beri nama, ruangan tersimpan sebagai titik | Penanda dan label muncul di titik ketukan |
| F-03 | Rute otomatis | Hitung rute dari posisi pengguna ke tujuan | Rute valid pada graf |
| F-04 | Guiding line AR | Jalur 3D di lantai atau jalan menuju tujuan | Garis terlihat stabil dan mengikuti rute |
| F-05 | Penanda tujuan | Segitiga terbalik melayang di lokasi tujuan | Terlihat dari jauh, berputar dan naik turun |
| F-06 | Deteksi kedatangan | Mengenali bahwa pengguna sudah sampai | Terpicu pada ambang jarak yang ditetapkan |

### 2.2 Fitur pendukung

| ID | Fitur | Deskripsi | Prioritas |
|---|---|---|---|
| F-07 | Peta mini | Peta 2D kecil sebagai pendamping | Tinggi |
| F-08 | Indikator jarak dan waktu | Teks "120 m, 2 menit" di layar AR | Tinggi |
| F-09 | Panah arah tepi layar | Menunjuk tujuan di luar pandangan | Sedang |
| F-10 | Instruksi belokan | "Belok kiri 10 m lagi" (teks, opsional suara) | Sedang |
| F-11 | Re-routing | Hitung ulang saat pengguna menyimpang | Tinggi |
| F-12 | Kalibrasi dan checkpoint | Pemindaian gambar marker untuk mengoreksi posisi indoor | Tinggi (wajib indoor) |
| F-13 | Transisi outdoor ke indoor | Pindah mode lokalisasi di pintu gedung | Tinggi |
| F-14 | Peringatan kondisi | "Cahaya terlalu gelap", "Gerakkan ponsel perlahan", "Perhatikan sekitar" | Sedang |
| F-15 | Titik belok (waypoint) | Pengguna menaruh titik lorong agar rute tidak menembus dinding | Tinggi (setelah MVP) |
| F-16 | Penyimpanan data | Daftar ruangan dan titik bertahan antar sesi (JSON) | Tinggi (setelah MVP) |

### 2.3 Fitur pengembangan lanjutan

| ID | Fitur | Deskripsi |
|---|---|---|
| F-17 | Multi-lantai | Rute lewat tangga atau lift dengan instruksi pindah lantai |
| F-18 | Kategori dan favorit | Kantin, toilet, musala, ATM; simpan favorit |
| F-19 | Info tempat | Jam buka, jadwal kelas saat tiba |
| F-20 | Mode offline | Data lokal penuh tanpa internet (indoor) |
| F-21 | Aksesibilitas | Rute tanpa tangga, suara pemandu |
| F-22 | Editor/admin | Kelola lokasi, node, dan checkpoint tanpa mengubah kode |

---

## 3. Asumsi dan Batasan

- Perangkat mendukung **ARCore**, memiliki kamera belakang, sensor gerak, dan GPS. Pengujian AR dilakukan di perangkat yang mendukung ARCore (tidak semua perangkat anggota tim mendukung).
- **Outdoor** bergantung pada ARCore Geospatial API (internet dan cakupan data pemetaan visual/Street View). Jika kampus tidak tercakup, mode outdoor memakai GPS biasa dengan akurasi lebih rendah.
- **Indoor** tidak bisa mengandalkan GPS. Posisi dijaga oleh ARCore motion tracking dan dikoreksi lewat marker checkpoint.
- Lantai polos tanpa tekstur dan cahaya redup menurunkan kualitas pelacakan.
- Tahap 1 dibatasi pada **kos satu lantai**; tahap 2 pada **satu rute outdoor dan satu gedung** kampus.
- Pada MVP, data ruangan hanya bertahan selama aplikasi terbuka; penyimpanan antar sesi ditambahkan setelahnya (F-16).
- Aplikasi bukan pengganti kewaspadaan: pengguna tetap harus memperhatikan lingkungan saat berjalan.
- APK hasil build memakai debug keystore (untuk uji internal, bukan distribusi Play Store).

---

## 4. Teknologi dan Instalasi

### 4.1 Daftar teknologi

| Kategori | Teknologi | Fungsi |
|---|---|---|
| Engine | Unity 6000.3.24f1 (LTS) | Pengembangan, rendering, build |
| Bahasa | C# | Seluruh logika aplikasi |
| Render pipeline | Universal Render Pipeline (URP) | Material dan shader (mis. Unlit untuk garis dan penanda) |
| Kerangka AR | AR Foundation (6.x) | API AR: sesi, plane, raycast, anchor, tracked image |
| Provider AR | ARCore XR Plugin | Implementasi AR di Android |
| Geospatial | ARCore Extensions for AR Foundation | Posisi global (lat, lng, heading), geospatial anchor, cek ketersediaan VPS |
| Template | AR Mobile (Unity) | Rig AR dan konfigurasi awal |
| Input | Input System | Ketukan dan sentuhan |
| Interaksi | XR Interaction Toolkit (bawaan template) | Rig dan interaksi bawaan template |
| UI | uGUI (Canvas, Text, Button, InputField) | Antarmuka pencarian, daftar, HUD |
| Data | JSON dengan `JsonUtility`, `ScriptableObject` | Graf kampus, lokasi, checkpoint |
| Algoritma | Dijkstra (implementasi sendiri) | Rute terpendek |
| Marker indoor | `ARTrackedImageManager` + `XRReferenceImageLibrary` | Koreksi posisi indoor |
| Peta mini | Kamera ortografik top-down | Peta pendamping |
| Model 3D | Mesh dibuat lewat kode atau Blender | Penanda tujuan |
| Desain UI | Figma (opsional) | Prototipe |
| Versi kontrol | Git dan GitHub | Kolaborasi |

### 4.2 Instalasi: persiapan lingkungan

**Langkah A: Pasang Unity Hub dan Editor**

1. Unduh **Unity Hub** dari `unity.com/download`, pasang, lalu masuk dengan akun Unity (lisensi Personal).
2. Di Hub, tab **Installs, Install Editor**, pilih **6000.3.24f1** (jika tidak muncul, ambil dari halaman archive).
3. Centang modul **Android Build Support** beserta **OpenJDK** dan **Android SDK & NDK Tools**.
4. Tunggu instalasi selesai.

**Langkah B: Pasang Git**

1. Cek dengan `git --version` di terminal.
2. Jika belum ada: Windows dari `git-scm.com`, macOS `xcode-select --install`, Linux lewat manajer paket (`apt` atau `pacman`).
3. Atur identitas: `git config --global user.name "Nama"` dan `git config --global user.email "email@contoh.com"`.

**Langkah C: Siapkan perangkat uji**

1. Aktifkan **Opsi pengembang** (ketuk Nomor build 7 kali) dan **Debugging USB**.
2. Cek perangkat didukung di `developers.google.com/ar/devices`.
3. Pasang atau perbarui **Google Play Services for AR** dari Play Store.
4. Gunakan **perangkat fisik**; emulator tidak ideal untuk AR.

**Langkah D: Buat proyek Unity**

1. Unity Hub, **New project**, editor 6000.3.24f1, template **AR Mobile**.
2. Letakkan di folder dengan jalur **tanpa spasi dan karakter khusus** (disarankan).
3. Alihkan platform ke **Android** lewat File, Build Profiles, **Switch Platform**.
4. Di Project Settings, pastikan: XR Plug-in Management, tab Android, **ARCore** tercentang; Player, Scripting Backend **IL2CPP**; Target Architectures **ARM64**; Package Name milikmu sendiri.

**Langkah E: Siapkan Git untuk proyek**

1. Buat repositori kosong di GitHub (tanpa README/.gitignore).
2. Di folder proyek, buat `.gitignore` Unity (abaikan `Library`, `Temp`, `Logs`, `UserSettings`, `Builds`, `.vs`, `.vscode`, `*.csproj`, `*.sln`, `*.slnx`, `*.apk`, `/.plastic/`, `ignore.conf`).
3. Jalankan `git init`, `git branch -M main`, `git remote add origin <url>`, `git add .`, `git commit`, `git push -u origin main`.

**Langkah F: Siapkan Geospatial (tahap 2, outdoor)**

1. Buat proyek di Google Cloud Console dan aktifkan **ARCore API**.
2. Tambahkan paket **ARCore Extensions for AR Foundation** lewat Package Manager (**Add package from git URL**; ikuti URL dan versi pada dokumentasi resmi).
3. Atur autentikasi (API key atau keyless) di Project Settings sesuai panduan ARCore Extensions.
4. Tambahkan komponen **ARCore Extensions** dan **AR Earth Manager** ke scene, lalu aktifkan mode Geospatial pada konfigurasi.

> Detail langkah F berubah dari waktu ke waktu; ikuti panduan resmi di `developers.google.com/ar/develop/unity-arf/geospatial/enable`.

---

## 5. Arsitektur Sistem

### 5.1 Arsitektur berlapis

```
+----------------------------------------------------------------+
| LAPISAN PRESENTASI (UI)                                        |
| Beranda & Pencarian | Daftar Ruangan | HUD AR | Minimap        |
| (uGUI Canvas)   DemoUI / NavigationUI                          |
+----------------------------------------------------------------+
| LAPISAN LOGIKA NAVIGASI                                        |
| RoomManager | RouteService (Dijkstra) | NavigationController   |
| ArrivalDetector | OffRouteDetector | NavState (state machine)  |
+----------------------------------------------------------------+
| LAPISAN LOKALISASI                                             |
| OutdoorLocalizer (GPS + Geospatial, ARCore Extensions)         |
| IndoorLocalizer (motion tracking + marker checkpoint)          |
| LocalizationManager (pemilih mode + fusi posisi)               |
+----------------------------------------------------------------+
| LAPISAN RENDERING AR                                           |
| GuidanceController (LineRenderer) | DestinationMarker (mesh)   |
| TurnArrow | Billboard (label) | AnchorHelper                   |
+----------------------------------------------------------------+
| LAPISAN DATA                                                   |
| CampusData (JSON / ScriptableObject) | CampusGraph            |
| SaveSystem (persistentDataPath)                                |
+----------------------------------------------------------------+
| LAPISAN PLATFORM                                               |
| AR Foundation (ARSession, XROrigin, ARPlaneManager,            |
| ARRaycastManager, ARAnchorManager, ARTrackedImageManager)      |
| ARCore XR Plugin | ARCore Extensions | Input System            |
+----------------------------------------------------------------+
```

Setiap lapisan adalah kumpulan skrip C# dengan tanggung jawab jelas. Lapisan atas hanya memanggil lapisan di bawahnya, dan komunikasi antar-komponen memakai *event* (`System.Action`) agar longgar.

### 5.2 Tanggung jawab komponen

| Komponen | Jenis | Tanggung jawab |
|---|---|---|
| `DemoUI` / `NavigationUI` | `MonoBehaviour` | Membangun dan mengelola UI, meneruskan aksi pengguna |
| `RoomManager` | `MonoBehaviour` | Menyimpan daftar ruangan dan membuat penanda di dunia AR |
| `PlacementController` | `MonoBehaviour` | Mengubah ketukan layar menjadi titik di lantai (raycast ke plane) |
| `RouteService` | Kelas C# biasa | Membangun rute dari graf dengan Dijkstra |
| `NavigationController` | `MonoBehaviour` | Menyimpan rute aktif, waypoint berikutnya, sisa jarak, status navigasi |
| `ArrivalDetector` / `OffRouteDetector` | Kelas C# | Menentukan kedatangan dan penyimpangan jalur |
| `LocalizationManager` | `MonoBehaviour` | Memilih lokalisator aktif dan memberi posisi terpadu |
| `OutdoorLocalizer` | `MonoBehaviour` | Membaca pose geospasial (lat, lng, heading, akurasi) lewat `AREarthManager` |
| `IndoorLocalizer` | `MonoBehaviour` | Menjaga transformasi gedung ke dunia AR berdasarkan marker (`ARTrackedImageManager`) |
| `GuidanceController` | `MonoBehaviour` | Menggambar garis pemandu, penanda tujuan, dan deteksi tiba |
| `AnchorHelper` | `MonoBehaviour` | Membuat dan melepas `ARAnchor` agar objek menempel stabil |
| `SaveSystem` | Kelas C# | Membaca dan menulis data JSON |

### 5.3 Mesin status navigasi

```csharp
public enum NavState
{
    Idle,           // beranda
    RouteReady,     // tujuan dipilih, rute dihitung
    Calibrating,    // minta gerak ponsel / scan marker
    NavOutdoor,     // navigasi dengan Geospatial
    Transition,     // di pintu gedung, minta scan marker
    NavIndoor,      // navigasi dengan marker + motion tracking
    Arrived,        // tiba, tampil penanda tujuan
    TrackingLost    // pelacakan hilang, minta pemulihan
}
```

```
Idle -> RouteReady -> Calibrating -> NavOutdoor -> Transition -> NavIndoor -> Arrived
                                         |                          |
                                         +------ TrackingLost <-----+
```

Pada tahap 1 (demo kos) hanya `Idle`, `RouteReady`, `NavIndoor`, dan `Arrived` yang dipakai.

### 5.4 Dua mode lokalisasi

| | Outdoor | Indoor |
|---|---|---|
| Sumber posisi | GPS + ARCore Geospatial (ARCore Extensions) | ARCore motion tracking + marker checkpoint |
| Koordinat rute | Lat/lng | Koordinat lokal gedung (meter) |
| Koreksi | Otomatis (visual positioning) | Saat marker terdeteksi |
| Penempatan objek | Geospatial / terrain anchor | Anak dari objek `BuildingRoot` hasil transformasi |

### 5.5 Penyelarasan koordinat indoor (kunci akurasi)

Pendekatan Unity yang rapi: semua node indoor dijadikan **anak dari satu objek `BuildingRoot`**. Saat marker terdeteksi, posisi dan rotasi `BuildingRoot` diatur sehingga koordinat lokal gedung otomatis jatuh pada tempat yang benar di dunia AR.

Setiap checkpoint tersimpan dengan **pose marker pada koordinat gedung**. Saat kamera mengenali marker, AR Foundation memberi pose marker di **dunia AR**. Transformasinya:

```
worldFromBuilding = markerPoseInWorld * inverse(markerPoseInBuilding)
```

```csharp
// Contoh konseptual (Unity, memakai Matrix4x4 karena Pose tidak punya compose/inverse)
public void Align(Transform buildingRoot, Pose markerWorld, Pose markerBuilding)
{
    Matrix4x4 w = Matrix4x4.TRS(markerWorld.position, markerWorld.rotation, Vector3.one);
    Matrix4x4 b = Matrix4x4.TRS(markerBuilding.position, markerBuilding.rotation, Vector3.one);
    Matrix4x4 worldFromBuilding = w * b.inverse;

    buildingRoot.SetPositionAndRotation(
        worldFromBuilding.GetPosition(),
        worldFromBuilding.rotation);
}
```

Setiap kali marker terdeteksi lagi, `Align` dipanggil ulang sehingga drift terkoreksi. Karena node adalah anak dari `BuildingRoot`, garis pemandu indoor otomatis ikut bergeser ke tempat yang benar.

> **Catatan keputusan:** marker berupa gambar (`ARTrackedImageManager`) lebih disarankan daripada QR murni karena langsung memberi **pose 3D** marker. QR (mis. lewat paket pemindai) memberi isi kode dan posisi sudut 2D saja, sehingga pose 3D butuh hitungan tambahan.

### 5.6 Graf kampus bertingkat

```
[Graf Outdoor]  lat/lng
   Gerbang --- Persimpangan --- Pintu Gedung A  <-- node penghubung
                                      |
[Graf Indoor Gedung A]  x,y,z lokal + lantai
   Pintu A --- Lorong --- Tangga --- Lorong L2 --- Ruang 204
```

- Node **pintu masuk** menghubungkan graf outdoor dan indoor.
- Node **tangga/lift** menghubungkan antarlantai.
- Pathfinding berjalan pada satu graf gabungan; tiap node membawa atribut `zone` (`OUTDOOR` atau id gedung).
- Pada demo kos, graf berisi node ruangan dan node titik lorong yang ditaruh pengguna, semuanya dalam satu zona indoor.

### 5.7 Alur data saat navigasi

1. Pengguna memilih tujuan, lalu UI memanggil `NavigationController`.
2. `LocalizationManager` memberi posisi awal dan node terdekat.
3. `RouteService` menghitung rute; `NavigationController` menyimpan dan membaginya per zona.
4. Setiap frame: lokalisator memperbarui posisi; `OffRouteDetector` dan `ArrivalDetector` mengevaluasi.
5. `GuidanceController` memperbarui garis ke beberapa meter di depan pengguna.
6. Saat tiba, state menjadi `Arrived`; penanda tujuan dan informasi tempat ditampilkan.

---

## 6. Struktur Proyek

```
smart-ar-navigation/                  # root repositori (folder proyek Unity)
 ├─ Assets/
 │   ├─ Scenes/
 │   │   ├─ KosDemo.unity            # demo tahap 1 (kos)
 │   │   └─ Campus.unity             # tahap 2 (kampus)
 │   ├─ Scripts/
 │   │   ├─ Core/                    # NavState, Room, event
 │   │   ├─ Data/                    # CampusData, SaveSystem, model JSON
 │   │   ├─ Navigation/              # RouteService, NavigationController,
 │   │   │                           # ArrivalDetector, OffRouteDetector
 │   │   ├─ Localization/            # LocalizationManager, OutdoorLocalizer,
 │   │   │                           # IndoorLocalizer, CoordinateConverter
 │   │   ├─ ARRendering/             # GuidanceController, DestinationMarker,
 │   │   │                           # TurnArrow, Billboard, AnchorHelper
 │   │   ├─ Placement/               # PlacementController
 │   │   └─ UI/                      # DemoUI, NavigationUI, MiniMap
 │   ├─ Materials/                   # MatGuideLine, MatDestination, MatRoomMarker
 │   ├─ Prefabs/
 │   ├─ ReferenceImages/             # gambar marker + XRReferenceImageLibrary
 │   ├─ StreamingAssets/
 │   │   └─ campus_graph.json        # data seed node/edge/lokasi/checkpoint
 │   └─ (aset template: XR, XRI, MobileARTemplateAssets, Settings)
 ├─ Packages/                        # manifest.json (AR Foundation, ARCore, dst.)
 ├─ ProjectSettings/
 ├─ Docs/                            # dokumentasi dan panduan
 ├─ .gitignore
 └─ README.md
```

Folder yang **tidak** masuk Git: `Library`, `Temp`, `Logs`, `UserSettings`, `Builds`, berkas `.csproj`/`.sln`/`.slnx`.

---

## 7. Model Data

### 7.1 Kelas data (dapat diserialisasi ke JSON)

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BuildingData
{
    public string id;
    public string name;
    public string entranceNodeId;
}

[Serializable]
public class NodeData
{
    public string id;
    public string zone;        // "OUTDOOR" atau id gedung
    public string type;        // CORRIDOR, DOOR, STAIRS, ROOM, JUNCTION
    public int floor;
    public double lat, lng;    // node outdoor
    public Vector3 local;      // koordinat lokal gedung (meter), node indoor
}

[Serializable]
public class EdgeData
{
    public string fromId;
    public string toId;
    public float distance;     // meter
    public bool accessible = true;
}

[Serializable]
public class LocationData
{
    public string id;
    public string name;
    public string category;    // KELAS, LAB, KANTIN, TOILET, ...
    public string buildingId;
    public int floor;
    public string nodeId;
    public string description;
}

[Serializable]
public class CheckpointData
{
    public string id;
    public string imageName;   // nama gambar pada XRReferenceImageLibrary
    public float widthMeters;  // lebar fisik marker
    public string nodeId;
    public string buildingId;
    public Vector3 position;       // pose marker pada koordinat gedung
    public Vector3 eulerAngles;
}

[Serializable]
public class CampusData
{
    public List<BuildingData> buildings = new List<BuildingData>();
    public List<NodeData> nodes = new List<NodeData>();
    public List<EdgeData> edges = new List<EdgeData>();
    public List<LocationData> locations = new List<LocationData>();
    public List<CheckpointData> checkpoints = new List<CheckpointData>();
}
```

### 7.2 Contoh data seed (`campus_graph.json`)

```json
{
  "buildings": [
    { "id": "A", "name": "Gedung A", "entranceNodeId": "A_DOOR" }
  ],
  "nodes": [
    { "id": "GATE",   "zone": "OUTDOOR", "type": "JUNCTION", "lat": -7.0000, "lng": 110.0000 },
    { "id": "A_DOOR", "zone": "OUTDOOR", "type": "DOOR",     "lat": -7.0005, "lng": 110.0004 },
    { "id": "A_IN",   "zone": "A", "type": "DOOR",     "floor": 1, "local": { "x": 0,  "y": 0, "z": 0 } },
    { "id": "A_C1",   "zone": "A", "type": "CORRIDOR", "floor": 1, "local": { "x": 12, "y": 0, "z": 0 } },
    { "id": "A_R101", "zone": "A", "type": "ROOM",     "floor": 1, "local": { "x": 12, "y": 0, "z": 5 } }
  ],
  "edges": [
    { "fromId": "GATE",   "toId": "A_DOOR", "distance": 70 },
    { "fromId": "A_DOOR", "toId": "A_IN",   "distance": 1 },
    { "fromId": "A_IN",   "toId": "A_C1",   "distance": 12 },
    { "fromId": "A_C1",   "toId": "A_R101", "distance": 5 }
  ],
  "locations": [
    { "id": "L_R101", "name": "Ruang 101", "category": "KELAS",
      "buildingId": "A", "floor": 1, "nodeId": "A_R101" }
  ],
  "checkpoints": []
}
```

> Pada koordinat lokal Unity, sumbu **Y adalah tinggi** dan lantai berada pada bidang X-Z. Koordinat dan angka di atas hanyalah placeholder; ukur koordinat nyata di lapangan (lihat Fase 5).

### 7.3 Memuat dan menyimpan data

```csharp
using System.IO;
using UnityEngine;

public static class SaveSystem
{
    static string SavePath => Path.Combine(Application.persistentDataPath, "campus_data.json");

    // Muat data seed dari StreamingAssets (di Android perlu UnityWebRequest;
    // alternatif sederhana: simpan JSON sebagai TextAsset di folder Resources).
    public static CampusData LoadFromTextAsset(TextAsset asset)
        => JsonUtility.FromJson<CampusData>(asset.text);

    public static void Save(CampusData data)
        => File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));

    public static CampusData LoadSaved()
        => File.Exists(SavePath)
            ? JsonUtility.FromJson<CampusData>(File.ReadAllText(SavePath))
            : null;
}
```

Catatan: di Android, `StreamingAssets` dibaca lewat `UnityWebRequest`, bukan `File`. Cara paling sederhana adalah menyimpan seed sebagai `TextAsset` (di `Resources` atau direferensikan lewat Inspector).

---

## 8. Algoritma Inti

### 8.1 Pencarian rute (Dijkstra)

Dijkstra dipakai karena graf campuran (lat/lng dan meter lokal) menyulitkan heuristik A*. Bobot edge sudah dalam meter, dan graf kampus berukuran kecil sampai menengah, sehingga implementasi sederhana sudah cukup. (`PriorityQueue` bawaan .NET modern tidak tersedia di Unity, jadi pakai pencarian linear.)

```csharp
using System.Collections.Generic;

public static class RouteService
{
    public static List<string> ShortestPath(
        string start, string goal,
        Dictionary<string, List<(string to, float w)>> adj)
    {
        var dist = new Dictionary<string, float> { [start] = 0f };
        var prev = new Dictionary<string, string>();
        var open = new List<string> { start };
        var done = new HashSet<string>();

        while (open.Count > 0)
        {
            // ambil node terbuka dengan jarak terkecil
            string u = open[0];
            foreach (var n in open) if (dist[n] < dist[u]) u = n;
            open.Remove(u);
            if (!done.Add(u)) continue;
            if (u == goal) break;

            if (!adj.TryGetValue(u, out var neighbors)) continue;
            foreach (var (v, w) in neighbors)
            {
                float nd = dist[u] + w;
                if (!dist.TryGetValue(v, out float old) || nd < old)
                {
                    dist[v] = nd;
                    prev[v] = u;
                    if (!done.Contains(v)) open.Add(v);
                }
            }
        }

        if (!dist.ContainsKey(goal)) return null;
        var path = new List<string>();
        for (string at = goal; at != null; prev.TryGetValue(at, out at)) path.Add(at);
        path.Reverse();
        return path;
    }
}
```

Untuk rute ramah akses (F-21), saring tetangga agar hanya menyertakan edge dengan `accessible = true` saat membangun `adj`.

### 8.2 Menemukan node awal

- **Outdoor:** node outdoor terdekat dari posisi lat/lng (jarak Haversine).
- **Indoor:** node indoor terdekat dari posisi dalam koordinat lokal gedung (jarak Euclid) pada lantai yang sama. Posisi kamera dunia AR diubah ke koordinat gedung dengan `buildingRoot.InverseTransformPoint(...)`.

```csharp
public static double Haversine(double lat1, double lng1, double lat2, double lng2)
{
    const double R = 6371000.0;
    double dLat = (lat2 - lat1) * Mathf.Deg2Rad;
    double dLng = (lng2 - lng1) * Mathf.Deg2Rad;
    double a = System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
               System.Math.Cos(lat1 * Mathf.Deg2Rad) * System.Math.Cos(lat2 * Mathf.Deg2Rad) *
               System.Math.Sin(dLng / 2) * System.Math.Sin(dLng / 2);
    return 2 * R * System.Math.Asin(System.Math.Sqrt(a));
}
```

### 8.3 Deteksi kedatangan

```csharp
public class ArrivalDetector
{
    readonly float threshold;
    float insideSince = -1f;

    public ArrivalDetector(float thresholdMeters = 2.5f) { threshold = thresholdMeters; }

    public bool Update(float distanceToGoal, float time)
    {
        if (distanceToGoal <= threshold)
        {
            if (insideSince < 0f) insideSince = time;
            return time - insideSince >= 0.8f;   // tahan 0,8 detik agar tidak "berkedip"
        }
        insideSince = -1f;
        return false;
    }
}
```

Pada demo kos, ambang sekitar 1 meter. Untuk outdoor, naikkan ambang (mis. 5 m) sesuai akurasi Geospatial.

### 8.4 Deteksi keluar jalur (re-routing)

- Hitung jarak pengguna ke **segmen rute terdekat** (jarak titik ke garis, pada bidang X-Z).
- Jika jarak melebihi ambang (6 sampai 8 m di kampus; lebih kecil di kos) selama beberapa detik berturut-turut, hitung ulang rute dari posisi terkini.
- Beri jeda minimum antar re-routing (mis. 5 detik).

### 8.5 Garis pemandu 3D di Unity

1. Ambil waypoint rute dalam koordinat dunia AR (untuk indoor: node anak `BuildingRoot`, jadi `node.position` sudah koordinat dunia).
2. Potong rute hanya sejauh sekitar **15 sampai 25 m** di depan pengguna.
3. Gambar dengan `LineRenderer` (`useWorldSpace = true`, `alignment = TransformZ`, rotasi objek 90 derajat pada sumbu X agar rata di lantai). Atur material **Render Face = Both** supaya terlihat dari sisi mana pun.
4. Untuk efek *racing line*, pakai tekstur panah dan geser *texture offset* tiap frame searah rute.
5. Naikkan garis sekitar 2 cm dari lantai untuk menghindari *z-fighting*.
6. Perbarui titik secara berkala (bukan setiap frame) bila rute panjang.

### 8.6 Penghalusan posisi

Posisi dan heading dari sensor bisa berderak. Pakai `Vector3.SmoothDamp` atau *low-pass filter* sederhana sebelum dipakai untuk menggambar garis.

### 8.7 Lokalisasi outdoor (konseptual, ARCore Extensions)

```csharp
// Referensi komponen di scene
[SerializeField] AREarthManager earthManager;
[SerializeField] ARAnchorManager anchorManager;

void Update()
{
    // Pastikan Earth melacak sebelum membaca pose
    if (earthManager.EarthTrackingState == TrackingState.Tracking)
    {
        GeospatialPose pose = earthManager.CameraGeospatialPose;
        // pose.Latitude, pose.Longitude, pose.Heading,
        // pose.HorizontalAccuracy, pose.HeadingAccuracy
    }
}

// Cek ketersediaan VPS di sekitar kampus (sekali di awal)
// earthManager.CheckVpsAvailabilityAsync(lat, lng) -> hasil: tersedia / tidak

// Tempel objek pada koordinat geografis
// anchorManager.AddAnchor(lat, lng, altitude, rotasiEUN) atau terrain anchor
```

Gunakan nilai akurasi untuk menentukan kapan garis pemandu boleh ditampilkan. Jika akurasi buruk, tampilkan peringatan "Arahkan kamera ke bangunan sekitar". Nama kelas dan metode ARCore Extensions bisa berbeda antar versi; cocokkan dengan dokumentasi paket yang terpasang.

### 8.8 Lokalisasi indoor dengan gambar marker (konseptual)

```csharp
[SerializeField] ARTrackedImageManager imageManager;   // dengan XRReferenceImageLibrary
[SerializeField] Transform buildingRoot;

void OnEnable()  => imageManager.trackablesChanged.AddListener(OnImagesChanged);
void OnDisable() => imageManager.trackablesChanged.RemoveListener(OnImagesChanged);

void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
{
    foreach (var img in args.added)   Handle(img);
    foreach (var img in args.updated) Handle(img);
}

void Handle(ARTrackedImage img)
{
    if (img.trackingState != UnityEngine.XR.ARSubsystems.TrackingState.Tracking) return;

    var cp = FindCheckpoint(img.referenceImage.name);     // dari CampusData
    if (cp == null) return;

    var markerWorld    = new Pose(img.transform.position, img.transform.rotation);
    var markerBuilding = new Pose(cp.position, Quaternion.Euler(cp.eulerAngles));
    Align(buildingRoot, markerWorld, markerBuilding);     // lihat bagian 5.5
}
```

Pastikan gambar marker kaya detail dan kontras, ukuran fisiknya diisi akurat di `XRReferenceImageLibrary`, dan cek skor kualitas gambar di editor. API `trackablesChanged` berlaku di AR Foundation 6; pada versi lain event-nya bernama berbeda.

---

## 9. Rancangan UI dan Objek AR

### 9.1 Layar

| Layar | Isi utama |
|---|---|
| Onboarding | Penjelasan singkat dan permintaan izin kamera dan lokasi |
| Beranda | Kolom pencarian, kategori cepat, riwayat |
| Hasil pencarian / daftar ruangan | Daftar tempat (nama, gedung, lantai) |
| Detail lokasi | Info tempat, jarak, estimasi waktu, tombol **Mulai Navigasi** |
| Kalibrasi | Animasi ajakan menggerakkan ponsel atau memindai marker |
| Layar AR | Kamera, garis pemandu, jarak, instruksi, peta mini, tombol berhenti |
| Layar tiba | Penanda tujuan, info tempat, tombol selesai |

Pada MVP kos, UI dibangun lewat kode (`DemoUI`) dengan tombol **Tambah Ruangan**, **Navigasi**, daftar ruangan, HUD jarak, dan tombol **Berhenti**.

### 9.2 Objek AR

| Objek | Implementasi Unity | Catatan |
|---|---|---|
| Guiding line | `LineRenderer` rata di lantai, material URP Unlit (cyan) | Hanya tampil beberapa meter ke depan |
| Penanda tujuan | Mesh piramida terbalik buatan kode, material URP Unlit (kuning) | Berputar dan naik turun pelan; label nama tempat |
| Penanda ruangan | Bola kecil + `TextMesh` label yang selalu menghadap kamera (`Billboard`) | Hijau |
| Panah tepi layar | Gambar UI (uGUI) yang diputar sesuai arah tujuan | Muncul bila tujuan di luar pandangan |
| Penanda belokan | Mesh panah di titik belok | Muncul beberapa meter sebelum belokan |
| Highlight checkpoint | Bingkai di sekitar marker yang terdeteksi | Umpan balik pemindaian |

Prinsip: model low-poly, warna kontras tinggi, material **URP/Unlit dengan Render Face = Both**, skala konsisten, dan UI seminimal mungkin di layar AR. Gunakan material yang direferensikan lewat Inspector (bukan `Shader.Find`) agar shader tidak terpangkas saat build.

---

## 10. Step by Step Pengerjaan

Setiap fase memiliki **tujuan**, **langkah**, **keluaran**, dan **kriteria selesai (DoD)**. Kerjakan berurutan.

### Fase 0: Persiapan lingkungan *(selesai)*

**Tujuan:** lingkungan kerja siap dan aplikasi AR dasar bisa berjalan.

1. Pasang Unity Hub, editor 6000.3.24f1, dan modul Android (bagian 4.2 langkah A).
2. Pasang Git dan siapkan identitas (langkah B).
3. Siapkan perangkat uji yang mendukung ARCore (langkah C).

**Keluaran:** editor siap; perangkat uji teridentifikasi.
**DoD:** aplikasi AR bawaan terpasang dan berjalan di perangkat uji.

### Fase 1: Proyek dan repositori *(selesai)*

**Tujuan:** proyek baru terstruktur dan terhubung ke GitHub.

1. Buat proyek dari template AR Mobile dan alihkan ke Android (langkah D).
2. Pastikan ARCore aktif, IL2CPP, ARM64, dan Package Name sendiri.
3. Hubungkan ke repositori GitHub dengan `.gitignore` Unity (langkah E).

**Keluaran:** proyek `smart-ar-navigation` di GitHub.
**DoD:** push pertama sukses dan folder `Library` tidak ikut terunggah.

### Fase 2: MVP demo kos *(sedang dikerjakan)*

**Tujuan:** alur inti berjalan di kos: tambah ruangan, pilih tujuan, garis pemandu, penanda tiba.

Ikuti `Panduan_MVP_Smart_AR_Navigation_Kos.md`, ringkasnya:

1. Duplikat scene template menjadi `KosDemo`; nonaktifkan Object Spawner bawaan.
2. Buat tiga material (garis, penanda tujuan, penanda ruangan).
3. Buat skrip `Room`, `Billboard`, `RoomManager`, `PlacementController`, `GuidanceController`, `DemoUI`.
4. Pasang pada objek `Demo`, isi material di Inspector.
5. Build APK dan uji di perangkat uji.

**Keluaran:** APK demo kos.
**DoD:** tambah ruangan, pilih tujuan, ikuti garis, dan tiba berfungsi di perangkat uji.

> **Titik rilis MVP.** Beri tag Git `mvp-kos-v1` sebelum lanjut.

### Fase 3: Graf dan titik belok

**Tujuan:** rute mengikuti lorong dan tidak menembus dinding.

1. Tambahkan mode **Tambah Titik Lorong** (ketuk lantai tanpa nama) yang membuat node tipe `CORRIDOR`.
2. Hubungkan node otomatis ke node terdekat (atau pengguna memilih pasangan) dan hitung bobot jarak.
3. Ganti garis lurus dengan rute hasil `RouteService.ShortestPath` (bagian 8.1).
4. Gambar garis melalui seluruh waypoint rute (bagian 8.5).
5. Tambahkan re-routing sederhana (bagian 8.4).

**Keluaran:** navigasi berbasis graf di kos.
**DoD:** rute melewati titik lorong yang benar dan menyesuaikan saat pengguna menyimpang.

### Fase 4: Penyimpanan data dan gambar acuan

**Tujuan:** data bertahan antar sesi dan posisi bisa dipulihkan.

1. Terapkan `CampusData` dan `SaveSystem` (bagian 7) untuk menyimpan ruangan, node, dan edge ke `persistentDataPath`.
2. Siapkan satu **gambar acuan** (poster atau marker) yang ditempel di pintu masuk.
3. Tambahkan `XRReferenceImageLibrary` dan `ARTrackedImageManager` pada XR Origin.
4. Simpan posisi semua node **relatif terhadap gambar acuan**. Saat aplikasi dibuka, deteksi gambar lalu panggil `Align` (bagian 5.5) untuk memuat ulang node di tempat yang benar.

**Keluaran:** demo kos dengan data persisten.
**DoD:** setelah aplikasi ditutup dan dibuka lagi, ruangan yang tersimpan muncul di posisi benar setelah memindai gambar acuan.

### Fase 5: Survei kampus dan pengumpulan data

**Tujuan:** menentukan cakupan prototipe kampus dan mengumpulkan data nyata.

1. Pilih **satu rute outdoor** (mis. gerbang ke satu gedung) dan **satu gedung** (satu lantai dulu).
2. Cek ketersediaan Street View di sekitar rute (indikator kelayakan Geospatial).
3. Catat **titik node outdoor** (gerbang, persimpangan, pintu gedung) beserta koordinat lat/lng dari titik sebenarnya.
4. Gambar **denah gedung**, tentukan titik asal (0,0) di pintu masuk, dan ukur jarak antar node.
5. Tentukan **lokasi checkpoint** indoor (pintu masuk, persimpangan, dekat tujuan; idealnya tiap 15 sampai 25 m).
6. Rancang gambar marker: kaya detail, kontras, tidak simetris, ukuran fisik tetap (mis. 30 x 30 cm).
7. Minta izin pengelola gedung untuk menempel marker saat uji.
8. Isi `campus_graph.json` dengan hasil survei.

Metode pemetaan yang disarankan: draf dari citra satelit dan denah, lalu verifikasi di lapangan. Untuk outdoor, hasil rekaman titik lewat Geospatial dijadikan data final; untuk indoor, ukur dari titik asal di marker pintu masuk.

**Keluaran:** data node, edge, lokasi, checkpoint, dan gambar marker.
**DoD:** data cukup membentuk rute dari gerbang ke minimal tiga ruangan.

### Fase 6: Navigasi outdoor (Geospatial)

**Tujuan:** garis AR mengikuti rute outdoor.

1. Tambahkan paket ARCore Extensions dan atur Geospatial (bagian 4.2 langkah F).
2. Implementasikan `OutdoorLocalizer` (bagian 8.7) yang mengalirkan posisi, heading, dan akurasi.
3. Ubah waypoint outdoor menjadi anchor geospasial di depan pengguna (15 sampai 25 m).
4. Pakai `GuidanceController` untuk menggambar garis pada anchor tersebut.
5. Tambahkan penghalusan posisi (bagian 8.6) dan peringatan akurasi rendah.
6. Uji berjalan di rute outdoor nyata dan catat penyimpangan.

**Keluaran:** garis pemandu outdoor berjalan.
**DoD:** garis terlihat mengikuti jalan dengan penyimpangan sesuai target pengujian.

> Bila Geospatial tidak tersedia di kampusmu, pakai GPS biasa dengan garis yang kurang presisi atau tambahkan checkpoint di area outdoor.

### Fase 7: Navigasi indoor di kampus

**Tujuan:** garis pemandu akurat di dalam gedung.

1. Cetak dan tempel marker di titik checkpoint (rata dan tidak mengkilap).
2. Daftarkan gambar ke `XRReferenceImageLibrary` dengan ukuran fisik yang benar.
3. Implementasikan `IndoorLocalizer` (bagian 8.8) dan `Align` (bagian 5.5) memakai `BuildingRoot`.
4. Instansiasi node gedung sebagai anak `BuildingRoot` sesuai data JSON.
5. Gambar garis indoor seperti Fase 6.
6. Beri umpan balik saat marker dikenali (bingkai, getar singkat) dan peringatan saat pelacakan hilang.
7. Uji di lorong; catat drift per jarak.

**Keluaran:** navigasi indoor dengan checkpoint.
**DoD:** garis indoor menempel di lantai dan terkoreksi setelah melewati marker.

### Fase 8: Transisi outdoor ke indoor

**Tujuan:** satu sesi navigasi menyambung dari luar ke dalam gedung.

1. Implementasikan `LocalizationManager` yang memilih lokalisator berdasarkan zona node saat ini.
2. Bagi rute menjadi segmen outdoor dan indoor di `NavigationController`.
3. Saat mendekati node pintu masuk: masuk state `Transition` dan tampilkan "Scan marker di pintu untuk lanjut".
4. Setelah marker pintu dipindai, pindah ke `NavIndoor` dan gambar segmen indoor.
5. Tangani arah sebaliknya (keluar gedung) dengan menunggu Geospatial stabil.
6. Uji rute penuh: gerbang, Gedung A, ruangan.

**Keluaran:** navigasi hybrid menyambung.
**DoD:** rute gerbang ke ruangan berjalan tanpa restart manual.

### Fase 9: Peta mini, peringatan, dan polish

**Tujuan:** pengalaman lebih tangguh.

1. Tambahkan peta mini lewat kamera ortografik top-down ke `RenderTexture` yang ditampilkan di `RawImage` (indoor).
2. Tambahkan indikator jarak dan waktu, instruksi belokan, serta panah tepi layar.
3. Tambahkan banner peringatan: cahaya gelap, pelacakan lemah, "Perhatikan sekitar".
4. Perhalus visual: tekstur panah bergerak pada garis, animasi UI.
5. Optimasi performa: batasi pembaruan garis, kurangi jumlah titik, lepas anchor yang tidak dipakai.
6. Tangani error: izin ditolak, tidak ada internet, VPS tidak tersedia, kamera gagal.

**Keluaran:** aplikasi stabil dan rapi.
**DoD:** tidak ada crash pada skenario uji utama.

### Fase 10: Pengujian menyeluruh

**Tujuan:** bukti aplikasi bekerja dan mudah digunakan.

1. Jalankan pengujian fungsional, akurasi, lingkungan, performa, dan kompatibilitas (bagian 11).
2. Lakukan uji kegunaan dengan 10 sampai 15 pengguna dan kuesioner SUS.
3. Catat temuan, perbaiki bug prioritas tinggi, lalu uji ulang.

**Keluaran:** laporan pengujian.
**DoD:** target pengujian tercapai atau ada penjelasan terdokumentasi untuk yang belum.

### Fase 11: Dokumentasi dan demo

**Tujuan:** siap dipresentasikan.

1. Tulis `README.md` repositori: deskripsi, versi Unity, cara membuka dan membangun, cara memakai, batasan.
2. Rekam video demo (tambah ruangan atau rute kampus, ikuti garis, tiba).
3. Siapkan slide: masalah, solusi AR, arsitektur, demo, hasil uji, kendala, pengembangan lanjutan.
4. Siapkan APK untuk dikumpulkan dan beri tag rilis di Git.

**Keluaran:** laporan, video, slide, APK.
**DoD:** semua deliverable lengkap.

---

## 11. Rencana Pengujian

| Jenis | Skenario | Kriteria keberhasilan |
|---|---|---|
| Unit | Dijkstra, deteksi kedatangan, off-route, transformasi koordinat (Unity Test Framework, mode Edit) | Semua kasus lulus |
| Fungsional | Tambah ruangan, pilih tujuan, garis tampil, tiba, re-routing | Alur lengkap tanpa error |
| Akurasi rute | Bandingkan jalur AR dengan jalur nyata di outdoor dan indoor | Selisih di bawah target (mis. 2 m) |
| Akurasi tiba | Jarak penanda tujuan ke titik sebenarnya | Dalam ambang yang ditetapkan |
| Persistensi | Tutup dan buka aplikasi, lalu pindai gambar acuan | Ruangan muncul di posisi benar |
| Lingkungan | Terang, redup, lantai polos, lantai bertekstur, siang, sore | Stabil atau ada peringatan jelas |
| Transisi | Outdoor ke indoor, indoor ke outdoor | Perpindahan berhasil tanpa kehilangan rute |
| Performa | Frame rate, suhu, baterai dalam 10 menit | Stabil, tidak ada panas berlebih |
| Kompatibilitas | Minimal 2 sampai 3 model ponsel | Berjalan di semua perangkat uji |
| Kegunaan | Tugas navigasi + kuesioner SUS | Skor SUS di atas 68 (target usulan) |
| Perbandingan | Waktu tempuh dan salah arah vs peta 2D | AR sama atau lebih baik |

**Metode pengumpulan data:** catat waktu tempuh, jumlah salah arah, keberhasilan tugas, skor SUS, dan komentar singkat. Untuk akurasi, tandai titik uji di lapangan dan ukur selisih dengan meteran.

---

## 12. Risiko dan Mitigasi

| Risiko | Dampak | Mitigasi |
|---|---|---|
| Perangkat anggota tim tidak mendukung ARCore | Pengujian AR terbatas | Pinjam perangkat teman sejak awal; kerjakan logika di editor; rekam video sebagai cadangan |
| Geospatial tidak mencakup kampus | Outdoor kurang presisi | Cek di Fase 5; fallback ke GPS dan checkpoint tambahan |
| Drift pelacakan indoor | Garis melenceng | Marker setiap 15 sampai 25 m; koreksi saat marker terdeteksi |
| Lantai polos, cahaya redup | Pelacakan gagal | Peringatan, marker lebih rapat, uji di jam berbeda |
| Marker sulit terdeteksi | Koreksi gagal | Gambar kaya detail, ukuran memadai, cetak matte |
| Build lambat dan APK besar | Siklus uji lambat | Gunakan Build And Run; kurangi aset; uji logika di editor |
| Shader terpangkas saat build (objek pink) | Visual rusak | Referensikan material lewat Inspector; pakai URP/Unlit |
| Ketidakcocokan versi paket (AR Foundation, ARCore Extensions) | Error kompilasi | Kunci versi paket; cocokkan kode dengan dokumentasi versi tersebut |
| Data graf salah ukur | Rute tidak akurat | Ukur ulang di lapangan, uji tiap segmen |
| Waktu pengerjaan terbatas | MVP tidak selesai | Kerjakan fase berurutan; amankan MVP kos lebih dulu |
| Pengguna menatap layar sambil berjalan | Risiko keselamatan | Peringatan "Perhatikan sekitar", garis hanya tampil dekat |

---

## 13. Timeline dan Checklist

### 13.1 Timeline usulan (8 minggu)

| Minggu | Fase | Fokus |
|---|---|---|
| 1 | 0, 1, 2 | Lingkungan, proyek, repositori, mulai MVP kos |
| 2 | 2 | MVP demo kos selesai dan diuji di perangkat |
| 3 | 3 | Graf dan titik belok |
| 4 | 4, 5 | Persistensi, survei dan data kampus |
| 5 | 6 | Navigasi outdoor (Geospatial) |
| 6 | 7, 8 | Indoor dengan marker, transisi |
| 7 | 9 | Peta mini, peringatan, polish |
| 8 | 10, 11 | Pengujian, dokumentasi, demo |

Bila waktu terbatas, tahap 2 dipersempit: satu rute outdoor dan satu gedung, sementara multi-lantai dan mode offline menjadi pengembangan lanjutan.

### 13.2 Checklist progres

**Persiapan**
- [x] Unity Hub dan editor 6000.3.24f1 terpasang dengan modul Android
- [x] Perangkat uji yang mendukung ARCore tersedia
- [x] Proyek dari template AR Mobile dibuat dan dialihkan ke Android
- [x] Repositori Git terhubung dengan `.gitignore` Unity

**MVP demo kos**
- [ ] Scene `KosDemo` dan material dibuat
- [ ] Skrip MVP terpasang tanpa error
- [ ] APK terbangun dan berjalan di perangkat uji
- [ ] Tambah ruangan, garis pemandu, penanda tujuan, dan deteksi tiba berfungsi

**Pengembangan lanjutan**
- [ ] Graf, titik belok, dan Dijkstra
- [ ] Penyimpanan data dan gambar acuan
- [ ] Rute dan lokasi kampus tersurvei, `campus_graph.json` terisi
- [ ] Navigasi outdoor dengan Geospatial
- [ ] Marker indoor dan transformasi `BuildingRoot`
- [ ] Transisi outdoor ke indoor menyambung
- [ ] Peta mini, re-routing, peringatan selesai
- [ ] Optimasi dan penanganan error selesai

**Penutup**
- [ ] Pengujian fungsional dan akurasi selesai
- [ ] Uji kegunaan (SUS) selesai
- [ ] README, video demo, slide, dan APK siap

---

## 14. Referensi

1. Azuma, R. T. (1997). A Survey of Augmented Reality. *Presence: Teleoperators and Virtual Environments*, 6(4), 355-385.
2. Milgram, P., dan Kishino, F. (1994). A Taxonomy of Mixed Reality Visual Displays. *IEICE Transactions on Information and Systems*, E77-D(12), 1321-1329.
3. Dijkstra, E. W. (1959). A Note on Two Problems in Connexion with Graphs. *Numerische Mathematik*, 1, 269-271.
4. Hart, P. E., Nilsson, N. J., dan Raphael, B. (1968). A Formal Basis for the Heuristic Determination of Minimum Cost Paths. *IEEE Transactions on Systems Science and Cybernetics*, 4(2), 100-107.
5. Brooke, J. (1996). SUS: A "Quick and Dirty" Usability Scale. Dalam *Usability Evaluation in Industry*. Taylor and Francis.
6. Nielsen, J. (1994). 10 Usability Heuristics for User Interface Design. Nielsen Norman Group.
7. Unity Technologies. Unity Manual dan AR Foundation Documentation (plane detection, raycast, anchor, tracked image). `https://docs.unity3d.com`
8. Google. ARCore Developer Documentation dan ARCore Extensions for AR Foundation (Geospatial). `https://developers.google.com/ar`
9. Unity Technologies. Universal Render Pipeline, Input System, dan Unity Test Framework Documentation. `https://docs.unity3d.com`
