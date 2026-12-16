using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

// BOS KLUB v1.1.0 rombak visual total — manajer bola 2D, full free, offline penuh.
// Referensi tunggal: LigaFoot Manager. Nol 3D, nol paywall, nol login, nol server.
public class BosKlub : MonoBehaviour
{
    // ---------- data ----------
    [Serializable] public class PlayerDef { public string name; public string pos; public int rating; public int age; }
    [Serializable] public class ClubDef { public string name; public string shortName; public string color; public int strength; public int funds; public int target; public string stadium; public int capacity; public List<PlayerDef> players; }
    [Serializable] public class LeagueDef { public string name; public List<ClubDef> clubs; }
    [Serializable] public class LeagueFile { public List<LeagueDef> leagues; }

    [Serializable] public class Player
    {
        public string name, pos; public int rating, age, morale = 70, fitness = 92;
        public int value, wage, goals, assists, yellow, red, injured, suspended, contract = 2;
        public float avgRating; public int apps;
    }
    [Serializable] public class ClubState
    {
        public string name, shortName, color, stadium; public int strength, target, capacity;
        public int pts, w, d, l, gf, ga;
    }
    [Serializable] public class Scorer { public string name, club; public int goals, assists; }
    [Serializable] public class Save
    {
        public int version = 1, leagueIdx, myClub, season = 1, week;
        public string leagueName = "";
        public int funds, trust = 65, formation, style = 1, pressing = 1, tempo = 1, training = 3;
        public int facStad = 1, facAcad = 1, facClin = 1, sponsor = -1, sponsorPay, debt;
        public string execPen = "", execFk = "", execCk = "";
        public List<ClubState> clubs = new List<ClubState>();
        public List<Player> players = new List<Player>();
        public List<Scorer> scorers = new List<Scorer>();
        public List<string> news = new List<string>();
        public List<string> results = new List<string>();
    }

    static readonly string[] Formations = { "4-4-2", "4-3-3", "3-5-2", "5-3-2", "4-2-3-1" };
    static readonly string[] Styles = { "Bertahan", "Seimbang", "Menyerang" };
    static readonly string[] Levels = { "Rendah", "Sedang", "Tinggi" };
    static readonly string[] Trainings = { "Menyerang", "Bertahan", "Fisik", "Taktik", "Istirahat" };
    static readonly string[] SponsorNames = { "Kopi Nusantara", "Bank Garuda", "Sultan Bet88" };
    static readonly int[] SponsorPays = { 20, 45, 90 };
    static readonly string[] Weathers = { "Cerah", "Berawan", "Gerimis", "Mendung", "Angin sepoi" };
    static readonly string[] Referees = { "Sarah Garratt", "Budi Santoso", "Agus Wijaya", "Dewi Lestari", "Rudi Hartono", "Maya Putri" };
    static readonly string[] Broadcasters = { "TNTea SPORTS", "BrokSport", "Garuda TV", "NusaLive" };
    static readonly string[] FirstNames = { "Raka","Dimas","Fajar","Bima","Rizky","Agus","Yoga","Ilham","Dedi","Eko","Fikri","Galih","Hendra","Irfan","Joko","Kevin","Lukman","Made","Nanda","Oki","Putra","Rendi","Satria","Teguh","Umar","Vino","Wahyu","Yusuf","Zaki","Andi","Bagas","Cahya","Doni","Evan","Farhan","Gilang","Hafiz","Indra","Johan","Krisna" };
    static readonly string[] LastNames = { "Pradana","Saputra","Nugroho","Aditya","Ramadhan","Salim","Pratama","Akbar","Kurniawan","Purnomo","Hidayat","Permana","Wijaya","Maulana","Santoso","Ardian","Hakim","Wirawan","Saputro","Firmansyah","Hidayatullah","Kusuma","Laksmana","Mahesa","Nugraha","Pangestu","Rahman","Setiawan","Utama","Wibowo" };
    static readonly string[] EuroFirst = { "Liam","Noah","Lucas","Mateo","Enzo","Hugo","Leo","Felix","Jonas","Marco","Diego","Pablo","Andre","Bruno","Carlos","David","Emil","Fabio","Gabriel","Henrik","Ivan","Jorge","Kai","Lorenzo","Mario","Nico","Oscar","Pedro","Rafael","Stefan" };
    static readonly string[] EuroLast = { "Silva","Costa","Rossi","Muller","Garcia","Lopez","Kovac","Novak","Fischer","Weber","Santos","Pereira","Almeida","Moreira","Cardoso","Teixeira","Ribeiro","Carvalho","Gomes","Martins" };

    LeagueFile leagueFile;
    Save data;
    Canvas canvas; RectTransform root; Font font;
    Sprite sprRound, sprCircle, sprGrad, sprShield, sprStadium, sprPitch, sprRing, sprCard, sprShadow;
    Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
    Image minuteRing;
    System.Random rng = new System.Random();
    string screen = "menu";
    int pickLeague;
    List<Player> market = new List<Player>();

    // match state
    bool inMatch, matchPaused, matchEnded;
    int mMinute, mHome, mAway, mOpp, mSubs, mSpeed = 1, mTab;
    float mTimer, talkBoost, talkTimer;
    int shH, shA, sotH, sotA, possH = 50, pressH = 50;
    int yelH, yelA, redH, redA;
    List<string> mEvents = new List<string>();
    List<string> mScorersH = new List<string>(), mScorersA = new List<string>();
    List<Player> xi = new List<Player>();
    int[,] otherScore; int[] otherHome, otherAway;
    string mWeather = "", mReferee = "", mBroadcaster = "";
    int mCrowd; float mCrowdPct;
    RectTransform matchRoot; Text tMinute, tScore, tScorers, tStats, tEvent1, tEvent2, tPoss;
    Image possBar, pressBar; RectTransform tabArea;
    List<RectTransform> dots = new List<RectTransform>(); RectTransform ballDot;
    Vector2 ballPos = new Vector2(0.5f, 0.5f), ballTarget = new Vector2(0.5f, 0.5f);
    Dictionary<string, float> matchRatings = new Dictionary<string, float>();

