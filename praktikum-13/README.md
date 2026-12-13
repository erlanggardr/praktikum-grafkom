# Final Project Kelompok — Sci-Fi Cargo Bay & Inspection Lab

**EF234504 Grafika Komputer · Teknik Informatika ITS · Kelompok YOLO**

- **Jalu Cahyo Senodiputro** (5025241155) — penyusunan scene, lighting Day/Night, bake, Volume, dan eksperimen Inspector.
- **Erlangga Rizqi Dwi Raswanto** (5025241179) — ekspor model Blender, konversi tekstur PBR, prefab, kontrol pemain, interaksi, dan HUD.

[Bukti visual](screenshots/) · [Benchmark dan profil performa](benchmarks/) · [GitHub proyek Unity](https://github.com/erlanggardr/praktikum-grafkom/tree/final-project-urp/praktikum-13/unity)

**Build Linux x86-64** · [Unduh ZIP](https://github.com/erlanggardr/praktikum-grafkom/releases/download/cargo-bay-final-v1.0/YOLO-Cargo-Bay-Linux-x86_64.zip). Ekstrak lalu jalankan `./YOLO-Cargo-Bay.x86_64` dari folder hasil ekstrak. Build diuji di Ubuntu 24.04 dengan OpenGL Core. [Day pada executable](screenshots/linux-build-day.jpg) · [Night pada executable](screenshots/linux-build-night.jpg)

**Video demo EAS** · [Unduh MP4 1080p (4:36)](https://github.com/erlanggardr/praktikum-grafkom/releases/download/cargo-bay-final-v1.0/Demo_Final_YOLO_Cargo_Bay_EAS_Dubbing_2026-12-13_1080p.mp4). Demo mencakup eksplorasi, interaksi, pergantian Day/Night, Shader Graph, VFX, dan hasil optimasi.

## Menjalankan proyek

Tambahkan folder `praktikum-13/unity/` di Unity Hub dan buka dengan Unity **6000.3.29f1**. Buka `Assets/Scenes/P13_SciFiBay_Day.unity` atau `P13_SciFiBay_Night.unity`, lalu tekan **Play**. Kedua scene, model FBX, material, Volume, prefab, dan bake sudah tersedia. Menu **YOLO** berisi generator, perintah bake, pemasangan FX pada scene yang sudah dibake, dan benchmark A/B. Regenerasi menyusun ulang kedua scene dan memerlukan bake ulang.

| Kontrol | Aksi |
|---|---|
| `WASD`, mouse, `Shift`, `Space` | Bergerak, melihat, sprint, dan lompat |
| `E` | Interaksi dengan objek yang ditunjuk crosshair |
| `L` | Ganti suasana Day/Night saat aplikasi berjalan |
| `1`–`4`, `0` | Overview, crate, helm, pintu, dan kembali ke FPS |
| `P` | Post-processing ON/OFF dari kamera aktif |
| `H`, `Esc`, `F12` | Tampilkan/sembunyikan HUD, lepas/kunci kursor, dan ambil screenshot |

Ikuti jalur sian menuju pintu annex. Tekan `E` pada panel pintu atau pembaca di sisi kiri. Sakelar lampu berada di kanan pintu dari arah hangar. Crate di kiri jalur dan helm di meja menampilkan informasi saat diperiksa. Crate juga mengganti warna emisi dan Point Light. Membuka pintu memicu burst partikel, warna hijau pada Shader Graph indikator, dan toast HUD.

## Aset dan penyusunan scene

Cargo Bay berukuran 16 × 14 m. Skylight berkisi membentuk bayangan di lantai. Palet dan rak kargo mengapit jalur ke annex. Meja inspeksi menempatkan helm di bawah Spot Light. Collider pada lantai, dinding, furnitur, crate, dan panel pintu menjaga jalur eksplorasi.

| Aset | Sumber dan kontribusi |
|---|---|
| SciFi Crate | Model dan tekstur kelompok dari Blender Praktikum 9–10. FBX hanya berisi mesh crate. Ekspor segitiga menghindari poligon yang dibuang importer. Prefab crate dipakai lima kali dari mesh yang sama. |
| Damaged Helmet | Khronos glTF Sample Assets. Konversi GLB ke FBX, material URP/Lit, dan penempatan di meja oleh kelompok. Kredit sumber mencatat ctxwing (CC BY 4.0) dan theblueturtle_ (CC BY-NC 4.0). [Kredit aset](https://raw.githubusercontent.com/KhronosGroup/glTF-Sample-Assets/main/Models/DamagedHelmet/README.md) |
| Hangar, meja, palet, pintu, konsol | Geometri disusun di Unity. Tekstur beton, kayu, dan baja memakai peta yang sudah tersedia di proyek. |

Kedua FBX diukur setelah impor. Crate dinormalisasi ke sisi terpanjang 1,35 m dan helm 0,62 m. Pivot penempatan berada di tengah alas. Crate memiliki 3.954 segitiga, data normal dan UV0, serta UV2 hasil importer Unity untuk instans statis. UV0 dan normal helm tetap digunakan oleh material PBR. Root dalam Hierarchy mengelompokkan Environment, Props, Interactables, Lighting, PostProcessing, ShowcaseCameras, Player, dan UI.

## Material URP/Lit

Base Map memakai sRGB dan data metal/smoothness/AO memakai linear. Normal diimpor sebagai Normal Map. Map packed memakai kanal R untuk Metallic dan A untuk `1 − Roughness`. Nilai Smoothness di Inspector mengalikan nilai dari kanal A pada material yang memakai map tersebut.

| Material | Permukaan | Tiling | Nilai akhir Smoothness |
|---|---|---:|---:|
| `MAT_ConcreteFloor` | Beton matte, Base Map + Normal + packed map | 6 × 6 | 0,25 |
| `MAT_WoodPallet` | Kayu palet dan meja, Base Map + Normal + packed map | 1,5 × 1,5 | 0,32 |
| `MAT_SteelWall` | Baja panel, Base Map + Normal + packed map | 3 × 1,5 | 0,62 |
| `MAT_SciFiCrate` | Logam dicat, Base Map + Normal + packed map + Emission | 1 × 1 | 0,85 |
| `MAT_DamagedHelmet` | Logam aus, Base Map + Normal + packed map + AO + Emission | 1 × 1 | 0,90 |

Emisi membuat panel dan jalur terlihat bercahaya. Point Light di crate, helm, dan beacon pintu menerangi permukaan sekitarnya.

## Lighting dan post-processing

Day memakai Directional Light hangat dengan intensitas 2,35. Skylight dan kisi meninggalkan pola bayangan di lantai. Night memakai Directional Light biru dengan intensitas 0,35, ambient lebih gelap, lampu sisi barat biru, dan Spot Light hangat pada meja helm. Spot Light memiliki range 10 m dan sudut 52°. Sakelar mengendalikan Spot Light meja dan Point Light sisi barat.

**Bake** memakai Progressive CPU dan mode Mixed Baked Indirect. Directional Light dan lampu annex memakai Mixed. Rak crate, palet, lantai, dan struktur memberi kontribusi GI. Masing-masing scene memuat dua lightmap. Perbandingan dari kamera yang sama menunjukkan perubahan halus pada intensitas permukaan statis, sementara pola bayangan langsung tetap terlihat. Pintu tetap dinamis dan lampu sakelar bersifat realtime, sehingga pengguna melihat perubahan tanpa perlu bake ulang. Kontribusi tak langsung yang sudah tersimpan tetap ada. Tombol **L** memuat scene pasangan dengan lightmap, Volume, dan environment lighting miliknya. Posisi dan arah pandang pemain, kamera aktif, Post-FX, pintu, serta sakelar lampu dipulihkan setelah perpindahan. Warna inspeksi crate mengikuti konfigurasi awal scene yang baru.

**Post-processing** memakai Global Volume dengan ACES, Color Adjustments, dan Bloom. Bloom Day 0,42 dan Night 0,72. SSAO aktif pada `PC_Renderer`. Perbandingan SSAO ON/OFF dari kamera yang sama memperlihatkan perubahan lokal di kontak lantai dan properti. [Bukti SSAO](screenshots/13-ssao.jpg) Night memakai Bokeh di kamera helm dengan jarak fokus 1,96 m, aperture f/2,8, dan focal length 75 mm. Tangkapan Game View memperlihatkan panel belakang lebih lunak dengan helm tetap tajam. Tombol `P` membandingkan Post-FX ON/OFF pada pose kamera yang sama.

## Shader Graph dan VFX

| Aset | Teknik | Parameter dan penggunaan |
|---|---|---|
| `SG_DoorSignalPulse.shadergraph` | Time × Speed masuk Sine, hasil bergeser dengan Minimum Signal lalu dikalikan Signal Color. | `_Speed`, `_Minimum`, `_SignalColor`. Pintu mengganti warna menjadi hijau saat terbuka dan jingga saat tertutup melalui MaterialPropertyBlock. |
| `SG_AnnexScanlines.shadergraph` | Koordinat UV vertikal dan waktu membentuk pola periodik. Step memilih area garis dan Lerp mencampur warna. | `_Speed`, `_BandCount`, `_BandEdge`, `_LineColor`, `_PanelColor`. Panel di samping pintu annex menampilkan garis yang terus bergerak. |
| `VFX_SkylightDust` | Particle System continuous, billboard bertekstur radial lembut dengan fade seumur partikel. | Debu ditempatkan di bawah skylight. Preset final menghasilkan 11 partikel per detik dan membatasi jumlah hidup ke 48. |
| `VFX_UnlockSparkBurst` | Particle System satu burst dengan 30 partikel, gravitasi ringan, dan fade cepat. | Dipanggil saat pintu mulai membuka. Semburan hijau di bawah indikator menandai akses annex terbuka. |

Kedua Shader Graph memakai target URP Unlit. Material panel dipisahkan dari material bangunan supaya emisi animasi berfungsi sebagai penanda visual, sementara pencahayaan fisik tetap ditangani lampu yang sudah ada. Tekstur partikel `vfx_soft_particle.png` dibuat untuk proyek ini dan dipakai bersama kedua efek. [Graph pulse](screenshots/sg-pulse.jpg) · [Graph scanline](screenshots/sg-scan.jpg) · [Burst pada pintu](screenshots/final-burst.jpg)

## Optimasi dan bukti

Target pengujian **45 FPS pada 1280 × 720** untuk GPU Intel terintegrasi. Dalam Play Mode, pengukuran 600 frame per preset pada kamera overview Night menunjukkan **37,77 → 49,04 FPS**, dengan p95 **27,91 → 21,73 ms**. Empat perubahan meliputi render scale, jarak shadow, resolusi SSAO, dan anggaran partikel ambient. [Metode, konfigurasi, statistik dan bukti](benchmarks/README.md)

## Eksperimen Inspector

Tiap percobaan mengubah satu parameter. Eksperimen kamera tetap memakai Night. Uji kecepatan memakai titik awal, arah, dan durasi input yang sama. Nilai akhir terverifikasi di Edit Mode.

| Inspector | A → B | Pengamatan | Nilai akhir |
|---|---|---|---|
| `Player_FPS` · `Move Speed` | 3,0 → 6,0 m/s | Input `W` sekitar satu detik menghasilkan 3,43 m dan 6,90 m pada uji desktop. | 4,2 m/s untuk bergerak dan tetap mudah berhenti dekat objek. |
| `MAT_WoodPallet` · `Smoothness` | 0,20 → 0,80 | Pantulan pada meja kayu menguat dan lebih sempit pada nilai tinggi. | 0,32 menjaga kesan kayu kering. |
| `SpotLight_HelmetInspection` · `Intensity` | 8 → 32 | Nilai tinggi menguatkan highlight helm dan cahaya di meja. | 14 Day dan 28 Night agar helm terbaca sebagai fokus. |
| `VolumeProfile_Night` · `Bloom Intensity` | 0,20 → 2,00 | Nilai tinggi memperlebar pendar di garis lantai dan panel. | 0,72 untuk pendar Night yang terkontrol, dengan 0,42 di Day. |

## Challenge dan verifikasi

- **Pekan 12, B — Nested Hierarchy.** Root pintu mengelompokkan panel geser, indikator, pembaca, dan lampu. Posisi lokal menjaga susunan saat root dipindah.
- **Pekan 12, F — Camera Presentation.** Empat shot alternatif tersedia. FPS menjadi Main Camera agar jalur dan objek interaksi mudah dibidik. Overview dipakai untuk perbandingan suasana.
- **Pekan 12, G — Material Pipeline Review.** Konversi Blender/GLB ke FBX dan pemetaan PBR dijelaskan di atas. [Modul Pekan 12](https://github.com/Darlis-ITS/materi-grafika-komputer/blob/main/praktikum/modul-praktikum-grafika-komputer-pertemuan-12-unity-6-urp.md)
- **Pekan 13, D, E, F, G.** Indikator emisi dengan Bloom, area statis dengan lightmap, pintu dinamis di lingkungan Mixed, dan kamera Night dengan uji Bokeh ON/OFF. [Modul Pekan 13](https://github.com/Darlis-ITS/materi-grafika-komputer/blob/main/praktikum/modul-praktikum-grafika-komputer-pertemuan-13-unity-6-lighting-material-post-processing.md)

Play Mode diuji dengan keyboard dan mouse. Pemain tertahan dinding dan pintu tertutup, lalu berhasil menyeberang ke annex setelah pintu dibuka. Sakelar mengubah lampu dan indikator, dan inspeksi crate mengubah warna emisi serta menampilkan informasi. Rekaman menyertakan kontrol, respons visual, dan bukti eksperimen.

## Panduan demo langsung

1. Mulai di Day dan pilih kamera 1. Tekan `L` untuk Night. Tunjukkan perubahan lightmap melalui Lighting Inspector di kedua scene.
2. Kembali ke FPS dengan `0`. Tunjukkan collision pada pintu, tekan `E`, lihat indikator dan burst, lalu masuk ke annex.
3. Uji sakelar, inspeksi crate dan helm, lalu bandingkan Post-FX dengan `P` pada sudut yang sama.
4. Buka kedua Shader Graph dan tunjukkan parameter material. Bandingkan tangkapan dan tabel benchmark A/B.

Bahasan presentasi mengikuti kontribusi yang tercatat di atas. Jalu membahas penyusunan scene, pencahayaan, dan evaluasi visual. Erlangga membahas aset Blender, material, prefab, dan alur interaksi. Kelompok dapat menjelaskan transisi lightmap, Shader Graph, dan VFX dengan aset serta dokumentasi proyek.
