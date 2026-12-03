# Dokumentasi Proyek: Smart AR Navigation Kampus

Aplikasi Android berbasis Augmented Reality (AR) yang memandu pengguna menuju gedung atau ruangan tujuan di kampus melalui garis pemandu (*guiding line*) dan penanda tujuan (*destination marker*) yang tampil langsung di kamera.

> Dokumen ini adalah acuan kerja: mencakup fitur, teknologi dan instalasi, arsitektur, struktur proyek, model data, algoritma, langkah pengerjaan bertahap, pengujian, risiko, dan checklist. Potongan kode bersifat **contoh konseptual**; sesuaikan dengan versi library yang kamu pakai (cek dokumentasi resmi ARCore dan SceneView).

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

| Item | Isi |
|---|---|
| Nama | Smart AR Navigation Kampus |
| Platform | Android (minimal perangkat yang mendukung ARCore) |
| Bahasa | Kotlin |
| Jenis AR | Markerless AR (motion tracking, Geospatial) dipadu marker checkpoint untuk indoor |
| Cakupan rute | Outdoor dan indoor |
| Pengalaman inti | Cari tujuan, nyalakan kamera, ikuti garis pemandu, tiba dengan penanda tujuan |

**Konsep pengalaman pengguna**

1. Pengguna mencari nama tempat atau ruangan.
2. Pengguna menyalakan kamera; garis pemandu seperti *racing line* pada game balap muncul di lantai atau jalan menuju tujuan.
3. Saat tiba, penanda berbentuk segitiga terbalik melayang (ala GTA San Andreas) muncul di lokasi tujuan.

---

## 2. Fitur

### 2.1 Fitur inti (MVP, wajib)

| ID | Fitur | Deskripsi | Kriteria selesai |
|---|---|---|---|
| F-01 | Pencarian lokasi | Cari tempat berdasarkan nama atau kategori | Mengetik "perpus" menampilkan hasil relevan dalam kurang dari 1 detik |
| F-02 | Detail lokasi | Nama, gedung, lantai, jarak, estimasi waktu, tombol Mulai | Informasi tampil sesuai data |
| F-03 | Rute otomatis | Hitung rute dari posisi pengguna ke tujuan | Rute valid pada graf kampus |
| F-04 | Guiding line AR | Jalur 3D di lantai atau jalan menuju tujuan | Garis terlihat stabil dan mengikuti rute |
| F-05 | Penanda tujuan | Segitiga terbalik melayang di lokasi tujuan | Muncul saat tiba dan terlihat dari jauh |
| F-06 | Deteksi kedatangan | Mengenali bahwa pengguna sudah sampai | Terpicu pada ambang jarak yang ditetapkan |

### 2.2 Fitur pendukung

| ID | Fitur | Deskripsi | Prioritas |
|---|---|---|---|
| F-07 | Peta mini | Peta 2D kecil sebagai pendamping | Tinggi |
| F-08 | Indikator jarak dan waktu | Teks "120 m, 2 menit" di layar AR | Tinggi |
| F-09 | Panah arah tepi layar | Menunjuk tujuan yang di luar pandangan | Sedang |
| F-10 | Instruksi belokan | "Belok kiri 10 m lagi" (teks, opsional suara) | Sedang |
| F-11 | Re-routing | Hitung ulang saat pengguna menyimpang | Tinggi |
| F-12 | Kalibrasi dan checkpoint | Pemindaian marker di titik tertentu untuk mengoreksi posisi indoor | Tinggi (wajib untuk indoor) |
| F-13 | Transisi outdoor ke indoor | Pindah mode lokalisasi di pintu gedung | Tinggi |
| F-14 | Peringatan kondisi | "Cahaya terlalu gelap", "Gerakkan ponsel perlahan", "Perhatikan sekitar" | Sedang |

### 2.3 Fitur pengembangan lanjutan (bonus)

| ID | Fitur | Deskripsi |
|---|---|---|
| F-15 | Multi-lantai | Rute lewat tangga atau lift dengan instruksi pindah lantai |
| F-16 | Kategori dan favorit | Kantin, toilet, musala, ATM; simpan tempat favorit |
| F-17 | Info tempat | Jam buka, jadwal kelas saat tiba |
| F-18 | Mode offline | Data lokal penuh tanpa internet (indoor) |
| F-19 | Aksesibilitas | Rute tanpa tangga, suara pemandu |
| F-20 | Panel admin | Kelola lokasi, node, dan checkpoint tanpa mengubah kode |

---

## 3. Asumsi dan Batasan

- Perangkat mendukung **ARCore** dan memiliki kamera belakang, sensor gerak, dan GPS.
- **Outdoor** bergantung pada ARCore Geospatial API, yang membutuhkan internet dan area yang tercakup data pemetaan visual (Street View). Jika tidak tersedia di kampusmu, mode outdoor jatuh ke GPS biasa dengan akurasi lebih rendah.
- **Indoor** tidak bisa mengandalkan GPS. Posisi dijaga oleh ARCore motion tracking dan dikoreksi lewat marker checkpoint.
- Lantai polos tanpa tekstur dan cahaya redup menurunkan kualitas pelacakan.
- Prototipe dibatasi pada **satu rute outdoor dan satu gedung** terlebih dahulu.
- Aplikasi bukan pengganti kewaspadaan: pengguna tetap harus memperhatikan lingkungan saat berjalan.

---

## 4. Teknologi dan Instalasi

### 4.1 Daftar teknologi

