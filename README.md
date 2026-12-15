# Tes Unity

Proyek tes minimal Unity **6000.3.30f1** (Unity 6.3 LTS) untuk membuktikan
pipeline build APK Android lewat **GitHub Actions + GameCI**
(`game-ci/unity-builder@v4`) di runner publik.

Isinya cuma satu scene: kamera, directional light, dan kubus berputar
dengan teks "Tes Unity jalan!" di layar. Target APK: **armeabi-v7a
(ARMv7) saja**, IL2CPP, applicationId `com.rian.tesunity`, minSdk 24 —
buat HP Android 32-bit.

## Cara menjalankan build

1. Push folder ini ke repo GitHub (repo **publik** supaya runner-nya
   4 vCPU/16GB gratis tanpa batas menit).
   > Catatan: repo publik = source proyek ini terlihat semua orang.
   > Ini proyek tes kecil, jadi tidak masalah. Game beneran jangan
   > ditaruh publik tanpa keputusan pemiliknya.
2. Isi 3 secrets di repo: **Settings → Secrets and variables →
   Actions → New repository secret**. Yang mengisi pemilik akun Unity
   sendiri, langsung di GitHub — jangan kirim lewat chat dan jangan
   commit ke repo:
   - `UNITY_LICENSE` — isi file `Unity_lic.ulf`. Cara ambil: login
     Unity Hub → Preferences → Licenses → Add → "Get a free personal
     license", lalu ambil file `Unity_lic.ulf`
     (Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`).
   - `UNITY_EMAIL` — email akun Unity.
   - `UNITY_PASSWORD` — password akun Unity.
   - Catatan: 2FA di akun Unity bisa membuat aktivasi di CI gagal.
3. Jalankan workflow manual: tab **Actions → Build Android (Unity) →
   Run workflow**.
4. APK hasil build ada di artifact **Build-Android** pada run tersebut.

## Catatan

- File `*.ulf` dan kredensial apa pun tidak boleh masuk repo
  (sudah diblokir `.gitignore`, tapi tetap jangan ditaruh di folder ini).
- Scene dan ProjectSettings ditulis manual tanpa Unity Editor;
  build pertama di CI adalah bukti sebenarnya.
