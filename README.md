# Smart AR Navigation Kampus

Aplikasi Android berbasis **Augmented Reality (AR)** yang memandu pengguna menuju gedung atau ruangan tujuan lewat **garis pemandu (guiding line)** di lantai dan **penanda tujuan (destination marker)** yang tampil langsung di kamera, mirip *racing line* pada game balap dan penanda tujuan pada game bertema kota.

> **Status:** dalam pengembangan. MVP demo (kos) sedang dikerjakan; tahap kampus (outdoor dan indoor) menyusul. Lihat [Status dan Roadmap](#status-dan-roadmap).

---

## Daftar Isi

- [Konsep Singkat](#konsep-singkat)
- [Fitur](#fitur)
- [Teknologi](#teknologi)
- [Dokumentasi](#dokumentasi)
- [Memulai](#memulai)
- [Struktur Repositori](#struktur-repositori)
- [Status dan Roadmap](#status-dan-roadmap)
- [Pengujian](#pengujian)
- [Kontribusi dan Alur Git](#kontribusi-dan-alur-git)
- [Batasan](#batasan)
- [Penulis](#penulis)

---

## Konsep Singkat

1. Pengguna **mencari atau memilih** nama tempat atau ruangan tujuan.
2. Pengguna **menyalakan kamera**; garis pemandu muncul di lantai atau jalan menuju tujuan.
3. Saat **tiba**, penanda segitiga terbalik melayang di lokasi tujuan.

Pengerjaan dibagi dua tahap:

| Tahap | Lokasi | Tujuan |
|---|---|---|
| **Tahap 1: MVP demo** | Kos (satu lantai) | Tambah ruangan, pilih tujuan, garis pemandu, penanda tiba |
| **Tahap 2: Gedung Pattimura** | Gedung 4 lantai | Kalibrasi dari Mapping Pattimura scale 1 : 200, pilih tujuan, garis pemandu, penanda tiba, Minimap |
| **Tahap 3: Kampus** | Satu rute outdoor dan satu gedung | Geospatial (outdoor), marker checkpoint (indoor), transisi |

---

## Fitur

**Inti (MVP)**

- Pencarian dan pemilihan lokasi tujuan
- Tambah ruangan dengan mengetuk lantai lalu memberi nama (demo kos)
- Garis pemandu AR dari posisi pengguna ke tujuan
- Penanda tujuan berbentuk segitiga terbalik yang melayang
- Deteksi kedatangan

**Pendukung dan lanjutan** (sebagian sudah direncanakan, sebagian belum dikerjakan)

- Titik belok dan rute berbasis graf (Dijkstra)
- Re-routing saat pengguna menyimpang
- Peta mini, indikator jarak dan waktu, panah arah tepi layar
- Penyimpanan data antar sesi
- Navigasi outdoor (Geospatial) dan indoor (marker checkpoint), serta transisi di antaranya
- Multi-lantai, kategori, favorit, mode offline, aksesibilitas

Daftar lengkap beserta ID dan kriteria selesai ada di [dokumentasi utama](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#2-fitur).

---

## Teknologi

| Kategori | Teknologi |
|---|---|
| Engine | Unity **6000.6.12f1** (versi proyek saat ini) |
| Bahasa | C# |
| Kerangka AR | AR Foundation 6.x + ARCore XR Plugin |
| Geospatial (outdoor) | ARCore Extensions for AR Foundation (tahap 2) |
| Render | Universal Render Pipeline (URP) |
| Input | Input System |
| UI | uGUI |
| Data | JSON (`JsonUtility`) |
| Platform | Android (perangkat yang mendukung **ARCore**) |

Rincian teknologi dan langkah instalasinya ada di [dokumentasi utama, bagian 4](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#4-teknologi-dan-instalasi).

---

## Dokumentasi

Seluruh dokumen berada di folder [`Docs/`](Docs/).

| Dokumen | Isi |
|---|---|
| [Dokumentasi Proyek (Unity)](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md) | Dokumen acuan utama: fitur, teknologi dan instalasi, arsitektur, struktur proyek, model data, algoritma, UI dan objek AR, alur pengerjaan, pengujian, risiko, timeline, referensi |
| [Panduan MVP Demo Kos](Docs/Panduan_MVP_Smart_AR_Navigation_Kos.md) | Panduan step by step membangun MVP: scene, material, skrip C#, build APK, skenario uji, pemecahan masalah |

**Pintasan ke bagian penting dokumentasi utama**

- [Ringkasan proyek dan perubahan dari versi Kotlin](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#1-ringkasan-proyek)
- [Arsitektur sistem](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#5-arsitektur-sistem)
- [Struktur proyek](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#6-struktur-proyek)
- [Model data](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#7-model-data)
- [Algoritma inti](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#8-algoritma-inti)
- [Step by step pengerjaan](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#10-step-by-step-pengerjaan)
- [Rencana pengujian](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#11-rencana-pengujian)
- [Risiko dan mitigasi](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#12-risiko-dan-mitigasi)

---

## Memulai

### Prasyarat

| Kebutuhan | Keterangan |
|---|---|
| Unity Hub dan Unity Editor | Versi **6000.6.12f1** (versi proyek saat ini) dengan modul **Android Build Support** (termasuk OpenJDK serta Android SDK & NDK Tools) |
| Git | Untuk mengambil repositori ini |
| Perangkat uji | Ponsel Android dengan dukungan **ARCore** dan **Google Play Services for AR** terbaru; cek di [daftar perangkat resmi](https://developers.google.com/ar/devices) |
| Kabel USB | Dengan **Debugging USB** aktif di perangkat uji |
| Internet | Untuk impor paket pertama dan build pertama (Gradle) |

> Emulator tidak ideal untuk pengujian AR. Gunakan perangkat fisik yang mendukung ARCore.

### Membuka proyek

1. Ambil repositori:

   ```
   git clone https://github.com/anubluskrin/smart-ar-navigation.git
   ```

2. Buka **Unity Hub**, tab **Projects**, klik **Add**, lalu pilih folder hasil clone.
3. Buka dengan Unity Editor **6000.6.12f1**. Tunggu impor selesai (pembukaan pertama cukup lama).
4. Buka `Assets/Scenes/KosDemo.unity`; scene demo dan material sudah disiapkan. Untuk membuat ulang scene dari template, pilih **Smart AR → Setup Kos MVP Scene**. Perintah ini menonaktifkan UI dan spawner template serta menetapkan `KosDemo` sebagai satu-satunya scene build.
5. Pastikan XR Origin memiliki **AR Plane Manager**, **AR Raycast Manager**, dan **AR Camera Manager**.

### Build dan pasang di perangkat

1. Untuk menghasilkan APK, pilih **Smart AR → Build Android MVP APK**. APK disimpan di `Build/SmartARNavigation-KosMVP.apk`. Alternatifnya, buka **File, Build Profiles**, pilih **Android**, pastikan `KosDemo` tercentang, lalu tekan **Build**.
2. Untuk memasang APK, sambungkan perangkat via USB dan jalankan:

   ```
   adb install -r Builds\KosDemo.apk
   ```

3. Izinkan akses kamera saat aplikasi pertama kali dibuka.

Langkah rinci beserta pemecahan masalah ada di [Panduan MVP Demo Kos](Docs/Panduan_MVP_Smart_AR_Navigation_Kos.md).

### Cara memakai (demo kos & Gedung Pattimura)

1. Arahkan kamera ke lantai dan gerakkan ponsel perlahan sampai lantai terdeteksi.
2. **Mode manual (demo kos):** tekan **+ Tambah**, ketuk lantai di depan pintu ruangan, lalu beri nama.
3. **Mode Gedung Pattimura (GF, Lt. 1–3):** berdiri di lobi tengah menghadap koridor, tekan **Pattimura** untuk memuat 108 node graf (`pattimura_graph.json`), lalu tekan **Kalibrasi** kapan saja di lobi lantai terkait untuk menyelaraskan posisi.
4. Tekan **Navigasi**, pilih ruangan tujuan, lalu ikuti panah chevron di lantai (melewati lorong dan tangga bila beda lantai).
5. Saat tiba di lantai dan titik tujuan, panah berhenti dan penanda tujuan muncul bersama tulisan **TIBA!**.

---

## Struktur Repositori

```
smart-ar-navigation/
 ├─ Assets/               # skrip, scene, material, aset template
 │   ├─ Scenes/           # KosDemo (tahap 1), Campus (tahap 2)
 │   ├─ Scripts/          # logika aplikasi (C#), termasuk RouteService (Dijkstra)
 │   ├─ StreamingAssets/  # data graf JSON (pattimura_graph.json)
 │   └─ Materials/        # material garis dan penanda
 ├─ Packages/             # manifest.json (AR Foundation, ARCore, dst.)
 ├─ ProjectSettings/      # pengaturan proyek Unity
 ├─ Docs/                 # dokumentasi proyek (markdown)
 ├─ .gitignore
 └─ README.md
```

Struktur folder skrip yang direncanakan dijelaskan di [dokumentasi utama, bagian 6](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#6-struktur-proyek). Folder `Library`, `Temp`, `Logs`, `UserSettings`, dan `Builds` tidak ikut Git.

---

## Status dan Roadmap

- [x] Lingkungan pengembangan (Unity, Android, Git)
- [x] Proyek dari template AR Mobile dan repositori GitHub
- [x] **Kode MVP demo kos:** tambah ruangan, panah pemandu chevron, deteksi lantai/elevasi, penanda tiba, UI SafeArea
- [x] Scene `KosDemo` dan konfigurasi scene build
- [x] APK Android berhasil dibangun (`Build/SmartARNavigation-KosMVP.apk`)
- [x] Uji perangkat fisik ARCore (demo kos lintas lantai)
- [x] **Graf dan titik belok (Dijkstra):** `BuildingGraphData`, `RouteService`, dan pemetaan awal Gedung Pattimura 4 tingkat — GF, Lt. 1–3 (`pattimura_graph.json`)
- [ ] Penyimpanan data permanen dan gambar acuan (`ARTrackedImageManager` anti-drift di tangga)
- [ ] Survei kampus lanjutan dan pengumpulan data outdoor
- [ ] Navigasi outdoor (Geospatial)
- [ ] Navigasi indoor dengan marker checkpoint
- [ ] Transisi outdoor ke indoor
- [ ] Peta mini, peringatan, dan polish
- [ ] Pengujian menyeluruh dan uji kegunaan (SUS)
- [ ] Dokumentasi akhir, video demo, dan APK rilis

Fase, tujuan, dan kriteria selesai tiap tahap ada di [Step by step pengerjaan](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#10-step-by-step-pengerjaan).

---

## Pengujian

Pengujian mencakup fungsional, akurasi rute dan kedatangan, kondisi lingkungan, transisi, performa, kompatibilitas perangkat, dan kegunaan (System Usability Scale). Skenario dan kriteria keberhasilan lengkap ada di [Rencana pengujian](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#11-rencana-pengujian); skenario cepat untuk MVP kos ada di [Panduan MVP, bagian 8](Docs/Panduan_MVP_Smart_AR_Navigation_Kos.md#8-uji-dan-skenario-demo).

---

## Kontribusi dan Alur Git

- Cabang utama: `main`.
- Simpan perubahan dengan pesan commit yang jelas, misalnya: `MVP demo kos: tambah ruangan dan garis pemandu`.
- Beri tag pada titik rilis penting, misalnya `mvp-kos-v1`.
- Jangan commit APK, folder `Library`, `Temp`, atau berkas `.csproj`/`.sln`.
- Gunakan versi Unity yang sama (**6000.6.12f1**) agar proyek tidak berubah otomatis akibat perbedaan versi.

---

## Batasan

- Pada MVP, data ruangan hanya bertahan selama aplikasi terbuka dan garis pemandu berupa garis lurus (peningkatan ada di roadmap).
- Navigasi outdoor bergantung pada cakupan Geospatial di lokasi; indoor membutuhkan marker checkpoint yang ditempel fisik.
- Lantai polos, cahaya redup, dan gerakan kamera cepat menurunkan kualitas pelacakan AR.
- APK memakai debug keystore, jadi hanya untuk uji internal, bukan distribusi Play Store.
- Aplikasi bukan pengganti kewaspadaan: perhatikan lingkungan sekitar saat berjalan.

Daftar risiko dan mitigasi lengkap ada di [dokumentasi utama](Docs/Dokumentasi_Smart_AR_Navigation_Kampus_Unity%20%28yang%20sekarang%29.md#12-risiko-dan-mitigasi).

---

## Penulis

Proyek tugas mata kuliah AR.

| | |
|---|---|
| Pengembang | [isi nama dan NIM] |
| Mata kuliah | [isi nama mata kuliah] |
| Dosen pengampu | [isi nama dosen] |
| Repositori | [github.com/anubluskrin/smart-ar-navigation](https://github.com/anubluskrin/smart-ar-navigation) |

---

## Lisensi

[Tentukan lisensi, mis. MIT, atau hapus bagian ini bila proyek hanya untuk keperluan tugas.]