| Kategori | Teknologi | Fungsi |
|---|---|---|
| IDE | Android Studio | Pengembangan aplikasi |
| Bahasa | Kotlin | Bahasa utama |
| UI | Jetpack Compose | Antarmuka non-AR |
| AR engine | ARCore | Motion tracking, plane detection, Augmented Images, Geospatial |
| Render 3D | SceneView (modul AR) | Menampilkan objek 3D di atas ARCore |
| Lokalisasi outdoor | ARCore Geospatial API | Posisi dan arah presisi di luar ruangan |
| Marker indoor | ARCore Augmented Images (utama), QR dengan ML Kit (alternatif) | Koreksi posisi di dalam gedung |
| Database lokal | Room (SQLite) | Menyimpan lokasi, node, edge, checkpoint |
| Arsitektur | MVVM + Repository | Pemisahan UI, logika, dan data |
| Async | Kotlin Coroutines dan Flow | Pembaruan posisi dan rute |
| Peta mini | Google Maps SDK atau OpenStreetMap (osmdroid) | Peta 2D pendamping |
| Model 3D | Blender (opsional) | Membuat penanda tujuan |
| Desain | Figma | Prototipe UI |
| Versi kontrol | Git dan GitHub | Kolaborasi |

### 4.2 Instalasi: persiapan lingkungan

**Langkah A: Pasang Android Studio**

1. Unduh dari `developer.android.com/studio`.
2. Windows: jalankan installer lalu ikuti wizard. macOS: seret ke folder Applications. Linux: ekstrak arsip lalu jalankan `studio.sh` di folder `bin`.
3. Saat pertama dibuka, pilih **Standard** pada setup wizard agar Android SDK, platform tools, dan emulator ikut terpasang.

**Langkah B: Siapkan ponsel untuk debugging**

1. Di ponsel: **Pengaturan, Tentang ponsel**, ketuk **Nomor build** 7 kali untuk membuka opsi pengembang.
2. Aktifkan **Opsi pengembang, Debugging USB**.
3. Sambungkan ponsel ke komputer via kabel USB dan izinkan debugging saat muncul dialog.
4. Cek di Android Studio: ponsel muncul di daftar perangkat. (Atau jalankan `adb devices` di terminal.)

**Langkah C: Pastikan ponsel mendukung ARCore**

1. Cek daftar perangkat didukung di `developers.google.com/ar/devices`.
2. Pasang atau perbarui **Google Play Services for AR** dari Play Store di ponsel.
3. Emulator tidak ideal untuk uji AR dan lokasi nyata; gunakan **ponsel fisik**.

**Langkah D: Siapkan akses Geospatial API (untuk outdoor)**

1. Buat proyek di Google Cloud Console.
2. Aktifkan **ARCore API** pada proyek tersebut.
3. Siapkan autentikasi (API key atau keyless authorization) sesuai panduan resmi ARCore Geospatial.
4. Tambahkan konfigurasi di `AndroidManifest.xml` sesuai metode autentikasi yang dipilih.

> Detail langkah D berubah dari waktu ke waktu; ikuti panduan resmi di `developers.google.com/ar/develop/java/geospatial/enable`.

---

## 5. Arsitektur Sistem

### 5.1 Arsitektur berlapis

```
+----------------------------------------------------------------+
| LAPISAN PRESENTASI (UI)                                        |
| Beranda & Pencarian | Detail Lokasi | Layar AR | Minimap       |
| (Compose + ARScene)         ViewModel: HomeVM, NavigationVM    |
+----------------------------------------------------------------+
| LAPISAN DOMAIN / LOGIKA NAVIGASI                               |
| SearchLocationUseCase | ComputeRouteUseCase | RouteManager     |
| ArrivalDetector | OffRouteDetector | NavigationStateMachine    |
+----------------------------------------------------------------+
| LAPISAN LOKALISASI                                             |
| OutdoorLocalizer (GPS + Geospatial)                            |
| IndoorLocalizer (Motion Tracking + Marker Checkpoint)          |
| LocalizationManager (pemilih mode + fusi posisi)               |
+----------------------------------------------------------------+
| LAPISAN RENDERING AR                                           |
| GuidingLineRenderer | DestinationMarkerRenderer |              |
| TurnArrowRenderer | AnchorManager                              |
+----------------------------------------------------------------+
| LAPISAN DATA                                                   |
| Room DB (Location, Node, Edge, Checkpoint, Building)          |
| CampusGraphRepository | LocationRepository                     |
+----------------------------------------------------------------+
```

### 5.2 Tanggung jawab komponen

| Komponen | Tanggung jawab |
|---|---|
| `HomeViewModel` | Mengelola pencarian dan daftar hasil |
| `NavigationViewModel` | Menyimpan state sesi navigasi dan menggabungkan aliran posisi, rute, dan status |
| `ComputeRouteUseCase` | Membangun rute (daftar node) dari posisi pengguna ke tujuan |
| `RouteManager` | Menyimpan rute aktif, waypoint berikutnya, sisa jarak, dan membagi rute per segmen (outdoor atau indoor) |
| `ArrivalDetector` | Menentukan apakah pengguna sudah tiba |
| `OffRouteDetector` | Mendeteksi penyimpangan dari jalur untuk memicu re-routing |
| `LocalizationManager` | Memilih lokalisator aktif dan memberi posisi terpadu |
| `OutdoorLocalizer` | Membaca pose geospasial (lat, lng, heading, akurasi) |
| `IndoorLocalizer` | Menjaga transformasi antara dunia AR dan koordinat gedung berdasarkan marker |
| `GuidingLineRenderer` | Membangun dan memperbarui garis pemandu 3D |
| `DestinationMarkerRenderer` | Menampilkan segitiga terbalik di tujuan |
| `AnchorManager` | Membuat dan melepas anchor agar objek tetap menempel |

### 5.3 Mesin status navigasi