    // token desain v1.1.0 (tetap)
    static readonly Color Bg = Hex(0x0B1410);
    static readonly Color Surface = Hex(0x16211B);
    static readonly Color Card = Hex(0x1C2A21);
    static readonly Color Card2 = Hex(0x24352A);
    static readonly Color Green = Hex(0x22C55E);
    static readonly Color DarkGreen = Hex(0x14532D);
    static readonly Color Gold = Hex(0xF5C542);
    static readonly Color White = Hex(0xF2F5F3);
    static readonly Color Muted = Hex(0x9DB3A6);
    static readonly Color Red = Hex(0xE5484D);
    static readonly Color Blue = Hex(0x3B82F6);
    static readonly Color Magenta = Hex(0xD946EF);
    static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f); }
    void Start()
    {
        Application.targetFrameRate = 30;
        Screen.orientation = ScreenOrientation.Portrait;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        MakeSprites();
        var cgo = new GameObject("Canvas");
        canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
        }
        root = canvas.GetComponent<RectTransform>();
        StartCoroutine(LoadLeagues());
    }

    IEnumerator LoadLeagues()
    {
        string overridePath = Path.Combine(Application.persistentDataPath, "liga.json");
        string json = null;
        if (File.Exists(overridePath))
        {
            try { json = File.ReadAllText(overridePath); } catch { json = null; }
        }
        if (string.IsNullOrEmpty(json))
        {
            using (var req = UnityWebRequest.Get(Path.Combine(Application.streamingAssetsPath, "liga.json")))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) json = req.downloadHandler.text;
            }
        }
        leagueFile = ParseLeagues(json);
        if (leagueFile == null) leagueFile = FallbackLeagues();
        ShowMenu();
    }

    LeagueFile ParseLeagues(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            var f = JsonUtility.FromJson<LeagueFile>(json);
            if (f == null || f.leagues == null || f.leagues.Count == 0) return null;
            foreach (var lg in f.leagues)
            {
                if (lg == null || lg.clubs == null || lg.clubs.Count < 4 || lg.clubs.Count % 2 != 0) return null;
                foreach (var c in lg.clubs) if (c == null || string.IsNullOrEmpty(c.name)) return null;
            }
            return f;
        }
        catch { return null; }
    }

    LeagueFile FallbackLeagues()
    {
        var f = new LeagueFile { leagues = new List<LeagueDef>() };
        f.leagues.Add(MakeLeague("Liga Nusantara", new[] {
            "Garuda Nusantara","Anoa City","Badak Biru","Banteng Merah","Cendrawasih SC","Elang Timur",
            "Harimau Selatan","Komodo United","Kuda Hitam","Macan Kemayoran","Rajawali FC","Singa Utara" }, true));
        f.leagues.Add(MakeLeague("Liga Eropa Mini", new[] {
            "Real Kastila","Atletico Sur","Inter Milano","AC Rossoneri","Bayern Munchenia","Borussia Kuning",
            "London Merah","London Biru","Manchester Merah","Merseyside FC","Paris Saint","Ajax Amsterdamia" }, false));
        return f;
    }

    LeagueDef MakeLeague(string name, string[] clubs, bool indo)
    {
        string[] colors = { "#1D9E57","#2563EB","#DC2626","#F59E0B","#7C3AED","#0891B2","#DB2777","#65A30D","#EA580C","#0F766E","#B45309","#475569" };
        var lg = new LeagueDef { name = name, clubs = new List<ClubDef>() };
        for (int i = 0; i < clubs.Length; i++)
        {
            int str = 78 - i * 2 + (i % 3);
            lg.clubs.Add(new ClubDef
            {
                name = clubs[i], shortName = Initials(clubs[i]), color = colors[i % colors.Length],
                strength = str, funds = 400 + (12 - i) * 60, target = Mathf.Clamp(i + 1, 1, 10),
                stadium = "Stadion " + clubs[i].Split(' ')[0], capacity = 12000 + (12 - i) * 2500,
                players = new List<PlayerDef>()
            });
        }
        return lg;
    }

    static string Initials(string name)
    {
        var parts = name.Split(' ');
        string s = "";
        foreach (var p in parts) if (p.Length > 0 && s.Length < 3) s += char.ToUpper(p[0]);
        return s.Length >= 2 ? s : (name.Length >= 2 ? name.Substring(0, 2).ToUpper() : name.ToUpper());
    }

    // ---------- sprites prosedural ----------
    Texture2D Tex(int w, int h, Func<int, int, Color> px)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var cols = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) cols[y * w + x] = px(x, y);
        t.SetPixels(cols); t.Apply();
        return t;
    }
    Sprite Spr(Texture2D t, Vector4 border)
    {
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }
    void MakeSprites()
    {
        sprRound = Spr(Tex(96, 96, (x, y) =>
        {
            float dx = Mathf.Max(Mathf.Abs(x - 47.5f) - 31.5f, 0), dy = Mathf.Max(Mathf.Abs(y - 47.5f) - 31.5f, 0);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return new Color(1, 1, 1, Mathf.Clamp01(16.5f - d));
        }), new Vector4(24, 24, 24, 24));
        sprCircle = Spr(Tex(96, 96, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(47.5f, 47.5f));
            return new Color(1, 1, 1, Mathf.Clamp01(47.5f - d));
        }), Vector4.zero);
        sprGrad = Spr(Tex(4, 256, (x, y) => Color.Lerp(Hex(0x0B1410), Hex(0x162A1E), y / 255f)), Vector4.zero);
        // perisai berlapis: tepi terang (jadi emas saat ditint? digambar grayscale), pita diagonal, bintang
        sprShield = Spr(Tex(192, 216, (x, y) =>
        {
            float u = x / 191f, v = y / 215f;
            float half = v > 0.34f ? 0.47f : 0.47f * (0.18f + 0.82f * Mathf.Pow(v / 0.34f, 0.7f));
            float dEdge = half - Mathf.Abs(u - 0.5f);
            bool inside = dEdge > 0 && v > 0.035f && v < 0.975f;
            if (!inside) return new Color(0, 0, 0, 0);
            float alpha = Mathf.Clamp01(Mathf.Min(dEdge * 191f, Mathf.Min((v - 0.035f) * 215f, (0.975f - v) * 215f)));
            if (dEdge < 0.055f || v > 0.925f) return new Color(1.25f, 1.12f, 0.55f, alpha); // tepi emas (tint klub menggelapkan sebagian)
            float diag = u + v * 0.55f;
            float shade = (diag > 0.72f && diag < 1.02f) ? 0.55f : 1.0f;      // pita diagonal dua warna
            shade *= 0.82f + 0.30f * v;                                        // gradien vertikal
            // bintang kecil di atas tengah
            float ds = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.865f));
            if (ds < 0.028f) return new Color(1.3f, 1.15f, 0.5f, alpha);
            return new Color(shade, shade, shade, alpha);
        }), Vector4.zero);
        sprRing = Spr(Tex(192, 192, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(95.5f, 95.5f));
            float a = Mathf.Clamp01(92f - d) * Mathf.Clamp01(d - 74f);
            return new Color(1, 1, 1, a);
        }), Vector4.zero);
        sprCard = Spr(Tex(96, 96, (x, y) =>
        {
            float dx = Mathf.Max(Mathf.Abs(x - 47.5f) - 31.5f, 0), dy = Mathf.Max(Mathf.Abs(y - 47.5f) - 31.5f, 0);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float g = 0.88f + 0.22f * (y / 95f);
            return new Color(g, g, g, Mathf.Clamp01(16.5f - d));
        }), new Vector4(24, 24, 24, 24));
        sprShadow = Spr(Tex(96, 96, (x, y) =>
        {
            float dx = Mathf.Max(Mathf.Abs(x - 47.5f) - 30f, 0), dy = Mathf.Max(Mathf.Abs(y - 47.5f) - 30f, 0);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return new Color(0, 0, 0, 0.38f * Mathf.Clamp01(1f - d / 17f));
        }), new Vector4(26, 26, 26, 26));
        sprStadium = Spr(MakeStadiumTex(), Vector4.zero);
        sprPitch = Spr(Tex(640, 800, (x, y) =>
        {
            float u = x / 639f, v = y / 799f;
            float stripe = ((y / 80) % 2 == 0) ? 1f : 0.88f;
            var c = new Color(0.075f * stripe, 0.38f * stripe, 0.16f * stripe);
            float lw = 0.0045f;
            bool line = u < 0.018f || u > 0.982f || v < 0.014f || v > 0.986f || Mathf.Abs(v - 0.5f) < lw;
            float dc = Vector2.Distance(new Vector2(u * 0.8f, v), new Vector2(0.4f, 0.5f));
            if (Mathf.Abs(dc - 0.135f) < lw) line = true;
            if (dc < 0.010f) line = true;
            bool box = (v > 0.845f && u > 0.20f && u < 0.80f && (v < 0.855f || u < 0.212f || u > 0.788f)) ||
                       (v < 0.155f && u > 0.20f && u < 0.80f && (v > 0.145f || u < 0.212f || u > 0.788f)) ||
                       (v > 0.925f && u > 0.36f && u < 0.64f && (v < 0.935f || u < 0.372f || u > 0.628f)) ||
                       (v < 0.075f && u > 0.36f && u < 0.64f && (v > 0.065f || u < 0.372f || u > 0.628f));
            if (box) line = true;
            if (Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.895f)) < 0.008f) line = true;
            if (Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.105f)) < 0.008f) line = true;
            return line ? new Color(0.94f, 0.97f, 0.94f) : c;
        }), Vector4.zero);
        MakeIcons();
    }

    // Ilustrasi stadion 2D prosedural 1080x1350: langit senja, atap melengkung,
    // tribun berlapis kerumunan halus, papan iklan, lapangan perspektif, lampu berpendar.
    Texture2D MakeStadiumTex()
    {
        const int W = 1080, H = 1350;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var cols = new Color[W * H];
        Color skyTop = Hex(0x1B2A4A), skyMid = Hex(0x3A4A72), skyLow = Hex(0xC97B4A);
        Color roof = Hex(0x10161F), roofEdge = Hex(0x2A3648);
        Color[] crowdPal = { Hex(0x8A2F2B), Hex(0xB04A3A), Hex(0xD9C6A5), Hex(0x31456B), Hex(0xE8E2D4), Hex(0x5B2A3A), Hex(0x7A3B2E) };
        Color[] boardPal = { Hex(0x14532D), Hex(0x0F2A4A), Hex(0x7A1F2B), Hex(0x0B3D2E), Hex(0x1E3A8A) };
        for (int y = 0; y < H; y++)
        {
            float v = y / (float)(H - 1); // 0 bawah (lapangan) .. 1 atas (langit)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)(W - 1);
                Color c;
                // garis atap melengkung: parabola, tengah lebih tinggi
                float roofLine = 0.80f + 0.10f * (1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f));
                if (v > roofLine)
                {
                    float k = Mathf.Clamp01((v - roofLine) / 0.14f);
                    c = k < 0.45f ? Color.Lerp(skyLow, skyMid, k / 0.45f) : Color.Lerp(skyMid, skyTop, (k - 0.45f) / 0.55f);
                    // bintang halus di langit atas
                    int hsh = (x * 73856093) ^ (y * 19349663);
                    if (v > 0.94f && (hsh & 1023) < 3) c = Color.Lerp(c, Color.white, 0.7f);
                }
                else if (v > roofLine - 0.055f)
                {
                    // siluet atap + rangka
                    float rib = Mathf.Abs(((u * 24f) % 1f) - 0.5f);
                    c = rib > 0.44f ? roofEdge : roof;
                    if (v > roofLine - 0.012f) c = Color.Lerp(c, Hex(0xE8B27A), 0.55f); // tepi atap kena senja
                }
                else if (v > 0.40f)
                {
                    // tribun 3 tingkat, kerumunan titik halus rapat (sel 4x5 px, hash deterministik)
                    float tv = (v - 0.40f) / 0.345f;
                    int tier = tv > 0.68f ? 2 : tv > 0.36f ? 1 : 0;
                    float tierShade = 0.62f + tier * 0.16f + tv * 0.18f;
                    int cx = x / 4, cy = y / 5;
                    int hsh = (cx * 374761393 + cy * 668265263) ^ ((cx + cy * 57) * 1274126177);
                    hsh = (hsh ^ (hsh >> 13)) & 0x7fffffff;
                    Color baseC = crowdPal[hsh % crowdPal.Length];
                    float jitter = 0.82f + (hsh % 37) / 100f;
                    c = baseC * tierShade * jitter;
                    // lorong tangga vertikal + garis antar-tingkat
                    if ((x % 180) < 7) c = Hex(0x1A1F26) * (0.7f + tv * 0.3f);
                    if (Mathf.Abs(tv - 0.36f) < 0.012f || Mathf.Abs(tv - 0.68f) < 0.012f) c = Hex(0x232B36);
                    // spanduk suporter di tingkat tengah
                    if (tv > 0.44f && tv < 0.60f && u > 0.30f && u < 0.70f)
                    {
                        bool border = u < 0.308f || u > 0.692f || tv < 0.452f || tv > 0.588f;
                        c = border ? Hex(0xF5C542) : Hex(0x14532D);
                        if (!border && ((x / 26) % 2 == 0) && tv > 0.49f && tv < 0.55f) c = Hex(0xF2F5F3);
                    }
                    // vignette sisi tribun
                    c *= 0.72f + 0.28f * (1f - Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 2f));
                }
                else if (v > 0.355f)
                {
                    // papan iklan bersegmen
                    int seg = Mathf.Min(4, (int)(u * 5f));
                    c = boardPal[seg];
                    float su = (u * 5f) % 1f;
                    if (su < 0.012f || su > 0.988f) c = Hex(0x0B1410);
                    else if (v > 0.372f && v < 0.390f && su > 0.18f && su < 0.82f && ((x / 18) % 2 == 0))
                        c = Color.Lerp(c, Color.white, 0.75f); // kesan huruf iklan
                }
                else
                {
                    // lapangan perspektif: garis menyempit ke horizon
                    float pv = v / 0.355f;                       // 0 dekat .. 1 horizon
                    float spread = Mathf.Lerp(1.35f, 0.52f, pv);
                    float pu = 0.5f + (u - 0.5f) / spread;       // koordinat lapangan
                    float stripe = ((int)(pu * 12f) % 2 == 0) ? 1f : 0.86f;
                    float light = 0.55f + pv * 0.55f;
                    c = new Color(0.075f, 0.36f, 0.15f) * stripe * light;
                    if (pu < 0.02f || pu > 0.98f) c = Hex(0x0E2A18); // luar lapangan
                    bool line = Mathf.Abs(pu - 0.5f) < 0.0035f || Mathf.Abs(pv - 0.52f) < 0.006f;
                    float dc = Vector2.Distance(new Vector2((pu - 0.5f) * 1.5f, pv - 0.52f), Vector2.zero);
                    if (Mathf.Abs(dc - 0.16f) < 0.008f) line = true;
                    if (line && pu > 0.02f && pu < 0.98f) c = Color.Lerp(c, new Color(0.94f, 0.97f, 0.94f), 0.85f);
                }
                // pendaran lampu sorot di empat titik bawah atap
                for (int i = 0; i < 4; i++)
                {
                    float lx = 0.14f + i * 0.24f, ly = 0.795f + 0.055f * (1f - Mathf.Pow(Mathf.Abs(lx - 0.5f) * 2f, 2f));
                    float d = Vector2.Distance(new Vector2(u, v * 1.25f), new Vector2(lx, ly * 1.25f));
                    if (d < 0.16f) c = Color.Lerp(c, new Color(1f, 0.95f, 0.78f), Mathf.Pow(1f - d / 0.16f, 2.2f) * 0.75f);
                    if (d < 0.016f) c = new Color(1f, 0.99f, 0.92f);
                }
                cols[y * W + x] = c;
            }
        }
        t.SetPixels(cols); t.Apply();
        t.filterMode = FilterMode.Bilinear;
        return t;
    }

    // Keluarga ikon garis 128px digambar prosedural (satu gaya: garis 9px, ujung bulat).
    void MakeIcons()
    {
        icons["squad"] = IconTex((u, v) =>
            Ring(u, v, 0.5f, 0.68f, 0.16f) || Arc(u, v, 0.5f, 0.18f, 0.30f));
        icons["tactics"] = IconTex((u, v) =>
            RectLine(u, v, 0.14f, 0.16f, 0.86f, 0.84f) || Mathf.Abs(u - 0.5f) < 0.035f && v > 0.16f && v < 0.84f ||
            Ring(u, v, 0.5f, 0.5f, 0.15f));
        icons["trophy"] = IconTex((u, v) =>
            (v > 0.55f && v < 0.86f && Mathf.Abs(u - 0.5f) < 0.20f - (0.86f - v) * 0.18f) ||
            Ring(u, v, 0.24f, 0.72f, 0.11f) || Ring(u, v, 0.76f, 0.72f, 0.11f) ||
            (Mathf.Abs(u - 0.5f) < 0.045f && v > 0.28f && v < 0.58f) ||
            (v > 0.16f && v < 0.28f && Mathf.Abs(u - 0.5f) < 0.22f));
        icons["calendar"] = IconTex((u, v) =>
            RectLine(u, v, 0.16f, 0.14f, 0.84f, 0.80f) || (v > 0.62f && v < 0.80f && u > 0.16f && u < 0.84f && Mathf.Abs(v - 0.62f) < 0.04f) ||
            Dot(u, v, 0.34f, 0.44f) || Dot(u, v, 0.5f, 0.44f) || Dot(u, v, 0.66f, 0.44f) ||
            Dot(u, v, 0.34f, 0.28f) || Dot(u, v, 0.5f, 0.28f) ||
            (Mathf.Abs(u - 0.34f) < 0.04f && v > 0.74f && v < 0.90f) || (Mathf.Abs(u - 0.66f) < 0.04f && v > 0.74f && v < 0.90f));
        icons["cone"] = IconTex((u, v) =>
            (v > 0.22f && v < 0.82f && Mathf.Abs(u - 0.5f) < 0.30f * (0.82f - v) / 0.60f + 0.02f &&
             ((v > 0.40f && v < 0.50f) || (v > 0.62f && v < 0.72f) || v > 0.78f)) ||
            (v > 0.12f && v < 0.22f && Mathf.Abs(u - 0.5f) < 0.36f));
        icons["swap"] = IconTex((u, v) =>
            Arrow(u, v, 0.22f, 0.68f, 0.78f, 0.68f) || Arrow(u, v, 0.78f, 0.34f, 0.22f, 0.34f));
        icons["stadium"] = IconTex((u, v) =>
            Arc(u, v, 0.5f, 0.30f, 0.38f) || (Mathf.Abs(v - 0.30f) < 0.04f && u > 0.12f && u < 0.88f) ||
            Ring(u, v, 0.5f, 0.30f, 0.13f) ||
            (Mathf.Abs(u - 0.20f) < 0.035f && v > 0.30f && v < 0.78f) || (Mathf.Abs(u - 0.80f) < 0.035f && v > 0.30f && v < 0.78f) ||
            Dot(u, v, 0.20f, 0.84f) || Dot(u, v, 0.80f, 0.84f));
        icons["money"] = IconTex((u, v) =>
            RectLine(u, v, 0.12f, 0.28f, 0.88f, 0.72f) || Ring(u, v, 0.5f, 0.5f, 0.15f) ||
            Dot(u, v, 0.22f, 0.62f) || Dot(u, v, 0.78f, 0.38f));
        icons["news"] = IconTex((u, v) =>
            RectLine(u, v, 0.18f, 0.14f, 0.74f, 0.86f) ||
            (u > 0.74f && u < 0.86f && v > 0.14f && v < 0.72f && Mathf.Abs(u - 0.80f) < 0.035f) ||
            LineSeg(u, v, 0.28f, 0.72f, 0.64f, 0.72f) || LineSeg(u, v, 0.28f, 0.56f, 0.64f, 0.56f) ||
            LineSeg(u, v, 0.28f, 0.40f, 0.64f, 0.40f) || LineSeg(u, v, 0.28f, 0.24f, 0.52f, 0.24f));
        icons["ball"] = IconTex((u, v) =>
            Ring(u, v, 0.5f, 0.5f, 0.36f) || Dot(u, v, 0.5f, 0.5f) ||
            LineSeg(u, v, 0.5f, 0.58f, 0.5f, 0.84f) || LineSeg(u, v, 0.43f, 0.44f, 0.20f, 0.34f) ||
            LineSeg(u, v, 0.57f, 0.44f, 0.80f, 0.34f));
        icons["card"] = IconTex((u, v) => RectLine(u, v, 0.30f, 0.14f, 0.70f, 0.86f) ||
            (u > 0.30f && u < 0.70f && v > 0.14f && v < 0.86f));
        icons["whistle"] = IconTex((u, v) =>
            Ring(u, v, 0.42f, 0.42f, 0.24f) || LineSeg(u, v, 0.55f, 0.60f, 0.86f, 0.72f) ||
            LineSeg(u, v, 0.86f, 0.72f, 0.86f, 0.56f));
    }
    static bool Ring(float u, float v, float cx, float cy, float r)
    { return Mathf.Abs(Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) - r) < 0.045f; }
    static bool Dot(float u, float v, float cx, float cy)
    { return Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) < 0.055f; }
    static bool Arc(float u, float v, float cx, float cy, float r)
    { return v >= cy && Mathf.Abs(Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) - r) < 0.045f; }
    static bool RectLine(float u, float v, float x0, float y0, float x1, float y1)
    {
        return ((Mathf.Abs(u - x0) < 0.04f || Mathf.Abs(u - x1) < 0.04f) && v >= y0 && v <= y1) ||
               ((Mathf.Abs(v - y0) < 0.04f || Mathf.Abs(v - y1) < 0.04f) && u >= x0 && u <= x1);
    }
    static bool LineSeg(float u, float v, float x0, float y0, float x1, float y1)
    {
        var a = new Vector2(x0, y0); var b = new Vector2(x1, y1); var p = new Vector2(u, v);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max(0.0001f, (b - a).sqrMagnitude));
        return Vector2.Distance(p, a + (b - a) * t) < 0.042f;
    }
    static bool Arrow(float u, float v, float x0, float y, float x1, float y1)
    {
        float dir = x1 > x0 ? 1f : -1f;
        return LineSeg(u, v, x0, y, x1, y1) ||
               LineSeg(u, v, x1, y1, x1 - dir * 0.14f, y1 + 0.11f) ||
               LineSeg(u, v, x1, y1, x1 - dir * 0.14f, y1 - 0.11f);
    }
    Sprite IconTex(Func<float, float, bool> shape)
    {
        return Spr(Tex(128, 128, (x, y) =>
        {
            // supersample 2x2 untuk tepi halus
            float a = 0;
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
                if (shape((x + 0.25f + i * 0.5f) / 128f, (y + 0.25f + j * 0.5f) / 128f)) a += 0.25f;
            return new Color(1, 1, 1, a);
        }), Vector4.zero);
    }
    Image Icon(Transform parent, string name, float x, float y, float size, Color col)
    {
        Sprite sp;
        if (!icons.TryGetValue(name, out sp)) return null;
        var im = Img(parent, x, y, size, size, col, sp);
        im.type = Image.Type.Simple;
        return im;
    }

    // ---------- UI helpers ----------
    RectTransform Box(Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject("box", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = (parent != null && parent.name == "content")
            ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }
    Image Img(Transform parent, float x, float y, float w, float h, Color col, Sprite spr = null)
    {
        var rt = Box(parent, x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = col; im.sprite = spr != null ? spr : sprRound;
        im.type = Image.Type.Sliced; im.raycastTarget = false;
        return im;
    }
    Image CardBox(Transform parent, float x, float y, float w, float h, Color col)
    {
        var sh = Img(parent, x, y - 7, w + 6, h + 6, White, sprShadow); sh.type = Image.Type.Sliced;
        var im = Img(parent, x, y, w, h, col, sprCard); im.type = Image.Type.Sliced;
        return im;
    }
    Text Txt(Transform parent, string s, float x, float y, float w, float h, int size, Color col,
             TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
    {
        var rt = Box(parent, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.text = s; t.font = font; t.fontSize = size; t.color = col; t.alignment = anchor;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;                 // nol teks kepotong tepi
        t.resizeTextMinSize = 24;
        t.resizeTextMaxSize = size;
        t.raycastTarget = false;
        return t;
    }
    Button Btn(Transform parent, string s, float x, float y, float w, float h, Color col, Action act, int size = 40, Color? textCol = null)
    {
        var rt = Box(parent, x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = col; im.sprite = sprRound; im.type = Image.Type.Sliced;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        var cb = b.colors; cb.highlightedColor = Color.Lerp(col, Color.white, 0.18f);
        cb.pressedColor = Color.Lerp(col, Color.black, 0.18f); cb.disabledColor = new Color(0.25f, 0.28f, 0.26f);
        b.colors = cb;
        if (act != null) b.onClick.AddListener(() => act());
        Txt(rt, s, 0, 0, w - 16, h - 8, size, textCol ?? White, TextAnchor.MiddleCenter, true);
        return b;
    }
    void Clear()
    {
        for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
        dots.Clear(); ballDot = null; matchRoot = null; tabArea = null; minuteRing = null; tMinute = null;
    }
    void BgFill(bool stadium = false)
    {
        var im = Img(root, 0, 0, 1080, 1920, White, stadium ? sprStadium : sprGrad);
        im.type = Image.Type.Simple;
        if (stadium)
        {
            // overlay gelap gradien: pekat di bawah (teks terbaca), jernih di tengah hero
            var ov = Img(root, 0, 0, 1080, 1920, new Color(0.02f, 0.05f, 0.035f, 0.55f), sprGrad);
            ov.type = Image.Type.Simple;
        }
    }
    Color ClubColor(string hex)
    {
        Color c;
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) return c;
        return Green;
    }
    void Logo(Transform parent, ClubState club, float x, float y, float size)
    {
        var sh = Img(parent, x, y - size * 0.05f, size * 1.04f, size * 1.17f, White, sprShadow); sh.type = Image.Type.Simple;
        var im = Img(parent, x, y, size, size * 1.125f, ClubColor(club.color), sprShield);
        im.type = Image.Type.Simple;
        Txt(parent, club.shortName, x, y + size * 0.08f, size, size * 0.5f, Mathf.RoundToInt(size * 0.34f), White, TextAnchor.MiddleCenter, true);
    }
    void LogoDef(Transform parent, ClubDef club, float x, float y, float size)
    {
        var sh = Img(parent, x, y - size * 0.05f, size * 1.04f, size * 1.17f, White, sprShadow); sh.type = Image.Type.Simple;
        var im = Img(parent, x, y, size, size * 1.125f, ClubColor(club.color), sprShield);
        im.type = Image.Type.Simple;
        Txt(parent, string.IsNullOrEmpty(club.shortName) ? Initials(club.name) : club.shortName, x, y + size * 0.08f, size, size * 0.5f, Mathf.RoundToInt(size * 0.34f), White, TextAnchor.MiddleCenter, true);
    }
    void Header(string title, Action back)
    {
        // bar gelap bersih ala LigaFoot: back lingkaran kiri, judul kiri, garis aksen bawah
        var bar = Img(root, 0, 892, 1080, 136, Surface); bar.type = Image.Type.Simple;
        Img(root, 0, 822, 1080, 4, new Color(Green.r, Green.g, Green.b, 0.55f)).type = Image.Type.Simple;
        float titleX = -468;
        if (back != null)
        {
            var circ = Img(root, -448, 892, 92, 92, Card2, sprCircle); circ.type = Image.Type.Simple;
            Btn(root, "‹", -448, 892, 92, 92, new Color(0, 0, 0, 0), back, 64).GetComponent<Image>().color = new Color(0, 0, 0, 0);
            titleX = -372;
        }
        Txt(root, title, titleX + 330, 892, 660, 100, 50, White, TextAnchor.MiddleLeft, true);
    }
    RectTransform ScrollArea(float yTop, float yBot)
    {
        float h = yTop - yBot;
        var view = Box(root, 0, (yTop + yBot) / 2f, 1008, h);
        var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0.01f);
        view.gameObject.AddComponent<RectMask2D>();
        var content = Box(view, 0, 0, 1008, h);
        content.name = "content";
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.viewport = view;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 60f;
        return content;
    }
    void SetScrollHeight(RectTransform content, float h)
    {
        content.sizeDelta = new Vector2(1008, Mathf.Max(h, 100f));
    }
    string Money(int jt) { return jt >= 1000 ? "Rp " + (jt / 1000f).ToString("0.0") + " M" : "Rp " + jt + " jt"; }
    Color PosColor(string pos)
    {
        if (pos == "GK") return Gold;
        if (pos == "DF") return Blue;
        if (pos == "MF") return Green;
        return new Color(0.976f, 0.451f, 0.086f);
    }

    // ---------- save ----------
    string SavePath { get { return Path.Combine(Application.persistentDataPath, "bosklub-save.json"); } }
    bool HasSave() { return File.Exists(SavePath); }
    void SaveGame()
    {
        if (data == null) return;
        NormalizeData();
        try { File.WriteAllText(SavePath, JsonUtility.ToJson(data)); } catch { }
    }
    bool LoadGame()
    {
        if (!HasSave()) return false;
        try
        {
            data = JsonUtility.FromJson<Save>(File.ReadAllText(SavePath));
            if (data == null || data.clubs == null || data.clubs.Count < 4 || data.players == null || data.players.Count < 11) return false;
            NormalizeData();
            return true;
        }
        catch { return false; }
    }
    void NormalizeData()
    {
        if (data == null) return;
        data.season = Mathf.Max(1, data.season);
        data.week = Mathf.Clamp(data.week, 0, TotalWeeks());
        data.funds = Mathf.Max(0, data.funds);
        data.trust = Mathf.Clamp(data.trust, 0, 100);
        data.formation = Mathf.Clamp(data.formation, 0, Formations.Length - 1);
        data.style = Mathf.Clamp(data.style, 0, 2);
        data.pressing = Mathf.Clamp(data.pressing, 0, 2);
        data.tempo = Mathf.Clamp(data.tempo, 0, 2);
        data.training = Mathf.Clamp(data.training, 0, Trainings.Length - 1);
        data.facStad = Mathf.Clamp(data.facStad, 1, 5);
        data.facAcad = Mathf.Clamp(data.facAcad, 1, 5);
        data.facClin = Mathf.Clamp(data.facClin, 1, 5);
        data.debt = Mathf.Max(0, data.debt);
        data.myClub = Mathf.Clamp(data.myClub, 0, data.clubs.Count - 1);
        if (data.scorers == null) data.scorers = new List<Scorer>();
        if (data.news == null) data.news = new List<string>();
        if (data.results == null) data.results = new List<string>();
        foreach (var p in data.players)
        {
            p.rating = Mathf.Clamp(p.rating, 40, 99);
            p.morale = Mathf.Clamp(p.morale, 0, 100);
            p.fitness = Mathf.Clamp(p.fitness, 0, 100);
            p.injured = Mathf.Max(0, p.injured);
            p.suspended = Mathf.Max(0, p.suspended);
            if (p.value <= 0) p.value = ValueOf(p.rating, p.age);
            if (p.wage <= 0) p.wage = WageOf(p.rating);
        }
    }
    int ValueOf(int rating, int age) { return Mathf.Max(20, (rating - 55) * (rating - 55) / 2 - Mathf.Max(0, age - 29) * 30); }
    int WageOf(int rating) { return Mathf.Max(2, (rating - 55) / 2); }
    int TotalWeeks() { return data == null || data.clubs == null ? 22 : (data.clubs.Count - 1) * 2; }

    List<Player> GenerateSquad(int strength, bool indo, int seed)
    {
        var r = new System.Random(seed);
        string[] poss = { "GK","GK","DF","DF","DF","DF","DF","DF","MF","MF","MF","MF","MF","MF","FW","FW","FW","FW","DF","MF" };
        var used = new HashSet<string>();
        var list = new List<Player>();
        for (int i = 0; i < poss.Length; i++)
        {
            string nm;
            do
            {
                nm = (indo ? FirstNames[r.Next(FirstNames.Length)] : EuroFirst[r.Next(EuroFirst.Length)]) + " " +
                     (indo ? LastNames[r.Next(LastNames.Length)] : EuroLast[r.Next(EuroLast.Length)]);
            } while (!used.Add(nm));
            int rating = Mathf.Clamp(strength + r.Next(-7, 6) - (i >= 18 ? 4 : 0), 52, 94);
            int age = 18 + r.Next(0, 17);
            list.Add(new Player
            {
                name = nm, pos = poss[i], rating = rating, age = age,
                morale = 68 + r.Next(0, 10), fitness = 90 + r.Next(0, 9),
                value = ValueOf(rating, age), wage = WageOf(rating), contract = 1 + r.Next(0, 3)
            });
        }
        return list;
    }

    void NewGame(int leagueIdx, int clubIdx)
    {
        var lg = leagueFile.leagues[leagueIdx];
        bool indo = leagueIdx == 0;
        data = new Save { leagueIdx = leagueIdx, leagueName = lg.name, myClub = clubIdx };
        foreach (var c in lg.clubs)
        {
            data.clubs.Add(new ClubState
            {
                name = c.name, shortName = string.IsNullOrEmpty(c.shortName) ? Initials(c.name) : c.shortName,
                color = c.color, stadium = string.IsNullOrEmpty(c.stadium) ? "Stadion " + c.name : c.stadium,
                strength = c.strength > 0 ? c.strength : 70, target = c.target > 0 ? c.target : 6,
                capacity = c.capacity > 0 ? c.capacity : 20000
            });
        }
        var mine = lg.clubs[clubIdx];
        data.funds = mine.funds > 0 ? mine.funds : 600;
        if (mine.players != null && mine.players.Count >= 16)
        {
            foreach (var pd in mine.players)
            {
                if (string.IsNullOrEmpty(pd.name)) continue;
                string pos = (pd.pos == "GK" || pd.pos == "DF" || pd.pos == "MF" || pd.pos == "FW") ? pd.pos : "MF";
                int rating = pd.rating > 0 ? pd.rating : 70;
                int age = pd.age > 0 ? pd.age : 25;
                data.players.Add(new Player { name = pd.name, pos = pos, rating = rating, age = age, value = ValueOf(rating, age), wage = WageOf(rating) });
            }
        }
        if (data.players.Count < 16)
            data.players = GenerateSquad(data.clubs[clubIdx].strength, indo, clubIdx * 131 + leagueIdx * 17 + 5);
        data.news.Add("Selamat datang, Bos! " + mine.name + " menargetkan finis " + data.clubs[clubIdx].target + " besar musim ini.");
        data.news.Add("BOS KLUB full free + offline. Tanpa paywall, tanpa login, selamanya.");
        PickExecutorsAuto();
        NormalizeData(); SaveGame();
        ShowHub();
    }

    void PickExecutorsAuto()
    {
        Player bestPen = null, bestFk = null, bestCk = null;
        foreach (var p in data.players)
        {
            if (p.pos == "FW" && (bestPen == null || p.rating > bestPen.rating)) bestPen = p;
            if (p.pos == "MF" && (bestFk == null || p.rating > bestFk.rating)) bestFk = p;
            if ((p.pos == "MF" || p.pos == "FW") && (bestCk == null || Attr(p, 2) > Attr(bestCk, 2))) bestCk = p;
        }
        if (bestPen != null) data.execPen = bestPen.name;
        if (bestFk != null) data.execFk = bestFk.name;
        if (bestCk != null) data.execCk = bestCk.name;
    }

    // atribut: 0 Kecepatan 1 Tembakan 2 Umpan 3 Bertahan 4 Fisik 5 Mental
    int Attr(Player p, int kind)
    {
        int h = 0; foreach (char ch in p.name) h = h * 31 + ch;
        var r = new System.Random(h + kind * 97);
        int baseV = p.rating + r.Next(-6, 7);
        if (p.pos == "FW" && kind == 1) baseV += 7;
        if (p.pos == "DF" && kind == 3) baseV += 7;
        if (p.pos == "MF" && kind == 2) baseV += 7;
        if (p.pos == "GK" && kind == 3) baseV += 9;
        if (p.pos == "GK" && kind == 1) baseV -= 25;
        if (kind == 0 && p.age > 31) baseV -= (p.age - 31) * 2;
        if (kind == 5) baseV += Mathf.Clamp(p.age - 24, -3, 6);
        return Mathf.Clamp(baseV, 30, 99);
    }

    // ---------- fixtures (double round robin) ----------
    List<int[]> FixturesForWeek(int week)
    {
        int n = data.clubs.Count;
        int rounds = n - 1;
        int round = week % rounds;
        bool secondHalf = week >= rounds;
        var ids = new List<int>();
        for (int i = 0; i < n; i++) ids.Add(i);
        for (int r = 0; r < round; r++)
        {
            int last = ids[n - 1];
            ids.RemoveAt(n - 1); ids.Insert(1, last);
        }
        var pairs = new List<int[]>();
        for (int i = 0; i < n / 2; i++)
        {
            int a = ids[i], b = ids[n - 1 - i];
            if ((round + i) % 2 == 1) { int t = a; a = b; b = t; }
            if (secondHalf) { int t = a; a = b; b = t; }
            pairs.Add(new[] { a, b });
        }
        return pairs;
    }
    int[] MyFixture(int week)
    {
        foreach (var pr in FixturesForWeek(week))
            if (pr[0] == data.myClub || pr[1] == data.myClub) return pr;
        return null;
    }
    List<int> TableOrder()
    {
        var idx = new List<int>();
        for (int i = 0; i < data.clubs.Count; i++) idx.Add(i);
        idx.Sort((a, b) =>
        {
            var A = data.clubs[a]; var B = data.clubs[b];
            if (A.pts != B.pts) return B.pts.CompareTo(A.pts);
            int gdA = A.gf - A.ga, gdB = B.gf - B.ga;
            if (gdA != gdB) return gdB.CompareTo(gdA);
            if (A.gf != B.gf) return B.gf.CompareTo(A.gf);
            return string.Compare(A.name, B.name, StringComparison.Ordinal);
        });
        return idx;
    }
    int MyPosition() { return TableOrder().IndexOf(data.myClub) + 1; }
    int TeamStrength()
    {
        var best = BestXI();
        if (best.Count == 0) return 65;
        float s = 0; foreach (var p in best) s += p.rating + (p.morale - 70) * 0.05f + (p.fitness - 85) * 0.04f;
        return Mathf.RoundToInt(s / best.Count) + (data.facAcad - 1);
    }
    int[] FormationCounts()
    {
        switch (data.formation)
        {
            case 1: return new[] { 1, 4, 3, 3 };
            case 2: return new[] { 1, 3, 5, 2 };
            case 3: return new[] { 1, 5, 3, 2 };
            case 4: return new[] { 1, 4, 5, 1 };
            default: return new[] { 1, 4, 4, 2 };
        }
    }
    List<Player> BestXI()
    {
        string[] poss = { "GK", "DF", "MF", "FW" };
        int[] need = FormationCounts();
        var xiList = new List<Player>();
        var pool = new List<Player>(data.players);
        pool.Sort((a, b) => ScorePick(b).CompareTo(ScorePick(a)));
        for (int k = 0; k < 4; k++)
        {
            int got = 0;
            foreach (var p in pool)
            {
                if (got >= need[k]) break;
                if (p.pos == poss[k] && p.injured <= 0 && p.suspended <= 0 && !xiList.Contains(p)) { xiList.Add(p); got++; }
            }
        }
        foreach (var p in pool)
        {
            if (xiList.Count >= 11) break;
            if (p.injured <= 0 && p.suspended <= 0 && !xiList.Contains(p)) xiList.Add(p);
        }
        foreach (var p in pool)
        {
            if (xiList.Count >= 11) break;
            if (!xiList.Contains(p)) xiList.Add(p);
        }
        return xiList;
    }
    float ScorePick(Player p) { return p.rating + p.morale * 0.04f + p.fitness * 0.05f; }

    // ---------- menu ----------
    void ShowMenu()
    {
        screen = "menu"; Clear(); BgFill(true);
        // hero stadion jernih di tengah-atas, judul bersih tanpa panel menimpa
        Icon(root, "ball", 0, 760, 92, Gold);
        Txt(root, "BOS KLUB", 0, 625, 1008, 160, 124, Gold, TextAnchor.MiddleCenter, true);
        Txt(root, "Bos Tim Bola", 0, 505, 900, 80, 54, White, TextAnchor.MiddleCenter, true);
        Img(root, 0, 415, 600, 76, Green);
        Txt(root, "FULL FREE  •  OFFLINE", 0, 415, 600, 76, 40, Hex(0x06280F), TextAnchor.MiddleCenter, true);
        Txt(root, "Tanpa paywall. Tanpa login. Tanpa server.\nSemua fitur terbuka selamanya.", 0, 285, 936, 130, 40, White);
        var lanjut = Btn(root, "LANJUT", 0, -430, 828, 156, HasSave() ? Green : Card2,
            () => { if (LoadGame()) ShowHub(); }, 58, HasSave() ? Hex(0x06280F) : Muted);
        lanjut.interactable = HasSave();
        Btn(root, "MAIN BARU", 0, -625, 828, 156, Gold, () => ShowPickLeague(), 58, Hex(0x2A1D02));
        Txt(root, "v1.1.0  •  Full Free • Offline", 0, -800, 700, 60, 34, Muted);
    }

    void ShowPickLeague()
    {
        screen = "pickLeague"; Clear(); BgFill();
        Header("PILIH LIGA", ShowMenu);
        float y = 620;
        for (int i = 0; i < leagueFile.leagues.Count; i++)
        {
            int idx = i;
            var lg = leagueFile.leagues[i];
            CardBox(root, 0, y, 1008, 240, Card);
            Txt(root, lg.name, -40, y + 45, 820, 90, 56, White, TextAnchor.MiddleLeft, true);
            Txt(root, lg.clubs.Count + " klub  •  " + ((lg.clubs.Count - 1) * 2) + " pekan  •  full free", -40, y - 45, 820, 70, 38, Muted, TextAnchor.MiddleLeft);
            Btn(root, ">", 400, y, 110, 150, Green, () => { pickLeague = idx; ShowPickClub(); }, 56, new Color(0.02f, 0.10f, 0.05f));
            y -= 290;
        }
        Txt(root, "Data liga bisa diganti paket ORI dari luar APK\n(taruh liga.json di folder data game).", 0, y - 60, 940, 120, 36, Muted);
    }

    void ShowPickClub()
    {
        screen = "pickClub"; Clear(); BgFill();
        var lg = leagueFile.leagues[pickLeague];
        Header("PILIH KLUB — " + lg.name.ToUpper(), ShowPickLeague);
        var content = ScrollArea(790, -900);
        float y = -95;
        for (int i = 0; i < lg.clubs.Count; i++)
        {
            int idx = i; var c = lg.clubs[i];
            var card = CardBox(content, 0, y, 1008, 170, Card);
            LogoDef(content, c, -400, y, 105);
            Txt(content, c.name, -16, y + 38, 540, 70, 46, White, TextAnchor.MiddleLeft, true);
            Txt(content, "Kekuatan " + c.strength + "  •  Dana " + Money(c.funds) + "  •  Target " + c.target + " besar", -16, y - 35, 540, 60, 34, Muted, TextAnchor.MiddleLeft);
            Btn(content, "PILIH", 385, y, 170, 110, Green, () => ConfirmNewGame(idx), 38, new Color(0.02f, 0.10f, 0.05f));
            y -= 195;
        }
        SetScrollHeight(content, -y + 40);
    }

    void ConfirmNewGame(int clubIdx)
    {
        var lg = leagueFile.leagues[pickLeague];
        var c = lg.clubs[clubIdx];
        Clear(); BgFill(true);
        Img(root, 0, 120, 940, 760, new Color(0.03f, 0.07f, 0.05f, 0.96f));
        LogoDef(root, c, 0, 360, 170);
        Txt(root, c.name, 0, 180, 880, 90, 60, White, TextAnchor.MiddleCenter, true);
        Txt(root, lg.name + "\nKekuatan " + c.strength + "  •  Dana " + Money(c.funds) +
            "\nTarget direksi: finis " + c.target + " besar\n" + c.stadium + " (" + c.capacity.ToString("N0") + " penonton)" +
            (HasSave() ? "\n\nSave lama akan tertimpa." : ""), 0, -40, 860, 320, 40, Muted);
        Btn(root, "MULAI KARier".ToUpper(), 0, -420, 760, 150, Green, () => NewGame(pickLeague, clubIdx), 52, new Color(0.02f, 0.10f, 0.05f));
        Btn(root, "KEMBALI", 0, -610, 760, 130, Card2, ShowPickClub, 44);
    }

    // ---------- markas ----------
    void ShowHub()
    {
        screen = "hub"; Clear(); BgFill();
        var me = data.clubs[data.myClub];
        Img(root, 0, 800, 1080, 320, DarkGreen).type = Image.Type.Simple;
        Logo(root, me, -420, 815, 150);
        Txt(root, me.name, 60, 880, 760, 80, 56, White, TextAnchor.MiddleLeft, true);
        Txt(root, data.leagueName + "  •  Musim " + data.season + "  •  Pekan " + Mathf.Min(data.week + 1, TotalWeeks()) + "/" + TotalWeeks(),
            60, 805, 760, 60, 36, new Color(0.80f, 0.92f, 0.84f), TextAnchor.MiddleLeft);
        Txt(root, "Posisi " + MyPosition() + "   •   " + Money(data.funds) + "   •   Kepercayaan " + data.trust,
            60, 735, 760, 60, 38, Gold, TextAnchor.MiddleLeft, true);

        // kartu laga berikutnya
        CardBox(root, 0, 500, 1008, 300, Card);
        if (data.week < TotalWeeks())
        {
            var fx = MyFixture(data.week);
            var home = data.clubs[fx[0]]; var away = data.clubs[fx[1]];
            Txt(root, "LAGA BERIKUTNYA — PEKAN " + (data.week + 1), 0, 605, 900, 55, 34, Muted, TextAnchor.MiddleCenter, true);
            Logo(root, home, -300, 475, 120); Logo(root, away, 300, 475, 120);
            Txt(root, "VS", 0, 475, 160, 90, 56, Gold, TextAnchor.MiddleCenter, true);
            Txt(root, home.name, -300, 375, 420, 60, 36, White, TextAnchor.MiddleCenter, true);
            Txt(root, away.name, 300, 375, 420, 60, 36, White, TextAnchor.MiddleCenter, true);
        }
        else Txt(root, "Musim selesai!", 0, 500, 900, 90, 52, Gold, TextAnchor.MiddleCenter, true);

        string[] labels = { "SKUAD", "TAKTIK", "KLASEMEN", "JADWAL", "LATIHAN", "TRANSFER", "FASILITAS", "SPONSOR", "BERITA" };
        string[] iconNames = { "squad", "tactics", "trophy", "calendar", "cone", "swap", "stadium", "money", "news" };
        Action[] acts = { ShowSquad, ShowTactics, () => ShowTable(0), ShowSchedule, ShowTraining, ShowTransfer, ShowFacilities, ShowSponsor, ShowNews };
        for (int i = 0; i < 9; i++)
        {
            int idx = i;
            float x = -336 + (i % 3) * 336, y = 190 - (i / 3) * 185;
            CardBox(root, x, y, 312, 160, Card);
            Img(root, x, y + 76, 312, 6, new Color(Green.r, Green.g, Green.b, 0.5f)).type = Image.Type.Simple;
            Icon(root, iconNames[i], x, y + 34, 62, Gold);
            Btn(root, labels[i], x, y - 42, 312, 72, new Color(0, 0, 0, 0), acts[idx], 38).GetComponent<Image>().color = new Color(0, 0, 0, 0);
            // area sentuh penuh kartu
            var hit = Btn(root, "", x, y, 312, 160, new Color(0, 0, 0, 0), acts[idx], 10);
            hit.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            hit.transform.SetAsLastSibling();
        }
        if (data.week < TotalWeeks())
            Btn(root, "MAIN LAGA", 0, -430, 1008, 170, Green, StartMatch, 64, new Color(0.02f, 0.10f, 0.05f));
        else
            Btn(root, "MUSIM BARU", 0, -430, 1008, 170, Gold, NewSeason, 60, new Color(0.10f, 0.07f, 0.01f));
        CardBox(root, 0, -700, 1008, 300, Hex(0xF5EEDD));
        Txt(root, "KORAN KLUB", 0, -595, 900, 55, 36, new Color(0.35f, 0.25f, 0.10f), TextAnchor.MiddleCenter, true);
        Txt(root, data.news.Count > 0 ? data.news[data.news.Count - 1] : "-", 0, -725, 900, 170, 38, new Color(0.16f, 0.14f, 0.10f));
        Btn(root, "MENU", -390, -915, 240, 80, Card2, ShowMenu, 34);
        Txt(root, "Full Free • Offline", 180, -915, 560, 60, 32, Muted);
    }

    void AddNews(string s)
    {
        data.news.Add(s);
        while (data.news.Count > 30) data.news.RemoveAt(0);
    }

    // ---------- skuad ----------
    void ShowSquad()
    {
        screen = "squad"; Clear(); BgFill();
        Header("SKUAD", ShowHub);
        Txt(root, "Kekuatan tim: " + TeamStrength() + "   •   " + data.players.Count + " pemain", 0, 745, 940, 60, 40, Gold, TextAnchor.MiddleCenter, true);
        var xiList = BestXI();
        var sorted = new List<Player>(data.players);
        string[] order = { "GK", "DF", "MF", "FW" };
        sorted.Sort((a, b) =>
        {
            int oa = Array.IndexOf(order, a.pos), ob = Array.IndexOf(order, b.pos);
            return oa != ob ? oa.CompareTo(ob) : b.rating.CompareTo(a.rating);
        });
        var content = ScrollArea(700, -920);
        float y = -62;
        foreach (var p in sorted)
        {
            var pl = p;
            CardBox(content, 0, y, 1008, 112, Card);
            var badge = Img(content, -425, y, 92, 92, PosColor(p.pos), sprCircle); badge.type = Image.Type.Simple;
            Txt(content, p.pos, -425, y, 92, 60, 34, White, TextAnchor.MiddleCenter, true);
            string tag = p.injured > 0 ? "  CEDERA " + p.injured + " pkn" : p.suspended > 0 ? "  SKORSING" : xiList.Contains(p) ? "  INTI" : "";
            Txt(content, p.name + tag, 10, y + 24, 640, 55, 42, White, TextAnchor.MiddleLeft, true);
            Txt(content, "Umur " + p.age + "  •  Moral " + p.morale + "  •  Bugar " + p.fitness + "  •  " + Money(p.value),
                10, y - 28, 680, 50, 33, Muted, TextAnchor.MiddleLeft);
            Txt(content, p.rating.ToString(), 425, y, 110, 80, 56, Gold, TextAnchor.MiddleCenter, true);
            Btn(content, "", 0, y, 980, 112, new Color(0, 0, 0, 0), () => ShowProfile(pl), 10).GetComponent<Image>().color = new Color(0, 0, 0, 0);
            y -= 126;
        }
        SetScrollHeight(content, -y + 30);
    }

    void ShowProfile(Player p)
    {
        screen = "profile"; Clear(); BgFill();
        Header("PROFIL PEMAIN", ShowSquad);
        var badge = Img(root, -360, 600, 170, 170, PosColor(p.pos), sprCircle); badge.type = Image.Type.Simple;
        Txt(root, p.pos, -360, 600, 170, 90, 58, White, TextAnchor.MiddleCenter, true);
        Txt(root, p.name, 80, 650, 700, 80, 58, White, TextAnchor.MiddleLeft, true);
        Txt(root, "Rating " + p.rating + "  •  Umur " + p.age + "  •  Kontrak " + p.contract + " thn", 80, 575, 700, 60, 38, Muted, TextAnchor.MiddleLeft);
        Txt(root, "Nilai " + Money(p.value) + "  •  Gaji " + Money(p.wage) + "/pekan", 80, 515, 700, 60, 38, Gold, TextAnchor.MiddleLeft, true);
        string[] attrNames = { "Kecepatan", "Tembakan", "Umpan", "Bertahan", "Fisik", "Mental" };
        float y = 380;
        for (int i = 0; i < 6; i++)
        {
            int v = Attr(p, i);
            Txt(root, attrNames[i], -330, y, 320, 55, 40, White, TextAnchor.MiddleLeft, true);
            Img(root, 90, y, 520, 34, Card2);
            Img(root, 90 - 260 + 260f * v / 100f, y, 520f * v / 100f, 34, v >= 75 ? Green : v >= 60 ? Gold : Red);
            Txt(root, v.ToString(), 430, y, 100, 55, 44, Gold, TextAnchor.MiddleCenter, true);
            y -= 88;
        }
        CardBox(root, 0, y - 60, 1008, 240, Card);
        Txt(root, "Musim ini: " + p.apps + " laga  •  " + p.goals + " gol  •  " + p.assists + " assist\nKartu kuning " + p.yellow + "  •  Merah " + p.red +
            "  •  Nilai rata-rata " + (p.apps > 0 ? p.avgRating.ToString("0.0") : "-") +
            "\nMoral " + p.morale + "  •  Kebugaran " + p.fitness +
            (p.injured > 0 ? "\nCedera: absen " + p.injured + " pekan" : "") +
            (p.suspended > 0 ? "\nSkorsing: absen " + p.suspended + " laga" : ""),
            0, y - 60, 920, 220, 40, White);
        if (data.players.Count > 15)
            Btn(root, "JUAL " + Money(Mathf.RoundToInt(p.value * 0.8f)), 0, y - 300, 760, 130, Red, () =>
            {
                data.funds += Mathf.RoundToInt(p.value * 0.8f);
                AddNews(p.name + " dijual seharga " + Money(Mathf.RoundToInt(p.value * 0.8f)) + ".");
                data.players.Remove(p);
                PickExecutorsAuto(); SaveGame(); ShowSquad();
            }, 44);
    }

    // ---------- taktik ----------
    Vector2[] FormationSpots()
    {
        switch (data.formation)
        {
            case 1: return new[] { V(.5f,.06f),V(.15f,.24f),V(.38f,.20f),V(.62f,.20f),V(.85f,.24f),V(.30f,.48f),V(.5f,.44f),V(.70f,.48f),V(.16f,.74f),V(.5f,.80f),V(.84f,.74f) };
            case 2: return new[] { V(.5f,.06f),V(.22f,.22f),V(.5f,.18f),V(.78f,.22f),V(.10f,.46f),V(.32f,.44f),V(.5f,.50f),V(.68f,.44f),V(.90f,.46f),V(.35f,.78f),V(.65f,.78f) };
            case 3: return new[] { V(.5f,.06f),V(.10f,.26f),V(.30f,.20f),V(.5f,.18f),V(.70f,.20f),V(.90f,.26f),V(.30f,.48f),V(.5f,.44f),V(.70f,.48f),V(.35f,.78f),V(.65f,.78f) };
            case 4: return new[] { V(.5f,.06f),V(.15f,.24f),V(.38f,.20f),V(.62f,.20f),V(.85f,.24f),V(.35f,.42f),V(.65f,.42f),V(.16f,.64f),V(.5f,.60f),V(.84f,.64f),V(.5f,.82f) };
            default: return new[] { V(.5f,.06f),V(.15f,.24f),V(.38f,.20f),V(.62f,.20f),V(.85f,.24f),V(.15f,.50f),V(.38f,.46f),V(.62f,.46f),V(.85f,.50f),V(.35f,.78f),V(.65f,.78f) };
        }
    }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    void ShowTactics()
    {
        screen = "tactics"; Clear(); BgFill();
        Header("TAKTIK", ShowHub);
        var pitch = Img(root, 0, 330, 860, 900, White, sprPitch); pitch.type = Image.Type.Simple;
        var spots = FormationSpots();
        var xiList = BestXI();
        var me = data.clubs[data.myClub];
        for (int i = 0; i < Mathf.Min(11, xiList.Count); i++)
        {
            float x = -430 + spots[i].x * 860, y = 330 - 450 + spots[i].y * 900;
            var dot = Img(root, x, y, 84, 84, i == 0 ? Gold : ClubColor(me.color), sprCircle); dot.type = Image.Type.Simple;
            Txt(root, (i + 1).ToString(), x, y, 84, 60, 38, White, TextAnchor.MiddleCenter, true);
            string last = xiList[i].name.Split(' ')[xiList[i].name.Split(' ').Length - 1];
            Img(root, x, y - 64, 196, 42, new Color(0.02f, 0.06f, 0.04f, 0.78f));
            Txt(root, last, x, y - 64, 196, 42, 30, White, TextAnchor.MiddleCenter, true);
        }
        float fy = -215;
        for (int i = 0; i < Formations.Length; i++)
        {
            int idx = i;
            Btn(root, Formations[i], -400 + i * 200, fy, 185, 95, data.formation == i ? Gold : Card2,
                () => { data.formation = idx; SaveGame(); ShowTactics(); }, 38,
                data.formation == i ? new Color(0.10f, 0.07f, 0.01f) : White);
        }
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            Btn(root, Styles[i], -330 + i * 330, fy - 130, 305, 95, data.style == i ? Green : Card2,
                () => { data.style = idx; SaveGame(); ShowTactics(); }, 38,
                data.style == i ? new Color(0.02f, 0.10f, 0.05f) : White);
        }
        Txt(root, "Pressing", -396, fy - 250, 216, 60, 38, White, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            Btn(root, Levels[i], -90 + i * 230, fy - 250, 210, 85, data.pressing == i ? Blue : Card2,
                () => { data.pressing = idx; SaveGame(); ShowTactics(); }, 36);
        }
        Txt(root, "Tempo", -396, fy - 355, 216, 60, 38, White, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            Btn(root, Levels[i], -90 + i * 230, fy - 355, 210, 85, data.tempo == i ? Blue : Card2,
                () => { data.tempo = idx; SaveGame(); ShowTactics(); }, 36);
        }
        Btn(root, "ASISTEN: SUSUN TERBAIK", -250, fy - 490, 500, 110, Gold, Assistant, 38, new Color(0.10f, 0.07f, 0.01f));
        Btn(root, "EKSEKUTOR", 270, fy - 490, 420, 110, Card2, ShowExecutors, 40);
    }

    void Assistant()
    {
        var fx = data.week < TotalWeeks() ? MyFixture(data.week) : null;
        int oppStr = fx != null ? data.clubs[fx[0] == data.myClub ? fx[1] : fx[0]].strength : 70;
        int mine = TeamStrength();
        if (oppStr >= mine + 4) { data.formation = 3; data.style = 0; data.pressing = 0; }
        else if (mine >= oppStr + 4) { data.formation = 1; data.style = 2; data.pressing = 2; }
        else { data.formation = 4; data.style = 1; data.pressing = 1; }
        data.tempo = 1;
        PickExecutorsAuto(); SaveGame();
        ShowTactics();
    }

    void ShowExecutors()
    {
        screen = "exec"; Clear(); BgFill();
        Header("EKSEKUTOR BOLA MATI", ShowTactics);
        Txt(root, "Penalti: " + data.execPen + "\nTendangan bebas: " + data.execFk + "\nCorner: " + data.execCk,
            0, 690, 940, 170, 42, Gold, TextAnchor.MiddleCenter, true);
        var sorted = new List<Player>(data.players);
        sorted.Sort((a, b) => b.rating.CompareTo(a.rating));
        var content = ScrollArea(580, -920);
        float y = -60;
        foreach (var p in sorted)
        {
            var pl = p;
            CardBox(content, 0, y, 1008, 108, Card);
            Txt(content, p.name + " (" + p.pos + " " + p.rating + ")", -180, y, 560, 60, 40, White, TextAnchor.MiddleLeft, true);
            Btn(content, "PEN", 186, y, 124, 84, data.execPen == p.name ? Gold : Card2,
                () => { data.execPen = pl.name; SaveGame(); ShowExecutors(); }, 34, data.execPen == p.name ? new Color(0.10f, 0.07f, 0.01f) : White);
            Btn(content, "FK", 322, y, 124, 84, data.execFk == p.name ? Gold : Card2,
                () => { data.execFk = pl.name; SaveGame(); ShowExecutors(); }, 34, data.execFk == p.name ? new Color(0.10f, 0.07f, 0.01f) : White);
            Btn(content, "CK", 448, y, 104, 84, data.execCk == p.name ? Gold : Card2,
                () => { data.execCk = pl.name; SaveGame(); ShowExecutors(); }, 34, data.execCk == p.name ? new Color(0.10f, 0.07f, 0.01f) : White);
            y -= 122;
        }
        SetScrollHeight(content, -y + 30);
    }

    // ---------- latihan / transfer / fasilitas / sponsor / berita ----------
    void ShowTraining()
    {
        screen = "training"; Clear(); BgFill();
        Header("LATIHAN", ShowHub);
        string[] desc = {
            "Peluang gol naik, kebugaran lebih terkuras.",
            "Pertahanan rapat, kebobolan lebih sulit.",
            "Kebugaran naik, cedera lebih jarang.",
            "Seimbang: moral + kekompakan naik.",
            "Pemulihan penuh, cedera cepat sembuh." };
        float y = 620;
        for (int i = 0; i < Trainings.Length; i++)
        {
            int idx = i;
            CardBox(root, 0, y, 1008, 190, data.training == i ? DarkGreen : Card);
            Icon(root, "cone", -430, y, 74, data.training == i ? Gold : Muted);
            Txt(root, Trainings[i], -20, y + 38, 640, 70, 52, White, TextAnchor.MiddleLeft, true);
            Txt(root, desc[i], -20, y - 38, 640, 60, 36, Muted, TextAnchor.MiddleLeft);
            Btn(root, data.training == i ? "AKTIF" : "PILIH", 380, y, 180, 110, data.training == i ? Gold : Green,
                () => { data.training = idx; SaveGame(); ShowTraining(); }, 38, new Color(0.05f, 0.08f, 0.03f));
            y -= 225;
        }
        // ringkasan skuad: layar terisi proporsional
        float avgFit = 0, avgMor = 0;
        foreach (var pl in data.players) { avgFit += pl.fitness; avgMor += pl.morale; }
        if (data.players.Count > 0) { avgFit /= data.players.Count; avgMor /= data.players.Count; }
        CardBox(root, 0, y - 60, 1008, 210, Surface);
        Txt(root, "KONDISI SKUAD", -430 + 250, y + 5, 500, 55, 36, Gold, TextAnchor.MiddleLeft, true);
        Txt(root, "Kebugaran rata-rata " + Mathf.RoundToInt(avgFit), -180, y - 55, 560, 52, 38, White, TextAnchor.MiddleLeft);
        Img(root, 250, y - 55, 380, 26, Card2);
        Img(root, 250 - 190 + 190f * avgFit / 100f, y - 55, 380f * avgFit / 100f, 26, Green);
        Txt(root, "Moral rata-rata " + Mathf.RoundToInt(avgMor), -180, y - 125, 560, 52, 38, White, TextAnchor.MiddleLeft);
        Img(root, 250, y - 125, 380, 26, Card2);
        Img(root, 250 - 190 + 190f * avgMor / 100f, y - 125, 380f * avgMor / 100f, 26, Gold);
    }

    void EnsureMarket()
    {
        if (market.Count > 0) return;
        bool indo = data.leagueIdx == 0;
        var r = new System.Random(data.season * 977 + data.week * 31 + 13);
        string[] poss = { "GK","DF","DF","DF","MF","MF","MF","FW","FW","FW","DF","MF" };
        for (int i = 0; i < poss.Length; i++)
        {
            int rating = 62 + r.Next(0, 26);
            int age = 18 + r.Next(0, 16);
            market.Add(new Player
            {
                name = (indo ? FirstNames[r.Next(FirstNames.Length)] : EuroFirst[r.Next(EuroFirst.Length)]) + " " +
                       (indo ? LastNames[r.Next(LastNames.Length)] : EuroLast[r.Next(EuroLast.Length)]),
                pos = poss[i], rating = rating, age = age,
                value = ValueOf(rating, age), wage = WageOf(rating), contract = 3
            });
        }
    }

    void ShowTransfer()
    {
        screen = "transfer"; Clear(); BgFill();
        Header("TRANSFER", ShowHub);
        EnsureMarket();
        Txt(root, "Dana: " + Money(data.funds) + "   •   Skuad " + data.players.Count + "/24", 0, 745, 940, 60, 42, Gold, TextAnchor.MiddleCenter, true);
        var content = ScrollArea(700, -920);
        float y = -68;
        foreach (var p in new List<Player>(market))
        {
            var pl = p;
            CardBox(content, 0, y, 1008, 122, Card);
            var badge = Img(content, -425, y, 92, 92, PosColor(p.pos), sprCircle); badge.type = Image.Type.Simple;
            Txt(content, p.pos, -425, y, 92, 60, 34, White, TextAnchor.MiddleCenter, true);
            Txt(content, p.name + "  " + p.rating, 0, y + 26, 600, 55, 44, White, TextAnchor.MiddleLeft, true);
            Txt(content, "Umur " + p.age + "  •  Gaji " + Money(p.wage) + "/pekan", 0, y - 28, 600, 50, 34, Muted, TextAnchor.MiddleLeft);
            bool can = data.funds >= p.value && data.players.Count < 24;
            Btn(content, "BELI\n" + Money(p.value), 385, y, 190, 108, can ? Green : Card2, () =>
            {
                if (data.funds < pl.value || data.players.Count >= 24) return;
                if (rng.NextDouble() < 0.25)
                {
                    pl.value = Mathf.RoundToInt(pl.value * 1.1f);
                    AddNews("Tawaran untuk " + pl.name + " ditolak! Harga naik jadi " + Money(pl.value) + ".");
                    SaveGame(); ShowTransfer(); return;
                }
                data.funds -= pl.value;
                pl.morale = 78; pl.fitness = 92;
                data.players.Add(pl); market.Remove(pl);
                AddNews(pl.name + " resmi bergabung! Nilai transfer " + Money(pl.value) + ".");
                SaveGame(); ShowTransfer();
            }, 34, can ? new Color(0.02f, 0.10f, 0.05f) : Muted);
            y -= 138;
        }
        SetScrollHeight(content, -y + 30);
    }

    void ShowFacilities()
    {
        screen = "facilities"; Clear(); BgFill();
        Header("FASILITAS & KEUANGAN", ShowHub);
        Txt(root, "Dana: " + Money(data.funds) + (data.debt > 0 ? "   •   Utang: " + Money(data.debt) : ""),
            0, 745, 940, 60, 44, Gold, TextAnchor.MiddleCenter, true);
        string[] names = { "STADION", "AKADEMI", "KLINIK" };
        string[] desc = { "Tiket + hadiah laga naik", "Pemain makin kuat + wonderkid", "Moral & cedera pulih cepat" };
        int[] lvls = { data.facStad, data.facAcad, data.facClin };
        float y = 540;
        for (int i = 0; i < 3; i++)
        {
            int idx = i; int lvl = lvls[i]; int cost = lvl * 200;
            CardBox(root, 0, y, 1008, 230, Card);
            Icon(root, i == 0 ? "stadium" : i == 1 ? "squad" : "whistle", -438, y + 55, 66, Gold);
            Txt(root, names[i], -60, y + 55, 600, 75, 56, White, TextAnchor.MiddleLeft, true);
            string stars = "";
            for (int s = 0; s < 5; s++) stars += s < lvl ? "★" : "☆";
            Txt(root, stars, -260, y - 45, 360, 65, 52, Gold, TextAnchor.MiddleLeft);
            Txt(root, desc[i], 60, y - 45, 420, 65, 34, Muted, TextAnchor.MiddleLeft);
            if (lvl < 5)
                Btn(root, "UPGRADE\n" + Money(cost), 360, y, 230, 150, data.funds >= cost ? Gold : Card2, () =>
                {
                    if (data.funds < cost) return;
                    data.funds -= cost;
                    if (idx == 0) data.facStad++; else if (idx == 1) data.facAcad++; else data.facClin++;
                    AddNews(names[idx] + " naik level! Fasilitas klub makin berkelas.");
                    SaveGame(); ShowFacilities();
                }, 36, data.funds >= cost ? new Color(0.10f, 0.07f, 0.01f) : Muted);
            else Txt(root, "MAKS", 360, y, 230, 80, 44, Green, TextAnchor.MiddleCenter, true);
            y -= 275;
        }
        CardBox(root, 0, y - 40, 1008, 300, Card);
        Txt(root, "PINJAMAN BANK", 0, y + 55, 900, 65, 46, White, TextAnchor.MiddleCenter, true);
        Txt(root, "Bunga 2%/pekan, cicilan otomatis tiap laga.", 0, y - 5, 900, 55, 36, Muted);
        Btn(root, "PINJAM 200 jt", -250, y - 120, 440, 110, Blue, () => { data.funds += 200; data.debt += 200; SaveGame(); ShowFacilities(); }, 40);
        Btn(root, "PINJAM 500 jt", 250, y - 120, 440, 110, Blue, () => { data.funds += 500; data.debt += 500; SaveGame(); ShowFacilities(); }, 40);
        if (data.debt > 0)
            Btn(root, "LUNASI " + Money(Mathf.Min(data.debt, data.funds)), 0, y - 270, 620, 110, Green, () =>
            {
                int pay = Mathf.Min(data.debt, data.funds);
                data.funds -= pay; data.debt -= pay; SaveGame(); ShowFacilities();
            }, 42, new Color(0.02f, 0.10f, 0.05f));
    }

    void ShowSponsor()
    {
        screen = "sponsor"; Clear(); BgFill();
        Header("SPONSOR", ShowHub);
        Txt(root, "Sponsor sekarang: " + (data.sponsor >= 0 ? SponsorNames[data.sponsor] : "Belum ada"),
            0, 720, 940, 65, 44, Gold, TextAnchor.MiddleCenter, true);
        string[] desc = { "Aman, bayaran kecil", "Bayaran sedang", "Bayaran besar, citra berisiko (moral -5)" };
        float y = 500;
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            CardBox(root, 0, y, 1008, 230, data.sponsor == i ? DarkGreen : Card);
            Icon(root, "money", -438, y + 45, 66, Gold);
            Txt(root, SponsorNames[i], -60, y + 45, 620, 75, 54, White, TextAnchor.MiddleLeft, true);
            Txt(root, desc[i], -60, y - 45, 640, 60, 36, Muted, TextAnchor.MiddleLeft);
            Btn(root, data.sponsor == i ? "AKTIF" : "AMBIL\n+" + SponsorPays[i] + " jt/laga", 360, y, 230, 150,
                data.sponsor == i ? Gold : Green, () =>
                {
                    if (idx == 2 && data.sponsor != 2) foreach (var p in data.players) p.morale = Mathf.Clamp(p.morale - 5, 0, 100);
                    data.sponsor = idx; data.sponsorPay = SponsorPays[idx];
                    AddNews(SponsorNames[idx] + " jadi sponsor resmi klub!");
                    SaveGame(); ShowSponsor();
                }, 36, new Color(0.03f, 0.08f, 0.04f));
            y -= 280;
        }
        CardBox(root, 0, y - 90, 1008, 220, Surface);
        Txt(root, "Sponsor membayar tiap laga selesai.\nPemasukan sponsor musim ini masuk ke dana klub\nbersama tiket dan hadiah laga.", 0, y - 90, 936, 190, 40, Muted);
    }

    void ShowNews()
    {
        screen = "news"; Clear(); BgFill();
        Header("BERITA", ShowHub);
        CardBox(root, 0, 640, 1008, 200, Hex(0xF5EEDD));
        Txt(root, "KORAN KLUB", 0, 690, 900, 65, 48, new Color(0.35f, 0.25f, 0.10f), TextAnchor.MiddleCenter, true);
        Txt(root, "Target finis " + data.clubs[data.myClub].target + " besar  •  Posisi " + MyPosition() +
            "  •  Percaya " + data.trust, 0, 600, 936, 60, 38, Hex(0x2A2418));
        var content = ScrollArea(510, -920);
        float y = -70;
        for (int i = data.news.Count - 1; i >= 0; i--)
        {
            CardBox(content, 0, y, 1008, 124, Card);
            Icon(content, "news", -446, y, 54, Gold);
            Txt(content, data.news[i], 36, y, 852, 112, 38, White, TextAnchor.MiddleLeft);
            y -= 140;
        }
        SetScrollHeight(content, -y + 30);
    }

    // ---------- klasemen & jadwal ----------
    void ShowTable(int tab)
    {
        screen = "table"; Clear(); BgFill();
        Header("KLASEMEN", ShowHub);
        string[] tabs = { "KLASEMEN", "TOP SKOR", "ASSIST" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            Btn(root, tabs[i], -330 + i * 330, 730, 305, 95, tab == i ? Green : Card2,
                () => ShowTable(idx), 38, tab == i ? new Color(0.02f, 0.10f, 0.05f) : White);
        }
        var content = ScrollArea(660, -920);
        float y = -55;
        if (tab == 0)
        {
            Txt(content, "#   Klub", -300, y, 360, 55, 36, Gold, TextAnchor.MiddleLeft, true);
            Txt(content, "M  S  K  SG  Poin", 268, y, 400, 55, 36, Gold, TextAnchor.MiddleRight, true);
            y -= 75;
            var order = TableOrder();
            for (int r = 0; r < order.Count; r++)
            {
                var c = data.clubs[order[r]];
                Color bg = order[r] == data.myClub ? new Color(0.45f, 0.35f, 0.08f) :
                           r == 0 ? DarkGreen : r >= order.Count - 2 ? new Color(0.35f, 0.10f, 0.10f) : Card;
                CardBox(content, 0, y, 1008, 104, bg);
                Txt(content, (r + 1).ToString(), -450, y, 70, 65, 44, White, TextAnchor.MiddleCenter, true);
                Logo(content, c, -375, y, 62);
                Txt(content, c.name, -70, y, 430, 60, 40, White, TextAnchor.MiddleLeft, true);
                Txt(content, c.w + "  " + c.d + "  " + c.l + "  " + (c.gf - c.ga) + "  " + c.pts,
                    268, y, 400, 60, 42, White, TextAnchor.MiddleRight, true);
                y -= 118;
            }
            Txt(content, "Juara di puncak  •  2 terbawah degradasi", 0, y - 20, 900, 55, 36, Muted);
            y -= 90;
        }
        else
        {
            var list = new List<Scorer>(data.scorers);
            list.Sort((a, b) => tab == 1 ? b.goals.CompareTo(a.goals) : b.assists.CompareTo(a.assists));
            if (list.Count == 0) Txt(content, "Belum ada data. Mainkan laga pertama!", 0, y - 80, 900, 70, 42, Muted);
            int shown = 0;
            foreach (var s in list)
            {
                if (shown++ >= 20) break;
                if ((tab == 1 ? s.goals : s.assists) <= 0) break;
                CardBox(content, 0, y, 1008, 104, Card);
                Txt(content, shown.ToString(), -450, y, 70, 65, 44, Gold, TextAnchor.MiddleCenter, true);
                Txt(content, s.name, -60, y + 22, 560, 55, 42, White, TextAnchor.MiddleLeft, true);
                Txt(content, s.club, -60, y - 28, 560, 48, 34, Muted, TextAnchor.MiddleLeft);
                Txt(content, (tab == 1 ? s.goals : s.assists).ToString(), 430, y, 100, 75, 58, Gold, TextAnchor.MiddleCenter, true);
                y -= 118;
            }
        }
        SetScrollHeight(content, -y + 30);
    }

    void ShowSchedule()
    {
        screen = "schedule"; Clear(); BgFill();
        Header("JADWAL", ShowHub);
        var content = ScrollArea(790, -920);
        float y = -60;
        for (int wk = 0; wk < TotalWeeks(); wk++)
        {
            var fx = MyFixture(wk);
            if (fx == null) continue;
            bool done = wk < data.week, next = wk == data.week;
            CardBox(content, 0, y, 1008, 108, next ? DarkGreen : Card);
            Txt(content, "Pekan " + (wk + 1), -388, y, 176, 55, 36, next ? Gold : Muted, TextAnchor.MiddleLeft, true);
            Txt(content, data.clubs[fx[0]].name + " vs " + data.clubs[fx[1]].name, 28, y, 620, 84, 38, White, TextAnchor.MiddleLeft, true);
            if (done && wk < data.results.Count)
                Txt(content, data.results[wk], 408, y, 120, 60, 44, Gold, TextAnchor.MiddleCenter, true);
            y -= 122;
        }
        SetScrollHeight(content, -y + 30);
    }

    // ---------- LAGA gaya LigaFoot ----------
    void StartMatch()
    {
        if (data.week >= TotalWeeks() || inMatch) return;
        var fx = MyFixture(data.week);
        if (fx == null) return;
        bool iAmHome = fx[0] == data.myClub;
        mOpp = iAmHome ? fx[1] : fx[0];
        inMatch = true; matchEnded = false; matchPaused = false;
        mMinute = 0; mHome = 0; mAway = 0; mSubs = 0; mSpeed = 1; mTab = 0;
        shH = shA = sotH = sotA = yelH = yelA = redH = redA = 0;
        possH = 50; pressH = 50; talkBoost = 0; talkTimer = 0; mTimer = 0;
        mEvents.Clear(); mScorersH.Clear(); mScorersA.Clear();
        matchRatings.Clear();
        xi = BestXI();
        foreach (var p in xi) matchRatings[p.name] = 6.5f;
        mWeather = Weathers[rng.Next(Weathers.Length)];
        mReferee = Referees[rng.Next(Referees.Length)];
        mBroadcaster = Broadcasters[rng.Next(Broadcasters.Length)];
        var homeClub = data.clubs[fx[0]];
        mCrowdPct = Mathf.Clamp(0.55f + data.facStad * 0.06f + rng.Next(0, 20) / 100f, 0.4f, 0.99f);
        mCrowd = Mathf.RoundToInt(homeClub.capacity * mCrowdPct);
        // laga lain pekan ini: skor akhir disimulasikan, tampil bertahap di klasemen live
        var pairs = FixturesForWeek(data.week);
        otherHome = new int[pairs.Count]; otherAway = new int[pairs.Count];
        otherScore = new int[pairs.Count, 2];
        for (int i = 0; i < pairs.Count; i++)
        {
            otherHome[i] = pairs[i][0]; otherAway[i] = pairs[i][1];
            if (pairs[i][0] == data.myClub || pairs[i][1] == data.myClub) continue;
            otherScore[i, 0] = SimGoals(data.clubs[pairs[i][0]].strength, data.clubs[pairs[i][1]].strength, true);
            otherScore[i, 1] = SimGoals(data.clubs[pairs[i][1]].strength, data.clubs[pairs[i][0]].strength, false);
        }
        AddEvent("Kick-off! " + data.clubs[fx[0]].name + " vs " + data.clubs[fx[1]].name);
        ShowMatch();
    }

    int SimGoals(int atk, int def, bool home)
    {
        double lambda = 1.25 + (atk - def) * 0.06 + (home ? 0.25 : 0);
        lambda = Math.Max(0.15, Math.Min(3.2, lambda));
        double L = Math.Exp(-lambda), p = 1; int k = 0;
        do { k++; p *= rng.NextDouble(); } while (p > L && k < 8);
        return k - 1;
    }

    bool IAmHome() { var fx = MyFixture(data.week); return fx != null && fx[0] == data.myClub; }
    int MyGoals() { return IAmHome() ? mHome : mAway; }
    int OppGoals() { return IAmHome() ? mAway : mHome; }

    void ShowMatch()
    {
        screen = "match"; Clear();
        var fx = MyFixture(data.week);
        var home = data.clubs[fx[0]]; var away = data.clubs[fx[1]];
        var order = TableOrder();
        int posH = order.IndexOf(fx[0]) + 1, posA = order.IndexOf(fx[1]) + 1;
        BgFill();
        // header stadion ala LigaFoot: ilustrasi + overlay bawah
        var stad = Img(root, 0, 585, 1080, 750, White, sprStadium); stad.type = Image.Type.Simple;
        var ov = Img(root, 0, 585, 1080, 750, new Color(0.02f, 0.04f, 0.03f, 0.42f), sprGrad); ov.type = Image.Type.Simple;
        // pill kompetisi
        Img(root, 0, 878, 720, 128, new Color(0.03f, 0.06f, 0.045f, 0.94f));
        Icon(root, "trophy", -318, 878, 54, Gold);
        Txt(root, data.leagueName + " — Pekan " + (data.week + 1), 24, 902, 600, 58, 40, White, TextAnchor.MiddleCenter, true);
        Txt(root, "Musim " + data.season + "  •  " + (IAmHome() ? "Kandang" : "Tandang"), 24, 848, 600, 48, 33, Muted);
        // lingkaran menit ber-ring hijau progres
        var ringBg = Img(root, 0, 700, 204, 204, new Color(1, 1, 1, 0.22f), sprRing); ringBg.type = Image.Type.Simple;
        minuteRing = Img(root, 0, 700, 204, 204, Green, sprRing);
        minuteRing.type = Image.Type.Filled; minuteRing.fillMethod = Image.FillMethod.Radial360;
        minuteRing.fillOrigin = (int)Image.Origin360.Top; minuteRing.fillClockwise = true; minuteRing.fillAmount = 0f;
        var circ = Img(root, 0, 700, 178, 178, new Color(0.03f, 0.06f, 0.045f, 0.96f), sprCircle); circ.type = Image.Type.Simple;
        tMinute = Txt(root, "0'", 0, 718, 178, 92, 66, White, TextAnchor.MiddleCenter, true);
        Txt(root, "BK", 0, 652, 120, 44, 32, Green, TextAnchor.MiddleCenter, true);
        // skor: nama di dalam margin 36, logo, kotak hitam membulat
        Txt(root, home.name, -356, 520, 296, 120, 42, White, TextAnchor.MiddleRight, true);
        Txt(root, away.name, 356, 520, 296, 120, 42, White, TextAnchor.MiddleLeft, true);
        Logo(root, home, -168, 520, 118); Logo(root, away, 168, 520, 118);
        Img(root, -62, 520, 112, 140, new Color(0.02f, 0.03f, 0.025f, 0.97f));
        Img(root, 62, 520, 112, 140, new Color(0.02f, 0.03f, 0.025f, 0.97f));
        tScore = Txt(root, "0  x  0", 0, 520, 260, 130, 80, White, TextAnchor.MiddleCenter, true);
        Txt(root, "ke-" + posH, -168, 428, 200, 52, 40, Gold, TextAnchor.MiddleCenter, true);
        Txt(root, "ke-" + posA, 168, 428, 200, 52, 40, Gold, TextAnchor.MiddleCenter, true);
        tScorers = Txt(root, "", 0, 372, 936, 52, 34, Hex(0xD8F3DC));
        Txt(root, home.stadium + "  •  " + mCrowd.ToString("N0") + " (" + Mathf.RoundToInt(mCrowdPct * 100) + "%)  •  " +
            Money(Mathf.RoundToInt(mCrowd / 1000f * (2 + data.facStad))),
            0, 318, 936, 48, 34, White);
        Txt(root, mWeather + "  •  Wasit " + mReferee, -196, 262, 616, 48, 34, Muted, TextAnchor.MiddleLeft);
        Img(root, 340, 262, 328, 60, Magenta);
        Txt(root, mBroadcaster, 340, 262, 328, 60, 34, White, TextAnchor.MiddleCenter, true);
        // kartu kejadian: menit + ikon + teks, aksen warna per jenis
        CardBox(root, -258, 92, 492, 216, Card);
        CardBox(root, 258, 92, 492, 216, Surface);
        Img(root, -258, 196, 492, 6, Green).type = Image.Type.Simple;
        Icon(root, "ball", -446, 150, 52, Green);
        Icon(root, "whistle", 70, 150, 52, Gold);
        tEvent1 = Txt(root, "", -216, 82, 408, 190, 37, White, TextAnchor.MiddleLeft);
        tEvent2 = Txt(root, "", 300, 82, 408, 190, 37, Muted, TextAnchor.MiddleLeft);
        // kontrol
        Btn(root, "II", -420, -90, 150, 115, Card2, () => { matchPaused = !matchPaused; RefreshMatch(); }, 48);
        Btn(root, SpeedLabel(), -215, -90, 240, 115, Card2, () => { mSpeed = (mSpeed + 1) % 3; RefreshMatch(); }, 40);
        Btn(root, "BICARA", 45, -90, 260, 115, Card2, ShowTalk, 40);
        Btn(root, "Ganti (" + mSubs + "/5)", 355, -90, 330, 115, Card2, ShowSub, 40, Blue);
        // statistik bar
        CardBox(root, 0, -285, 1008, 240, Card);
        tPoss = Txt(root, "50%        Penguasaan        50%", 0, -205, 920, 55, 40, White, TextAnchor.MiddleCenter, true);
        Img(root, 0, -260, 880, 26, Blue);
        possBar = Img(root, -220, -260, 440, 26, Green);
        Txt(root, "Tekanan, 15 menit terakhir", 0, -305, 700, 45, 32, Muted);
        Img(root, 0, -345, 880, 20, Red);
        pressBar = Img(root, -220, -345, 440, 20, Gold);
        tStats = Txt(root, "", 0, -400, 920, 50, 38, White);
        // tab
        string[] tabs = { "Putaran", "Lapangan", "Statistik" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            Btn(root, tabs[i], -336 + i * 336, -500, 312, 100, mTab == i ? DarkGreen : Card2,
                () => { mTab = idx; ShowMatch(); }, 40, mTab == i ? Green : Muted);
            if (mTab == i) Img(root, -336 + i * 336, -552, 312, 7, Green).type = Image.Type.Simple;
        }
        tabArea = Box(root, 0, -760, 1008, 400);
        BuildTab();
        RefreshMatch();
    }
    string SpeedLabel() { return mSpeed == 0 ? "Lambat" : mSpeed == 1 ? "10 dtk" : "Cepat"; }

    void BuildTab()
    {
        if (tabArea == null) return;
        for (int i = tabArea.childCount - 1; i >= 0; i--) Destroy(tabArea.GetChild(i).gameObject);
        dots.Clear(); ballDot = null;
        if (mTab == 0)
        {
            // klasemen live
            var live = LiveTable();
            float y = 165;
            for (int r = 0; r < Mathf.Min(7, live.Count); r++)
            {
                var c = data.clubs[live[r]];
                CardBox(tabArea, 0, y, 1008, 52, live[r] == data.myClub ? DarkGreen : Card);
                Logo(tabArea, c, -420, y, 40);
                Txt(tabArea, (r + 1) + "   " + c.name, -36, y, 600, 48, 36, White, TextAnchor.MiddleLeft, true);
                Txt(tabArea, LivePts(live[r]) + " poin", 376, y, 184, 48, 36, Gold, TextAnchor.MiddleRight, true);
                y -= 58;
            }
        }
        else if (mTab == 1)
        {
            var pitch = Img(tabArea, 0, 0, 980, 400, White, sprPitch); pitch.type = Image.Type.Simple;
            pitch.rectTransform.rotation = Quaternion.Euler(0, 0, 90);
            pitch.rectTransform.sizeDelta = new Vector2(400, 980);
            var spots = FormationSpots();
            var me = data.clubs[data.myClub]; var opp = data.clubs[mOpp];
            for (int i = 0; i < 11; i++)
            {
                var d1 = Img(tabArea, 0, 0, 44, 44, ClubColor(me.color), sprCircle); d1.type = Image.Type.Simple;
                dots.Add(d1.rectTransform);
                var d2 = Img(tabArea, 0, 0, 44, 44, ClubColor(opp.color), sprCircle); d2.type = Image.Type.Simple;
                dots.Add(d2.rectTransform);
            }
            var bd = Img(tabArea, 0, 0, 30, 30, White, sprCircle); bd.type = Image.Type.Simple;
            ballDot = bd.rectTransform;
            UpdateDots(0f);
        }
        else
        {
            Txt(tabArea, "Statistik laga akan tampil di panel atas.\nKartu: " + (IAmHome() ? yelH : yelA) + " kuning, " + (IAmHome() ? redH : redA) +
                " merah (kita)\nPergantian: " + mSubs + "/5  •  Gaya: " + Styles[data.style] +
                "\nFormasi: " + Formations[data.formation] + "  •  Pressing " + Levels[data.pressing] + "  •  Tempo " + Levels[data.tempo],
                0, 40, 940, 300, 40, White);
        }
    }

    List<int> LiveTable()
    {
        var idx = new List<int>();
        for (int i = 0; i < data.clubs.Count; i++) idx.Add(i);
        idx.Sort((a, b) =>
        {
            int pa = LivePts(a), pb = LivePts(b);
            if (pa != pb) return pb.CompareTo(pa);
            return LiveGd(b).CompareTo(LiveGd(a));
        });
        return idx;
    }
    int LiveScore(int club, bool goalsFor)
    {
        var fx = MyFixture(data.week);
        if (club == fx[0]) return goalsFor ? mHome : mAway;
        if (club == fx[1]) return goalsFor ? mAway : mHome;
        for (int i = 0; i < otherHome.Length; i++)
        {
            float frac = Mathf.Clamp01(mMinute / 90f);
            if (otherHome[i] == club) return goalsFor ? Mathf.FloorToInt(otherScore[i, 0] * frac + 0.001f) : Mathf.FloorToInt(otherScore[i, 1] * frac + 0.001f);
            if (otherAway[i] == club) return goalsFor ? Mathf.FloorToInt(otherScore[i, 1] * frac + 0.001f) : Mathf.FloorToInt(otherScore[i, 0] * frac + 0.001f);
        }
        return 0;
    }
    int LivePts(int club)
    {
        var fx = MyFixture(data.week);
        int opp = -1;
        if (club == fx[0]) opp = fx[1]; else if (club == fx[1]) opp = fx[0];
        else for (int i = 0; i < otherHome.Length; i++)
        {
            if (otherHome[i] == club) opp = otherAway[i];
            if (otherAway[i] == club) opp = otherHome[i];
        }
        int gf = LiveScore(club, true), ga = LiveScore(club, false);
        return data.clubs[club].pts + (gf > ga ? 3 : gf == ga ? 1 : 0);
    }
    int LiveGd(int club)
    {
        var c = data.clubs[club];
        return (c.gf + LiveScore(club, true)) - (c.ga + LiveScore(club, false));
    }

    void AddEvent(string s)
    {
        mEvents.Add(s);
        while (mEvents.Count > 12) mEvents.RemoveAt(0);
    }

    void RefreshMatch()
    {
        if (tMinute == null) return;
        tMinute.text = matchPaused ? "II" : mMinute + "'";
        if (minuteRing != null) minuteRing.fillAmount = Mathf.Clamp01(mMinute / 90f);
        tScore.text = mHome + "  x  " + mAway;
        string sc = "";
        if (mScorersH.Count > 0) sc += string.Join(", ", mScorersH.ToArray());
        if (mScorersA.Count > 0) sc += (sc.Length > 0 ? "   |   " : "") + string.Join(", ", mScorersA.ToArray());
        tScorers.text = sc;
        int n = mEvents.Count;
        tEvent1.text = n > 0 ? mEvents[n - 1] : "";
        tEvent2.text = n > 1 ? mEvents[n - 2] : "";
        int pH = IAmHome() ? possH : 100 - possH;
        tPoss.text = pH + "%        Penguasaan        " + (100 - pH) + "%";
        float pw = 880f * pH / 100f;
        possBar.rectTransform.sizeDelta = new Vector2(pw, 26);
        possBar.rectTransform.anchoredPosition = new Vector2(-440 + pw / 2f, -260);
        int prH = IAmHome() ? pressH : 100 - pressH;
        float prw = 880f * prH / 100f;
        pressBar.rectTransform.sizeDelta = new Vector2(prw, 20);
        pressBar.rectTransform.anchoredPosition = new Vector2(-440 + prw / 2f, -345);
        int mySh = IAmHome() ? shH : shA, opSh = IAmHome() ? shA : shH;
        int mySot = IAmHome() ? sotH : sotA, opSot = IAmHome() ? sotA : sotH;
        tStats.text = mySh + " (" + mySot + ")     Tembakan (tepat sasaran)     " + opSh + " (" + opSot + ")";
        if (mTab == 0 && mMinute % 5 == 0) BuildTab();
    }

    void ShowTalk()
    {
        matchPaused = true;
        CardBox(root, 0, 0, 936, 640, Surface);
        Txt(root, "BICARA KE TIM", 0, 240, 800, 75, 52, Gold, TextAnchor.MiddleCenter, true);
        Btn(root, "SEMANGAT! (moral +)", 0, 110, 760, 120, Green, () =>
        { foreach (var p in xi) p.morale = Mathf.Clamp(p.morale + 3, 0, 100); talkBoost = 2f; talkTimer = 15; matchPaused = false; ShowMatch(); }, 44, new Color(0.02f, 0.10f, 0.05f));
        Btn(root, "TENANG, KONTROL BOLA", 0, -40, 760, 120, Blue, () =>
        { possH = Mathf.Clamp(possH + (IAmHome() ? 4 : -4), 25, 75); matchPaused = false; ShowMatch(); }, 44);
        Btn(root, "PRESSING KERAS!", 0, -190, 760, 120, Red, () =>
        { talkBoost = 3.5f; talkTimer = 12; foreach (var p in xi) p.fitness = Mathf.Clamp(p.fitness - 3, 0, 100); matchPaused = false; ShowMatch(); }, 44);
    }

    void ShowSub()
    {
        if (mSubs >= 5) return;
        matchPaused = true;
        var bench = new List<Player>();
        foreach (var p in data.players) if (!xi.Contains(p) && p.injured <= 0 && p.suspended <= 0) bench.Add(p);
        bench.Sort((a, b) => b.rating.CompareTo(a.rating));
        CardBox(root, 0, 0, 1008, 1200, Surface);
        Txt(root, "GANTI PEMAIN (" + mSubs + "/5)", 0, 510, 860, 75, 50, Gold, TextAnchor.MiddleCenter, true);
        Txt(root, "Pemain masuk menggantikan yang paling lelah seposisi.", 0, 445, 860, 55, 34, Muted);
        float y = 340;
        for (int i = 0; i < Mathf.Min(7, bench.Count); i++)
        {
            var bp = bench[i];
            Btn(root, bp.name + "  " + bp.pos + " " + bp.rating + "  bugar " + bp.fitness, 0, y, 840, 105, Card2, () =>
            {
                Player outP = null;
                foreach (var p in xi) if (p.pos == bp.pos && (outP == null || p.fitness < outP.fitness)) outP = p;
                if (outP == null) foreach (var p in xi) if (outP == null || p.fitness < outP.fitness) outP = p;
                if (outP != null)
                {
                    xi[xi.IndexOf(outP)] = bp;
                    if (!matchRatings.ContainsKey(bp.name)) matchRatings[bp.name] = 6.5f;
                    mSubs++;
                    AddEvent(mMinute + "' Pergantian: " + bp.name + " masuk, " + outP.name + " keluar");
                }
                matchPaused = false; ShowMatch();
            }, 40);
            y -= 125;
        }
        Btn(root, "BATAL", 0, y - 20, 500, 105, Card, () => { matchPaused = false; ShowMatch(); }, 42);
    }

    void Update()
    {
        if (!inMatch || matchEnded || matchPaused) return;
        float interval = mSpeed == 0 ? 1.1f : mSpeed == 1 ? 0.55f : 0.14f;
        mTimer += Time.deltaTime;
        if (mTab == 1) UpdateDots(Time.deltaTime);
        if (mTimer < interval) return;
        mTimer = 0;
        TickMinute();
    }

    void UpdateDots(float dt)
    {
        if (dots.Count < 22 || ballDot == null) return;
        if (rng.NextDouble() < dt * 0.7) ballTarget = new Vector2(0.15f + (float)rng.NextDouble() * 0.7f, 0.15f + (float)rng.NextDouble() * 0.7f);
        ballPos = Vector2.Lerp(ballPos, ballTarget, dt * 2.2f);
        ballDot.anchoredPosition = new Vector2(-468 + ballPos.x * 936, -200 + ballPos.y * 400);
        var spots = FormationSpots();
        for (int i = 0; i < 11; i++)
        {
            var s = spots[i];
            var mine = Vector2.Lerp(s, ballPos, i == 0 ? 0.08f : 0.28f);
            var theirs = Vector2.Lerp(new Vector2(1 - s.x, 1 - s.y), ballPos, i == 0 ? 0.08f : 0.28f);
            if (!IAmHome()) { var t = mine; mine = theirs; theirs = t; }
            dots[i * 2].anchoredPosition = Vector2.Lerp(dots[i * 2].anchoredPosition,
                new Vector2(-468 + mine.x * 936, -200 + mine.y * 400), dt * 3f + 0.02f);
            dots[i * 2 + 1].anchoredPosition = Vector2.Lerp(dots[i * 2 + 1].anchoredPosition,
                new Vector2(-468 + theirs.x * 936, -200 + theirs.y * 400), dt * 3f + 0.02f);
        }
    }

    void TickMinute()
    {
        mMinute++;
        if (talkTimer > 0) { talkTimer--; if (talkTimer <= 0) talkBoost = 0; }
        int myStr = TeamStrength() + (data.style == 2 ? 3 : data.style == 0 ? -2 : 0)
            + (data.training == 0 ? 2 : data.training == 1 ? 1 : 0) + Mathf.RoundToInt(talkBoost);
        int oppStr = data.clubs[mOpp].strength + rng.Next(-2, 3);
        int homeAdv = IAmHome() ? 3 : -3;
        float myShare = Mathf.Clamp(0.5f + (myStr + homeAdv - oppStr) * 0.012f + (data.style - 1) * 0.03f, 0.28f, 0.72f);
        possH = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(possH, IAmHome() ? myShare * 100 : (1 - myShare) * 100, 0.12f)), 25, 75);
        pressH = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(pressH, IAmHome() ? myShare * 100 : (1 - myShare) * 100, 0.25f)), 15, 85);

        bool myAttack = rng.NextDouble() < myShare;
        float chance = 0.16f + data.tempo * 0.035f;
        if (rng.NextDouble() < chance)
        {
            if (myAttack) MyShot(); else OppShot();
        }
        // penalti (eksekutor pilihan berpengaruh)
        if (rng.NextDouble() < 0.008f) PenaltyEvent(myAttack);
        // kartu & cedera
        if (rng.NextDouble() < 0.028f + data.pressing * 0.012f) CardEvent(true);
        if (rng.NextDouble() < 0.026f) CardEvent(false);
        if (rng.NextDouble() < 0.006f) InjuryEvent();
        if (mMinute == 45) AddEvent("Turun minum: " + mHome + " - " + mAway);
        RefreshMatch();
        if (mMinute >= 90) FinishMatch();
    }

    Player PickScorer(bool mine)
    {
        if (!mine) return null;
        var fw = xi.FindAll(p => p.pos == "FW");
        var mf = xi.FindAll(p => p.pos == "MF");
        double r = rng.NextDouble();
        var pool = r < 0.62 && fw.Count > 0 ? fw : r < 0.92 && mf.Count > 0 ? mf : xi;
        if (pool.Count == 0) pool = data.players;
        return pool[rng.Next(pool.Count)];
    }
    string OppScorerName()
    {
        bool indo = data.leagueIdx == 0;
        return (indo ? FirstNames[rng.Next(FirstNames.Length)] : EuroFirst[rng.Next(EuroFirst.Length)]) + " " +
               (indo ? LastNames[rng.Next(LastNames.Length)] : EuroLast[rng.Next(EuroLast.Length)]);
    }
    void AddScorer(string name, string club, bool assist)
    {
        var s = data.scorers.Find(x => x.name == name && x.club == club);
        if (s == null) { s = new Scorer { name = name, club = club }; data.scorers.Add(s); }
        if (assist) s.assists++; else s.goals++;
    }

    void MyShot()
    {
        if (IAmHome()) shH++; else shA++;
        var scorer = PickScorer(true);
        float conv = 0.30f + (Attr(scorer, 1) - 70) * 0.006f + (data.style - 1) * 0.03f;
        if (rng.NextDouble() < 0.55f)
        {
            if (IAmHome()) sotH++; else sotA++;
            if (rng.NextDouble() < conv)
            {
                if (IAmHome()) mHome++; else mAway++;
                scorer.goals++;
                string last = scorer.name.Split(' ')[scorer.name.Split(' ').Length - 1];
                (IAmHome() ? mScorersH : mScorersA).Add(mMinute + "' " + last);
                Player assister = null;
                if (rng.NextDouble() < 0.75f)
                {
                    var pool = xi.FindAll(p => p != scorer && p.pos != "GK");
                    assister = pool[rng.Next(pool.Count)];
                    assister.assists++;
                    AddScorer(assister.name, data.clubs[data.myClub].name, true);
                }
                AddScorer(scorer.name, data.clubs[data.myClub].name, false);
                if (!matchRatings.ContainsKey(scorer.name)) matchRatings[scorer.name] = 6.5f;
                matchRatings[scorer.name] = Mathf.Min(10f, matchRatings[scorer.name] + 0.8f);
                if (assister != null && matchRatings.ContainsKey(assister.name))
                    matchRatings[assister.name] = Mathf.Min(10f, matchRatings[assister.name] + 0.5f);
                AddEvent(mMinute + "' GOL! " + scorer.name + (assister != null ? " (assist " + assister.name + ")" : "") +
                    "  " + mHome + " - " + mAway);
                return;
            }
            AddEvent(mMinute + "' Tembakan " + scorer.name + " ditepis kiper!");
        }
        else if (rng.NextDouble() < 0.4f) AddEvent(mMinute + "' Peluang " + scorer.name + " melebar!");
    }

    void OppShot()
    {
        if (IAmHome()) shA++; else shH++;
        float conv = 0.28f + (data.clubs[mOpp].strength - TeamStrength()) * 0.006f - (data.style == 0 ? 0.04f : 0f)
            - (data.training == 1 ? 0.03f : 0f);
        if (rng.NextDouble() < 0.55f)
        {
            if (IAmHome()) sotA++; else sotH++;
            if (rng.NextDouble() < conv)
            {
                if (IAmHome()) mAway++; else mHome++;
                string nm = OppScorerName();
                (IAmHome() ? mScorersA : mScorersH).Add(mMinute + "' " + nm.Split(' ')[1]);
                AddScorer(nm, data.clubs[mOpp].name, false);
                if (rng.NextDouble() < 0.7f) AddScorer(OppScorerName(), data.clubs[mOpp].name, true);
                AddEvent(mMinute + "' Gol lawan: " + nm + "  " + mHome + " - " + mAway);
                return;
            }
            AddEvent(mMinute + "' Kiper kita menepis tembakan lawan!");
        }
    }

    void PenaltyEvent(bool mine)
    {
        if (mine)
        {
            var exec = xi.Find(p => p.name == data.execPen) ?? PickScorer(true);
            if (IAmHome()) { shH++; sotH++; } else { shA++; sotA++; }
            float conv = 0.72f + (Attr(exec, 1) - 70) * 0.004f;
            if (rng.NextDouble() < conv)
            {
                if (IAmHome()) mHome++; else mAway++;
                exec.goals++;
                (IAmHome() ? mScorersH : mScorersA).Add(mMinute + "' " + exec.name.Split(' ')[exec.name.Split(' ').Length - 1] + " (pen)");
                AddScorer(exec.name, data.clubs[data.myClub].name, false);
                if (!matchRatings.ContainsKey(exec.name)) matchRatings[exec.name] = 6.5f;
                matchRatings[exec.name] = Mathf.Min(10f, matchRatings[exec.name] + 0.8f);
                AddEvent(mMinute + "' PENALTI GOL! " + exec.name + " dingin mengeksekusi. " + mHome + " - " + mAway);
            }
            else AddEvent(mMinute + "' Penalti " + exec.name + " gagal! Ditepis kiper lawan!");
        }
        else
        {
            if (IAmHome()) { shA++; sotA++; } else { shH++; sotH++; }
            if (rng.NextDouble() < 0.72f)
            {
                if (IAmHome()) mAway++; else mHome++;
                string nm = OppScorerName();
                (IAmHome() ? mScorersA : mScorersH).Add(mMinute + "' " + nm.Split(' ')[1] + " (pen)");
                AddScorer(nm, data.clubs[mOpp].name, false);
                AddEvent(mMinute + "' Penalti lawan masuk: " + nm + "  " + mHome + " - " + mAway);
            }
            else AddEvent(mMinute + "' PENALTI LAWAN GAGAL! Kiper kita jadi pahlawan!");
        }
    }

    void CardEvent(bool mine)
    {
        if (mine && xi.Count > 0)
        {
            var p = xi[rng.Next(xi.Count)];
            if (rng.NextDouble() < 0.12f)
            {
                p.red++; p.suspended = 1;
                if (IAmHome()) redH++; else redA++;
                if (matchRatings.ContainsKey(p.name)) matchRatings[p.name] = Mathf.Max(4f, matchRatings[p.name] - 1.5f);
                AddEvent(mMinute + "' KARTU MERAH! " + p.name + " keluar, kita main 10 orang!");
                xi.Remove(p);
            }
            else
            {
                p.yellow++;
                if (IAmHome()) yelH++; else yelA++;
                if (p.yellow % 3 == 0) p.suspended = 1;
                if (matchRatings.ContainsKey(p.name)) matchRatings[p.name] = Mathf.Max(4f, matchRatings[p.name] - 0.4f);
                AddEvent(mMinute + "' Kartu kuning untuk " + p.name);
            }
        }
        else
        {
            if (rng.NextDouble() < 0.12f)
            {
                if (IAmHome()) redA++; else redH++;
                AddEvent(mMinute + "' KARTU MERAH untuk lawan! Mereka main 10 orang!");
            }
            else
            {
                if (IAmHome()) yelA++; else yelH++;
                AddEvent(mMinute + "' Kartu kuning untuk pemain lawan");
            }
        }
    }

    void InjuryEvent()
    {
        if (xi.Count == 0) return;
        var p = xi[rng.Next(xi.Count)];
        p.injured = 1 + rng.Next(0, 3);
        AddEvent(mMinute + "' " + p.name + " cedera! Absen " + p.injured + " pekan.");
        xi.Remove(p);
        var bench = data.players.FindAll(x => !xi.Contains(x) && x.injured <= 0 && x.suspended <= 0);
        if (bench.Count > 0 && mSubs < 5)
        {
            bench.Sort((a, b) => b.rating.CompareTo(a.rating));
            xi.Add(bench[0]); mSubs++;
            if (!matchRatings.ContainsKey(bench[0].name)) matchRatings[bench[0].name] = 6.5f;
            AddEvent(mMinute + "' " + bench[0].name + " masuk menggantikan.");
        }
    }

    void ApplyResult(int home, int away, int gh, int ga)
    {
        var H = data.clubs[home]; var A = data.clubs[away];
        H.gf += gh; H.ga += ga; A.gf += ga; A.ga += gh;
        if (gh > ga) { H.pts += 3; H.w++; A.l++; }
        else if (gh < ga) { A.pts += 3; A.w++; H.l++; }
        else { H.pts++; A.pts++; H.d++; A.d++; }
    }

    void FinishMatch()
    {
        if (matchEnded) return;
        matchEnded = true; inMatch = false;
        var fx = MyFixture(data.week);
        ApplyResult(fx[0], fx[1], mHome, mAway);
        for (int i = 0; i < otherHome.Length; i++)
        {
            if (otherHome[i] == data.myClub || otherAway[i] == data.myClub) continue;
            ApplyResult(otherHome[i], otherAway[i], otherScore[i, 0], otherScore[i, 1]);
            // pencetak gol laga lain (ringkas)
            for (int g = 0; g < otherScore[i, 0]; g++) AddScorer(OppScorerName(), data.clubs[otherHome[i]].name, false);
            for (int g = 0; g < otherScore[i, 1]; g++) AddScorer(OppScorerName(), data.clubs[otherAway[i]].name, false);
        }
        int myG = MyGoals(), opG = OppGoals();
        bool win = myG > opG, draw = myG == opG;
        // keuangan
        int ticket = Mathf.RoundToInt(mCrowd / 1000f * (2 + data.facStad));
        int prize = win ? 120 : draw ? 60 : 30;
        int wages = 0; foreach (var p in data.players) wages += p.wage;
        int interest = Mathf.RoundToInt(data.debt * 0.02f);
        int cicilan = data.debt > 0 ? Mathf.Min(data.debt, 50) : 0;
        data.debt -= cicilan;
        data.funds = Mathf.Max(0, data.funds + ticket + prize + data.sponsorPay - wages - interest - cicilan);
        // pemain: kebugaran, moral, nilai
        foreach (var p in data.players)
        {
            bool played = matchRatings.ContainsKey(p.name);
            if (played)
            {
                p.apps++;
                float r = matchRatings[p.name] + (win ? 0.3f : draw ? 0f : -0.2f);
                if (opG == 0 && (p.pos == "GK" || p.pos == "DF")) r += 0.4f;
                r = Mathf.Clamp(r, 4f, 10f);
                p.avgRating = p.apps == 1 ? r : (p.avgRating * (p.apps - 1) + r) / p.apps;
                int drain = 10 + data.pressing * 3 + (data.style == 2 ? 4 : 0) - (data.training == 2 ? 4 : 0);
                p.fitness = Mathf.Clamp(p.fitness - drain, 5, 100);
                p.morale = Mathf.Clamp(p.morale + (win ? 6 : draw ? 1 : -5), 0, 100);
            }
            else
            {
                p.fitness = Mathf.Clamp(p.fitness + 12 + data.facClin * 2 + (data.training == 4 ? 10 : 0), 0, 100);
                if (p.injured > 0) { p.injured--; if (data.training == 4 && p.injured > 0) p.injured--; }
                if (p.suspended > 0) p.suspended--;
            }
            if (data.training == 3) p.morale = Mathf.Clamp(p.morale + 2, 0, 100);
        }
        // kepercayaan direksi
        int expect = data.clubs[mOpp].strength > TeamStrength() + 4 ? 0 : data.clubs[mOpp].strength < TeamStrength() - 4 ? 3 : 1;
        int got = win ? 3 : draw ? 1 : 0;
        data.trust = Mathf.Clamp(data.trust + (got - expect) * 3 + (win ? 2 : 0), 0, 100);
        while (data.results.Count <= data.week) data.results.Add("");
        data.results[data.week] = mHome + "-" + mAway;
        AddNews(data.clubs[fx[0]].name + " " + mHome + " - " + mAway + " " + data.clubs[fx[1]].name +
            (win ? ". Kemenangan manis, Bos!" : draw ? ". Satu poin diamankan." : ". Kekalahan pahit, bangkit pekan depan."));
        market.Clear();
        data.week++;
        SaveGame();
        ShowResult(win, draw, ticket, prize, wages);
    }

    void ShowResult(bool win, bool draw, int ticket, int prize, int wages)
    {
        screen = "result"; Clear(); BgFill(true);
        CardBox(root, 0, 430, 1008, 620, new Color(0.03f, 0.07f, 0.05f, 0.97f));
        Txt(root, win ? "MENANG!" : draw ? "SERI" : "KALAH", 0, 650, 900, 110, 88, win ? Green : draw ? Gold : Red, TextAnchor.MiddleCenter, true);
        Txt(root, mHome + "  -  " + mAway, 0, 530, 900, 130, 104, White, TextAnchor.MiddleCenter, true);
        string sc = string.Join("\n", mEvents.FindAll(e => e.Contains("GOL") || e.Contains("Gol lawan")).ToArray());
        Txt(root, sc.Length > 0 ? sc : "Tidak ada gol.", 0, 350, 920, 200, 38, Muted);
        var best = new List<KeyValuePair<string, float>>(matchRatings);
        best.Sort((a, b) => b.Value.CompareTo(a.Value));
        string top = "Nilai terbaik: ";
        for (int i = 0; i < Mathf.Min(3, best.Count); i++)
            top += best[i].Key + " " + best[i].Value.ToString("0.0") + (i < 2 ? "  •  " : "");
        Txt(root, top, 0, 205, 940, 60, 38, Gold);
        CardBox(root, 0, 20, 1008, 260, Card);
        Txt(root, "Tiket +" + Money(ticket) + "  •  Hadiah +" + Money(prize) +
            (data.sponsorPay > 0 ? "  •  Sponsor +" + Money(data.sponsorPay) : "") +
            "\nGaji tim -" + Money(wages) + "  •  Dana sekarang " + Money(data.funds) +
            "\nPosisi klasemen: " + MyPosition() + "  •  Kepercayaan direksi: " + data.trust,
            0, 20, 920, 230, 40, White);
        CardBox(root, 0, -385, 1008, 470, Surface);
        Icon(root, "news", -446, -190, 52, Gold);
        Txt(root, "KONFERENSI PERS", -36, -190, 780, 58, 40, Gold, TextAnchor.MiddleLeft, true);
        Btn(root, "\"Kami pantas menang, kerja keras tim.\"", 0, -300, 900, 105, Card2, () =>
        { data.trust = Mathf.Clamp(data.trust + 2, 0, 100); SaveGame(); ShowHub(); }, 38);
        Btn(root, "\"Pemain saya luar biasa malam ini.\"", 0, -430, 900, 105, Card2, () =>
        { foreach (var p in data.players) p.morale = Mathf.Clamp(p.morale + 3, 0, 100); SaveGame(); ShowHub(); }, 38);
        Btn(root, "\"Wasit merugikan kami!\"", 0, -560, 900, 105, Card2, () =>
        { data.trust = Mathf.Clamp(data.trust - 3, 0, 100); data.funds = Mathf.Max(0, data.funds - 20); AddNews("Bos mengkritik wasit, kena denda Rp 20 jt."); SaveGame(); ShowHub(); }, 38);
        if (data.week >= TotalWeeks())
            Txt(root, "Musim selesai! Kembali ke markas untuk musim baru.", 0, -700, 940, 60, 40, Gold, TextAnchor.MiddleCenter, true);
    }

    void NewSeason()
    {
        var order = TableOrder();
        int pos = MyPosition();
        int bonus = pos == 1 ? 1500 : pos <= 3 ? 800 : pos <= 6 ? 400 : 150;
        data.funds += bonus;
        string champ = data.clubs[order[0]].name;
        AddNews("Musim " + data.season + " selesai. Juara: " + champ + ". Kita finis posisi " + pos + ", bonus " + Money(bonus) + ".");
        if (pos <= 2) AddNews("PROMOSI! Musim depan tantangan lebih berat, dana + sponsor naik.");
        if (pos > data.clubs.Count - 2) { AddNews("Degradasi... direksi kecewa, tapi Bos tetap dipercaya membangun ulang."); data.trust = Mathf.Clamp(data.trust - 15, 20, 100); }
        data.season++; data.week = 0;
        data.results.Clear(); data.scorers.Clear();
        foreach (var c in data.clubs) { c.pts = c.w = c.d = c.l = c.gf = c.ga = 0; c.strength = Mathf.Clamp(c.strength + rng.Next(-3, 4), 58, 92); }
        foreach (var p in data.players)
        {
            p.age++; p.goals = p.assists = p.yellow = p.red = p.apps = 0; p.avgRating = 0;
            p.injured = 0; p.suspended = 0; p.fitness = 95; p.morale = 72;
            if (p.age <= 26) p.rating = Mathf.Clamp(p.rating + rng.Next(0, 3) + (data.facAcad >= 3 ? 1 : 0), 40, 96);
            else if (p.age >= 32) p.rating = Mathf.Clamp(p.rating - rng.Next(0, 3), 40, 96);
            p.contract--;
            if (p.contract <= 0) { p.contract = 2; p.wage = WageOf(p.rating); }
            p.value = ValueOf(p.rating, p.age);
        }
        // wonderkid akademi
        if (data.players.Count < 24 && rng.NextDouble() < 0.4 + data.facAcad * 0.1)
        {
            bool indo = data.leagueIdx == 0;
            var kid = new Player
            {
                name = (indo ? FirstNames[rng.Next(FirstNames.Length)] : EuroFirst[rng.Next(EuroFirst.Length)]) + " " +
                       (indo ? LastNames[rng.Next(LastNames.Length)] : EuroLast[rng.Next(EuroLast.Length)]),
                pos = new[] { "DF", "MF", "FW" }[rng.Next(3)],
                rating = 58 + data.facAcad * 3 + rng.Next(0, 6), age = 16 + rng.Next(0, 3), contract = 4
            };
            kid.value = ValueOf(kid.rating, kid.age); kid.wage = WageOf(kid.rating);
            data.players.Add(kid);
            AddNews("Wonderkid akademi " + kid.name + " (" + kid.pos + " " + kid.rating + ") naik ke tim utama!");
        }
        market.Clear();
        SaveGame(); ShowHub();
    }
}
