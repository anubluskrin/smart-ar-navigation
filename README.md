# Smart AR Navigation Kampus

Aplikasi Android berbasis **Augmented Reality (AR)** yang memandu pengguna menuju gedung atau ruangan tujuan lewat **panah pemandu di lantai** dan **penanda tujuan** yang tampil langsung di kamera, dilengkapi **minimap** dan **denah layar penuh** per lantai.

> **Status:** dalam pengembangan. Demo kos (tahap 1) selesai. Navigasi indoor gedung **Pattimura 1 (4 lantai)** sudah berjalan, kalibrasinya masih manual. Navigasi outdoor belum dikerjakan. Lihat [Status dan Roadmap](#status-dan-roadmap).

---

## Daftar Isi :

- [Konsep Singkat](#konsep-singkat)
- [Status Saat Ini](#status-saat-ini)
- [Fitur](#fitur)
- [Cara Kerja](#cara-kerja)
- [Scene](#scene)
- [Data Graf Gedung](#data-graf-gedung)
- [Teknologi](#teknologi)
- [Memulai](#memulai)
- [Membangun APK](#membangun-apk)
- [Cara Memakai (scene PattNav)](#cara-memakai-scene-pattnav)
- [Struktur Proyek](#struktur-proyek)
- [Dokumentasi](#dokumentasi)
- [Pengujian](#pengujian)
- [Batasan dan Asumsi](#batasan-dan-asumsi)
- [Status dan Roadmap](#status-dan-roadmap)
- [Alur Git](#alur-git)
- [Penulis](#penulis)

---

## Konsep Singkat

1. Pengguna **memilih tujuan** (nama ruangan) dari daftar atau kolom pencarian.
2. Kamera AR menampilkan **panah cyan berdenyut** di lantai yang mengikuti rute, dengan penanda ungu di lift atau tangga dan penanda kuning di tujuan.
3. **Minimap** di pojok kiri bawah menunjukkan posisi dan arah pengguna. Ketuk untuk membuka **denah layar penuh** dengan zoom, geser, dan pilihan lantai.

Pengerjaan dibagi dua tahap:

| Tahap | Lokasi | Tujuan |
|---|---|---|
| **Tahap 1: MVP demo** | Kos (satu lantai) | Tambah ruangan, pilih tujuan, panah pemandu, penanda tiba |
| **Tahap 2: Kampus** | Gedung Pattimura 1 (indoor, 4 lantai), lalu outdoor | Graf gedung, rute lintas lantai, kalibrasi, denah, Geospatial |

---

## Status Saat Ini

| Bagian | Status |
|---|---|
| Demo kos (scene `KosDemo`) | Selesai, sudah diuji di perangkat |
| Navigasi indoor Pattimura 1 (scene `PattNav`) | Berjalan di editor dan sudah diuji sekali di gedung; versi terbaru (pemilih lantai, minimap, denah penuh) **belum diuji di gedung** |
| Kalibrasi posisi | Manual: pilih lantai dan titik, lalu berdiri dan menghadap sesuai petunjuk |
| Navigasi outdoor (ARCore Geospatial) | Belum dikerjakan |
| Marker acuan (koreksi drift) | Belum dikerjakan |

---

## Fitur

**Sudah ada**

- Graf gedung **4 lantai** (lobi, dua lorong per sayap, pintu ruangan, lift, tangga) dengan pencarian rute terpendek (Dijkstra) lintas lantai
- Ruangan dengan beberapa pintu (satu ruangan, satu entri pencarian, rute memilih pintu terdekat)
- Pilihan tujuan dengan kolom cari, urut per lantai, dan mode **ramah akses** (menghindari tangga)
- Panah pemandu berdenyut di lantai yang sama dengan pengguna; penanda ungu di lift atau tangga untuk pindah lantai; penanda kuning di tujuan; deteksi tiba yang memperhatikan lantai
- Kalibrasi manual dengan **pemilih lantai** (Lt 1 sampai Lt 4) dan lima titik acuan
- **Minimap** realtime (denah berputar mengikuti arah hadap, lantai mengikuti lantai pengguna)
- **Denah layar penuh**: geser, zoom, pilih lantai, tombol Ikuti saya, Putar, dan Tutup
- Pemeriksa graf di editor (Gizmos semua lantai dan alat uji rute)
- Demo kos: tambah ruangan dengan mengetuk lantai, garis dan panah pemandu, penanda tiba

**Belum ada**

- Rute dan tujuan digambar di denah; mengetuk denah untuk menetapkan posisi
- Marker acuan untuk koreksi drift; penyimpanan data antar sesi
- Re-routing, estimasi waktu, panah tepi layar, instruksi belokan, peringatan cahaya gelap
- Navigasi outdoor (Geospatial) dan transisi outdoor ke indoor

---

## Cara Kerja

```
Kalibrasi (lantai + titik) -> BuildingAligner memasang graf ke dunia AR
Pilih tujuan (PattNavUI)   -> titik awal = node graf terdekat dengan pengguna
                           -> RouteGuide mencari rute (CampusRouteFinder, Dijkstra)
                           -> panah AR hanya di segmen rute pada lantai pengguna
Minimap / denah penuh      -> kamera ortografik melihat denah yang dibuat dari data graf
```

Konsep kuncinya: semua node gedung disimpan dalam **koordinat gedung (meter)** dan graf dipasang ke dunia AR saat kalibrasi (pengguna berdiri di node yang dikenal sambil menghadap arah yang diketahui). ARCore lalu melacak gerakan relatif. Karena tanpa acuan tetap, posisi bisa bergeser (drift), terutama setelah naik atau turun tangga.

---

## Scene

| Scene | Fungsi |
|---|---|
| `KosDemo` | Demo tahap 1: tambah ruangan dan navigasi di kos |
| `PattNav` | Navigasi gedung Pattimura 1 (kalibrasi, tujuan, panah, minimap, denah penuh). **Scene utama untuk dibangun jadi APK** |
| `PattGraphCheck` | Alat pemeriksa di editor: gambar graf (Gizmos) dan uji rute. Bukan untuk dibangun |

---

## Data Graf Gedung

File: `Assets/Data/campus_graph_pattimura1.json` (**198 node, 217 jalur, 56 lokasi**).

| Lantai | Sebutan | Tinggi (Y) |
|---|---|---|
| 1 | Ground floor (PATT 0) | 0 m |
| 2 | PATT 1 | 3 m |
| 3 | PATT 2 | 6 m |
| 4 | PATT 3 | 9 m |

- Koordinat dalam meter: **X** ke arah sayap timur, **Z** ke arah sisi lift, **Y** adalah tinggi. Titik asal ada di pilar lobi dekat tangga utama.
- Tinggi antar lantai 3 m adalah **asumsi** yang perlu dibuktikan di lapangan.
- Tipe node: `ROOM`, `CORRIDOR`, `LOBBY`, `STAIRS`, `LIFT`, `ENTRANCE`. Node dengan catatan `note` adalah **perkiraan** (lift, tangga) dan perlu diukur.
- Struktur data ada di `Assets/Scripts/CampusData.cs`.

---

## Teknologi

| Kategori | Teknologi |
|---|---|
| Engine | Unity **6000.6.12f1** |
| Bahasa | C# |
| Kerangka AR | AR Foundation + ARCore XR Plugin (versi mengikuti `Packages/manifest.json`) |
| Render | Universal Render Pipeline (URP) |
| Input | Input System |
| UI | uGUI, dibangun lewat kode |
| Data | JSON (`JsonUtility`) |
| Platform | Android (perangkat yang mendukung **ARCore**) |

Rencana: ARCore Extensions (Geospatial) untuk outdoor dan `ARTrackedImageManager` untuk marker acuan.

---

## Memulai

### Prasyarat

| Kebutuhan | Keterangan |
|---|---|
| Unity Hub dan Editor | Versi **6000.6.12f1** dengan modul **Android Build Support** (OpenJDK, Android SDK dan NDK Tools) |
| Git | Untuk mengambil repositori |
| Perangkat uji | Ponsel Android dengan **ARCore** dan **Google Play Services for AR** terbaru ([daftar perangkat](https://developers.google.com/ar/devices)) |
| Kabel USB | Dengan Debugging USB aktif di perangkat uji |

> Emulator tidak ideal untuk AR. Gunakan perangkat fisik yang mendukung ARCore.

### Membuka proyek

```
git clone https://github.com/anubluskrin/smart-ar-navigation.git
git switch PattGraph
```

Buka **Unity Hub**, tab **Projects**, **Add** folder hasil clone, lalu buka dengan editor **6000.6.12f1** (jangan Upgrade atau Downgrade). Tunggu impor selesai, lalu buka scene `Assets/Scenes/PattNav`.

---

## Membangun APK

1. Buka **File, Build Profiles**, pilih **Android**.
2. Pastikan scene `PattNav` ada di **Scene List** dan tercentang (scene lain boleh dilepas).
3. Sambungkan perangkat, pilih di **Run Device**, lalu **Build And Run**. Atau **Build** untuk menghasilkan APK dan pasang dengan `adb install -r <file>.apk`.
4. Izinkan akses kamera saat aplikasi dibuka pertama kali.

Folder `Build/` tidak ikut Git.

---

## Cara Memakai (scene PattNav)

1. **Kalibrasi.** Tekan **Kalibrasi**, pilih tombol **lantai tempatmu berdiri** (Lt 1 sampai Lt 4), lalu pilih titik acuan. Berdirilah di titik itu dan hadap sesuai petunjuk. Titik "tengah lobi" paling mudah dikenali (di tengah empat pilar, hadap dinding lift).
2. **Pilih tujuan.** Tekan **Tujuan**, cari ruangan (misalnya `Lab`), lalu pilih. Aktifkan **Ramah akses** kalau perlu menghindari tangga.
3. **Ikuti panah.** Panah cyan menuju tujuan; ikuti penanda ungu ke lift atau tangga bila berbeda lantai.
4. **Minimap.** Pojok kiri bawah menunjukkan posisi dan arah. Ketuk untuk membuka denah layar penuh. Di sana: geser, cubit (atau tombol + dan -), pilih lantai, **Ikuti saya**, **Putar**, **Tutup**.
5. **Berhenti.** Tekan **Berhenti** untuk mengakhiri rute.

> Penting: pilih lantai yang sama dengan lantai tempatmu berdiri saat kalibrasi. Salah memilih lantai membuat seluruh graf bergeser satu lantai.

---

## Struktur Proyek

```
Assets/
 ├─ Data/campus_graph_pattimura1.json   # graf gedung 4 lantai
 ├─ Scenes/                             # KosDemo, PattNav, PattGraphCheck
 ├─ Scripts/
 │   ├─ CampusData.cs                   # kelas data JSON (node, jalur, lokasi, checkpoint)
 │   ├─ CampusGraph.cs                  # daftar tetangga dan pencarian lokasi
 │   ├─ CampusRouteFinder.cs            # rute terpendek (Dijkstra)
 │   ├─ BuildingAligner.cs              # kalibrasi: memasang graf ke dunia AR
 │   ├─ RouteGuide.cs                   # panah AR, penanda tujuan dan lift, deteksi tiba
 │   ├─ PattNavUI.cs                    # UI: kalibrasi, pilih tujuan, status
 │   ├─ MapGeometryBuilder.cs           # membangun denah skematik per lantai dari graf
 │   ├─ MinimapController.cs            # minimap pojok kiri bawah
 │   ├─ FullMapController.cs            # denah layar penuh (geser, zoom, lantai)
 │   ├─ CampusGraphGizmos.cs            # gambar graf di Scene view (editor)
 │   ├─ CampusRouteTester.cs            # uji rute di editor
 │   ├─ CampusGraphLoader.cs            # memuat JSON dan mencatat ringkasannya
 │   ├─ Room.cs, RoomManager.cs,        # demo kos
 │   │  PlacementController.cs,
 │   │  GuidanceController.cs,
 │   │  DemoUI.cs, Billboard.cs
 │   └─ BuildingGraphData.cs,           # skrip lain (perlu dijelaskan oleh pembuatnya)
 │      RouteService.cs
 ├─ Editor/                             # menu Smart AR (setup dan build demo kos)
 └─ ...                                 # aset template AR Mobile
Docs/                                   # dokumentasi proyek
```

---

## Dokumentasi

| Dokumen | Isi |
|---|---|
| [Dokumentasi Proyek (Unity)](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md) | Rancangan fitur, arsitektur, data, algoritma, dan fase pengerjaan |
| [Panduan MVP Demo Kos](Docs/Panduan_MVP_Smart_AR_Navigation_Kos.md) | Panduan langkah demi langkah MVP demo kos |
| [Rancangan awal (versi Kotlin)](Docs/Dokumentasi_Smart_AR_Navigation_Kampus%20%28Rancangan%20Awal%20yang%20lama%20versi%20Kotlin%29.md) | Arsip rancangan awal sebelum pindah ke Unity |

> Dokumentasi di `Docs/` belum sepenuhnya mengikuti kondisi terbaru proyek (misalnya versi Unity, graf 4 lantai, dan denah). README ini adalah rujukan yang paling baru.

---

## Pengujian

**Di editor:** pada scene `PattGraphCheck`, isi **Start** dan **Destination** di komponen `Campus Route Tester` lalu cocokkan jarak dengan nilai acuan.

| Start | Tujuan | Jarak | Keterangan |
|---|---|---|---|
| `L1_T1_END` | PATT 1-1D | 84,7 m | Pindah lantai 1 ke 2 lewat lift |
| Kantor Jurusan | Lab Batu Bara | 69,1 m | Satu lantai |
| Lab Jaringan | Lab Batu Bara | 74,7 m | Pindah lantai 2 ke 1 lewat lift |
| Lab Jaringan | Teaching Factory Teknik Kimia | 38,9 m | Pindah lantai 2 ke 1 lewat lift |
| `L1_T1_END` | Lab PPSI | 71,3 m | Pindah lantai 1 sampai 4 lewat lift |

**Di perangkat:** uji AR sungguhan hanya bisa di HP yang mendukung ARCore. Skenario terstruktur dan uji kegunaan (SUS) belum dilakukan.

---

## Batasan dan Asumsi

- **Kalibrasi manual.** Ketelitian bergantung pada ketepatan berdiri di titik acuan dan arah hadap. Salah memilih lantai menggeser graf satu lantai.
- **Drift pelacakan** ARCore, terutama setelah naik atau turun tangga. Belum ada marker acuan untuk mengoreksinya.
- **Posisi lift dan tangga** masih perkiraan dari denah (bertanda lingkaran kuning di Gizmos), dan **tinggi antar lantai 3 m** adalah asumsi.
- **Denah skematik:** lobi, lorong, pintu, dan label, bukan dinding persis (batas ruangan belum diukur).
- Data ruangan di graf bersifat tetap (JSON); penyimpanan data pengguna antar sesi belum ada.
- Panah hanya ditampilkan di lantai yang sama dengan pengguna.
- Lantai polos, cahaya redup, dan gerakan kamera cepat menurunkan kualitas pelacakan AR.
- APK memakai debug keystore, hanya untuk uji internal.
- Perhatikan lingkungan sekitar saat berjalan; aplikasi bukan pengganti kewaspadaan.

---

## Status dan Roadmap

- [x] Lingkungan pengembangan dan repositori
- [x] MVP demo kos (tambah ruangan, panah pemandu, penanda tiba)
- [x] Graf gedung Pattimura 1, 4 lantai, dengan lift dan tangga
- [x] Pencarian rute lintas lantai dan panah AR berdenyut
- [x] UI pilih tujuan dan kalibrasi dengan pemilih lantai
- [x] Minimap dan denah layar penuh
- [ ] Uji versi terbaru di gedung dan ukur ulang lift, tangga, tinggi lantai
- [ ] Rute dan tujuan digambar di denah; ketuk denah untuk menetapkan posisi
- [ ] Re-routing, estimasi waktu, peringatan kondisi
- [ ] Marker acuan (koreksi drift) dan penyimpanan data
- [ ] Navigasi outdoor (Geospatial) dan transisi outdoor ke indoor
- [ ] Pengujian terstruktur (skenario dan SUS)
- [ ] Perbarui dokumentasi, video demo, dan APK rilis

---

## Alur Git

- `main`: cabang utama (termasuk eksperimen awal).
- `PattGraph`: cabang pengembangan navigasi Pattimura 1 (graf, rute, denah).
- Jangan commit `Library/`, `Temp/`, `Logs/`, `Build/`, atau berkas `.csproj` dan `.sln`.
- Gunakan Unity **6000.6.12f1** agar proyek tidak berubah otomatis.
- Penggabungan ke `main` sebaiknya lewat *pull request* di GitHub.

---

## Penulis

Proyek tugas mata kuliah AR.

| | |
|---|---|
| Pengembang | [isi nama dan NIM] |
| Mata kuliah | [isi nama mata kuliah] |
| Dosen pengampu | [isi nama dosen] |
| Repositori | [github.com/anubluskrin/smart-ar-navigation](https://github.com/anubluskrin/smart-ar-navigation) |