```kotlin
enum class NavState {
    IDLE,            // beranda
    ROUTE_READY,     // tujuan dipilih, rute dihitung
    CALIBRATING,     // minta gerak ponsel / scan marker
    NAV_OUTDOOR,     // navigasi dengan Geospatial
    TRANSITION,      // di pintu gedung, minta scan marker
    NAV_INDOOR,      // navigasi dengan marker + motion tracking
    ARRIVED,         // tiba, tampil penanda tujuan
    TRACKING_LOST    // pelacakan hilang, minta pemulihan
}
```

Perpindahan utama:

```
IDLE -> ROUTE_READY -> CALIBRATING -> NAV_OUTDOOR -> TRANSITION -> NAV_INDOOR -> ARRIVED
                                          |                            |
                                          +-------- TRACKING_LOST <----+
```

### 5.4 Dua mode lokalisasi

| | Outdoor | Indoor |
|---|---|---|
| Sumber posisi | GPS + ARCore Geospatial | ARCore motion tracking + marker checkpoint |
| Koordinat rute | Lat/lng | Koordinat lokal gedung (meter) |
| Koreksi | Otomatis (visual positioning) | Saat marker terdeteksi |
| Penempatan objek | Geospatial / terrain anchor | Anchor di ruang AR hasil transformasi |

### 5.5 Penyelarasan koordinat indoor (kunci akurasi)

Setiap checkpoint disimpan dengan **pose marker pada koordinat gedung**. Saat kamera mendeteksi marker, ARCore memberi pose marker di **dunia AR**. Dari dua pose itu dihitung transformasi dari koordinat gedung ke dunia AR:

```
worldFromBuilding = markerPoseInWorld * inverse(markerPoseInBuilding)
```

Semua waypoint indoor (koordinat gedung) lalu diubah ke dunia AR dengan `worldFromBuilding`, sehingga garis pemandu menempel tepat di lantai. Setiap marker yang terdeteksi lagi akan **memperbarui** transformasi ini dan menghapus akumulasi drift.

```kotlin
// Contoh konseptual (ARCore Pose)
fun updateAlignment(markerWorld: Pose, markerBuilding: Pose) {
    worldFromBuilding = markerWorld.compose(markerBuilding.inverse())
}

fun buildingToWorld(x: Float, y: Float, z: Float): FloatArray =
    worldFromBuilding.transformPoint(floatArrayOf(x, y, z))
```

> **Catatan keputusan:** marker berupa gambar (ARCore Augmented Images) lebih disarankan daripada QR murni, karena Augmented Images langsung memberi **pose 3D** marker. QR lewat ML Kit memberi isi kode (ID) dan posisi sudut di gambar 2D, sehingga pose 3D perlu hitungan tambahan. QR tetap berguna sebagai pengenal ID bila diperlukan.

### 5.6 Graf kampus bertingkat

```
[Graf Outdoor]  lat/lng
   Gerbang --- Persimpangan --- Pintu Gedung A  <-- node penghubung
                                      |
[Graf Indoor Gedung A]  x,y,lantai   (koordinat lokal)
   Pintu A --- Lorong --- Tangga --- Lorong L2 --- Ruang 204
```

- Node **pintu masuk** menghubungkan graf outdoor dan indoor.
- Node **tangga/lift** menghubungkan antarlantai.
- Pathfinding berjalan pada satu graf gabungan; setiap node membawa atribut `zone` (OUTDOOR atau INDOOR_<gedung>).

### 5.7 Alur data saat navigasi

1. Pengguna memilih tujuan, lalu `NavigationViewModel` memanggil `ComputeRouteUseCase`.
2. `LocalizationManager` memberi posisi awal dan node terdekat.
3. Pathfinding menghasilkan daftar node (waypoint), lalu `RouteManager` menyimpannya dan membaginya per zona.
4. Setiap frame AR: lokalisator memperbarui posisi, `OffRouteDetector` dan `ArrivalDetector` mengevaluasi.
5. `GuidingLineRenderer` memperbarui garis ke beberapa meter di depan pengguna.
6. Saat tiba, state menjadi `ARRIVED`, lalu `DestinationMarkerRenderer` menampilkan penanda.

---

## 6. Struktur Proyek

```
app/
 └─ src/main/
     ├─ AndroidManifest.xml
     ├─ assets/
     │   ├─ campus_graph.json          # seed node/edge/lokasi
     │   ├─ checkpoints/               # gambar marker (Augmented Images)
     │   └─ models/                    # model 3D (penanda tujuan, panah)
     ├─ java/com/kampus/arnav/
     │   ├─ App.kt
     │   ├─ MainActivity.kt
     │   ├─ di/                        # dependency injection (Hilt/Koin, opsional)
     │   ├─ data/
     │   │   ├─ local/
     │   │   │   ├─ AppDatabase.kt
     │   │   │   ├─ entity/            # LocationEntity, NodeEntity, EdgeEntity, ...
     │   │   │   └─ dao/
     │   │   ├─ repository/
     │   │   │   ├─ LocationRepository.kt
     │   │   │   └─ CampusGraphRepository.kt
     │   │   └─ seed/GraphSeeder.kt    # memuat campus_graph.json ke Room
     │   ├─ domain/
     │   │   ├─ model/                 # Location, Node, Edge, Route, Waypoint
     │   │   ├─ pathfinding/Dijkstra.kt
     │   │   ├─ usecase/
     │   │   │   ├─ SearchLocationUseCase.kt
     │   │   │   └─ ComputeRouteUseCase.kt
     │   │   └─ navigation/
     │   │       ├─ NavState.kt
     │   │       ├─ RouteManager.kt
     │   │       ├─ ArrivalDetector.kt
     │   │       └─ OffRouteDetector.kt
     │   ├─ localization/
     │   │   ├─ LocalizationManager.kt
     │   │   ├─ OutdoorLocalizer.kt
     │   │   ├─ IndoorLocalizer.kt
     │   │   └─ CoordinateConverter.kt
     │   ├─ ar/
     │   │   ├─ ArSessionController.kt
     │   │   ├─ AnchorManager.kt
     │   │   └─ render/
     │   │       ├─ GuidingLineRenderer.kt
     │   │       ├─ DestinationMarkerRenderer.kt
     │   │       └─ TurnArrowRenderer.kt
     │   └─ ui/
     │       ├─ theme/
     │       ├─ home/       (HomeScreen, HomeViewModel)
     │       ├─ detail/     (DetailScreen)
     │       ├─ nav/        (ArNavigationScreen, NavigationViewModel, MiniMap)
     │       └─ components/ (SearchBar, DistanceBanner, WarningBanner)
     └─ res/
```

