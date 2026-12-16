# BOS KLUB — Bos Tim Bola

Game manajer bola pribadi Rian (Unity 6000.3.30f1, Android ARMv7/armeabi-v7a, IL2CPP, portrait).
Ringan dan cepat ala Super Kickoff, tapi visual + kedalaman di atasnya: markas stadion
diorama 3D hidup, UI modern sedikit kata, pertandingan highlight mini 3D kamera siaran
+ komentar, moral/berita/sponsor/akademi/fasilitas. Tanpa online, token, dan iklan.

## Fitur v0.3.0 (lapisan LigaFoot)

- Piala Nusantara: bracket 12 klub (4 bye + babak awal, perempat, semifinal,
  final) tersisip antar-pekan liga, hadiah + trofi, seri = adu penalti interaktif
- Kartu kuning/merah: merah = main 10 orang, akumulasi kuning = skorsing
- Eksekutor penalti/tendangan bebas/corner pilihan sendiri, berpengaruh ke gol
- Asisten auto-lineup: formasi + XI terbaik vs lawan, substitusi otomatis (toggle)
- Karier manajer: reputasi, tawaran klub lain, dipecat = tawaran klub penyelamat,
  pindah klub dengan skuad baru, riwayat karier
- Riwayat/arsip musim + Hall of Fame gol/assist sepanjang masa + lemari trofi
- Pinjaman bank: batas dari stadion+reputasi, bunga 2% + cicilan tiap pekan
- Assist + nilai pemain per laga 6,0–10,0 tampil di hasil
- Save v0.1.0/v0.2.0 tetap terbaca

## Fitur v0.2.0

- Visual rombak total: layar non-markas berlatar opak penuh (diorama tidak bocor),
  sprite prosedural sudut membulat/lingkaran/gradien, palet hijau premium + emas,
  font kontras tinggi ukuran terbaca, menu hero stadion rapi
- Lapangan bergaris utuh: pita rumput, lingkaran tengah mulus, kotak penalti +
  kotak kecil + titik penalti, gawang berjaring, bendera sudut
- Pemain 3D manusiawi: kepala+rambut, jersey bergaris, lengan/kaki berporos
  dengan animasi lari, kaos kaki+sepatu, bayangan blob; bola bercak hitam;
  stadion 4 tribun + penonton + atap + lampu sorot + papan skor/iklan
- Profil pemain (ketuk di skuad): atribut Kecepatan/Tembakan/Umpan/Bertahan/
  Fisik/Mental, kebugaran, nilai pasar, gaji, kontrak
- Latihan mingguan 5 fokus berpengaruh nyata; transfer beli/jual + nego
  (ditolak = harga naik), skuad 14–24 dijaga; kebugaran + cedera + rotasi
- Direksi: target musim + kepercayaan; wartawan/event pilihan sesudah laga
- Statistik laga (penguasaan bola, tembakan, tepat sasaran), pencetak gol +
  top skor liga, jadwal 11 pekan + riwayat hasil semua laga
- Save v0.1.0 tetap terbaca (field baru default aman)

## Fitur v0.1.0 (fondasi)

- Menu utama (Lanjut / Main Baru dengan konfirmasi)
- Markas diorama 3D: stadion, tribun + penonton, bendera, papan iklan, akademi/klinik/kantor/mess
- Skuad 18 pemain fiktif (posisi, rating, umur, moral), scroll ringan
- Formasi 4-4-2 / 4-3-3 / 3-5-2 / 5-3-2 + gaya Bertahan/Seimbang/Menyerang, titik formasi visual
- Pertandingan mini 3D ±90 detik: 22 pemain, skor + menit, komentar, taktik tengah laga,
  ganti pemain (maks 3), kamera siaran mengikuti bola
- Klasemen 12 klub, musim 11 pekan satu putaran, juara/promosi/degradasi, musim baru
- Fasilitas (Stadion/Akademi/Klinik level 1–5), sponsor pilihan, berita klub
- Dana + hadiah laga, moral berubah, save/load JSON otomatis

## Data liga eksternal (`liga.json`)

Data klub + pemain TIDAK dikunci di kode. Urutan baca saat start:

1. `Application.persistentDataPath/liga.json` — override dari luar (paket data liga asli
   bisa ditaruh/diganti di sini tanpa build ulang)
2. `Assets/StreamingAssets/liga.json` — bawaan (klub/pemain fiktif)
3. Fallback fiktif bawaan kode bila keduanya tidak valid

Format singkat:

```json
{
  "clubs": [
    { "name": "Garuda Nusantara", "strength": 70, "r": 0.85, "g": 0.15, "b": 0.15 }
  ],
  "players": [
    { "name": "Raka Pradana", "pos": "GK", "rating": 72, "age": 24, "moral": 70 }
  ]
}
```

Syarat valid: tepat 12 klub (klub pertama = klub pemain), pemain minimal 11
(ideal 18: 2 GK, 6 DF, 6 MF, 4 FW). `pos` salah satu `GK/DF/MF/FW`,
`r/g/b` warna jersey 0–1. Save lama tetap memakai data saat save dibuat;
paket liga baru berlaku untuk Main Baru.

## Build (GitHub Actions)

Proyek ini siap ditaruh di subfolder `BosKlub/` repo `Kokonon295/Tes-unity-`.
Workflow terbukti: `RageAgainstThePixel/unity-setup@v3` (`version-file: None`) +
`activate-unity-license@v3` Personal (secrets `UNITY_USERNAME`/`UNITY_PASSWORD`) +
`unity-action@v4` menjalankan `BuildScript.BuildAndroid`
(project-path `BosKlub`), hasil `BosKlub/build/Android/BosKlub.apk`.
