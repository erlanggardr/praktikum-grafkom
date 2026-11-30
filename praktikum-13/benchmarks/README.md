# Profil performa Cargo Bay

Target perangkat kelas laptop/desktop dengan GPU Intel terintegrasi. Target awal untuk perangkat ini adalah **45 FPS pada output 1280 × 720**. Pengujian menggunakan Unity 6000.3.29f1, CPU Intel Core i7-13650HX, dan GPU Mesa Intel Raptor Lake-S dengan OpenGL Core. Lihat [metadata perangkat](environment.txt).

## Metode

Uji Play Mode memakai scene Night, kamera `Cam1_BayOverview`, FOV 55°, Post-FX aktif, pintu tertutup, dan lampu inspeksi aktif. Output tetap 1280 × 720. VSync dan batas FPS dimatikan sementara. Empat fase berjalan dengan urutan A–B–B–A. Tiap fase memakai 120 frame pemanasan dan 300 sampel. Profiler merekam biner pada pasangan A/B pertama. Setiap frame mencatat waktu dan penghitung Game View Stats. FPS dihitung dari 1.000 dibagi rata-rata waktu frame. Median dan p95 menggambarkan distribusi frame time.

## Empat tindakan optimasi

| Pengaturan | A · Pembanding | B · Build final | Dampak visual |
|---|---:|---:|---|
| Render scale URP | 1,00 | 0,90 | Tepi garis terang dan detail kecil sedikit lebih lunak. HUD tetap pada resolusi output. |
| Jarak bayangan realtime | 50 m | 24 m | Bayangan di area eksplorasi utama tetap terlihat. Geometri lebih jauh dapat kehilangan bayangan realtime. |
| SSAO Renderer | Resolusi penuh | Downsample | Kontak di bawah palet dan dinding tetap terbaca. Detail AO kecil sedikit lebih lunak. |
| Partikel debu ambient | 22/s, maksimum 96 | 11/s, maksimum 48 | Debu lebih renggang. Burst pintu tetap 30 partikel. |

## Hasil pada perangkat uji

| Metrik | A | B |
|---|---:|---:|
| Sampel | 600 | 600 |
| FPS, dari rata-rata frame time | 37,77 | 49,04 |
| Frame time median | 26,10 ms | 20,14 ms |
| Frame time p95 | 27,91 ms | 21,73 ms |
| Draw calls / batches, median | 451 / 451 | 460 / 460 |
| SetPass calls, median | 82 | 82 |
| Segitiga terhitung, median | 173.237 | 177.207 |
| Vertex terhitung, median | 326.061 | 336.659 |
| Partikel ambient terlihat oleh sistem, median | 66 | 33 |

FPS naik **29,8%** dan p95 turun **6,18 ms**. Draw calls dan segitiga yang tercatat naik sedikit. Preset B tetap menghasilkan waktu frame lebih pendek pada perangkat uji. Ukuran geometri sumber sama pada kedua fase. Angka Play Mode mencakup overhead Editor dan berlaku untuk shot uji.

[CSV per frame](frames.csv) · [Render A](baseline.png) · [Render B](optimized.png) · [Game View Stats](../screenshots/stats-final.jpg) · [Profiler A](../screenshots/profiler-baseline.jpg) · [Profiler B](../screenshots/profiler-final.jpg)

Untuk mengulang, buka scene Night. Pilih Game View 1280 × 720, aktifkan Post-FX, masuk Play Mode, lalu pilih **YOLO → P13 - 5. Benchmark A-B (Night, Play Mode)**. Hentikan perekaman Profiler sebelum memulai. Tool menyimpan frame time, Stats, tangkapan A/B, dan dua capture Profiler di folder `benchmarks`.