---

## 7. Model Data

### 7.1 Entitas Room

```kotlin
@Entity(tableName = "building")
data class BuildingEntity(
    @PrimaryKey val id: String,
    val name: String,
    val entranceNodeId: String
)

@Entity(tableName = "node")
data class NodeEntity(
    @PrimaryKey val id: String,
    val zone: String,            // "OUTDOOR" atau id gedung
    val type: String,            // CORRIDOR, DOOR, STAIRS, ROOM, JUNCTION
    val floor: Int = 0,
    val lat: Double? = null,     // untuk node outdoor
    val lng: Double? = null,
    val x: Float? = null,        // koordinat lokal gedung (meter)
    val y: Float? = null,
    val z: Float? = null
)

@Entity(tableName = "edge", primaryKeys = ["fromId", "toId"])
data class EdgeEntity(
    val fromId: String,
    val toId: String,
    val distance: Float,         // meter
    val accessible: Boolean = true
)

@Entity(tableName = "location")
data class LocationEntity(
    @PrimaryKey val id: String,
    val name: String,
    val category: String,        // KELAS, LAB, KANTIN, TOILET, ...
    val buildingId: String?,
    val floor: Int,
    val nodeId: String,
    val description: String? = null
)

@Entity(tableName = "checkpoint")
data class CheckpointEntity(
    @PrimaryKey val id: String,
    val imageName: String,       // nama file marker di assets/checkpoints
    val widthMeters: Float,      // lebar fisik marker
    val nodeId: String,
    val buildingId: String,
    // pose marker pada koordinat gedung
    val px: Float, val py: Float, val pz: Float,
    val qx: Float, val qy: Float, val qz: Float, val qw: Float
)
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
    { "id": "A_IN",   "zone": "A", "type": "DOOR",     "floor": 1, "x": 0,  "y": 0, "z": 0 },
    { "id": "A_C1",   "zone": "A", "type": "CORRIDOR", "floor": 1, "x": 12, "y": 0, "z": 0 },
    { "id": "A_R101", "zone": "A", "type": "ROOM",     "floor": 1, "x": 12, "y": 5, "z": 0 }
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
  ]
}
```

> Koordinat contoh hanyalah placeholder. Ukur koordinat nyata di lapangan (lihat Fase 1).

---

## 8. Algoritma Inti

### 8.1 Pencarian rute (Dijkstra)

Dijkstra dipakai karena graf campuran (lat/lng dan meter lokal) menyulitkan heuristik A*. Bobot edge sudah dalam meter, jadi Dijkstra cukup untuk graf kampus berukuran kecil sampai menengah.

```kotlin
data class RouteResult(val nodeIds: List<String>, val totalDistance: Float)

fun shortestPath(
    start: String,
    goal: String,
    neighbors: (String) -> List<Pair<String, Float>> // (nodeId, jarak)
): RouteResult? {
    val dist = mutableMapOf(start to 0f)
    val prev = mutableMapOf<String, String>()
    val pq = java.util.PriorityQueue<Pair<String, Float>>(compareBy { it.second })
    pq.add(start to 0f)

    while (pq.isNotEmpty()) {
        val (u, d) = pq.poll()
        if (d > (dist[u] ?: Float.MAX_VALUE)) continue
        if (u == goal) break
        for ((v, w) in neighbors(u)) {
            val nd = d + w
            if (nd < (dist[v] ?: Float.MAX_VALUE)) {
                dist[v] = nd
                prev[v] = u
                pq.add(v to nd)
            }
        }
    }
    if (goal !in dist) return null
    val path = generateSequence(goal) { prev[it] }.toList().reversed()
    return RouteResult(path, dist.getValue(goal))
}
```

Untuk rute ramah akses (F-19), filter `neighbors` agar hanya menyertakan edge dengan `accessible = true`.

### 8.2 Menemukan node awal

- **Outdoor:** node outdoor terdekat dari posisi lat/lng (jarak Haversine).
- **Indoor:** node indoor terdekat dari posisi dalam koordinat gedung (jarak Euclid) pada lantai yang sama.

```kotlin
fun haversine(lat1: Double, lng1: Double, lat2: Double, lng2: Double): Double {
    val r = 6371000.0
    val dLat = Math.toRadians(lat2 - lat1)
    val dLng = Math.toRadians(lng2 - lng1)
    val a = Math.sin(dLat / 2).let { it * it } +
            Math.cos(Math.toRadians(lat1)) * Math.cos(Math.toRadians(lat2)) *
            Math.sin(dLng / 2).let { it * it }
    return 2 * r * Math.asin(Math.sqrt(a))
}
```

### 8.3 Deteksi kedatangan

