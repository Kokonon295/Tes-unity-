# BOS KLUB — Bos Tim Bola v1.1.0

Game manajer bola 2D pribadi, referensi tunggal LigaFoot Manager.
**Full free + offline penuh**: nol paywall, nol login, nol server, nol iklan/token.
Semua fitur terbuka selamanya. Unity 6000.3.30f1, Android ARMv7 (armeabi-v7a), portrait.

## Fitur v1.1.0 (rombak visual total ala LigaFoot)
- Ilustrasi stadion prosedural 1080x1350, ikon garis satu keluarga, logo perisai berlapis
- Margin aman 36px + teks auto-fit, header bersih, kartu gradien berbayangan
- Layar laga: ring menit progres, kartu kejadian berikon, tab bergaris aksen

## Fitur dasar
- Menu latar stadion 2D, badge Full Free • Offline
- Pilih liga + klub: Liga Nusantara 12 klub + Liga Eropa Mini 12 klub (fiktif)
- Markas hub: header klub, kartu laga berikutnya, grid menu, koran klub
- Skuad 20 pemain + profil 6 atribut, statistik, jual pemain
- Taktik: lapangan 2D titik jersey, 5 formasi, gaya, pressing, tempo,
  eksekutor penalti/tendangan bebas/corner, Asisten Susun Terbaik
- Laga gaya LigaFoot: latar stadion, lingkaran menit, skor + posisi klasemen,
  pencetak gol, stadion/penonton/cuaca/wasit/sponsor siaran, kartu kejadian,
  pause/kecepatan/bicara tim/ganti 0-5, penguasaan + tekanan + tembakan,
  tab Putaran (klasemen live) / Lapangan (titik 2D bergerak) / Statistik,
  kartu kuning/merah, cedera, nilai pemain, konferensi pers
- Klasemen + top skor/assist, jadwal 22 pekan (2 putaran), musim baru,
  pemain menua/berkembang, wonderkid akademi
- Latihan 5 fokus, transfer beli nego + jual, fasilitas stadion/akademi/klinik,
  sponsor pilihan, pinjaman bank berbunga
- Save lokal JSON, tanpa akun

## Data liga eksternal (paket ORI)
Game membaca `liga.json` dengan urutan prioritas:
1. `Application.persistentDataPath/liga.json` — taruh paket data asli di sini,
   berlaku tanpa build ulang APK (untuk Main Baru berikutnya).
2. `Assets/StreamingAssets/liga.json` — bawaan fiktif.
3. Fallback bawaan kode bila JSON tidak valid.

Format:
```json
{
  "leagues": [
    {
      "name": "Nama Liga",
      "clubs": [
        {
          "name": "Nama Klub", "shortName": "NK", "color": "#1D9E57",
          "strength": 75, "funds": 800, "target": 3,
          "stadium": "Stadion Nama", "capacity": 30000,
          "players": [
            { "name": "Nama Pemain", "pos": "FW", "rating": 80, "age": 25 }
          ]
        }
      ]
    }
  ]
}
```
Syarat: tiap liga jumlah klub genap (≥4); `pos` salah satu GK/DF/MF/FW;
`players` klub pilihan dipakai bila ≥16 pemain, selain itu skuad digenerate
dari kekuatan klub. Logo = perisai warna + inisial prosedural.

## Build
GitHub Actions workflow `build-bosklub.yml` (project-path `BosKlub`),
aktivasi Unity Personal dari secrets, output `build/Android/BosKlub.apk`.