```kotlin
class ArrivalDetector(private val thresholdMeters: Float = 2.5f) {
    private var insideSince: Long? = null
    fun update(distanceToGoal: Float, nowMs: Long): Boolean {
        if (distanceToGoal <= thresholdMeters) {
            if (insideSince == null) insideSince = nowMs
            return nowMs - insideSince!! >= 800   // tahan 0,8 detik agar tidak "berkedip"
        }
        insideSince = null
        return false
    }
}
```

Untuk outdoor, naikkan ambang (misalnya 5 m) mengingat akurasi GPS/Geospatial.

### 8.4 Deteksi keluar jalur (re-routing)

- Hitung jarak pengguna ke **segmen rute terdekat** (jarak titik ke garis).
- Jika jarak > ambang (mis. 6 sampai 8 m) selama beberapa detik berturut-turut, panggil `ComputeRouteUseCase` ulang dari posisi terkini.
- Beri jeda minimum antar re-routing (mis. 5 detik) agar tidak berulang-ulang.

### 8.5 Garis pemandu 3D

1. Ambil waypoint rute dalam dunia AR.
2. Potong rute hanya sejauh **±15 sampai 25 m** di depan pengguna.
3. Interpolasi titik tiap ±0,5 m sepanjang rute.
4. Bangun mesh pita (lebar ±0,3 m) di atas lantai dengan sedikit offset ke atas (±2 cm) untuk menghindari *z-fighting*.
5. Beri efek panah atau gradasi bergerak searah rute supaya arah jelas.
6. Perbarui mesh secara berkala (bukan setiap frame) agar ringan.

### 8.6 Penghalusan posisi

Posisi dari sensor bisa berderak. Gunakan *low-pass filter* atau rata-rata bergerak sederhana pada posisi dan heading sebelum dipakai untuk menggambar garis.

### 8.7 Lokalisasi outdoor (konseptual)

```kotlin
// Aktifkan Geospatial
val config = session.config.apply {
    geospatialMode = Config.GeospatialMode.ENABLED
}
session.configure(config)

// Cek ketersediaan VPS di sekitar kampus
session.checkVpsAvailabilityAsync(lat, lng) { availability ->
    // AVAILABLE / UNAVAILABLE / ERROR...
}

// Setiap frame
val earth = session.earth
if (earth?.trackingState == TrackingState.TRACKING) {
    val pose = earth.cameraGeospatialPose
    // pose.latitude, pose.longitude, pose.heading,
    // pose.horizontalAccuracy, pose.headingAccuracy
}
```

Gunakan nilai akurasi untuk menentukan kapan garis pemandu boleh ditampilkan. Jika akurasi buruk, tampilkan peringatan "Arahkan kamera ke bangunan sekitar".

### 8.8 Lokalisasi indoor dengan Augmented Images (konseptual)

```kotlin
val db = AugmentedImageDatabase(session)
db.addImage("cp_A_lobby", bitmap, 0.30f)   // lebar fisik marker 30 cm
config.augmentedImageDatabase = db
session.configure(config)

// Setiap frame
for (img in frame.getUpdatedTrackables(AugmentedImage::class.java)) {
    if (img.trackingState == TrackingState.TRACKING &&
        img.trackingMethod == AugmentedImage.TrackingMethod.FULL_TRACKING) {
        val markerWorld: Pose = img.centerPose
        val cp = checkpointByImageName(img.name)
        updateAlignment(markerWorld, cp.poseInBuilding)
    }
}
```

---

## 9. Rancangan UI dan Objek AR

### 9.1 Layar

| Layar | Isi utama |
|---|---|
| Onboarding | Penjelasan singkat dan permintaan izin kamera dan lokasi |
| Beranda | Kolom pencarian, kategori cepat, riwayat |
| Hasil pencarian | Daftar tempat (nama, gedung, lantai) |
| Detail lokasi | Info tempat, jarak, estimasi waktu, tombol **Mulai Navigasi** |
| Kalibrasi | Animasi ajakan menggerakkan ponsel atau memindai marker |
| Layar AR | Kamera, garis pemandu, jarak, instruksi, peta mini, tombol berhenti |
| Layar tiba | Penanda tujuan, info tempat, tombol selesai |

### 9.2 Objek AR

| Objek | Bentuk | Catatan |
|---|---|---|
| Guiding line | Pita 3D semitransparan dengan panah bergerak | Hanya tampil beberapa meter ke depan |
| Penanda tujuan | Segitiga atau piramida terbalik, berputar dan naik turun pelan | Warna mencolok, label nama tempat, membesar saat dekat |
| Panah tepi layar | Panah 2D | Muncul bila tujuan di luar pandangan |
| Penanda belokan | Panah besar di titik belok | Muncul beberapa meter sebelum belokan |
| Highlight checkpoint | Bingkai di sekitar marker | Memberi tahu marker terdeteksi |

Prinsip: model low-poly, warna kontras tinggi (misalnya cyan atau biru terang), skala konsisten, dan UI seminimal mungkin di layar AR.

---

## 10. Step by Step Pengerjaan

Setiap fase memiliki **tujuan**, **langkah**, **keluaran**, dan **kriteria selesai (DoD)**. Kerjakan berurutan; jangan lompat sebelum DoD terpenuhi.

### Fase 0: Persiapan lingkungan

**Tujuan:** lingkungan kerja siap dan bisa menjalankan aplikasi di ponsel.

1. Pasang Android Studio dan SDK (lihat bagian 4.2 langkah A).
2. Siapkan ponsel fisik dan aktifkan USB debugging (langkah B).
3. Pastikan ponsel mendukung ARCore dan Google Play Services for AR terpasang (langkah C).
4. Buat repositori Git dan push proyek kosong.
5. Siapkan proyek Google Cloud dan aktifkan ARCore API (langkah D).

**Keluaran:** aplikasi "Hello World" berjalan di ponsel; repo Git aktif.
**DoD:** ponsel terdeteksi dan aplikasi uji terpasang tanpa error.

### Fase 1: Survei lokasi dan pengumpulan data

**Tujuan:** menentukan cakupan prototipe dan mengumpulkan data nyata.

1. Pilih **satu rute outdoor** (mis. gerbang ke Gedung A) dan **satu gedung** (satu lantai dulu).
2. Cek ketersediaan Street View di sekitar rute (indikator kelayakan Geospatial).
3. Catat **titik-titik node outdoor**: gerbang, persimpangan, pintu gedung. Ambil koordinat lat/lng dengan aplikasi peta di titik sebenarnya.
4. Gambar **denah gedung** (sketsa) dan tentukan titik asal (0,0) di pintu masuk. Ukur jarak antar node dengan meteran atau langkah terukur.
5. Tentukan **lokasi checkpoint** indoor: pintu masuk, persimpangan lorong, dekat tujuan. Idealnya setiap 15 sampai 25 m.
6. Rancang gambar marker: kaya detail, kontras, tidak simetris, ukuran fisik tetap (mis. 30 x 30 cm). Hindari gambar polos atau pola berulang.
7. Minta izin pengelola gedung untuk menempel marker saat uji.
8. Isi `campus_graph.json` dengan node, edge, dan lokasi hasil survei.

**Keluaran:** daftar node, edge, lokasi, checkpoint, dan gambar marker.
**DoD:** data cukup untuk membentuk rute dari gerbang ke minimal tiga ruangan.

### Fase 2: Setup proyek

**Tujuan:** kerangka proyek rapi dan dependensi terpasang.

1. Buat proyek **Empty Activity (Compose)** di Android Studio dengan bahasa Kotlin.
2. Tambahkan dependensi ke `build.gradle.kts` (cek versi terbaru di dokumentasi masing-masing):
   - ARCore (`com.google.ar:core`)
   - SceneView modul AR (`io.github.sceneview:arsceneview`)
   - Room, Coroutines, Lifecycle/ViewModel, Navigation Compose
   - Opsional: Google Maps atau osmdroid untuk peta mini
3. Tambahkan izin di `AndroidManifest.xml`: `CAMERA`, `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION`, `INTERNET`.
4. Tambahkan deklarasi ARCore: `<uses-feature android:name="android.hardware.camera.ar" android:required="true"/>` dan metadata `com.google.ar.core` bernilai `required`.
5. Susun **struktur paket** sesuai bagian 6.
6. Buat tema aplikasi dan navigasi dasar antar layar (Home, Detail, AR).

**Keluaran:** proyek terstruktur, build sukses.
**DoD:** aplikasi berjalan, bisa berpindah antar layar kosong.

### Fase 3: Lapisan data

**Tujuan:** data kampus tersimpan dan bisa dibaca.

1. Buat entitas, DAO, dan `AppDatabase` (lihat bagian 7.1).
2. Buat `GraphSeeder` yang membaca `campus_graph.json` dari assets dan memasukkannya ke Room saat pertama jalan.
3. Buat `LocationRepository` (cari berdasarkan nama atau kategori) dan `CampusGraphRepository` (ambil tetangga node).
4. Tulis unit test sederhana: jumlah node, edge, dan pencarian "ruang".

**Keluaran:** data terbaca lewat repository.
**DoD:** pencarian "Ruang 101" mengembalikan lokasi yang benar.

### Fase 4: Pathfinding

**Tujuan:** rute dihitung dari data graf.

1. Implementasikan `shortestPath` (bagian 8.1).
2. Buat `ComputeRouteUseCase` yang: menentukan node awal terdekat, memanggil `shortestPath`, dan mengubah hasil menjadi `Route` berisi daftar `Waypoint` (dengan zona dan koordinat).
3. Uji unit: rute GATE ke A_R101 harus melewati A_DOOR, A_IN, A_C1; jarak total sesuai.
4. Uji kasus tanpa rute (node terputus) dan satu node saja.

**Keluaran:** use case rute teruji.
**DoD:** semua uji rute lulus.

### Fase 5: UI pencarian dan detail

**Tujuan:** pengguna bisa memilih tujuan.

1. Bangun `HomeScreen` dengan kolom pencarian dan daftar hasil (Compose).
2. Hubungkan ke `HomeViewModel` dan `SearchLocationUseCase`.
3. Bangun `DetailScreen`: nama, gedung, lantai, jarak kasar, tombol **Mulai Navigasi**.
4. Tangani kondisi kosong (tidak ada hasil) dan error.
5. Tambahkan permintaan izin kamera dan lokasi saat menekan Mulai Navigasi, plus penjelasan alasan izin dan opsi cadangan jika ditolak.

**Keluaran:** alur Beranda, Hasil, Detail, lalu izin.
**DoD:** bisa memilih tujuan dan masuk ke layar AR (masih kosong).

### Fase 6: Dasar AR

**Tujuan:** kamera AR aktif dan bidang lantai terdeteksi.

1. Buat `ArNavigationScreen` memakai komponen AR dari SceneView.
2. Konfigurasi sesi ARCore: deteksi bidang horizontal, mode cahaya, dan (nanti) Geospatial serta Augmented Images.
3. Tampilkan pesan status ("Gerakkan ponsel perlahan") sampai pelacakan siap.
4. Uji: letakkan satu objek uji (kubus) di lantai dengan ketukan, pastikan stabil saat ponsel digerakkan.
5. Tangani siklus hidup: pause dan resume sesi, kamera dilepas saat aplikasi di latar.

**Keluaran:** layar AR berfungsi dengan objek uji.
**DoD:** objek tetap menempel di lantai saat ponsel bergerak.

### Fase 7: Garis pemandu (versi outdoor)

**Tujuan:** garis AR mengikuti rute outdoor.

1. Aktifkan Geospatial dan cek VPS (bagian 8.7). Tampilkan peringatan bila akurasi rendah.
2. Implementasikan `OutdoorLocalizer` yang mengalirkan (Flow) posisi dan heading beserta akurasi.
3. Ubah waypoint outdoor menjadi anchor geospasial (atau terrain anchor) di depan pengguna, dalam jarak 15 sampai 25 m.
4. Implementasikan `GuidingLineRenderer`: interpolasi titik, bangun mesh pita (bagian 8.5), dan tempel pada anchor.
5. Tambahkan penghalusan posisi (bagian 8.6).
6. Perbarui garis saat pengguna maju: waypoint yang sudah dilewati dibuang dan yang baru ditambahkan.
7. Uji berjalan di rute outdoor nyata dan catat penyimpangan.

**Keluaran:** garis pemandu outdoor berjalan.
**DoD:** garis terlihat mengikuti jalan dan penyimpangan masih dapat diterima sesuai target pengujian.

> Jika Geospatial tidak tersedia di kampusmu, pakai GPS biasa dengan garis yang kurang presisi, atau pindah ke checkpoint tambahan di area outdoor.

### Fase 8: Penanda tujuan dan deteksi kedatangan

**Tujuan:** pengguna tahu kapan sudah tiba.

1. Buat model 3D segitiga terbalik (Blender atau bentuk primitif) dengan material cerah.
2. Implementasikan `DestinationMarkerRenderer`: tampil di node tujuan, berputar dan naik turun pelan, membesar saat dekat, serta menampilkan label nama.
3. Implementasikan `ArrivalDetector` (bagian 8.3) dan hubungkan ke `NavState.ARRIVED`.
4. Saat tiba: getaran singkat, tampilkan info tempat, sembunyikan garis pemandu.
5. Tambahkan panah tepi layar bila tujuan di luar pandangan (opsional).

**Keluaran:** alur penuh outdoor: cari, ikuti garis, tiba, tampil penanda.
**DoD:** demo rute outdoor dari awal sampai akhir berhasil.

> **Titik rilis MVP.** Sampai fase ini kamu sudah memiliki tiga fitur inti. Amankan versi ini (tag Git `mvp-outdoor`) sebelum melanjutkan.

### Fase 9: Lokalisasi indoor dengan marker checkpoint

**Tujuan:** garis pemandu akurat di dalam gedung.

1. Cetak marker sesuai ukuran fisik yang tercatat, lalu tempel di titik checkpoint (rata dan tidak mengkilap).
2. Daftarkan gambar marker ke `AugmentedImageDatabase` (bagian 8.8). Periksa kualitas gambar (skor deteksi) agar mudah dikenali.
3. Implementasikan `IndoorLocalizer`: saat marker terdeteksi, hitung `worldFromBuilding` (bagian 5.5) dan simpan.
4. Ubah waypoint indoor (koordinat gedung) ke dunia AR dengan transformasi tersebut, lalu gambar garis pemandu seperti Fase 7.
5. Setiap marker yang terdeteksi lagi memperbarui transformasi (koreksi drift).
6. Tampilkan umpan balik saat marker dikenali: bingkai highlight dan getar singkat.
7. Tangani pelacakan hilang: tampilkan "Arahkan kamera ke marker terdekat".
8. Uji di lorong: bandingkan posisi garis dengan jalur sebenarnya dan catat drift per jarak.

**Keluaran:** navigasi indoor satu lantai dengan checkpoint.
**DoD:** garis indoor menempel di lantai dan terkoreksi setelah melewati marker.

### Fase 10: Transisi outdoor ke indoor

**Tujuan:** satu sesi navigasi menyambung dari luar ke dalam gedung.

1. Tambahkan `LocalizationManager` untuk memilih lokalisator berdasarkan zona node saat ini.
2. Bagi rute menjadi segmen (outdoor, indoor) di `RouteManager`.
3. Saat mendekati node pintu masuk: pindah ke `NavState.TRANSITION`, tampilkan "Scan marker di pintu untuk lanjut ke dalam".
4. Setelah marker pintu dipindai, pindah ke `NAV_INDOOR` dan gambar segmen indoor.
5. Tangani arah sebaliknya (keluar gedung) dengan menunggu Geospatial stabil.
6. Uji rute penuh: gerbang, Gedung A, ruangan.

**Keluaran:** navigasi hybrid menyambung.
**DoD:** rute gerbang ke ruangan berjalan tanpa restart manual.

### Fase 11: Peta mini, re-routing, dan peringatan

**Tujuan:** pengalaman lebih tangguh.

1. Tambahkan peta mini (posisi pengguna, rute, tujuan) di pojok layar AR; ketuk untuk memperbesar.
2. Implementasikan `OffRouteDetector` (bagian 8.4) dan hubungkan ke `ComputeRouteUseCase`.
3. Tambahkan banner peringatan: cahaya gelap, pelacakan lemah, "Perhatikan sekitar".
4. Tambahkan indikator jarak dan waktu dan instruksi belokan (teks).
5. Tambahkan tombol berhenti dengan dialog konfirmasi.

**Keluaran:** navigasi tahan terhadap salah jalan dan kondisi buruk.
**DoD:** menyimpang dari rute memicu re-routing; peringatan muncul pada kondisi uji.

### Fase 12: Penyempurnaan (polish)

**Tujuan:** aplikasi terasa matang.

1. Rapikan UI: warna konsisten, tipografi, animasi transisi.
2. Optimasi performa: batasi pembaruan mesh, turunkan jumlah titik, lepas anchor yang tidak dipakai.
3. Tangani semua error: izin ditolak, tidak ada internet, VPS tidak tersedia, kamera gagal.
4. Tambahkan kategori dan favorit (opsional).
5. Tambahkan mode peta 2D sebagai cadangan jika AR tidak didukung.

**Keluaran:** aplikasi stabil dan rapi.
**DoD:** tidak ada crash pada skenario uji utama.

### Fase 13: Pengujian menyeluruh

**Tujuan:** bukti aplikasi bekerja dan mudah digunakan.

1. Jalankan pengujian fungsional, akurasi, lingkungan, performa, dan kompatibilitas (bagian 11).
2. Lakukan uji kegunaan dengan 10 sampai 15 pengguna dan kuesioner SUS.
3. Catat temuan, perbaiki bug prioritas tinggi, lalu uji ulang.

**Keluaran:** laporan pengujian.
**DoD:** target pengujian tercapai atau ada penjelasan terdokumentasi untuk yang belum.

### Fase 14: Dokumentasi dan demo

**Tujuan:** siap dipresentasikan.

1. Perbarui README: cara instal, cara pakai, cara menambah lokasi.
2. Rekam video demo singkat (rute outdoor ke indoor ke tiba).
3. Siapkan slide: masalah, solusi AR, arsitektur, demo, hasil uji, kendala, pengembangan lanjutan.
4. Siapkan APK rilis atau debug untuk dikumpulkan.

**Keluaran:** laporan, video, slide, APK.
**DoD:** semua deliverable lengkap.

---

## 11. Rencana Pengujian

| Jenis | Skenario | Kriteria keberhasilan |
|---|---|---|
| Unit | Pathfinding, deteksi kedatangan, off-route, transformasi koordinat | Semua kasus lulus |
| Fungsional | Cari, pilih, mulai, garis tampil, tiba, re-routing | Alur lengkap tanpa error |
| Akurasi rute | Bandingkan jalur AR dengan jalur nyata di outdoor dan indoor | Selisih di bawah target (mis. 2 m) |
| Akurasi tiba | Jarak penanda tujuan ke titik sebenarnya | Dalam ambang yang ditetapkan |
| Lingkungan | Terang, redup, lantai polos, lantai bertekstur, siang, sore | Stabil atau ada peringatan yang jelas |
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
| Geospatial tidak mencakup kampus | Outdoor kurang presisi | Cek di Fase 1; fallback ke GPS dan checkpoint tambahan |
| Drift pelacakan indoor | Garis melenceng | Marker setiap 15 sampai 25 m; koreksi saat marker terdeteksi |
| Lantai polos, cahaya redup | Pelacakan gagal | Peringatan, marker lebih rapat, uji di jam berbeda |
| Marker sulit terdeteksi | Koreksi gagal | Gambar marker kaya detail, ukuran memadai, cetak matte |
| Ponsel tidak mendukung ARCore | Aplikasi tidak bisa dipakai | Cek kompatibilitas, siapkan mode peta 2D |
| Baterai boros dan panas | Pengalaman buruk | Batasi pembaruan mesh, turunkan jumlah objek, optimasi render |
| Data graf salah ukur | Rute tidak akurat | Ukur ulang di lapangan, uji tiap segmen |
| Waktu pengerjaan terbatas | MVP tidak selesai | Kerjakan fase berurutan dan amankan MVP outdoor lebih dulu |
| Pengguna menatap layar sambil berjalan | Risiko keselamatan | Peringatan "Perhatikan sekitar", garis hanya tampil dekat |

---

## 13. Timeline dan Checklist

### 13.1 Timeline usulan (8 minggu)

| Minggu | Fase | Fokus |
|---|---|---|
| 1 | 0, 1 | Persiapan, survei lokasi, data |
| 2 | 2, 3 | Setup proyek, lapisan data |
| 3 | 4, 5 | Pathfinding, UI pencarian |
| 4 | 6, 7 | Dasar AR, garis pemandu outdoor |
| 5 | 8 | Penanda tujuan, deteksi tiba (MVP) |
| 6 | 9, 10 | Indoor dengan marker, transisi |
| 7 | 11, 12 | Peta mini, re-routing, polish |
| 8 | 13, 14 | Pengujian, dokumentasi, demo |

### 13.2 Checklist progres

**Persiapan**
- [ ] Android Studio dan SDK terpasang
- [ ] Ponsel siap debugging dan mendukung ARCore
- [ ] Proyek Google Cloud dan ARCore API aktif
- [ ] Repositori Git dibuat

**Data**
- [ ] Rute outdoor dan gedung prototipe dipilih
- [ ] Koordinat node outdoor tercatat
- [ ] Denah gedung dan jarak antar node terukur
- [ ] Lokasi dan gambar marker ditentukan, izin tempel didapat
- [ ] `campus_graph.json` terisi

**Pengembangan**
- [ ] Proyek dan dependensi siap
- [ ] Room dan repository berfungsi
- [ ] Pathfinding teruji
- [ ] UI pencarian dan detail jadi
- [ ] Dasar AR dan objek uji stabil
- [ ] Garis pemandu outdoor berjalan
- [ ] Penanda tujuan dan deteksi tiba berjalan (**MVP**)
- [ ] Marker indoor dan transformasi koordinat berjalan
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
7. Google. ARCore Developer Documentation (Geospatial API, Augmented Images, Session configuration). `https://developers.google.com/ar`
8. Android Developers. Android Developer Documentation (Jetpack Compose, Room, Coroutines). `https://developer.android.com`
9. SceneView. Dokumentasi dan repositori resmi (modul AR untuk Android). Cari "SceneView" di GitHub untuk versi terbaru.
