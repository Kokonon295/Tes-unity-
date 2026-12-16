using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

// BOS KLUB — Bos Tim Bola v0.3.0
// Manajer bola pribadi: semua prosedural dari kode (primitif + uGUI),
// tanpa aset eksternal. Satu scene, semua layar dibangun di sini.
// v0.3.0: visual HD prosedural (sprite membulat/lingkaran/gradien, lapangan
// bergaris utuh, pemain beranggota badan + animasi lari, stadion lengkap),
// layar non-markas berlatar opak penuh, profil/atribut pemain, latihan,
// transfer, kebugaran/cedera, direksi + wartawan, statistik + top skor,
// jadwal + riwayat hasil. Save v0.1.0 tetap terbaca.

[Serializable]
public class PlayerData
{
    public string name;
    public string pos;          // GK / DF / MF / FW
    public int rating;
    public int age;
    public int moral;           // 0..100
    // v0.2.0 (default aman untuk save lama; 0 = belum diisi -> dinormalisasi)
    public int fitness;         // 0..100
    public int injuredWeeks;    // >0 = cedera, tidak bisa main
    public int goals;           // gol musim ini
    public int wage;            // gaji jt/pekan
    public int value;           // nilai pasar jt
    public int contractYears;   // sisa kontrak (musim)
    public string club;         // untuk pemain pasar transfer
    // v0.3.0 lapisan LigaFoot
    public int assists;
    public int yellow;          // kartu kuning musim ini (akumulasi)
    public int red;             // kartu merah musim ini
    public int suspended;       // sisa laga skorsing
    public int allGoals;        // gol sepanjang masa bersama kita
    public int allAssists;
    public float ratingSum;     // akumulasi nilai laga 6,0-10,0
    public int ratingCount;
}

[Serializable]
public class ClubData
{
    public string name;
    public int strength;
    public float r, g, b;       // warna jersey
    public int played, won, drawn, lost, gf, ga, points;
}

[Serializable]
public class ScorerData
{
    public string name;
    public string club;
    public int goals;
    public int assists;         // v0.3.0
}

[Serializable]
public class SeasonRecord
{
    public int season;
    public string club;
    public int position;
    public string champion;
    public string cupWinner;
    public string note;
}

[Serializable]
public class SaveData
{
    public int funds;           // juta rupiah
    public int week;            // 1..11
    public int season;
    public string formation;
    public int style;           // 0 bertahan, 1 seimbang, 2 menyerang
    public List<PlayerData> players = new List<PlayerData>();
    public List<ClubData> clubs = new List<ClubData>();
    public int stadion = 1;
    public int akademi = 1;
    public int klinik = 1;
    public string sponsor = "Belum ada";
    public int sponsorIncome = 0;
    public string news = "";
    // v0.2.0
    public int training = 3;        // 0 menyerang 1 bertahan 2 fisik 3 taktik 4 istirahat
    public int boardTrust = 60;     // 0..100 kepercayaan direksi
    public int boardTarget = 6;     // target posisi akhir musim
    public List<PlayerData> market = new List<PlayerData>();
    public List<ScorerData> scorers = new List<ScorerData>();
    public List<string> resultsHistory = new List<string>();
    public int saveVersion = 3;
    // v0.3.0 lapisan LigaFoot
    public string penTaker = "";
    public string fkTaker = "";
    public string cornerTaker = "";
    public bool autoSub = true;
    public int cupRound = 0;        // 0 awal,1 perempat,2 semi,3 final,4 selesai
    public bool cupPending = false; // laga piala kita menunggu dimainkan
    public bool cupAlive = true;
    public int cupOpponent = -1;
    public List<string> cupPairs = new List<string>();   // "a-b" babak berjalan
    public List<int> cupBye = new List<int>();            // bye babak awal
    public List<string> cupHistory = new List<string>();
    public string cupWinner = "";
    public int reputation = 50;     // reputasi manajer 0..100
    public int trophies = 0;
    public List<string> careerHistory = new List<string>();
    public List<SeasonRecord> seasonRecords = new List<SeasonRecord>();
    public List<ScorerData> allTimeScorers = new List<ScorerData>();
    public List<string> trophyCabinet = new List<string>();
    public int pendingOfferClub = -1;
    public int pendingOfferFunds = 0;
    public int pendingOfferTarget = 6;
    public bool pendingFired = false;
    public int loanBalance = 0;     // jt
    public int loanWeekly = 0;      // cicilan jt/pekan
}

[Serializable]
public class LeagueClub
{
    public string name;
    public int strength;
    public float r, g, b;
}

[Serializable]
public class LeagueData
{
    public List<LeagueClub> clubs = new List<LeagueClub>();
    public List<PlayerData> players = new List<PlayerData>();
}

public class BosKlub : MonoBehaviour
{
    // ---------- palet premium: hijau gelap + emas + putih (semua opak) ----------
    static readonly Color BgDeep = new Color(0.015f, 0.10f, 0.055f);
    static readonly Color BgPanel = new Color(0.03f, 0.16f, 0.09f);
    static readonly Color Card = new Color(0.06f, 0.24f, 0.14f);
    static readonly Color CardAlt = new Color(0.045f, 0.20f, 0.115f);
    static readonly Color HijauGelap = new Color(0.02f, 0.20f, 0.10f);
    static readonly Color Hijau = new Color(0.07f, 0.42f, 0.20f);
    static readonly Color HijauMuda = new Color(0.16f, 0.60f, 0.28f);
    static readonly Color Emas = new Color(0.98f, 0.78f, 0.28f);
    static readonly Color EmasGelap = new Color(0.72f, 0.52f, 0.10f);
    static readonly Color Putih = Color.white;
    static readonly Color TeksLembut = new Color(0.82f, 0.92f, 0.85f);
    static readonly Color Merah = new Color(0.82f, 0.22f, 0.16f);
    static readonly Color Biru = new Color(0.13f, 0.38f, 0.78f);
    static readonly Color AbuNonaktif = new Color(0.30f, 0.34f, 0.32f);

    static readonly Color[] AdPalette =
    {
        new Color(0.98f, 0.78f, 0.28f), new Color(0.13f, 0.45f, 0.92f),
        new Color(0.87f, 0.20f, 0.20f), new Color(0.13f, 0.72f, 0.36f),
        new Color(0.62f, 0.30f, 0.87f), new Color(0.96f, 0.52f, 0.15f)
    };
    static readonly string[] AdWords = { "BOS KLUB", "GARUDA", "KOPI NUSA", "BANK GARUDA", "SEPATU PRO", "MINUM SEGAR" };
    static readonly string[] Formations = { "4-4-2", "4-3-3", "3-5-2", "5-3-2" };
    static readonly string[] StyleNames = { "Bertahan", "Seimbang", "Menyerang" };
    static readonly string[] TrainingNames = { "Menyerang", "Bertahan", "Fisik", "Taktik", "Istirahat" };
    static readonly string[] TrainingDesc =
    {
        "Peluang gol naik, kebugaran turun lebih cepat.",
        "Pertahanan rapat, lawan sulit mencetak gol.",
        "Kebugaran + perkembangan pemain muda naik.",
        "Penguasaan bola + kekuatan tim seimbang naik.",
        "Kebugaran pulih besar, cedera lebih cepat sembuh."
    };

    SaveData data;
    string savePath;
    Font font;
    Canvas canvas;
    RectTransform uiRoot;
    GameObject dioramaRoot;
    GameObject matchRoot;
    Camera cam;
    string screen = "menu";
    System.Random rng = new System.Random();
    Sprite roundedSprite;
    Sprite circleSprite;
    Sprite gradientSprite;

    // ---------- pertandingan ----------
    bool matchRunning;
    bool matchEnded;
    float matchMinute;
    int scoreUs, scoreThem;
    int opponentIdx;
    int subsLeft;
    float eventTimer;
    float ballTimer;
    Transform ball;
    Vector3 ballTarget;
    readonly List<Transform> matchPlayers = new List<Transform>();
    readonly List<Vector3> matchHome = new List<Vector3>();
    readonly List<bool> matchIsUs = new List<bool>();
    readonly List<Transform> limbL = new List<Transform>();   // kaki kiri (pivot pinggul)
    readonly List<Transform> limbR = new List<Transform>();
    readonly List<Transform> armL = new List<Transform>();
    readonly List<Transform> armR = new List<Transform>();
    readonly List<float> runPhase = new List<float>();
    readonly List<PlayerData> matchXI = new List<PlayerData>(); // 11 pemain kita yang main
    Text matchScoreText;
    Text matchCommentText;
    Text matchStatsText;
    int statPossUs, statShotsUs, statShotsThem, statOnUs, statOnThem;
    readonly List<string> matchScorers = new List<string>();
    // v0.3.0 keadaan laga
    bool matchIsCup;
    int matchCardsUs, matchCardsThem, matchRedUs, matchRedThem;
    readonly List<string> matchCards = new List<string>();
    readonly List<PlayerData> matchAssisters = new List<PlayerData>();
    readonly List<PlayerData> suspendedAtStart = new List<PlayerData>();
    readonly Dictionary<string, float> matchRatings = new Dictionary<string, float>();
    int shootUs, shootThem, shootRound;
    string shootLog = "";
    string lastMatchSummary = "";
    string pendingSeasonNote = "";
    LeagueData league;
    readonly List<Transform> flags = new List<Transform>();
    readonly List<Transform> crowd = new List<Transform>();
    readonly List<float> crowdBaseY = new List<float>();
    readonly List<Renderer> adBoards = new List<Renderer>();
    float adTimer;
    int adStep;
    Image fadeOverlay;
    float fadeTimer;

    void Awake()
    {
        Application.targetFrameRate = 30;
        Screen.orientation = ScreenOrientation.Portrait;
        savePath = Path.Combine(Application.persistentDataPath, "bosklub-save.json");
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        MakeSprites();

        cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.42f, 0.70f, 0.92f);
            cam.fieldOfView = 55f;
        }
        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights) l.shadows = LightShadows.None;

        BuildCanvas();
        BuildDiorama();
        ClearUI();
        BgFull();
        Label(uiRoot, "BOS KLUB", 0.05f, 0.50f, 0.95f, 0.62f, 118, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Memuat data liga...", 0.05f, 0.42f, 0.95f, 0.50f, 44, Putih, TextAnchor.MiddleCenter, false);
        StartCoroutine(LoadLeagueThenMenu());
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (screen == "markas") ShowMenu();
            else if (screen != "menu" && screen != "match" && screen != "result" && screen != "press" && screen != "offer" && screen != "shootout")
                ShowMarkas();
        }
        bool dioramaVisible = dioramaRoot != null && dioramaRoot.activeSelf;
        if ((screen == "markas" || screen == "menu") && dioramaVisible && cam != null)
        {
            float t = Time.time * 0.06f;
            cam.transform.position = new Vector3(Mathf.Sin(t) * 5f, 33f, -45f);
            cam.transform.LookAt(new Vector3(0f, 0f, 2f));
        }
        if (matchRunning) UpdateMatch(Time.deltaTime);
        if (dioramaVisible || (matchRoot != null && matchRoot.activeSelf))
        {
            for (int i = 0; i < flags.Count; i++)
                if (flags[i] != null && flags[i].gameObject.activeInHierarchy)
                    flags[i].rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 3f + i) * 26f, 0f);
            for (int i = 0; i < crowd.Count; i++)
                if (crowd[i] != null && crowd[i].gameObject.activeInHierarchy)
                {
                    Vector3 cp = crowd[i].localPosition;
                    crowd[i].localPosition = new Vector3(cp.x,
                        Mathf.Abs(Mathf.Sin(Time.time * 4f + i * 0.9f)) * 0.16f + crowdBaseY[i], cp.z);
                }
            adTimer -= Time.deltaTime;
            if (adTimer <= 0f && adBoards.Count > 0)
            {
                adTimer = 1.4f;
                adStep++;
                for (int i = 0; i < adBoards.Count; i++)
                    if (adBoards[i] != null && adBoards[i].gameObject.activeInHierarchy)
                        adBoards[i].sharedMaterial = Mat(AdPalette[(adStep + i) % AdPalette.Length]);
            }
        }
        if (fadeOverlay != null && fadeTimer > 0f)
        {
            fadeTimer -= Time.deltaTime;
            Color c = fadeOverlay.color;
            c.a = Mathf.Clamp01(fadeTimer / 0.30f) * 0.85f;
            fadeOverlay.color = c;
            if (fadeTimer <= 0f) { Destroy(fadeOverlay.gameObject); fadeOverlay = null; }
        }
    }

    // ================= sprite prosedural HD =================

    void MakeSprites()
    {
        // sudut membulat (9-slice)
        int s = 96, rad = 30;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Max(rad - x, x - (s - 1 - rad), 0f);
                float dy = Mathf.Max(rad - y, y - (s - 1 - rad), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(rad - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        roundedSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));

        // lingkaran penuh anti-alias
        int cs = 128;
        Texture2D ctex = new Texture2D(cs, cs, TextureFormat.RGBA32, false);
        float half = cs / 2f;
        for (int y = 0; y < cs; y++)
            for (int x = 0; x < cs; x++)
            {
                float dx = x - half + 0.5f, dy = y - half + 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(half - d + 0.5f);
                ctex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        ctex.Apply();
        circleSprite = Sprite.Create(ctex, new Rect(0, 0, cs, cs), new Vector2(0.5f, 0.5f), 100f);

        // gradien vertikal latar
        Texture2D gtex = new Texture2D(4, 256, TextureFormat.RGBA32, false);
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255f;
            Color c = Color.Lerp(BgDeep, new Color(0.05f, 0.30f, 0.16f), t);
            for (int x = 0; x < 4; x++) gtex.SetPixel(x, y, c);
        }
        gtex.Apply();
        gradientSprite = Sprite.Create(gtex, new Rect(0, 0, 4, 256), new Vector2(0.5f, 0.5f), 100f);
    }

    // ================= data & save =================

    IEnumerator LoadLeagueThenMenu()
    {
        string overridePath = Path.Combine(Application.persistentDataPath, "liga.json");
        if (File.Exists(overridePath))
        {
            try { league = JsonUtility.FromJson<LeagueData>(File.ReadAllText(overridePath)); }
            catch { league = null; }
        }
        if (!ValidLeague(league))
        {
            string url = Path.Combine(Application.streamingAssetsPath, "liga.json");
            if (!url.Contains("://")) url = "file://" + url;
            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { league = JsonUtility.FromJson<LeagueData>(req.downloadHandler.text); }
                    catch { league = null; }
                }
            }
        }
        if (!ValidLeague(league)) league = null;
        ShowMenu();
    }

    bool ValidLeague(LeagueData l)
    {
        if (l == null || l.clubs == null || l.clubs.Count != 12) return false;
        if (l.players == null || l.players.Count < 11) return false;
        foreach (LeagueClub c in l.clubs)
            if (c == null || string.IsNullOrEmpty(c.name)) return false;
        foreach (PlayerData p in l.players)
            if (p == null || string.IsNullOrEmpty(p.name) || !ValidPos(p.pos)) return false;
        return true;
    }

    bool ValidPos(string pos)
    {
        return pos == "GK" || pos == "DF" || pos == "MF" || pos == "FW";
    }

    int WageFor(int rating) { return Mathf.Max(2, (rating - 55) / 2); }
    int ValueFor(int rating, int age)
    {
        int v = Mathf.Max(30, (rating - 52) * (rating - 52) / 2);
        if (age <= 23) v = v * 13 / 10;
        else if (age >= 31) v = v * 6 / 10;
        return v;
    }

    void NormalizePlayer(PlayerData p)
    {
        if (p == null) return;
        if (string.IsNullOrEmpty(p.name)) p.name = "Pemain";
        if (!ValidPos(p.pos)) p.pos = "MF";
        p.rating = Mathf.Clamp(p.rating, 40, 95);
        p.age = Mathf.Clamp(p.age, 15, 45);
        p.moral = p.moral <= 0 ? 70 : Mathf.Clamp(p.moral, 5, 100);
        p.fitness = p.fitness <= 0 ? 90 : Mathf.Clamp(p.fitness, 10, 100);
        p.injuredWeeks = Mathf.Clamp(p.injuredWeeks, 0, 8);
        p.goals = Mathf.Max(0, p.goals);
        if (p.wage <= 0) p.wage = WageFor(p.rating);
        if (p.value <= 0) p.value = ValueFor(p.rating, p.age);
        if (p.contractYears <= 0) p.contractYears = 2;
        if (p.club == null) p.club = "";
        p.assists = Mathf.Max(0, p.assists);
        p.yellow = Mathf.Clamp(p.yellow, 0, 20);
        p.red = Mathf.Max(0, p.red);
        p.suspended = Mathf.Clamp(p.suspended, 0, 5);
        p.allGoals = Mathf.Max(p.allGoals, p.goals);
        p.allAssists = Mathf.Max(p.allAssists, p.assists);
        p.ratingCount = Mathf.Max(0, p.ratingCount);
        if (p.ratingSum < 0f) p.ratingSum = 0f;
    }

    // Jaga semua invariant data: save lama/korup tidak boleh bikin crash.
    void NormalizeData()
    {
        if (data == null) data = NewGameData();
        data.funds = Mathf.Max(0, data.funds);
        data.week = Mathf.Clamp(data.week, 1, 11);
        data.season = Mathf.Max(1, data.season);
        bool formOk = false;
        foreach (string f in Formations) if (data.formation == f) formOk = true;
        if (!formOk) data.formation = "4-4-2";
        data.style = Mathf.Clamp(data.style, 0, 2);
        data.training = Mathf.Clamp(data.training, 0, 4);
        data.stadion = Mathf.Clamp(data.stadion, 1, 5);
        data.akademi = Mathf.Clamp(data.akademi, 1, 5);
        data.klinik = Mathf.Clamp(data.klinik, 1, 5);
        if (string.IsNullOrEmpty(data.sponsor)) data.sponsor = "Belum ada";
        data.sponsorIncome = Mathf.Max(0, data.sponsorIncome);
        if (data.news == null) data.news = "";
        data.boardTrust = Mathf.Clamp(data.boardTrust, 0, 100);
        data.boardTarget = Mathf.Clamp(data.boardTarget <= 0 ? 6 : data.boardTarget, 1, 12);
        if (data.players == null) data.players = new List<PlayerData>();
        data.players.RemoveAll(delegate (PlayerData p) { return p == null; });
        foreach (PlayerData p in data.players) NormalizePlayer(p);
        if (data.clubs == null) data.clubs = new List<ClubData>();
        data.clubs.RemoveAll(delegate (ClubData c) { return c == null; });
        foreach (ClubData c in data.clubs)
        {
            if (string.IsNullOrEmpty(c.name)) c.name = "Klub";
            c.strength = Mathf.Clamp(c.strength, 45, 92);
            c.played = Mathf.Max(0, c.played); c.won = Mathf.Max(0, c.won);
            c.drawn = Mathf.Max(0, c.drawn); c.lost = Mathf.Max(0, c.lost);
            c.gf = Mathf.Max(0, c.gf); c.ga = Mathf.Max(0, c.ga);
            c.points = Mathf.Max(0, c.points);
        }
        if (data.market == null) data.market = new List<PlayerData>();
        data.market.RemoveAll(delegate (PlayerData p) { return p == null; });
        foreach (PlayerData p in data.market) NormalizePlayer(p);
        if (data.scorers == null) data.scorers = new List<ScorerData>();
        data.scorers.RemoveAll(delegate (ScorerData s) { return s == null || string.IsNullOrEmpty(s.name); });
        if (data.resultsHistory == null) data.resultsHistory = new List<string>();
        data.resultsHistory.RemoveAll(delegate (string s) { return s == null; });
        while (data.resultsHistory.Count > 90) data.resultsHistory.RemoveAt(0);
        // v0.3.0
        if (data.penTaker == null) data.penTaker = "";
        if (data.fkTaker == null) data.fkTaker = "";
        if (data.cornerTaker == null) data.cornerTaker = "";
        data.cupRound = Mathf.Clamp(data.cupRound, 0, 4);
        if (data.cupPairs == null) data.cupPairs = new List<string>();
        if (data.cupBye == null) data.cupBye = new List<int>();
        if (data.cupHistory == null) data.cupHistory = new List<string>();
        data.cupPairs.RemoveAll(delegate (string x) { return string.IsNullOrEmpty(x); });
        data.cupHistory.RemoveAll(delegate (string x) { return x == null; });
        while (data.cupHistory.Count > 60) data.cupHistory.RemoveAt(0);
        if (data.cupWinner == null) data.cupWinner = "";
        if (data.cupOpponent < -1 || data.cupOpponent >= data.clubs.Count) data.cupOpponent = -1;
        if (data.cupRound >= 4) { data.cupPending = false; data.cupAlive = false; }
        data.reputation = Mathf.Clamp(data.reputation <= 0 ? 50 : data.reputation, 0, 100);
        data.trophies = Mathf.Max(0, data.trophies);
        if (data.careerHistory == null) data.careerHistory = new List<string>();
        if (data.seasonRecords == null) data.seasonRecords = new List<SeasonRecord>();
        if (data.allTimeScorers == null) data.allTimeScorers = new List<ScorerData>();
        if (data.trophyCabinet == null) data.trophyCabinet = new List<string>();
        data.careerHistory.RemoveAll(delegate (string x) { return x == null; });
        data.trophyCabinet.RemoveAll(delegate (string x) { return x == null; });
        data.seasonRecords.RemoveAll(delegate (SeasonRecord x) { return x == null; });
        data.allTimeScorers.RemoveAll(delegate (ScorerData x) { return x == null || string.IsNullOrEmpty(x.name); });
        if (data.pendingOfferClub < -1 || data.pendingOfferClub >= data.clubs.Count) data.pendingOfferClub = -1;
        data.pendingOfferFunds = Mathf.Max(0, data.pendingOfferFunds);
        data.pendingOfferTarget = Mathf.Clamp(data.pendingOfferTarget <= 0 ? 6 : data.pendingOfferTarget, 1, 12);
        data.loanBalance = Mathf.Clamp(data.loanBalance, 0, 5000);
        data.loanWeekly = data.loanBalance <= 0 ? 0 : Mathf.Clamp(data.loanWeekly, 10, 1000);
        if (data.saveVersion < 3) data.saveVersion = 3;
    }

    SaveData NewGameData()
    {
        SaveData d = new SaveData();
        d.funds = 500;
        d.week = 1;
        d.season = 1;
        d.formation = "4-4-2";
        d.style = 1;
        d.training = 3;
        d.boardTrust = 60;
        d.boardTarget = 6;
        d.news = "Selamat datang, Bos! Direksi menargetkan finis 6 besar musim ini.";
        if (league != null)
        {
            foreach (PlayerData p in league.players)
            {
                PlayerData copy = new PlayerData();
                copy.name = p.name; copy.pos = p.pos; copy.rating = p.rating;
                copy.age = p.age; copy.moral = p.moral > 0 ? p.moral : 70;
                d.players.Add(copy);
            }
            foreach (LeagueClub c in league.clubs)
                AddClub(d, c.name, c.strength, c.r, c.g, c.b);
        }
        else
        {
            string[] names =
            {
                "Raka Pradana", "Dimas Saputra", "Fajar Nugroho", "Bima Aditya",
                "Rizky Ramadhan", "Agus Salim", "Yoga Pratama", "Ilham Akbar",
                "Dedi Kurniawan", "Eko Purnomo", "Fikri Hidayat", "Galih Permana",
                "Hendra Wijaya", "Irfan Maulana", "Joko Santoso", "Kevin Ardian",
                "Lukman Hakim", "Made Wirawan"
            };
            string[] poss =
            {
                "GK", "GK", "DF", "DF", "DF", "DF", "DF", "DF",
                "MF", "MF", "MF", "MF", "MF", "MF", "FW", "FW", "FW", "FW"
            };
            int[] ratings = { 72, 66, 70, 69, 71, 67, 65, 64, 73, 70, 68, 67, 65, 63, 76, 72, 69, 66 };
            for (int i = 0; i < names.Length; i++)
            {
                PlayerData p = new PlayerData();
                p.name = names[i]; p.pos = poss[i]; p.rating = ratings[i];
                p.age = 19 + (i * 3) % 15; p.moral = 70;
                d.players.Add(p);
            }
            AddClub(d, "Garuda Nusantara", 70, 0.85f, 0.15f, 0.15f);
            AddClub(d, "Elang Timur", 74, 0.15f, 0.35f, 0.85f);
            AddClub(d, "Macan Kemayoran", 78, 0.95f, 0.55f, 0.10f);
            AddClub(d, "Banteng Merah", 72, 0.60f, 0.05f, 0.05f);
            AddClub(d, "Kuda Hitam", 68, 0.15f, 0.15f, 0.18f);
            AddClub(d, "Singa Utara", 75, 0.95f, 0.80f, 0.20f);
            AddClub(d, "Harimau Selatan", 71, 0.10f, 0.55f, 0.45f);
            AddClub(d, "Rajawali FC", 69, 0.45f, 0.20f, 0.70f);
            AddClub(d, "Badak Biru", 73, 0.10f, 0.60f, 0.85f);
            AddClub(d, "Komodo United", 67, 0.35f, 0.65f, 0.20f);
            AddClub(d, "Cendrawasih SC", 66, 0.90f, 0.35f, 0.60f);
            AddClub(d, "Anoa City", 64, 0.55f, 0.40f, 0.25f);
        }
        d.careerHistory.Add("Musim 1: mulai karier di " + (d.clubs.Count > 0 ? d.clubs[0].name : "klub"));
        SaveData keep = data;
        data = d;
        NormalizeData();
        InitCup();
        EnsureTakers();
        GenerateMarket();
        SaveData result = data;
        data = keep;
        return result;
    }

    void AddClub(SaveData d, string name, int strength, float r, float g, float b)
    {
        ClubData c = new ClubData();
        c.name = name; c.strength = strength; c.r = r; c.g = g; c.b = b;
        d.clubs.Add(c);
    }

    void Save()
    {
        if (data == null) return;
        NormalizeData();
        try { File.WriteAllText(savePath, JsonUtility.ToJson(data)); }
        catch (Exception e) { Debug.LogWarning("Save gagal: " + e.Message); }
    }

    bool HasSave() { return File.Exists(savePath); }

    bool Load()
    {
        try
        {
            if (!HasSave()) return false;
            SaveData loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            if (loaded == null || loaded.clubs == null || loaded.clubs.Count != 12
                || loaded.players == null || loaded.players.Count < 11)
                return false;
            data = loaded;
            if (data.saveVersion < 2) // save v0.1.0: field baru diberi default
            {
                data.training = 3;
                data.boardTrust = 60;
                data.boardTarget = 6;
                data.saveVersion = 2;
            }
            NormalizeData();
            if (data.cupPairs.Count == 0 && data.cupRound < 4 && string.IsNullOrEmpty(data.cupWinner))
                InitCup();
            EnsureTakers();
            if (data.market.Count == 0) GenerateMarket();
            lastMatchSummary = "";
            return true;
        }
        catch { return false; }
    }

    // Jadwal satu putaran 12 klub (circle method), 11 pekan.
    List<int[]> FixturesForWeek(int week)
    {
        week = Mathf.Clamp(week, 1, 11);
        int n = 12;
        List<int> ring = new List<int>();
        for (int i = 0; i < n; i++) ring.Add(i);
        for (int w = 1; w < week; w++)
        {
            int last = ring[n - 1];
            ring.RemoveAt(n - 1);
            ring.Insert(1, last);
        }
        List<int[]> pairs = new List<int[]>();
        for (int i = 0; i < n / 2; i++)
            pairs.Add(new int[] { ring[i], ring[n - 1 - i] });
        return pairs;
    }

    int OpponentThisWeek()
    {
        foreach (int[] pair in FixturesForWeek(data.week))
        {
            if (pair[0] == 0) return pair[1];
            if (pair[1] == 0) return pair[0];
        }
        return 1;
    }

    int OurPosition()
    {
        List<int> order = TableOrder();
        int idx = order.IndexOf(0);
        return idx < 0 ? data.clubs.Count : idx + 1;
    }

    List<int> TableOrder()
    {
        List<int> order = new List<int>();
        for (int i = 0; i < data.clubs.Count; i++) order.Add(i);
        order.Sort(delegate (int a, int b)
        {
            ClubData ca = data.clubs[a], cb = data.clubs[b];
            if (ca.points != cb.points) return cb.points.CompareTo(ca.points);
            int da = ca.gf - ca.ga, db = cb.gf - cb.ga;
            if (da != db) return db.CompareTo(da);
            if (ca.gf != cb.gf) return cb.gf.CompareTo(ca.gf);
            return string.Compare(ca.name, cb.name, StringComparison.Ordinal);
        });
        return order;
    }

    // Kebutuhan posisi per formasi: GK, DF, MF, FW
    int[] FormationNeeds(string formation)
    {
        if (formation == "4-3-3") return new int[] { 1, 4, 3, 3 };
        if (formation == "3-5-2") return new int[] { 1, 3, 5, 2 };
        if (formation == "5-3-2") return new int[] { 1, 5, 3, 2 };
        return new int[] { 1, 4, 4, 2 };
    }

    float PlayerForm(PlayerData p)
    {
        return p.rating + (p.moral - 70) * 0.04f + (p.fitness - 85) * 0.05f;
    }

    // 11 pemain inti: terbaik per posisi, cedera dilewati; bila kurang,
    // posisi lain mengisi (darurat) supaya laga selalu bisa jalan.
    List<PlayerData> StartingXI() { return StartingXIFor(data.formation); }

    List<PlayerData> StartingXIFor(string formation)
    {
        List<PlayerData> xi = new List<PlayerData>();
        int[] needs = FormationNeeds(formation);
        string[] poss = { "GK", "DF", "MF", "FW" };
        for (int k = 0; k < 4; k++)
        {
            List<PlayerData> pool = new List<PlayerData>();
            foreach (PlayerData p in data.players)
                if (p.pos == poss[k] && p.injuredWeeks <= 0 && p.suspended <= 0) pool.Add(p);
            pool.Sort(delegate (PlayerData a, PlayerData b)
            { return PlayerForm(b).CompareTo(PlayerForm(a)); });
            for (int i = 0; i < needs[k] && i < pool.Count; i++) xi.Add(pool[i]);
        }
        if (xi.Count < 11)
        {
            List<PlayerData> rest = new List<PlayerData>();
            foreach (PlayerData p in data.players)
                if (!xi.Contains(p) && p.injuredWeeks <= 0 && p.suspended <= 0) rest.Add(p);
            rest.Sort(delegate (PlayerData a, PlayerData b)
            { return PlayerForm(b).CompareTo(PlayerForm(a)); });
            foreach (PlayerData p in rest)
            {
                if (xi.Count >= 11) break;
                xi.Add(p);
            }
        }
        if (xi.Count < 11) // semua cedera: pakai siapa pun yang ada
            foreach (PlayerData p in data.players)
            {
                if (xi.Count >= 11) break;
                if (!xi.Contains(p)) xi.Add(p);
            }
        return xi;
    }

    float TeamStrength()
    {
        List<PlayerData> xi = StartingXI();
        if (xi.Count == 0) return 60f;
        float sum = 0f;
        foreach (PlayerData p in xi) sum += PlayerForm(p);
        float s = sum / xi.Count + (data.akademi - 1) * 0.7f;
        if (data.training == 3) s += 1.2f;       // taktik
        if (data.training == 2) s += 0.5f;       // fisik
        return s;
    }

    int CountPos(string pos)
    {
        int n = 0;
        foreach (PlayerData p in data.players) if (p.pos == pos) n++;
        return n;
    }

    string FundsText()
    {
        if (data.funds >= 1000) return "Rp " + (data.funds / 1000f).ToString("0.00") + " M";
        return "Rp " + data.funds + " jt";
    }

    string MoneyText(int jt)
    {
        if (jt >= 1000) return "Rp " + (jt / 1000f).ToString("0.00") + " M";
        return "Rp " + jt + " jt";
    }

    // Atribut turunan rating+posisi+umur, konsisten per pemain (hash nama).
    int Attr(PlayerData p, int kind)
    {
        int h = 0;
        foreach (char ch in p.name) h = h * 31 + ch;
        int jitter = ((h >> (kind * 3)) & 7) - 3;
        int v = p.rating + jitter;
        if (kind == 0) v += p.pos == "FW" ? 6 : p.pos == "GK" ? -18 : p.age >= 31 ? -6 : 2;   // kecepatan
        if (kind == 1) v += p.pos == "FW" ? 7 : p.pos == "MF" ? 0 : p.pos == "DF" ? -10 : -25; // tembakan
        if (kind == 2) v += p.pos == "MF" ? 7 : p.pos == "GK" ? -8 : 0;                        // umpan
        if (kind == 3) v += p.pos == "DF" ? 7 : p.pos == "GK" ? 5 : p.pos == "FW" ? -12 : -2;  // bertahan
        if (kind == 4) v += p.age >= 28 ? 3 : p.age <= 20 ? -3 : 1;                             // fisik
        if (kind == 5) v += p.age >= 29 ? 6 : p.age <= 20 ? -5 : 1;                             // mental
        return Mathf.Clamp(v, 25, 97);
    }


    // ================= v0.3.0: piala, eksekutor, asisten, pinjaman =================

    string CupRoundName(int r)
    {
        return r == 0 ? "Babak Awal" : r == 1 ? "Perempat Final" :
               r == 2 ? "Semifinal" : r == 3 ? "FINAL" : "Selesai";
    }

    // Bracket 12 klub: 4 terkuat bye, 8 lainnya main babak awal.
    void InitCup()
    {
        if (data == null || data.clubs.Count != 12) return;
        List<int> seed = new List<int>();
        for (int i = 0; i < 12; i++) seed.Add(i);
        seed.Sort(delegate (int a, int b)
        { return data.clubs[b].strength.CompareTo(data.clubs[a].strength); });
        data.cupRound = 0;
        data.cupAlive = true;
        data.cupWinner = "";
        data.cupBye = new List<int> { seed[0], seed[1], seed[2], seed[3] };
        data.cupPairs = new List<string>
        {
            seed[4] + "-" + seed[11], seed[5] + "-" + seed[10],
            seed[6] + "-" + seed[9], seed[7] + "-" + seed[8]
        };
        RefreshCupPending();
    }

    bool ParsePair(string pair, out int a, out int b)
    {
        a = -1; b = -1;
        if (string.IsNullOrEmpty(pair)) return false;
        string[] parts = pair.Split('-');
        return parts.Length == 2 && int.TryParse(parts[0], out a) &&
               int.TryParse(parts[1], out b) &&
               a >= 0 && a < data.clubs.Count && b >= 0 && b < data.clubs.Count && a != b;
    }

    void RefreshCupPending()
    {
        data.cupPending = false;
        data.cupOpponent = -1;
        if (!data.cupAlive || data.cupRound >= 4) return;
        foreach (string pair in data.cupPairs)
        {
            int a, b;
            if (!ParsePair(pair, out a, out b)) continue;
            if (a == 0) { data.cupOpponent = b; data.cupPending = true; }
            if (b == 0) { data.cupOpponent = a; data.cupPending = true; }
        }
    }

    // Piala tersisip antar-pekan: jatuh tempo sesudah pekan 2/5/8/10.
    bool CupDueNow()
    {
        if (data.cupRound >= 4) return false;
        int dueWeek = data.cupRound == 0 ? 3 : data.cupRound == 1 ? 6 :
                      data.cupRound == 2 ? 9 : 11;
        return data.week >= dueWeek;
    }

    int SimCupWinner(int a, int b)
    {
        int ga = SimGoals(data.clubs[a].strength + 1f, data.clubs[b].strength);
        int gb = SimGoals(data.clubs[b].strength, data.clubs[a].strength + 1f);
        data.cupHistory.Add(CupRoundName(data.cupRound) + ": " + data.clubs[a].name +
            " " + ga + "-" + gb + " " + data.clubs[b].name +
            (ga == gb ? " (adu penalti)" : ""));
        if (ga != gb) return ga > gb ? a : b;
        return rng.NextDouble() < 0.5 ? a : b;
    }

    // Selesaikan babak piala: ourWinner = hasil laga kita (-1 bila kita bye/gugur).
    void AdvanceCup(int ourWinner)
    {
        List<int> winners = new List<int>();
        foreach (string pair in data.cupPairs)
        {
            int a, b;
            if (!ParsePair(pair, out a, out b)) continue;
            if (a == 0 || b == 0)
            {
                if (ourWinner >= 0) winners.Add(ourWinner);
                else winners.Add(SimCupWinner(a, b));
            }
            else winners.Add(SimCupWinner(a, b));
        }
        if (data.cupRound == 0) winners.AddRange(data.cupBye);
        data.cupBye.Clear();
        if (data.cupRound >= 3 || winners.Count <= 1)
        {
            int champ = winners.Count > 0 ? winners[0] : 0;
            data.cupWinner = data.clubs[champ].name;
            data.cupRound = 4;
            data.cupPairs.Clear();
            data.cupAlive = false;
            data.cupPending = false;
            data.cupOpponent = -1;
            if (champ == 0)
            {
                data.trophies++;
                data.trophyCabinet.Add("Piala Nusantara Musim " + data.season);
                data.funds += 400;
                data.reputation = Mathf.Clamp(data.reputation + 8, 0, 100);
                data.news = "JUARA PIALA NUSANTARA! Trofi + hadiah Rp 400 jt untuk " +
                            data.clubs[0].name + "!";
            }
            else data.news = "Piala Nusantara dimenangkan " + data.cupWinner + ".";
            return;
        }
        // babak berikut: pasangan unggulan vs terlemah
        winners.Sort(delegate (int a, int b)
        { return data.clubs[b].strength.CompareTo(data.clubs[a].strength); });
        data.cupPairs = new List<string>();
        for (int i = 0; i < winners.Count / 2; i++)
            data.cupPairs.Add(winners[i] + "-" + winners[winners.Count - 1 - i]);
        data.cupRound++;
        data.cupAlive = winners.Contains(0);
        RefreshCupPending();
    }

    // Bila piala jatuh tempo tapi kita bye/gugur: simulasikan babak itu.
    void MaybeAutoCup()
    {
        int guard = 0;
        while (data.cupRound < 4 && CupDueNow() && !data.cupPending && guard++ < 5)
            AdvanceCup(-1);
    }

    PlayerData FindPlayer(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (PlayerData p in data.players) if (p.name == name) return p;
        return null;
    }

    PlayerData BestTaker(int kind) // 0 penalti 1 tendangan bebas 2 corner
    {
        PlayerData best = null; float bestScore = -1f;
        foreach (PlayerData p in data.players)
        {
            if (p.pos == "GK" || p.injuredWeeks > 0 || p.suspended > 0) continue;
            float sc = kind == 0 ? Attr(p, 1) + Attr(p, 5) * 0.5f
                     : kind == 1 ? Attr(p, 1) * 0.6f + Attr(p, 2) * 0.6f
                     : Attr(p, 2) + Attr(p, 0) * 0.3f;
            if (sc > bestScore) { bestScore = sc; best = p; }
        }
        return best;
    }

    void EnsureTakers()
    {
        if (data == null || data.players.Count == 0) return;
        if (FindPlayer(data.penTaker) == null) { PlayerData b = BestTaker(0); data.penTaker = b != null ? b.name : ""; }
        if (FindPlayer(data.fkTaker) == null) { PlayerData b = BestTaker(1); data.fkTaker = b != null ? b.name : ""; }
        if (FindPlayer(data.cornerTaker) == null) { PlayerData b = BestTaker(2); data.cornerTaker = b != null ? b.name : ""; }
    }

    PlayerData TakerFor(int kind)
    {
        EnsureTakers();
        PlayerData p = FindPlayer(kind == 0 ? data.penTaker : kind == 1 ? data.fkTaker : data.cornerTaker);
        if (p != null && matchXI.Contains(p)) return p;
        PlayerData best = null;
        foreach (PlayerData q in matchXI)
            if (q.pos != "GK" && (best == null || Attr(q, 1) + Attr(q, 2) > Attr(best, 1) + Attr(best, 2))) best = q;
        return best;
    }

    float XIStrength(List<PlayerData> xi)
    {
        if (xi.Count == 0) return 0f;
        float sum = 0f;
        foreach (PlayerData p in xi) sum += PlayerForm(p);
        return sum / xi.Count;
    }

    string AssistantPick()
    {
        int opp = data.cupPending && CupDueNow() ? data.cupOpponent : OpponentThisWeek();
        int oppStr = opp >= 0 && opp < data.clubs.Count ? data.clubs[opp].strength : 70;
        string bestForm = data.formation; float bestScore = -999f;
        foreach (string f in Formations)
        {
            float sc = XIStrength(StartingXIFor(f));
            if (oppStr >= 75 && (f == "5-3-2" || f == "3-5-2")) sc += 1.2f;
            if (oppStr <= 67 && f == "4-3-3") sc += 1.2f;
            if (sc > bestScore) { bestScore = sc; bestForm = f; }
        }
        data.formation = bestForm;
        float ours = XIStrength(StartingXI());
        data.style = ours >= oppStr + 3 ? 2 : ours <= oppStr - 4 ? 0 : 1;
        EnsureTakers();
        Save();
        return "Asisten: " + bestForm + " • " + StyleNames[data.style] +
               " vs " + (opp >= 0 ? data.clubs[opp].name : "lawan") +
               " (kuat " + oppStr + "). XI terbaik dipilih, cedera/skorsing dilewati.";
    }

    int LoanLimit()
    {
        return Mathf.Max(0, data.stadion * 300 + data.reputation * 5 - data.loanBalance);
    }

    // Cicilan + bunga tiap pekan; gagal bayar = kepercayaan turun.
    int PayLoanWeekly()
    {
        if (data.loanBalance <= 0) return 0;
        int interest = Mathf.Max(1, data.loanBalance * 2 / 100);
        data.loanBalance += interest;
        int due = Mathf.Min(data.loanBalance, Mathf.Max(data.loanWeekly, 20));
        int paid = Mathf.Min(due, data.funds);
        data.funds -= paid;
        data.loanBalance -= paid;
        if (paid < due)
        {
            data.boardTrust = Mathf.Clamp(data.boardTrust - 5, 0, 100);
            data.news = "Cicilan pinjaman tak terbayar penuh! Direksi kecewa. Sisa utang " +
                        MoneyText(data.loanBalance) + ".";
        }
        if (data.loanBalance <= 0) { data.loanBalance = 0; data.loanWeekly = 0; }
        return paid;
    }

    // ================= UI helpers =================

    void BuildCanvas()
    {
        GameObject go = new GameObject("Canvas");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        uiRoot = go.GetComponent<RectTransform>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    void ClearUI()
    {
        for (int i = uiRoot.childCount - 1; i >= 0; i--)
            Destroy(uiRoot.GetChild(i).gameObject);
        fadeOverlay = Panel(uiRoot, 0f, 0f, 1f, 1f, new Color(0.01f, 0.07f, 0.04f, 0.85f), false);
        fadeOverlay.raycastTarget = false;
        fadeTimer = 0.30f;
    }

    // Layar non-markas: diorama dimatikan + latar gradien opak penuh.
    void OpaqueScreen()
    {
        if (dioramaRoot != null) dioramaRoot.SetActive(false);
        if (matchRoot != null) matchRoot.SetActive(false);
        ClearUI();
        BgFull();
    }

    void BgFull()
    {
        RectTransform rt = MakeRect(uiRoot, 0f, 0f, 1f, 1f);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = gradientSprite;
        img.color = Putih;
        img.raycastTarget = false;
    }

    RectTransform MakeRect(Transform parent, float x0, float y0, float x1, float y1)
    {
        GameObject go = new GameObject("UI");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    Image Panel(Transform parent, float x0, float y0, float x1, float y1, Color color, bool rounded)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (rounded && roundedSprite != null)
        {
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
        }
        img.raycastTarget = false;
        return img;
    }

    Image CardPanel(Transform parent, float x0, float y0, float x1, float y1, Color color)
    {
        return Panel(parent, x0, y0, x1, y1, color, true);
    }

    Text Label(Transform parent, string text, float x0, float y0, float x1, float y1,
               int size, Color color, TextAnchor align, bool bold)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = Mathf.Max(32, size);
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        t.lineSpacing = 1.05f;
        return t;
    }

    Button MakeButton(Transform parent, string text, float x0, float y0, float x1, float y1,
                      Color bg, Color fg, int size, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = bg;
        if (roundedSprite != null)
        {
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
        }
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = bg;
        cb.highlightedColor = Color.Lerp(bg, Putih, 0.18f);
        cb.pressedColor = Color.Lerp(bg, Color.black, 0.25f);
        cb.selectedColor = bg;
        cb.disabledColor = AbuNonaktif;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        Label(rt, text, 0.02f, 0f, 0.98f, 1f, size, fg, TextAnchor.MiddleCenter, true);
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    void Header(string title, UnityEngine.Events.UnityAction back)
    {
        Panel(uiRoot, 0f, 0.925f, 1f, 1f, HijauGelap, false);
        Panel(uiRoot, 0f, 0.921f, 1f, 0.925f, Emas, false);
        Label(uiRoot, title, 0.19f, 0.925f, 0.98f, 1f, 54, Putih, TextAnchor.MiddleLeft, true);
        if (back != null)
            MakeButton(uiRoot, "‹", 0.02f, 0.933f, 0.16f, 0.993f, Hijau, Putih, 64, back);
    }

    // Daftar scroll vertikal; kembalikan content untuk diisi baris.
    RectTransform ScrollList(float x0, float y0, float x1, float y1)
    {
        RectTransform view = MakeRect(uiRoot, x0, y0, x1, y1);
        Image viewImg = view.gameObject.AddComponent<Image>();
        viewImg.color = BgPanel;
        if (roundedSprite != null)
        {
            viewImg.sprite = roundedSprite;
            viewImg.type = Image.Type.Sliced;
        }
        view.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 45f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.12f;

        RectTransform content = MakeRect(view, 0f, 0f, 1f, 1f);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = view;
        scroll.content = content;
        return content;
    }

    RectTransform ScrollRow(RectTransform content, float height, Color bg,
                            UnityEngine.Events.UnityAction onClick)
    {
        GameObject row = new GameObject("Row");
        row.transform.SetParent(content, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, height);
        Image img = row.AddComponent<Image>();
        img.color = bg;
        if (roundedSprite != null)
        {
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
        }
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        if (onClick != null)
        {
            Button btn = row.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = bg;
            cb.highlightedColor = Color.Lerp(bg, Putih, 0.15f);
            cb.pressedColor = Color.Lerp(bg, Color.black, 0.2f);
            cb.selectedColor = bg;
            cb.disabledColor = AbuNonaktif;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);
        }
        return rt;
    }

    Color PosColor(string pos)
    {
        if (pos == "GK") return Emas;
        if (pos == "DF") return new Color(0.45f, 0.78f, 1f);
        if (pos == "MF") return new Color(0.55f, 0.97f, 0.62f);
        return new Color(1f, 0.62f, 0.45f);
    }

    // Lencana lingkaran posisi + inisial
    void AvatarBadge(Transform parent, PlayerData p, float x0, float y0, float x1, float y1)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = circleSprite;
        img.color = PosColor(p.pos);
        img.raycastTarget = false;
        img.preserveAspect = true;
        Label(rt, p.pos, 0f, 0f, 1f, 1f, 36, HijauGelap, TextAnchor.MiddleCenter, true);
    }

    void BarMeter(Transform parent, float x0, float y0, float x1, float y1, float frac, Color fill)
    {
        CardPanel(parent, x0, y0, x1, y1, new Color(0.02f, 0.10f, 0.06f));
        float fx = x0 + (x1 - x0) * Mathf.Clamp01(frac);
        if (fx > x0 + 0.004f) CardPanel(parent, x0, y0, fx, y1, fill);
    }

    // ================= menu utama =================

    void ShowMenu()
    {
        screen = "menu";
        matchRunning = false;
        if (dioramaRoot != null) dioramaRoot.SetActive(true);
        if (matchRoot != null) matchRoot.SetActive(false);

        ClearUI();
        // panel atas opak: judul
        Panel(uiRoot, 0f, 0.74f, 1f, 1f, BgPanel, false);
        Panel(uiRoot, 0f, 0.736f, 1f, 0.74f, Emas, false);
        Label(uiRoot, "BOS KLUB", 0.05f, 0.875f, 0.95f, 0.99f, 128, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Bos Tim Bola", 0.05f, 0.805f, 0.95f, 0.875f, 62, Putih, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Bangun klubmu dari divisi bawah jadi juara!",
            0.06f, 0.745f, 0.94f, 0.805f, 40, TeksLembut, TextAnchor.MiddleCenter, false);
        // tengah: diorama stadion terlihat rapi di antara dua panel
        // panel bawah opak: tombol
        Panel(uiRoot, 0f, 0f, 1f, 0.30f, BgPanel, false);
        Panel(uiRoot, 0f, 0.30f, 1f, 0.304f, Emas, false);
        bool hasSave = HasSave();
        Button lanjut = MakeButton(uiRoot, "LANJUT", 0.12f, 0.185f, 0.88f, 0.265f,
            hasSave ? Emas : AbuNonaktif, hasSave ? HijauGelap : Putih, 58,
            delegate { if (Load()) ShowMarkas(); else ShowMenu(); });
        lanjut.interactable = hasSave;
        MakeButton(uiRoot, "MAIN BARU", 0.12f, 0.085f, 0.88f, 0.165f, Hijau, Putih, 58,
            delegate { ConfirmNewGame(); });
        Label(uiRoot, "v0.3.0", 0.05f, 0.012f, 0.95f, 0.07f, 36, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    void ConfirmNewGame()
    {
        if (!HasSave())
        {
            data = NewGameData();
            lastMatchSummary = "";
            Save();
            ShowMarkas();
            return;
        }
        OpaqueScreen();
        CardPanel(uiRoot, 0.07f, 0.33f, 0.93f, 0.67f, Card);
        Label(uiRoot, "Mulai baru?", 0.12f, 0.565f, 0.88f, 0.65f, 68, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Save lama akan dihapus.", 0.12f, 0.49f, 0.88f, 0.56f, 44, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "YA, MULAI BARU", 0.14f, 0.405f, 0.86f, 0.475f, Merah, Putih, 46,
            delegate { data = NewGameData(); lastMatchSummary = ""; Save(); ShowMarkas(); });
        MakeButton(uiRoot, "BATAL", 0.14f, 0.345f, 0.86f, 0.395f, Hijau, Putih, 46,
            delegate { ShowMenu(); });
    }

    // ================= markas =================

    void ShowMarkas()
    {
        if (data == null) { ShowMenu(); return; }
        screen = "markas";
        matchRunning = false;
        if (dioramaRoot != null) dioramaRoot.SetActive(true);
        if (matchRoot != null) matchRoot.SetActive(false);

        ClearUI();
        Panel(uiRoot, 0f, 0.885f, 1f, 1f, BgPanel, false);
        Panel(uiRoot, 0f, 0.881f, 1f, 0.885f, Emas, false);
        ClubData us = data.clubs[0];
        RectTransform crest = MakeRect(uiRoot, 0.03f, 0.935f, 0.115f, 0.99f);
        Image crestImg = crest.gameObject.AddComponent<Image>();
        crestImg.sprite = circleSprite;
        crestImg.color = new Color(us.r, us.g, us.b);
        crestImg.raycastTarget = false;
        crestImg.preserveAspect = true;
        Label(uiRoot, us.name, 0.13f, 0.94f, 0.66f, 1f, 52, Emas, TextAnchor.MiddleLeft, true);
        Label(uiRoot, FundsText(), 0.64f, 0.94f, 0.97f, 1f, 46, Putih, TextAnchor.MiddleRight, true);
        Label(uiRoot, "Musim " + data.season + "  •  Pekan " + data.week + "/11  •  Posisi " +
            OurPosition() + "  •  Direksi " + data.boardTrust + "%  •  Reputasi " + data.reputation,
            0.04f, 0.885f, 0.97f, 0.94f, 38, TeksLembut, TextAnchor.MiddleLeft, false);

        Panel(uiRoot, 0f, 0f, 1f, 0.50f, BgPanel, false);
        Panel(uiRoot, 0f, 0.50f, 1f, 0.504f, Emas, false);
        int opp = OpponentThisWeek();
        string info = "";
        if (lastMatchSummary.Length > 0) info += lastMatchSummary + "\n";
        MaybeAutoCup();
        bool cupNow = data.cupPending && CupDueNow();
        info += cupNow
            ? "PIALA " + CupRoundName(data.cupRound) + ": vs " + data.clubs[data.cupOpponent].name +
              " (kuat " + data.clubs[data.cupOpponent].strength + ")"
            : "Berikutnya: vs " + data.clubs[opp].name + " (kuat " + data.clubs[opp].strength +
              ")  •  Latihan: " + TrainingNames[data.training];
        if (data.loanBalance > 0)
            info += "\nUtang bank " + MoneyText(data.loanBalance) + " • cicilan " +
                    MoneyText(data.loanWeekly) + "/pekan";
        Label(uiRoot, info, 0.04f, 0.425f, 0.96f, 0.498f, 38, Putih, TextAnchor.MiddleCenter, false);

        string[,] grid =
        {
            { "SKUAD", "FORMASI", "LATIHAN" },
            { "KLASEMEN", "TRANSFER", "JADWAL" },
            { "FASILITAS", "SPONSOR", "BERITA" },
            { "PIALA", "RIWAYAT", "KARIER" }
        };
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
            {
                string label = grid[r, c];
                float x0 = 0.03f + c * 0.325f;
                float y1 = 0.418f - r * 0.076f;
                MakeButton(uiRoot, label, x0, y1 - 0.067f, x0 + 0.305f, y1, Hijau, Putih, 40,
                    delegate { OpenMarkasMenu(label); });
            }
        MakeButton(uiRoot, cupNow ? "MAIN PIALA" : "MAIN LAGA",
            0.03f, 0.012f, 0.97f, 0.102f, Emas, HijauGelap, 58,
            delegate { StartMatch(); });
    }

    void OpenMarkasMenu(string label)
    {
        if (label == "SKUAD") ShowSquad();
        else if (label == "FORMASI") ShowFormation();
        else if (label == "LATIHAN") ShowTraining();
        else if (label == "KLASEMEN") ShowTable(false);
        else if (label == "TRANSFER") ShowTransfer(false);
        else if (label == "JADWAL") ShowSchedule();
        else if (label == "FASILITAS") ShowFacilities();
        else if (label == "SPONSOR") ShowSponsor();
        else if (label == "PIALA") ShowCup();
        else if (label == "RIWAYAT") ShowHistory();
        else if (label == "KARIER") ShowCareer();
        else ShowNews();
    }

    // ================= skuad & profil =================

    void ShowSquad()
    {
        screen = "squad";
        OpaqueScreen();
        Header("SKUAD", delegate { ShowMarkas(); });
        List<PlayerData> xi = StartingXI();
        int injured = 0;
        foreach (PlayerData p in data.players) if (p.injuredWeeks > 0) injured++;
        Label(uiRoot, "Kekuatan tim " + Mathf.RoundToInt(TeamStrength()) + "  •  " +
            data.players.Count + " pemain" + (injured > 0 ? "  •  " + injured + " cedera" : "") +
            "  •  ketuk pemain untuk profil",
            0.04f, 0.868f, 0.96f, 0.92f, 38, Emas, TextAnchor.MiddleCenter, true);

        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.862f);
        List<PlayerData> sorted = new List<PlayerData>(data.players);
        sorted.Sort(delegate (PlayerData a, PlayerData b)
        {
            int pa = PosOrder(a.pos), pb = PosOrder(b.pos);
            if (pa != pb) return pa.CompareTo(pb);
            return b.rating.CompareTo(a.rating);
        });
        foreach (PlayerData p in sorted)
        {
            PlayerData player = p;
            bool inXI = xi.Contains(p);
            RectTransform row = ScrollRow(content, 118f, inXI ? Card : CardAlt,
                delegate { ShowPlayerProfile(player, delegate { ShowSquad(); }); });
            if (inXI) Panel(row, 0f, 0f, 0.012f, 1f, Emas, false);
            AvatarBadge(row, p, 0.025f, 0.16f, 0.135f, 0.84f);
            string status = p.injuredWeeks > 0 ? "CEDERA " + p.injuredWeeks + " pekan"
                : p.suspended > 0 ? "SKORSING " + p.suspended + " laga"
                : inXI ? "INTI" : "Cadangan";
            Label(row, p.name, 0.155f, 0.50f, 0.76f, 0.97f, 44, Putih, TextAnchor.MiddleLeft, true);
            Label(row, "Umur " + p.age + "  •  Moral " + p.moral + "  •  Bugar " + p.fitness +
                "  •  " + status,
                0.155f, 0.05f, 0.80f, 0.50f, 35,
                p.injuredWeeks > 0 ? new Color(1f, 0.55f, 0.45f) : TeksLembut,
                TextAnchor.MiddleLeft, false);
            Label(row, p.rating.ToString(), 0.80f, 0f, 0.985f, 1f, 66, Emas, TextAnchor.MiddleCenter, true);
        }
    }

    int PosOrder(string pos)
    {
        if (pos == "GK") return 0;
        if (pos == "DF") return 1;
        if (pos == "MF") return 2;
        return 3;
    }

    void ShowPlayerProfile(PlayerData p, UnityEngine.Events.UnityAction back)
    {
        screen = "profile";
        OpaqueScreen();
        Header("PROFIL PEMAIN", back);
        CardPanel(uiRoot, 0.04f, 0.755f, 0.96f, 0.91f, Card);
        AvatarBadge(uiRoot, p, 0.07f, 0.79f, 0.22f, 0.885f);
        Label(uiRoot, p.name, 0.25f, 0.845f, 0.95f, 0.91f, 54, Putih, TextAnchor.MiddleLeft, true);
        Label(uiRoot, p.pos + "  •  Umur " + p.age + "  •  Rating " + p.rating +
            (p.injuredWeeks > 0 ? "  •  CEDERA " + p.injuredWeeks + " pekan" : ""),
            0.25f, 0.79f, 0.95f, 0.845f, 40,
            p.injuredWeeks > 0 ? new Color(1f, 0.55f, 0.45f) : TeksLembut,
            TextAnchor.MiddleLeft, false);
        Label(uiRoot, p.rating.ToString(), 0.80f, 0.755f, 0.95f, 0.83f, 72, Emas, TextAnchor.MiddleRight, true);

        string[] attrNames = { "Kecepatan", "Tembakan", "Umpan", "Bertahan", "Fisik", "Mental" };
        for (int i = 0; i < 6; i++)
        {
            float y1 = 0.735f - i * 0.062f;
            int v = Attr(p, i);
            Label(uiRoot, attrNames[i], 0.06f, y1 - 0.052f, 0.34f, y1, 40, Putih, TextAnchor.MiddleLeft, false);
            BarMeter(uiRoot, 0.36f, y1 - 0.042f, 0.82f, y1 - 0.012f, v / 100f,
                v >= 75 ? Emas : v >= 62 ? HijauMuda : new Color(0.85f, 0.55f, 0.25f));
            Label(uiRoot, v.ToString(), 0.84f, y1 - 0.052f, 0.95f, y1, 42, Emas, TextAnchor.MiddleCenter, true);
        }

        CardPanel(uiRoot, 0.04f, 0.115f, 0.96f, 0.345f, Card);
        string detail =
            "Moral " + p.moral + "  •  Kebugaran " + p.fitness + "  •  Gol " + p.goals +
            "  •  Assist " + p.assists + "\n" +
            "Kartu kuning " + p.yellow + "  •  merah " + p.red +
            (p.suspended > 0 ? "  •  SKORSING " + p.suspended + " laga" : "") +
            "  •  Nilai laga " + (p.ratingCount > 0 ? (p.ratingSum / p.ratingCount).ToString("0.0") : "-") + "\n" +
            "Sepanjang masa: " + p.allGoals + " gol, " + p.allAssists + " assist\n" +
            "Nilai pasar " + MoneyText(p.value) + "\n" +
            "Gaji " + MoneyText(p.wage) + "/pekan  •  Kontrak " + p.contractYears + " musim lagi" +
            (string.IsNullOrEmpty(p.club) ? "" : "\nKlub sekarang: " + p.club);
        Label(uiRoot, detail, 0.08f, 0.13f, 0.92f, 0.33f, 42, Putih, TextAnchor.MiddleLeft, false);
        MakeButton(uiRoot, "KEMBALI", 0.14f, 0.025f, 0.86f, 0.095f, Hijau, Putih, 48, back);
    }

    // ================= formasi =================

    Vector2[] FormationPoints(string formation)
    {
        if (formation == "4-3-3") return new Vector2[]
        {
            new Vector2(0f, -0.90f),
            new Vector2(-0.75f, -0.60f), new Vector2(-0.25f, -0.68f),
            new Vector2(0.25f, -0.68f), new Vector2(0.75f, -0.60f),
            new Vector2(-0.5f, -0.22f), new Vector2(0f, -0.30f), new Vector2(0.5f, -0.22f),
            new Vector2(-0.65f, 0.42f), new Vector2(0f, 0.56f), new Vector2(0.65f, 0.42f)
        };
        if (formation == "3-5-2") return new Vector2[]
        {
            new Vector2(0f, -0.90f),
            new Vector2(-0.55f, -0.64f), new Vector2(0f, -0.70f), new Vector2(0.55f, -0.64f),
            new Vector2(-0.82f, -0.18f), new Vector2(-0.40f, -0.26f), new Vector2(0f, -0.16f),
            new Vector2(0.40f, -0.26f), new Vector2(0.82f, -0.18f),
            new Vector2(-0.32f, 0.50f), new Vector2(0.32f, 0.50f)
        };
        if (formation == "5-3-2") return new Vector2[]
        {
            new Vector2(0f, -0.90f),
            new Vector2(-0.82f, -0.50f), new Vector2(-0.42f, -0.64f), new Vector2(0f, -0.70f),
            new Vector2(0.42f, -0.64f), new Vector2(0.82f, -0.50f),
            new Vector2(-0.5f, -0.16f), new Vector2(0f, -0.24f), new Vector2(0.5f, -0.16f),
            new Vector2(-0.32f, 0.48f), new Vector2(0.32f, 0.48f)
        };
        return new Vector2[] // 4-4-2
        {
            new Vector2(0f, -0.90f),
            new Vector2(-0.75f, -0.60f), new Vector2(-0.25f, -0.68f),
            new Vector2(0.25f, -0.68f), new Vector2(0.75f, -0.60f),
            new Vector2(-0.75f, -0.13f), new Vector2(-0.25f, -0.20f),
            new Vector2(0.25f, -0.20f), new Vector2(0.75f, -0.13f),
            new Vector2(-0.32f, 0.50f), new Vector2(0.32f, 0.50f)
        };
    }

    // Urutan posisi titik formasi (GK, DF..., MF..., FW...)
    string[] FormationRoles(string formation)
    {
        int[] needs = FormationNeeds(formation);
        List<string> roles = new List<string>();
        string[] poss = { "GK", "DF", "MF", "FW" };
        for (int k = 0; k < 4; k++)
            for (int i = 0; i < needs[k]; i++) roles.Add(poss[k]);
        return roles.ToArray();
    }

    string ShortName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        string[] parts = name.Split(' ');
        return parts[parts.Length - 1];
    }

    void ShowFormation()
    {
        screen = "formation";
        OpaqueScreen();
        Header("FORMASI", delegate { ShowMarkas(); });

        // lapangan mini bergaris lengkap
        RectTransform pitch = MakeRect(uiRoot, 0.07f, 0.415f, 0.93f, 0.905f);
        Image pitchImg = pitch.gameObject.AddComponent<Image>();
        pitchImg.color = new Color(0.10f, 0.48f, 0.22f);
        if (roundedSprite != null)
        {
            pitchImg.sprite = roundedSprite;
            pitchImg.type = Image.Type.Sliced;
        }
        pitchImg.raycastTarget = false;
        // pita rumput
        for (int i = 0; i < 6; i += 2)
            Panel(pitch, 0.012f, 0.012f + i * 0.163f, 0.988f, 0.012f + (i + 1) * 0.163f,
                new Color(0.13f, 0.54f, 0.25f), false);
        Color line = new Color(1f, 1f, 1f, 0.92f);
        Panel(pitch, 0.03f, 0.02f, 0.97f, 0.028f, line, false);
        Panel(pitch, 0.03f, 0.972f, 0.97f, 0.98f, line, false);
        Panel(pitch, 0.03f, 0.02f, 0.038f, 0.98f, line, false);
        Panel(pitch, 0.962f, 0.02f, 0.97f, 0.98f, line, false);
        Panel(pitch, 0.03f, 0.496f, 0.97f, 0.504f, line, false);
        // lingkaran tengah (segmen titik rapat = mulus)
        for (int i = 0; i < 44; i++)
        {
            float a = i / 44f * Mathf.PI * 2f;
            float cx = 0.5f + Mathf.Cos(a) * 0.17f;
            float cy = 0.5f + Mathf.Sin(a) * 0.105f;
            RectTransform seg = MakeRect(pitch, cx - 0.011f, cy - 0.006f, cx + 0.011f, cy + 0.006f);
            Image segImg = seg.gameObject.AddComponent<Image>();
            segImg.sprite = circleSprite;
            segImg.color = line;
            segImg.raycastTarget = false;
        }
        RectTransform spot = MakeRect(pitch, 0.49f, 0.494f, 0.51f, 0.506f);
        Image spotImg = spot.gameObject.AddComponent<Image>();
        spotImg.sprite = circleSprite; spotImg.color = line; spotImg.raycastTarget = false;
        // kotak penalti atas/bawah
        Panel(pitch, 0.24f, 0.845f, 0.76f, 0.853f, line, false);
        Panel(pitch, 0.24f, 0.845f, 0.248f, 0.98f, line, false);
        Panel(pitch, 0.752f, 0.845f, 0.76f, 0.98f, line, false);
        Panel(pitch, 0.24f, 0.147f, 0.76f, 0.155f, line, false);
        Panel(pitch, 0.24f, 0.02f, 0.248f, 0.155f, line, false);
        Panel(pitch, 0.752f, 0.02f, 0.76f, 0.155f, line, false);
        Panel(pitch, 0.38f, 0.925f, 0.62f, 0.933f, line, false);
        Panel(pitch, 0.38f, 0.067f, 0.62f, 0.075f, line, false);

        // pemain inti di titik formasi: jersey lingkaran warna klub + nomor + nama
        List<PlayerData> xi = StartingXI();
        string[] roles = FormationRoles(data.formation);
        Dictionary<string, Queue<PlayerData>> byPos = new Dictionary<string, Queue<PlayerData>>();
        foreach (string pos in new string[] { "GK", "DF", "MF", "FW" })
            byPos[pos] = new Queue<PlayerData>();
        foreach (PlayerData p in xi)
            if (byPos.ContainsKey(p.pos)) byPos[p.pos].Enqueue(p);
        // sisa pemain posisi lain (darurat cedera) untuk slot yang kosong
        ClubData us = data.clubs[0];
        Color jersey = new Color(us.r, us.g, us.b);
        Vector2[] pts = FormationPoints(data.formation);
        for (int i = 0; i < pts.Length; i++)
        {
            PlayerData p = null;
            if (byPos[roles[i]].Count > 0) p = byPos[roles[i]].Dequeue();
            else
                foreach (Queue<PlayerData> q in byPos.Values)
                    if (q.Count > 0) { p = q.Dequeue(); break; }
            float cx = 0.5f + pts[i].x * 0.42f;
            float cy = 0.5f + pts[i].y * 0.43f;
            // ring putih lalu jersey lingkaran di atasnya
            RectTransform ring = MakeRect(pitch, cx - 0.056f, cy - 0.014f, cx + 0.056f, cy + 0.056f);
            Image ringImg = ring.gameObject.AddComponent<Image>();
            ringImg.sprite = circleSprite;
            ringImg.color = Putih;
            ringImg.raycastTarget = false;
            ringImg.preserveAspect = true;
            RectTransform dot = MakeRect(pitch, cx - 0.052f, cy - 0.010f, cx + 0.052f, cy + 0.052f);
            Image dotImg = dot.gameObject.AddComponent<Image>();
            dotImg.sprite = circleSprite;
            dotImg.color = i == 0 ? Emas : jersey;
            dotImg.raycastTarget = false;
            dotImg.preserveAspect = true;
            Label(dot, (i + 1).ToString(), 0f, 0f, 1f, 1f, 36,
                i == 0 ? HijauGelap : Putih, TextAnchor.MiddleCenter, true);
            if (p != null)
                Label(pitch, ShortName(p.name), cx - 0.11f, cy - 0.052f, cx + 0.11f, cy - 0.012f,
                    33, Putih, TextAnchor.MiddleCenter, true);
        }

        for (int i = 0; i < Formations.Length; i++)
        {
            string f = Formations[i];
            float x0 = 0.03f + i * 0.2425f;
            MakeButton(uiRoot, f, x0, 0.325f, x0 + 0.225f, 0.402f,
                data.formation == f ? Emas : Hijau,
                data.formation == f ? HijauGelap : Putih, 48,
                delegate { data.formation = f; Save(); ShowFormation(); });
        }
        for (int i = 0; i < StyleNames.Length; i++)
        {
            int s = i;
            float x0 = 0.03f + i * 0.325f;
            MakeButton(uiRoot, StyleNames[i], x0, 0.240f, x0 + 0.305f, 0.315f,
                data.style == s ? Emas : Hijau,
                data.style == s ? HijauGelap : Putih, 46,
                delegate { data.style = s; Save(); ShowFormation(); });
        }
        MakeButton(uiRoot, "ASISTEN: SUSUN TERBAIK", 0.03f, 0.155f, 0.63f, 0.228f,
            Emas, HijauGelap, 40, delegate { data.news = AssistantPick(); Save(); ShowFormation(); });
        MakeButton(uiRoot, "EKSEKUTOR", 0.65f, 0.155f, 0.97f, 0.228f,
            Hijau, Putih, 40, delegate { ShowSetPieces(); });
        MakeButton(uiRoot, "Sub otomatis: " + (data.autoSub ? "NYALA" : "MATI"),
            0.03f, 0.085f, 0.50f, 0.145f, data.autoSub ? HijauMuda : AbuNonaktif, Putih, 38,
            delegate { data.autoSub = !data.autoSub; Save(); ShowFormation(); });
        Label(uiRoot, "Formasi " + data.formation + " • " + StyleNames[data.style] +
            " • Kuat " + Mathf.RoundToInt(TeamStrength()),
            0.52f, 0.085f, 0.97f, 0.145f, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, data.news, 0.04f, 0.012f, 0.96f, 0.08f, 34, TeksLembut,
            TextAnchor.MiddleCenter, false);
    }

    // ================= latihan =================

    void ShowTraining()
    {
        screen = "training";
        OpaqueScreen();
        Header("LATIHAN", delegate { ShowMarkas(); });
        Label(uiRoot, "Fokus latihan pekan ini berpengaruh nyata ke laga berikutnya.",
            0.05f, 0.855f, 0.95f, 0.92f, 40, TeksLembut, TextAnchor.MiddleCenter, false);
        for (int i = 0; i < TrainingNames.Length; i++)
        {
            int t = i;
            float y1 = 0.845f - i * 0.152f;
            bool active = data.training == t;
            CardPanel(uiRoot, 0.04f, y1 - 0.138f, 0.96f, y1, active ? new Color(0.35f, 0.30f, 0.08f) : Card);
            if (active) Panel(uiRoot, 0.04f, y1 - 0.138f, 0.052f, y1, Emas, false);
            Label(uiRoot, TrainingNames[t], 0.08f, y1 - 0.062f, 0.62f, y1 - 0.005f, 50,
                active ? Emas : Putih, TextAnchor.MiddleLeft, true);
            Label(uiRoot, TrainingDesc[t], 0.08f, y1 - 0.132f, 0.64f, y1 - 0.062f, 36,
                TeksLembut, TextAnchor.MiddleLeft, false);
            if (active)
                Label(uiRoot, "AKTIF", 0.68f, y1 - 0.105f, 0.94f, y1 - 0.03f, 46, Emas,
                    TextAnchor.MiddleCenter, true);
            else
                MakeButton(uiRoot, "PILIH", 0.68f, y1 - 0.115f, 0.94f, y1 - 0.025f, Emas, HijauGelap, 46,
                    delegate { data.training = t; Save(); ShowTraining(); });
        }
        Label(uiRoot, "Akademi Lv" + data.akademi + " mempercepat perkembangan  •  Klinik Lv" +
            data.klinik + " mempercepat pemulihan.",
            0.05f, 0.015f, 0.95f, 0.075f, 38, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    // ================= transfer =================

    static readonly string[] MarketFirst =
    {
        "Andi", "Budi", "Cahyo", "Dodi", "Erik", "Feri", "Galih", "Hadi",
        "Iwan", "Johan", "Kris", "Lukman", "Mario", "Nando", "Oki", "Pandu",
        "Reno", "Sandi", "Tegar", "Umar", "Vino", "Wahyu", "Yoga", "Zaki"
    };
    static readonly string[] MarketLast =
    {
        "Pratama", "Saputra", "Wijaya", "Nugroho", "Santoso", "Hidayat",
        "Kurniawan", "Ramadhan", "Firmansyah", "Setiawan", "Gunawan",
        "Hartono", "Salim", "Halim", "Purnama", "Anggara"
    };

    void GenerateMarket()
    {
        if (data == null || data.clubs == null || data.clubs.Count < 2) return;
        data.market = new List<PlayerData>();
        string[] poss = { "GK", "DF", "DF", "DF", "MF", "MF", "MF", "MF", "FW", "FW", "FW", "DF" };
        for (int i = 0; i < 12; i++)
        {
            PlayerData p = new PlayerData();
            p.name = MarketFirst[rng.Next(MarketFirst.Length)] + " " +
                     MarketLast[rng.Next(MarketLast.Length)];
            bool dup = false;
            foreach (PlayerData q in data.players) if (q.name == p.name) dup = true;
            foreach (PlayerData q in data.market) if (q.name == p.name) dup = true;
            if (dup) p.name += " Jr";
            p.pos = poss[i];
            p.rating = 62 + rng.Next(0, 21);          // 62..82
            p.age = 18 + rng.Next(0, 16);             // 18..33
            p.moral = 70;
            p.fitness = 88;
            p.club = rng.NextDouble() < 0.25 ? "Bebas transfer"
                : data.clubs[1 + rng.Next(data.clubs.Count - 1)].name;
            NormalizePlayer(p);
            data.market.Add(p);
        }
    }

    bool CanSell(PlayerData p)
    {
        if (data.players.Count <= 14) return false;
        int min = p.pos == "GK" ? 1 : p.pos == "DF" ? 5 : p.pos == "MF" ? 5 : 2;
        return CountPos(p.pos) > min;
    }

    void ShowTransfer(bool sellMode)
    {
        screen = "transfer";
        OpaqueScreen();
        Header("TRANSFER", delegate { ShowMarkas(); });
        Label(uiRoot, "Dana " + FundsText() + "  •  Skuad " + data.players.Count + "/24",
            0.04f, 0.868f, 0.96f, 0.92f, 42, Emas, TextAnchor.MiddleCenter, true);
        MakeButton(uiRoot, "BELI PEMAIN", 0.04f, 0.788f, 0.48f, 0.86f,
            !sellMode ? Emas : Hijau, !sellMode ? HijauGelap : Putih, 44,
            delegate { ShowTransfer(false); });
        MakeButton(uiRoot, "JUAL PEMAIN", 0.52f, 0.788f, 0.96f, 0.86f,
            sellMode ? Emas : Hijau, sellMode ? HijauGelap : Putih, 44,
            delegate { ShowTransfer(true); });

        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.775f);
        if (!sellMode)
        {
            if (data.market.Count == 0)
            {
                RectTransform empty = ScrollRow(content, 120f, Card, null);
                Label(empty, "Pasar kosong. Pemain baru muncul musim depan.",
                    0.05f, 0f, 0.95f, 1f, 40, Putih, TextAnchor.MiddleCenter, false);
            }
            foreach (PlayerData p in data.market)
            {
                PlayerData player = p;
                RectTransform row = ScrollRow(content, 132f, Card,
                    delegate { ShowPlayerProfile(player, delegate { ShowTransfer(false); }); });
                AvatarBadge(row, p, 0.025f, 0.18f, 0.125f, 0.82f);
                Label(row, p.name + "  (" + p.rating + ")", 0.145f, 0.52f, 0.66f, 0.97f, 42,
                    Putih, TextAnchor.MiddleLeft, true);
                Label(row, "Umur " + p.age + "  •  " + p.club, 0.145f, 0.06f, 0.66f, 0.52f, 35,
                    TeksLembut, TextAnchor.MiddleLeft, false);
                Button buy = MakeButton(row, "BELI\n" + MoneyText(p.value),
                    0.68f, 0.12f, 0.975f, 0.88f, Emas, HijauGelap, 38,
                    delegate { BuyPlayer(player); });
                buy.interactable = data.funds >= p.value && data.players.Count < 24;
            }
        }
        else
        {
            List<PlayerData> sorted = new List<PlayerData>(data.players);
            sorted.Sort(delegate (PlayerData a, PlayerData b)
            { return b.value.CompareTo(a.value); });
            foreach (PlayerData p in sorted)
            {
                PlayerData player = p;
                int price = Mathf.Max(10, p.value * 8 / 10);
                RectTransform row = ScrollRow(content, 132f, CardAlt,
                    delegate { ShowPlayerProfile(player, delegate { ShowTransfer(true); }); });
                AvatarBadge(row, p, 0.025f, 0.18f, 0.125f, 0.82f);
                Label(row, p.name + "  (" + p.rating + ")", 0.145f, 0.52f, 0.66f, 0.97f, 42,
                    Putih, TextAnchor.MiddleLeft, true);
                Label(row, "Umur " + p.age + "  •  Nilai " + MoneyText(p.value),
                    0.145f, 0.06f, 0.66f, 0.52f, 35, TeksLembut, TextAnchor.MiddleLeft, false);
                Button sell = MakeButton(row, "JUAL\n" + MoneyText(price),
                    0.68f, 0.12f, 0.975f, 0.88f, Merah, Putih, 38,
                    delegate { SellPlayer(player); });
                sell.interactable = CanSell(p);
            }
        }
    }

    void BuyPlayer(PlayerData p)
    {
        if (p == null || !data.market.Contains(p)) return;
        if (data.funds < p.value || data.players.Count >= 24) return;
        // nego: klub penjual bisa menolak; harga naik 10% bila ditolak
        double acceptChance = p.club == "Bebas transfer" ? 0.92 : 0.68;
        if (rng.NextDouble() > acceptChance)
        {
            p.value = p.value * 11 / 10 + 5;
            data.news = "Tawaran untuk " + p.name + " ditolak! Harga naik jadi " +
                MoneyText(p.value) + ".";
            Save();
            ShowTransfer(false);
            return;
        }
        data.funds -= p.value;
        data.market.Remove(p);
        p.club = "";
        p.moral = 78;
        p.contractYears = 3;
        p.goals = 0;
        data.players.Add(p);
        data.news = "RESMI: " + p.name + " (" + p.pos + ", rating " + p.rating +
            ") bergabung dengan " + data.clubs[0].name + "!";
        Save();
        ShowTransfer(false);
    }

    void SellPlayer(PlayerData p)
    {
        if (p == null || !data.players.Contains(p) || !CanSell(p)) return;
        int price = Mathf.Max(10, p.value * 8 / 10);
        data.players.Remove(p);
        data.funds += price;
        p.club = data.clubs[1 + rng.Next(data.clubs.Count - 1)].name;
        data.market.Add(p);
        data.news = p.name + " dijual seharga " + MoneyText(price) + ".";
        Save();
        ShowTransfer(true);
    }

    // ================= klasemen & top skor =================

    void ShowTable(bool scorersTab)
    {
        screen = "table";
        OpaqueScreen();
        Header(scorersTab ? "TOP SKOR" : "KLASEMEN", delegate { ShowMarkas(); });
        Label(uiRoot, "Musim " + data.season + "  •  Pekan " + Mathf.Max(0, data.week - 1) + "/11 dimainkan",
            0.04f, 0.868f, 0.96f, 0.92f, 40, Emas, TextAnchor.MiddleCenter, true);
        MakeButton(uiRoot, "KLASEMEN", 0.04f, 0.79f, 0.48f, 0.86f,
            !scorersTab ? Emas : Hijau, !scorersTab ? HijauGelap : Putih, 44,
            delegate { ShowTable(false); });
        MakeButton(uiRoot, "TOP SKOR", 0.52f, 0.79f, 0.96f, 0.86f,
            scorersTab ? Emas : Hijau, scorersTab ? HijauGelap : Putih, 44,
            delegate { ShowTable(true); });

        if (scorersTab)
        {
            List<ScorerData> list = new List<ScorerData>(data.scorers);
            list.Sort(delegate (ScorerData a, ScorerData b)
            {
                if (a.goals != b.goals) return b.goals.CompareTo(a.goals);
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.775f);
            if (list.Count == 0)
            {
                RectTransform empty = ScrollRow(content, 120f, Card, null);
                Label(empty, "Belum ada gol musim ini.", 0.05f, 0f, 0.95f, 1f, 42,
                    Putih, TextAnchor.MiddleCenter, false);
            }
            int rank = 0;
            foreach (ScorerData s in list)
            {
                rank++;
                if (rank > 20) break;
                bool ours = s.club == data.clubs[0].name;
                RectTransform row = ScrollRow(content, 104f, ours ? new Color(0.35f, 0.30f, 0.08f) : Card, null);
                Label(row, rank.ToString(), 0.02f, 0f, 0.11f, 1f, 44, Emas, TextAnchor.MiddleCenter, true);
                Label(row, s.name, 0.12f, 0.45f, 0.72f, 0.97f, 42, Putih, TextAnchor.MiddleLeft, ours);
                Label(row, s.club, 0.12f, 0.04f, 0.72f, 0.45f, 35, TeksLembut, TextAnchor.MiddleLeft, false);
                Label(row, s.goals + " gol\n" + s.assists + " assist", 0.73f, 0f, 0.97f, 1f, 38, Emas, TextAnchor.MiddleCenter, true);
            }
            return;
        }

        float top = 0.775f;
        Label(uiRoot, "#", 0.03f, top - 0.04f, 0.09f, top, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Klub", 0.10f, top - 0.04f, 0.50f, top, 38, Emas, TextAnchor.MiddleLeft, true);
        Label(uiRoot, "Mn", 0.51f, top - 0.04f, 0.58f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "M", 0.59f, top - 0.04f, 0.66f, top, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "S", 0.67f, top - 0.04f, 0.74f, top, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "K", 0.75f, top - 0.04f, 0.82f, top, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "SG", 0.83f, top - 0.04f, 0.91f, top, 38, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Poin", 0.91f, top - 0.04f, 0.99f, top, 38, Emas, TextAnchor.MiddleCenter, true);

        List<int> order = TableOrder();
        float rowH = 0.0565f;
        for (int i = 0; i < order.Count; i++)
        {
            ClubData c = data.clubs[order[i]];
            float y1 = top - 0.045f - i * rowH;
            float y0 = y1 - rowH + 0.005f;
            Color bg = order[i] == 0 ? new Color(0.42f, 0.34f, 0.07f)
                     : i == 0 ? new Color(0.08f, 0.42f, 0.18f)
                     : i >= order.Count - 2 ? new Color(0.45f, 0.14f, 0.11f)
                     : (i % 2 == 0 ? Card : CardAlt);
            CardPanel(uiRoot, 0.02f, y0, 0.98f, y1, bg);
            RectTransform crest = MakeRect(uiRoot, 0.085f, y0 + 0.008f, 0.125f, y1 - 0.008f);
            Image crestImg = crest.gameObject.AddComponent<Image>();
            crestImg.sprite = circleSprite;
            crestImg.color = new Color(c.r, c.g, c.b);
            crestImg.raycastTarget = false;
            crestImg.preserveAspect = true;
            int sg = c.gf - c.ga;
            Label(uiRoot, (i + 1).ToString(), 0.025f, y0, 0.08f, y1, 40, Putih, TextAnchor.MiddleCenter, true);
            Label(uiRoot, c.name, 0.135f, y0, 0.50f, y1, 37, Putih, TextAnchor.MiddleLeft, order[i] == 0);
            Label(uiRoot, c.played.ToString(), 0.51f, y0, 0.58f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.won.ToString(), 0.59f, y0, 0.66f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.drawn.ToString(), 0.67f, y0, 0.74f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.lost.ToString(), 0.75f, y0, 0.82f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, (sg > 0 ? "+" + sg : sg.ToString()), 0.83f, y0, 0.91f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.points.ToString(), 0.91f, y0, 0.985f, y1, 46, Emas, TextAnchor.MiddleCenter, true);
        }
        Label(uiRoot, "Juara di puncak  •  2 terbawah degradasi  •  Target direksi: " + data.boardTarget + " besar",
            0.04f, 0.012f, 0.96f, 0.06f, 36, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    // ================= jadwal & hasil =================

    void ShowSchedule()
    {
        screen = "schedule";
        OpaqueScreen();
        Header("JADWAL", delegate { ShowMarkas(); });
        Label(uiRoot, "Musim " + data.season + "  •  Pekan " + data.week + " berikutnya",
            0.04f, 0.868f, 0.96f, 0.92f, 42, Emas, TextAnchor.MiddleCenter, true);
        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.862f);

        RectTransform head1 = ScrollRow(content, 72f, Hijau, null);
        Label(head1, "JADWAL LAGA KITA", 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
        for (int w = 1; w <= 11; w++)
        {
            int oppIdx = 1;
            bool home = true;
            foreach (int[] pair in FixturesForWeek(w))
            {
                if (pair[0] == 0) { oppIdx = pair[1]; home = true; }
                if (pair[1] == 0) { oppIdx = pair[0]; home = false; }
            }
            bool played = w < data.week;
            bool next = w == data.week;
            RectTransform row = ScrollRow(content, 84f,
                next ? new Color(0.35f, 0.30f, 0.08f) : Card, null);
            Label(row, "Pekan " + w, 0.04f, 0f, 0.26f, 1f, 38,
                next ? Emas : TeksLembut, TextAnchor.MiddleLeft, true);
            Label(row, (home ? "vs " : "@ ") + data.clubs[oppIdx].name +
                " (kuat " + data.clubs[oppIdx].strength + ")",
                0.27f, 0f, 0.78f, 1f, 40, Putih, TextAnchor.MiddleLeft, next);
            Label(row, played ? "Selesai" : next ? "BERIKUTNYA" : "-",
                0.78f, 0f, 0.97f, 1f, 36, next ? Emas : TeksLembut, TextAnchor.MiddleCenter, true);
        }

        RectTransform head2 = ScrollRow(content, 72f, Hijau, null);
        Label(head2, "HASIL PEKAN TERAKHIR", 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
        if (data.resultsHistory.Count == 0)
        {
            RectTransform empty = ScrollRow(content, 90f, Card, null);
            Label(empty, "Belum ada laga dimainkan.", 0.04f, 0f, 0.96f, 1f, 40,
                TeksLembut, TextAnchor.MiddleLeft, false);
        }
        else
        {
            int start = Mathf.Max(0, data.resultsHistory.Count - 12);
            for (int i = start; i < data.resultsHistory.Count; i++)
            {
                RectTransform row = ScrollRow(content, 84f, CardAlt, null);
                Label(row, data.resultsHistory[i], 0.04f, 0f, 0.96f, 1f, 38,
                    Putih, TextAnchor.MiddleLeft, false);
            }
        }
    }

    // ================= fasilitas / sponsor / berita =================

    int UpgradeCost(int level) { return level * 200; }

    void ShowFacilities()
    {
        screen = "facilities";
        OpaqueScreen();
        Header("FASILITAS", delegate { ShowMarkas(); });
        Label(uiRoot, "Dana: " + FundsText(), 0.04f, 0.868f, 0.96f, 0.92f, 48, Emas, TextAnchor.MiddleCenter, true);
        FacilityRow(0.665f, "STADION", data.stadion,
            "Tiket + hadiah laga naik", delegate { UpgradeFacility(0); });
        FacilityRow(0.465f, "AKADEMI", data.akademi,
            "Pemain makin kuat + berkembang", delegate { UpgradeFacility(1); });
        FacilityRow(0.265f, "KLINIK", data.klinik,
            "Kebugaran + cedera pulih cepat", delegate { UpgradeFacility(2); });
        Label(uiRoot, "Upgrade pakai dana klub. Maks level 5.",
            0.04f, 0.195f, 0.96f, 0.255f, 38, TeksLembut, TextAnchor.MiddleCenter, false);
        CardPanel(uiRoot, 0.04f, 0.025f, 0.96f, 0.19f, Card);
        Label(uiRoot, "BANK  •  Utang " + MoneyText(data.loanBalance) +
            "  •  Batas pinjam " + MoneyText(LoanLimit()),
            0.07f, 0.125f, 0.93f, 0.185f, 40, Emas, TextAnchor.MiddleCenter, true);
        Button b1 = MakeButton(uiRoot, "PINJAM 200 jt", 0.06f, 0.045f, 0.36f, 0.115f,
            Hijau, Putih, 38, delegate { TakeLoan(200); });
        b1.interactable = LoanLimit() >= 200;
        Button b2 = MakeButton(uiRoot, "PINJAM 500 jt", 0.38f, 0.045f, 0.68f, 0.115f,
            Hijau, Putih, 38, delegate { TakeLoan(500); });
        b2.interactable = LoanLimit() >= 500;
        Button b3 = MakeButton(uiRoot, "LUNASI", 0.70f, 0.045f, 0.94f, 0.115f,
            Emas, HijauGelap, 38, delegate { RepayLoan(); });
        b3.interactable = data.loanBalance > 0 && data.funds > 0;
    }

    void TakeLoan(int amount)
    {
        if (amount <= 0 || amount > LoanLimit()) return;
        data.funds += amount;
        data.loanBalance += amount;
        data.loanWeekly = Mathf.Max(20, data.loanBalance / 10);
        data.news = "Pinjaman bank " + MoneyText(amount) + " cair. Cicilan " +
                    MoneyText(data.loanWeekly) + "/pekan + bunga 2%.";
        Save(); ShowFacilities();
    }

    void RepayLoan()
    {
        int pay = Mathf.Min(data.loanBalance, data.funds);
        if (pay <= 0) return;
        data.funds -= pay;
        data.loanBalance -= pay;
        if (data.loanBalance <= 0) { data.loanBalance = 0; data.loanWeekly = 0; }
        data.news = "Utang bank dibayar " + MoneyText(pay) + ". Sisa " + MoneyText(data.loanBalance) + ".";
        Save(); ShowFacilities();
    }

    void FacilityRow(float y, string name, int level, string desc,
                     UnityEngine.Events.UnityAction onUpgrade)
    {
        CardPanel(uiRoot, 0.04f, y, 0.96f, y + 0.175f, Card);
        Label(uiRoot, name, 0.08f, y + 0.095f, 0.66f, y + 0.17f, 54, Putih, TextAnchor.MiddleLeft, true);
        string stars = "";
        for (int i = 0; i < 5; i++) stars += i < level ? "★" : "☆";
        Label(uiRoot, stars, 0.08f, y + 0.015f, 0.34f, y + 0.09f, 46, Emas, TextAnchor.MiddleLeft, false);
        Label(uiRoot, desc, 0.35f, y + 0.015f, 0.68f, y + 0.09f, 36, TeksLembut, TextAnchor.MiddleLeft, false);
        if (level >= 5)
            Label(uiRoot, "MAKS", 0.70f, y + 0.03f, 0.94f, y + 0.145f, 50, Emas, TextAnchor.MiddleCenter, true);
        else
        {
            int cost = UpgradeCost(level);
            Button b = MakeButton(uiRoot, "UPGRADE\n" + MoneyText(cost),
                0.70f, y + 0.02f, 0.94f, y + 0.155f, Emas, HijauGelap, 40, onUpgrade);
            b.interactable = data.funds >= cost;
        }
    }

    void UpgradeFacility(int which)
    {
        int level = which == 0 ? data.stadion : which == 1 ? data.akademi : data.klinik;
        int cost = UpgradeCost(level);
        if (level >= 5 || data.funds < cost) return;
        data.funds -= cost;
        if (which == 0) data.stadion++;
        else if (which == 1) data.akademi++;
        else data.klinik++;
        data.news = "Fasilitas " + (which == 0 ? "stadion" : which == 1 ? "akademi" : "klinik") +
            " naik ke level " + (level + 1) + "!";
        Save();
        ShowFacilities();
    }

    void ShowSponsor()
    {
        screen = "sponsor";
        OpaqueScreen();
        Header("SPONSOR", delegate { ShowMarkas(); });
        Label(uiRoot, "Sponsor sekarang: " + data.sponsor +
            (data.sponsorIncome > 0 ? " (+" + data.sponsorIncome + " jt/laga)" : ""),
            0.04f, 0.83f, 0.96f, 0.92f, 46, Emas, TextAnchor.MiddleCenter, true);
        SponsorRow(0.625f, "Kopi Nusantara", 20, "Aman, bayaran kecil");
        SponsorRow(0.425f, "Bank Garuda", 45, "Bayaran sedang, citra bagus");
        SponsorRow(0.225f, "Sultan Bet88", 90, "Bayaran besar, moral tim turun");
        Label(uiRoot, "Sponsor membayar tiap laga selesai.",
            0.04f, 0.10f, 0.96f, 0.18f, 40, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    void SponsorRow(float y, string name, int income, string desc)
    {
        bool active = data.sponsor == name;
        CardPanel(uiRoot, 0.04f, y, 0.96f, y + 0.175f,
            active ? new Color(0.35f, 0.30f, 0.08f) : Card);
        if (active) Panel(uiRoot, 0.04f, y, 0.052f, y + 0.175f, Emas, false);
        Label(uiRoot, name, 0.08f, y + 0.095f, 0.68f, y + 0.17f, 52, Putih, TextAnchor.MiddleLeft, true);
        Label(uiRoot, desc, 0.08f, y + 0.02f, 0.68f, y + 0.09f, 38, TeksLembut, TextAnchor.MiddleLeft, false);
        if (active)
            Label(uiRoot, "AKTIF", 0.70f, y + 0.03f, 0.94f, y + 0.145f, 50, Emas, TextAnchor.MiddleCenter, true);
        else
            MakeButton(uiRoot, "AMBIL\n+" + income + " jt/laga",
                0.70f, y + 0.02f, 0.94f, y + 0.155f, Emas, HijauGelap, 40,
                delegate
                {
                    data.sponsor = name;
                    data.sponsorIncome = income;
                    if (name == "Sultan Bet88")
                        foreach (PlayerData p in data.players)
                            p.moral = Mathf.Max(5, p.moral - 4);
                    data.news = "Sponsor baru: " + name + " resmi mendukung klub!";
                    Save();
                    ShowSponsor();
                });
    }

    void ShowNews()
    {
        screen = "news";
        OpaqueScreen();
        Header("BERITA", delegate { ShowMarkas(); });
        CardPanel(uiRoot, 0.04f, 0.60f, 0.96f, 0.90f, new Color(0.93f, 0.90f, 0.80f));
        Label(uiRoot, "KORAN KLUB", 0.08f, 0.825f, 0.92f, 0.895f, 56, HijauGelap, TextAnchor.MiddleCenter, true);
        Panel(uiRoot, 0.10f, 0.818f, 0.90f, 0.822f, EmasGelap, false);
        Label(uiRoot, string.IsNullOrEmpty(data.news) ? "Belum ada berita." : data.news,
            0.09f, 0.615f, 0.91f, 0.81f, 46, new Color(0.10f, 0.12f, 0.10f),
            TextAnchor.MiddleCenter, false);

        CardPanel(uiRoot, 0.04f, 0.30f, 0.96f, 0.565f, Card);
        int wageBill = 0;
        foreach (PlayerData p in data.players) wageBill += p.wage;
        string info =
            "Posisi " + OurPosition() + "  •  Dana " + FundsText() + "\n" +
            "Target direksi: " + data.boardTarget + " besar  •  Kepercayaan " + data.boardTrust + "%\n" +
            "Stadion Lv" + data.stadion + "  •  Akademi Lv" + data.akademi + "  •  Klinik Lv" + data.klinik + "\n" +
            "Sponsor: " + data.sponsor + "  •  Gaji tim " + MoneyText(wageBill) + "/pekan";
        Label(uiRoot, info, 0.07f, 0.315f, 0.93f, 0.55f, 42, Putih, TextAnchor.MiddleCenter, false);
        BarMeter(uiRoot, 0.10f, 0.255f, 0.90f, 0.285f, data.boardTrust / 100f,
            data.boardTrust >= 50 ? HijauMuda : data.boardTrust >= 30 ? Emas : Merah);
        Label(uiRoot, "Kepercayaan direksi", 0.04f, 0.205f, 0.96f, 0.25f, 36,
            TeksLembut, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "KEMBALI", 0.14f, 0.055f, 0.86f, 0.145f, Hijau, Putih, 52,
            delegate { ShowMarkas(); });
    }


    // ================= v0.3.0 layar baru =================

    void ShowCup()
    {
        screen = "cup";
        OpaqueScreen();
        Header("PIALA NUSANTARA", delegate { ShowMarkas(); });
        MaybeAutoCup();
        string head = data.cupRound >= 4
            ? "Juara musim ini: " + data.cupWinner
            : CupRoundName(data.cupRound) + (data.cupAlive ? "  •  kita masih hidup!" : "  •  kita sudah gugur");
        Label(uiRoot, head, 0.04f, 0.862f, 0.96f, 0.92f, 44, Emas, TextAnchor.MiddleCenter, true);
        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.855f);
        if (data.cupRound < 4)
        {
            RectTransform h = ScrollRow(content, 72f, Hijau, null);
            Label(h, "BRACKET " + CupRoundName(data.cupRound).ToUpper(), 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
            foreach (string pair in data.cupPairs)
            {
                int a, b;
                if (!ParsePair(pair, out a, out b)) continue;
                bool ours = a == 0 || b == 0;
                RectTransform row = ScrollRow(content, 88f, ours ? new Color(0.35f, 0.30f, 0.08f) : Card, null);
                Label(row, data.clubs[a].name + "  vs  " + data.clubs[b].name +
                    (ours ? (CupDueNow() ? "   ← MAIN DI MARKAS" : "   ← tersisip antar-pekan") : ""),
                    0.04f, 0f, 0.96f, 1f, 40, Putih, TextAnchor.MiddleLeft, ours);
            }
            if (data.cupRound == 0 && data.cupBye.Count > 0)
            {
                RectTransform row = ScrollRow(content, 88f, CardAlt, null);
                string bye = "Bye (langsung perempat): ";
                for (int i = 0; i < data.cupBye.Count; i++)
                {
                    int idx = data.cupBye[i];
                    if (idx >= 0 && idx < data.clubs.Count)
                        bye += (i > 0 ? ", " : "") + data.clubs[idx].name;
                }
                Label(row, bye, 0.04f, 0f, 0.96f, 1f, 36, TeksLembut, TextAnchor.MiddleLeft, false);
            }
        }
        RectTransform h2 = ScrollRow(content, 72f, Hijau, null);
        Label(h2, "HASIL PIALA", 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
        if (data.cupHistory.Count == 0)
        {
            RectTransform row = ScrollRow(content, 84f, Card, null);
            Label(row, "Belum ada laga piala. Babak awal tersisip sesudah pekan 2.", 0.04f, 0f, 0.96f, 1f, 38, TeksLembut, TextAnchor.MiddleLeft, false);
        }
        for (int i = data.cupHistory.Count - 1; i >= 0; i--)
        {
            RectTransform row = ScrollRow(content, 80f, CardAlt, null);
            Label(row, data.cupHistory[i], 0.04f, 0f, 0.96f, 1f, 38, Putih, TextAnchor.MiddleLeft, false);
        }
        if (data.trophyCabinet.Count > 0)
        {
            RectTransform h3 = ScrollRow(content, 72f, Hijau, null);
            Label(h3, "LEMARI TROFI", 0.04f, 0f, 0.96f, 1f, 42, Emas, TextAnchor.MiddleLeft, true);
            foreach (string t in data.trophyCabinet)
            {
                RectTransform row = ScrollRow(content, 80f, Card, null);
                Label(row, "🏆 " + t, 0.04f, 0f, 0.96f, 1f, 40, Emas, TextAnchor.MiddleLeft, true);
            }
        }
    }

    void ShowHistory()
    {
        screen = "history";
        OpaqueScreen();
        Header("RIWAYAT & HALL OF FAME", delegate { ShowMarkas(); });
        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.91f);
        RectTransform h = ScrollRow(content, 72f, Hijau, null);
        Label(h, "ARSIP MUSIM", 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
        if (data.seasonRecords.Count == 0)
        {
            RectTransform row = ScrollRow(content, 84f, Card, null);
            Label(row, "Musim pertama sedang berjalan. Arsip terisi tiap musim selesai.", 0.04f, 0f, 0.96f, 1f, 38, TeksLembut, TextAnchor.MiddleLeft, false);
        }
        for (int i = data.seasonRecords.Count - 1; i >= 0; i--)
        {
            SeasonRecord r = data.seasonRecords[i];
            RectTransform row = ScrollRow(content, 118f, Card, null);
            Label(row, "Musim " + r.season + " • " + r.club + " finis #" + r.position,
                0.04f, 0.52f, 0.96f, 0.97f, 40, Putih, TextAnchor.MiddleLeft, true);
            Label(row, "Juara liga: " + r.champion + " • Piala: " + r.cupWinner + "\n" + r.note,
                0.04f, 0.04f, 0.96f, 0.52f, 35, TeksLembut, TextAnchor.MiddleLeft, false);
        }
        RectTransform h2 = ScrollRow(content, 72f, Hijau, null);
        Label(h2, "HALL OF FAME — GOL SEPANJANG MASA", 0.04f, 0f, 0.96f, 1f, 42, Emas, TextAnchor.MiddleLeft, true);
        List<ScorerData> hall = new List<ScorerData>(data.allTimeScorers);
        hall.Sort(delegate (ScorerData a, ScorerData b)
        {
            if (a.goals != b.goals) return b.goals.CompareTo(a.goals);
            return b.assists.CompareTo(a.assists);
        });
        if (hall.Count == 0)
        {
            RectTransform row = ScrollRow(content, 84f, Card, null);
            Label(row, "Belum ada legenda. Cetak gol pertamamu!", 0.04f, 0f, 0.96f, 1f, 38, TeksLembut, TextAnchor.MiddleLeft, false);
        }
        int rank = 0;
        foreach (ScorerData s in hall)
        {
            if (++rank > 15) break;
            RectTransform row = ScrollRow(content, 92f, rank == 1 ? new Color(0.35f, 0.30f, 0.08f) : Card, null);
            Label(row, rank + ". " + s.name + " (" + s.club + ")", 0.04f, 0f, 0.68f, 1f, 40, Putih, TextAnchor.MiddleLeft, rank == 1);
            Label(row, s.goals + " gol • " + s.assists + " ast", 0.68f, 0f, 0.97f, 1f, 38, Emas, TextAnchor.MiddleCenter, true);
        }
        if (data.trophyCabinet.Count > 0)
        {
            RectTransform h3 = ScrollRow(content, 72f, Hijau, null);
            Label(h3, "TROFI KLUB (" + data.trophies + ")", 0.04f, 0f, 0.96f, 1f, 42, Emas, TextAnchor.MiddleLeft, true);
            foreach (string t in data.trophyCabinet)
            {
                RectTransform row = ScrollRow(content, 80f, CardAlt, null);
                Label(row, "🏆 " + t, 0.04f, 0f, 0.96f, 1f, 40, Emas, TextAnchor.MiddleLeft, true);
            }
        }
    }

    void ShowCareer()
    {
        screen = "career";
        OpaqueScreen();
        Header("KARIER MANAJER", delegate { ShowMarkas(); });
        CardPanel(uiRoot, 0.04f, 0.66f, 0.96f, 0.91f, Card);
        Label(uiRoot, "Bos " + data.clubs[0].name, 0.08f, 0.835f, 0.92f, 0.90f, 52, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Reputasi " + data.reputation + "/100  •  Trofi " + data.trophies +
            "\nKepercayaan direksi " + data.boardTrust + "%  •  Target " + data.boardTarget + " besar" +
            "\nDana " + FundsText() + (data.loanBalance > 0 ? "  •  Utang " + MoneyText(data.loanBalance) : ""),
            0.08f, 0.685f, 0.92f, 0.835f, 42, Putih, TextAnchor.MiddleCenter, false);
        BarMeter(uiRoot, 0.10f, 0.615f, 0.90f, 0.645f, data.reputation / 100f, Emas);
        Label(uiRoot, "Reputasi manajer — naik dari hasil + trofi, membuka tawaran klub besar.",
            0.04f, 0.565f, 0.96f, 0.61f, 36, TeksLembut, TextAnchor.MiddleCenter, false);
        if (data.pendingOfferClub > 0)
            MakeButton(uiRoot, "LIHAT TAWARAN KLUB", 0.10f, 0.485f, 0.90f, 0.555f,
                Emas, HijauGelap, 44, delegate { ShowOffer(); });
        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, data.pendingOfferClub > 0 ? 0.465f : 0.55f);
        RectTransform h = ScrollRow(content, 72f, Hijau, null);
        Label(h, "RIWAYAT KARIER", 0.04f, 0f, 0.96f, 1f, 42, Putih, TextAnchor.MiddleLeft, true);
        if (data.careerHistory.Count == 0)
        {
            RectTransform row = ScrollRow(content, 84f, Card, null);
            Label(row, "Karier baru dimulai.", 0.04f, 0f, 0.96f, 1f, 38, TeksLembut, TextAnchor.MiddleLeft, false);
        }
        for (int i = data.careerHistory.Count - 1; i >= 0; i--)
        {
            RectTransform row = ScrollRow(content, 84f, CardAlt, null);
            Label(row, data.careerHistory[i], 0.04f, 0f, 0.96f, 1f, 38, Putih, TextAnchor.MiddleLeft, false);
        }
    }

    void ShowSetPieces()
    {
        screen = "setpieces";
        OpaqueScreen();
        Header("EKSEKUTOR BOLA MATI", delegate { ShowFormation(); });
        EnsureTakers();
        Label(uiRoot, "Ketuk pemain untuk menjadikannya eksekutor. Atribut eksekutor berpengaruh ke peluang gol.",
            0.05f, 0.835f, 0.95f, 0.915f, 38, TeksLembut, TextAnchor.MiddleCenter, false);
        string[] kinds = { "PENALTI", "TENDANGAN BEBAS", "CORNER" };
        string[] current = { data.penTaker, data.fkTaker, data.cornerTaker };
        for (int k = 0; k < 3; k++)
        {
            int kind = k;
            float x0 = 0.03f + k * 0.325f;
            CardPanel(uiRoot, x0, 0.725f, x0 + 0.305f, 0.825f, Card);
            Label(uiRoot, kinds[k], x0 + 0.01f, 0.775f, x0 + 0.295f, 0.82f, 34, Emas, TextAnchor.MiddleCenter, true);
            Label(uiRoot, ShortName(current[k]), x0 + 0.01f, 0.73f, x0 + 0.295f, 0.775f, 40, Putih, TextAnchor.MiddleCenter, true);
            MakeButton(uiRoot, "OTOMATIS", x0, 0.665f, x0 + 0.305f, 0.718f, Hijau, Putih, 36,
                delegate
                {
                    PlayerData b = BestTaker(kind);
                    if (b != null) SetTaker(kind, b.name);
                    Save(); ShowSetPieces();
                });
        }
        RectTransform content = ScrollList(0.03f, 0.025f, 0.97f, 0.655f);
        List<PlayerData> sorted = new List<PlayerData>(data.players);
        sorted.Sort(delegate (PlayerData a, PlayerData b)
        { return (Attr(b, 1) + Attr(b, 2)).CompareTo(Attr(a, 1) + Attr(a, 2)); });
        foreach (PlayerData p in sorted)
        {
            if (p.pos == "GK") continue;
            PlayerData player = p;
            RectTransform row = ScrollRow(content, 96f, Card, null);
            AvatarBadge(row, p, 0.025f, 0.14f, 0.125f, 0.86f);
            Label(row, p.name, 0.145f, 0.48f, 0.55f, 0.95f, 40, Putih, TextAnchor.MiddleLeft, true);
            Label(row, "Tembak " + Attr(p, 1) + " • Umpan " + Attr(p, 2), 0.145f, 0.05f, 0.55f, 0.48f, 34, TeksLembut, TextAnchor.MiddleLeft, false);
            string[] tags = { "PEN", "FK", "CK" };
            for (int k = 0; k < 3; k++)
            {
                int kind = k;
                bool active = current[k] == p.name;
                float bx = 0.56f + k * 0.145f;
                MakeButton(row, tags[k], bx, 0.18f, bx + 0.13f, 0.82f,
                    active ? Emas : Hijau, active ? HijauGelap : Putih, 36,
                    delegate { SetTaker(kind, player.name); Save(); ShowSetPieces(); });
            }
        }
    }

    void SetTaker(int kind, string name)
    {
        if (kind == 0) data.penTaker = name;
        else if (kind == 1) data.fkTaker = name;
        else data.cornerTaker = name;
    }

    // ================= 3D: material & primitif =================

    readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();

    Material Mat(Color c)
    {
        Material m;
        if (matCache.TryGetValue(c, out m)) return m;
        Shader sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
        if (c.a < 0.999f && m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
        }
        matCache[c] = m;
        return m;
    }

    Material GlowMat(Color c)
    {
        Material m = Mat(c);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 0.85f);
        }
        return m;
    }

    GameObject Prim(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = Mat(color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);
        return go;
    }

    void Label3D(Transform parent, string text, Vector3 pos, Color color, float size)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.fontStyle = FontStyle.Bold;
        go.transform.rotation = Quaternion.Euler(32f, 0f, 0f);
    }

    // Garis lapangan utuh: pita rumput, tepi, tengah, lingkaran penuh mulus
    // (segmen tipis tangensial rapat), kotak penalti + kotak kecil + titik.
    void BuildPitch(Transform parent, float w, float l)
    {
        int bands = 10;
        for (int i = 0; i < bands; i++)
        {
            float z = -l / 2f + l * (i + 0.5f) / bands;
            Color grass = i % 2 == 0 ? new Color(0.14f, 0.56f, 0.24f)
                                     : new Color(0.11f, 0.49f, 0.20f);
            Prim(parent, PrimitiveType.Cube, new Vector3(0f, -0.10f, z),
                new Vector3(w, 0.2f, l / bands + 0.02f), grass);
        }
        Color line = Color.white;
        float t = 0.16f, y = 0.015f, h = 0.03f;
        // tepi + tengah
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, l / 2f - t / 2f), new Vector3(w, h, t), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, -l / 2f + t / 2f), new Vector3(w, h, t), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(w / 2f - t / 2f, y, 0f), new Vector3(t, h, l), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(-w / 2f + t / 2f, y, 0f), new Vector3(t, h, l), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(w, h, t), line);
        // lingkaran tengah mulus
        float radius = w * 0.17f;
        int segs = 56;
        float segLen = 2f * Mathf.PI * radius / segs + 0.03f;
        for (int i = 0; i < segs; i++)
        {
            float a = i / (float)segs * Mathf.PI * 2f;
            GameObject seg = Prim(parent, PrimitiveType.Cube,
                new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius),
                new Vector3(segLen, h, t), line);
            seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg - 90f, 0f);
        }
        Prim(parent, PrimitiveType.Cylinder, new Vector3(0f, y, 0f),
            new Vector3(0.34f, h / 2f, 0.34f), line);
        // kotak penalti + kotak kecil + titik penalti, dua sisi
        for (int s = -1; s <= 1; s += 2)
        {
            float gz = s * l / 2f;
            float boxD = l * 0.15f, boxW = w * 0.58f;
            Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, gz - s * boxD),
                new Vector3(boxW, h, t), line);
            Prim(parent, PrimitiveType.Cube, new Vector3(-boxW / 2f, y, gz - s * boxD / 2f),
                new Vector3(t, h, boxD), line);
            Prim(parent, PrimitiveType.Cube, new Vector3(boxW / 2f, y, gz - s * boxD / 2f),
                new Vector3(t, h, boxD), line);
            float smallD = l * 0.06f, smallW = w * 0.30f;
            Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, gz - s * smallD),
                new Vector3(smallW, h, t), line);
            Prim(parent, PrimitiveType.Cube, new Vector3(-smallW / 2f, y, gz - s * smallD / 2f),
                new Vector3(t, h, smallD), line);
            Prim(parent, PrimitiveType.Cube, new Vector3(smallW / 2f, y, gz - s * smallD / 2f),
                new Vector3(t, h, smallD), line);
            Prim(parent, PrimitiveType.Cylinder, new Vector3(0f, y, gz - s * l * 0.105f),
                new Vector3(0.30f, h / 2f, 0.30f), line);
            BuildGoal(parent, new Vector3(0f, 0f, gz), s);
        }
        // bendera sudut
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 cp = new Vector3(sx * (w / 2f - 0.1f), 0f, sz * (l / 2f - 0.1f));
                Prim(parent, PrimitiveType.Cylinder, cp + new Vector3(0f, 0.55f, 0f),
                    new Vector3(0.05f, 0.55f, 0.05f), Emas);
                Prim(parent, PrimitiveType.Cube, cp + new Vector3(-sx * 0.22f, 1.0f, 0f),
                    new Vector3(0.45f, 0.3f, 0.04f), Merah);
            }
    }

    void BuildGoal(Transform parent, Vector3 pos, float dir)
    {
        float gw = 5.2f, gh = 1.9f;
        Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(-gw / 2f, gh / 2f, 0f),
            new Vector3(0.14f, gh / 2f, 0.14f), Color.white);
        Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(gw / 2f, gh / 2f, 0f),
            new Vector3(0.14f, gh / 2f, 0.14f), Color.white);
        GameObject bar = Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(0f, gh, 0f),
            new Vector3(0.14f, gw / 2f, 0.14f), Color.white);
        bar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        // jaring belakang + atap jaring (transparan lembut)
        Color net = new Color(1f, 1f, 1f, 0.30f);
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, gh / 2f, dir * 1.0f),
            new Vector3(gw, gh, 0.05f), net);
        GameObject top = Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, gh - 0.15f, dir * 0.5f),
            new Vector3(gw, 0.05f, 1.05f), net);
        top.transform.rotation = Quaternion.Euler(dir * 16f, 0f, 0f);
    }

    // Tribun 4 sisi bertingkat + penonton + atap + lampu + papan iklan + skor.
    void BuildStadium(Transform root, bool withBuildings)
    {
        Color[] standColors =
        {
            new Color(0.78f, 0.20f, 0.18f), new Color(0.18f, 0.34f, 0.78f),
            new Color(0.92f, 0.72f, 0.22f), new Color(0.22f, 0.62f, 0.38f)
        };
        Color concrete = new Color(0.55f, 0.58f, 0.62f);
        for (int side = 0; side < 4; side++)
        {
            for (int step = 0; step < 4; step++)
            {
                float h = 1.1f + step * 1.05f;
                Vector3 pos, scale;
                if (side == 0) { pos = new Vector3(0f, h / 2f, 20.6f + step * 1.55f); scale = new Vector3(31f, h, 1.55f); }
                else if (side == 1) { pos = new Vector3(0f, h / 2f, -20.6f - step * 1.55f); scale = new Vector3(31f, h, 1.55f); }
                else if (side == 2) { pos = new Vector3(15.2f + step * 1.55f, h / 2f, 0f); scale = new Vector3(1.55f, h, 41f); }
                else { pos = new Vector3(-15.2f - step * 1.55f, h / 2f, 0f); scale = new Vector3(1.55f, h, 41f); }
                Prim(root, PrimitiveType.Cube, pos, scale,
                    step == 3 ? concrete : standColors[side]);
            }
        }
        // atap tribun jauh + tiang penyangga
        Prim(root, PrimitiveType.Cube, new Vector3(0f, 6.6f, 24.6f),
            new Vector3(33f, 0.35f, 6.5f), new Color(0.13f, 0.28f, 0.52f));
        Prim(root, PrimitiveType.Cube, new Vector3(0f, 6.35f, 21.6f),
            new Vector3(33f, 0.18f, 0.5f), Emas);
        for (int i = -2; i <= 2; i++)
            Prim(root, PrimitiveType.Cylinder, new Vector3(i * 7.5f, 3.3f, 27f),
                new Vector3(0.3f, 3.3f, 0.3f), concrete);
        // atap samping
        Prim(root, PrimitiveType.Cube, new Vector3(18.6f, 5.9f, 0f),
            new Vector3(5.5f, 0.3f, 43f), new Color(0.13f, 0.28f, 0.52f));
        Prim(root, PrimitiveType.Cube, new Vector3(-18.6f, 5.9f, 0f),
            new Vector3(5.5f, 0.3f, 43f), new Color(0.13f, 0.28f, 0.52f));

        // lampu sorot 4 sudut menyala
        Vector3[] lampPos =
        {
            new Vector3(-16.5f, 0f, 20.5f), new Vector3(16.5f, 0f, 20.5f),
            new Vector3(-16.5f, 0f, -20.5f), new Vector3(16.5f, 0f, -20.5f)
        };
        foreach (Vector3 p in lampPos)
        {
            Prim(root, PrimitiveType.Cylinder, p + new Vector3(0f, 4.6f, 0f),
                new Vector3(0.32f, 4.6f, 0.32f), new Color(0.32f, 0.35f, 0.40f));
            GameObject head = Prim(root, PrimitiveType.Cube, p + new Vector3(0f, 9.5f, 0f),
                new Vector3(2.8f, 1.3f, 0.35f), new Color(0.20f, 0.22f, 0.26f));
            head.transform.LookAt(new Vector3(0f, 0f, 0f));
            for (int lx = -1; lx <= 1; lx++)
                for (int ly = 0; ly < 2; ly++)
                {
                    GameObject bulb = Prim(head.transform, PrimitiveType.Sphere,
                        new Vector3(lx * 0.30f, -0.22f + ly * 0.44f, -0.55f),
                        new Vector3(0.16f, 0.34f, 0.16f), new Color(1f, 0.97f, 0.78f));
                    bulb.GetComponent<Renderer>().sharedMaterial =
                        GlowMat(new Color(1f, 0.97f, 0.78f));
                }
        }

        // papan skor di tribun jauh
        Prim(root, PrimitiveType.Cube, new Vector3(0f, 5.1f, 25.4f),
            new Vector3(9f, 2.6f, 0.4f), new Color(0.04f, 0.08f, 0.14f));
        Label3D(root, "BOS KLUB", new Vector3(0f, 5.55f, 25.1f), Emas, 0.16f);
        Label3D(root, "STADION GARUDA", new Vector3(0f, 4.55f, 25.1f), Putih, 0.10f);

        // papan iklan keliling + kata
        int adIdx = 0;
        for (int i = 0; i < 7; i++)
        {
            float x = -12.6f + i * 4.2f;
            foreach (float z in new float[] { 19.3f, -19.3f })
            {
                GameObject ad = Prim(root, PrimitiveType.Cube, new Vector3(x, 0.55f, z),
                    new Vector3(4.0f, 1.1f, 0.22f), AdPalette[adIdx % AdPalette.Length]);
                adBoards.Add(ad.GetComponent<Renderer>());
                Label3D(root, AdWords[adIdx % AdWords.Length],
                    new Vector3(x, 0.62f, z + (z > 0 ? -0.16f : 0.16f)), Putih, 0.085f);
                adIdx++;
            }
        }
        for (int i = 0; i < 9; i++)
        {
            float z = -16.8f + i * 4.2f;
            foreach (float x in new float[] { 13.9f, -13.9f })
            {
                GameObject ad = Prim(root, PrimitiveType.Cube, new Vector3(x, 0.55f, z),
                    new Vector3(0.22f, 1.1f, 4.0f), AdPalette[adIdx % AdPalette.Length]);
                adBoards.Add(ad.GetComponent<Renderer>());
                adIdx++;
            }
        }

        // penonton: badan + kepala, warna beragam, melompat
        Color[] crowdColors =
        {
            Color.white, Emas, new Color(0.85f, 0.2f, 0.2f),
            new Color(0.2f, 0.4f, 0.9f), new Color(0.2f, 0.8f, 0.4f),
            new Color(0.95f, 0.55f, 0.75f), new Color(0.3f, 0.85f, 0.85f)
        };
        Color[] skinColors =
        {
            new Color(0.92f, 0.72f, 0.55f), new Color(0.78f, 0.55f, 0.38f),
            new Color(0.60f, 0.40f, 0.26f)
        };
        System.Random crowdRng = new System.Random(12345);
        for (int i = 0; i < 120; i++)
        {
            int side = i % 4;
            int row = crowdRng.Next(0, 3);
            float along = -1f + 2f * (float)crowdRng.NextDouble();
            Vector3 pos;
            if (side == 0) pos = new Vector3(along * 14f, 1.55f + row * 1.05f, 20.6f + row * 1.55f);
            else if (side == 1) pos = new Vector3(along * 14f, 1.55f + row * 1.05f, -20.6f - row * 1.55f);
            else if (side == 2) pos = new Vector3(15.2f + row * 1.55f, 1.55f + row * 1.05f, along * 19f);
            else pos = new Vector3(-15.2f - row * 1.55f, 1.55f + row * 1.05f, along * 19f);
            GameObject fan = new GameObject("Penonton");
            fan.transform.SetParent(root, false);
            fan.transform.localPosition = pos;
            Prim(fan.transform, PrimitiveType.Capsule, new Vector3(0f, 0.05f, 0f),
                new Vector3(0.52f, 0.42f, 0.52f), crowdColors[i % crowdColors.Length]);
            Prim(fan.transform, PrimitiveType.Sphere, new Vector3(0f, 0.62f, 0f),
                new Vector3(0.40f, 0.40f, 0.40f), skinColors[i % skinColors.Length]);
            crowd.Add(fan.transform);
            crowdBaseY.Add(pos.y);
        }

        // bendera klub
        Vector3[] flagPos =
        {
            new Vector3(-13.2f, 0f, 18.2f), new Vector3(13.2f, 0f, 18.2f),
            new Vector3(-13.2f, 0f, -18.2f), new Vector3(13.2f, 0f, -18.2f)
        };
        foreach (Vector3 fp in flagPos)
        {
            Prim(root, PrimitiveType.Cylinder, fp + new Vector3(0f, 3f, 0f),
                new Vector3(0.12f, 3f, 0.12f), Color.white);
            GameObject flag = Prim(root, PrimitiveType.Cube, fp + new Vector3(0.95f, 5.45f, 0f),
                new Vector3(1.9f, 1.05f, 0.07f), new Color(0.85f, 0.15f, 0.15f));
            Prim(flag.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(1.02f, 0.34f, 1.15f), Emas);
            flags.Add(flag.transform);
        }

        if (withBuildings)
        {
            BuildBuilding(root, new Vector3(-25f, 0f, 15f), new Color(0.96f, 0.86f, 0.62f),
                new Color(0.75f, 0.30f, 0.20f), "AKADEMI");
            BuildBuilding(root, new Vector3(25f, 0f, 15f), new Color(0.92f, 0.96f, 0.99f),
                new Color(0.20f, 0.60f, 0.75f), "KLINIK");
            BuildBuilding(root, new Vector3(25f, 0f, -15f), new Color(0.86f, 0.89f, 0.94f),
                new Color(0.15f, 0.30f, 0.55f), "KANTOR");
            BuildBuilding(root, new Vector3(-25f, 0f, -15f), new Color(0.93f, 0.81f, 0.66f),
                new Color(0.35f, 0.55f, 0.25f), "MESS");
            // jalan + parkir
            Prim(root, PrimitiveType.Cube, new Vector3(0f, -0.28f, -31f),
                new Vector3(64f, 0.12f, 5f), new Color(0.22f, 0.23f, 0.26f));
            for (int i = 0; i < 9; i++)
                Prim(root, PrimitiveType.Cube, new Vector3(-28f + i * 7f, -0.20f, -31f),
                    new Vector3(2.6f, 0.05f, 0.3f), Color.white);
            // pohon dua lapis
            for (int i = 0; i < 16; i++)
            {
                float x = -31.5f + (i % 8) * 9f;
                float z = i < 8 ? 31f : -36f;
                Prim(root, PrimitiveType.Cylinder, new Vector3(x, 0.9f, z),
                    new Vector3(0.42f, 0.9f, 0.42f), new Color(0.45f, 0.30f, 0.18f));
                Prim(root, PrimitiveType.Sphere, new Vector3(x, 2.7f, z),
                    new Vector3(2.5f, 2.5f, 2.5f), new Color(0.11f, 0.48f, 0.21f));
                Prim(root, PrimitiveType.Sphere, new Vector3(x + 0.7f, 3.6f, z),
                    new Vector3(1.7f, 1.7f, 1.7f), new Color(0.16f, 0.58f, 0.26f));
            }
        }
    }

    void BuildBuilding(Transform parent, Vector3 pos, Color wall, Color roof, string label)
    {
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 2.1f, 0f),
            new Vector3(8.5f, 4.2f, 7.5f), wall);
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 4.45f, 0f),
            new Vector3(9.5f, 0.5f, 8.5f), roof);
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 4.95f, 0f),
            new Vector3(6.5f, 0.55f, 5.5f), roof);
        for (int i = -1; i <= 1; i++)
            for (int j = 0; j < 2; j++)
                Prim(parent, PrimitiveType.Cube,
                    pos + new Vector3(i * 2.4f, 1.5f + j * 1.9f, -3.80f),
                    new Vector3(1.3f, 1.2f, 0.1f), new Color(0.55f, 0.82f, 0.96f));
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 0.9f, -3.80f),
            new Vector3(1.6f, 1.8f, 0.12f), new Color(0.30f, 0.20f, 0.12f));
        Label3D(parent, label, pos + new Vector3(0f, 6.0f, 0f), Emas, 0.15f);
    }

    void BuildDiorama()
    {
        dioramaRoot = new GameObject("Diorama");
        Transform root = dioramaRoot.transform;
        Prim(root, PrimitiveType.Cube, new Vector3(0f, -0.65f, 0f),
            new Vector3(74f, 1f, 88f), new Color(0.12f, 0.40f, 0.19f));
        BuildPitch(root, 24f, 36f);
        BuildStadium(root, true);
    }

    // Pemain prosedural manusiawi: kepala+rambut, jersey bergaris, lengan,
    // celana, kaki berkaos+sepatu, bayangan blob. Kaki/lengan berporos
    // untuk animasi lari. Mengembalikan root; poros disimpan ke daftar.
    Transform BuildPlayerFigure(Transform parent, Vector3 pos, Color jersey, bool keeper, int seed)
    {
        GameObject go = new GameObject("Pemain");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Transform t = go.transform;
        Color shirt = keeper ? Emas : jersey;
        Color stripe = keeper ? HijauGelap : Color.white;
        Color shorts = keeper ? HijauGelap : new Color(0.10f, 0.10f, 0.16f);
        Color[] skins =
        {
            new Color(0.92f, 0.72f, 0.55f), new Color(0.78f, 0.55f, 0.38f),
            new Color(0.60f, 0.40f, 0.26f)
        };
        Color skin = skins[Mathf.Abs(seed) % skins.Length];
        Color[] hairs =
        {
            new Color(0.08f, 0.06f, 0.05f), new Color(0.25f, 0.16f, 0.10f),
            new Color(0.05f, 0.05f, 0.08f)
        };
        Color hair = hairs[Mathf.Abs(seed + 1) % hairs.Length];

        // bayangan blob
        Prim(t, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f),
            new Vector3(0.95f, 0.02f, 0.95f), new Color(0f, 0f, 0f, 0.32f));
        // kaki berporos pinggul
        Transform legL = MakeLimb(t, new Vector3(-0.17f, 0.92f, 0f), shorts, skin, shirt);
        Transform legR = MakeLimb(t, new Vector3(0.17f, 0.92f, 0f), shorts, skin, shirt);
        // celana + badan jersey bergaris
        Prim(t, PrimitiveType.Cube, new Vector3(0f, 0.98f, 0f),
            new Vector3(0.62f, 0.34f, 0.42f), shorts);
        Prim(t, PrimitiveType.Capsule, new Vector3(0f, 1.42f, 0f),
            new Vector3(0.72f, 0.52f, 0.52f), shirt);
        Prim(t, PrimitiveType.Cube, new Vector3(0f, 1.42f, 0.24f),
            new Vector3(0.20f, 0.78f, 0.08f), stripe);
        Prim(t, PrimitiveType.Cube, new Vector3(0f, 1.42f, -0.24f),
            new Vector3(0.20f, 0.78f, 0.08f), stripe);
        // lengan berporos bahu (lengan baju + kulit)
        Transform armLp = MakeArm(t, new Vector3(-0.44f, 1.72f, 0f), shirt, skin);
        Transform armRp = MakeArm(t, new Vector3(0.44f, 1.72f, 0f), shirt, skin);
        // kepala + rambut
        Prim(t, PrimitiveType.Sphere, new Vector3(0f, 2.08f, 0f),
            new Vector3(0.52f, 0.56f, 0.52f), skin);
        GameObject hairGo = Prim(t, PrimitiveType.Sphere, new Vector3(0f, 2.22f, -0.04f),
            new Vector3(0.55f, 0.42f, 0.55f), hair);
        hairGo.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);

        limbL.Add(legL); limbR.Add(legR); armL.Add(armLp); armR.Add(armRp);
        runPhase.Add(seed * 1.37f);
        return t;
    }

    Transform MakeLimb(Transform parent, Vector3 hip, Color shorts, Color skin, Color sock)
    {
        GameObject pivot = new GameObject("Kaki");
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = hip;
        Prim(pivot.transform, PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f),
            new Vector3(0.26f, 0.26f, 0.26f), shorts);
        Prim(pivot.transform, PrimitiveType.Capsule, new Vector3(0f, -0.58f, 0f),
            new Vector3(0.20f, 0.24f, 0.20f), skin);
        Prim(pivot.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.78f, 0f),
            new Vector3(0.21f, 0.10f, 0.21f), sock);
        Prim(pivot.transform, PrimitiveType.Cube, new Vector3(0f, -0.90f, 0.10f),
            new Vector3(0.24f, 0.13f, 0.46f), new Color(0.08f, 0.08f, 0.10f));
        return pivot.transform;
    }

    Transform MakeArm(Transform parent, Vector3 shoulder, Color sleeve, Color skin)
    {
        GameObject pivot = new GameObject("Lengan");
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = shoulder;
        Prim(pivot.transform, PrimitiveType.Capsule, new Vector3(0f, -0.16f, 0f),
            new Vector3(0.24f, 0.20f, 0.24f), sleeve);
        Prim(pivot.transform, PrimitiveType.Capsule, new Vector3(0f, -0.48f, 0f),
            new Vector3(0.18f, 0.24f, 0.18f), skin);
        pivot.transform.rotation = Quaternion.Euler(0f, 0f, shoulder.x < 0 ? 10f : -10f);
        return pivot.transform;
    }

    Transform BuildBall(Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject("Bola");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Prim(go.transform, PrimitiveType.Sphere, Vector3.zero,
            new Vector3(0.66f, 0.66f, 0.66f), Color.white);
        // bercak hitam pentagonal sederhana di permukaan
        Vector3[] patches =
        {
            new Vector3(0f, 0.30f, 0.12f), new Vector3(0.28f, 0.08f, 0.14f),
            new Vector3(-0.28f, 0.08f, 0.14f), new Vector3(0.16f, -0.24f, 0.18f),
            new Vector3(-0.16f, -0.24f, 0.18f), new Vector3(0f, 0.05f, -0.32f),
            new Vector3(0.24f, 0.20f, -0.18f), new Vector3(-0.24f, 0.20f, -0.18f)
        };
        foreach (Vector3 p in patches)
        {
            GameObject patch = Prim(go.transform, PrimitiveType.Sphere, p,
                new Vector3(0.24f, 0.24f, 0.24f), new Color(0.07f, 0.07f, 0.09f));
            patch.transform.LookAt(go.transform.position + p * 2f);
        }
        Prim(go.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.30f, 0f),
            new Vector3(0.55f, 0.015f, 0.55f), new Color(0f, 0f, 0f, 0.30f));
        return go.transform;
    }

    // ================= pertandingan =================

    void StartMatch()
    {
        if (data == null || matchRunning) return;
        screen = "match";
        MaybeAutoCup();
        matchIsCup = data.cupPending && CupDueNow() && data.cupOpponent > 0;
        opponentIdx = matchIsCup ? data.cupOpponent : OpponentThisWeek();
        scoreUs = 0; scoreThem = 0;
        matchMinute = 0f;
        subsLeft = 3;
        eventTimer = 3f;
        ballTimer = 0f;
        matchEnded = false;
        statPossUs = 50;
        statShotsUs = statShotsThem = statOnUs = statOnThem = 0;
        matchScorers.Clear();
        matchCards.Clear();
        matchAssisters.Clear();
        matchRatings.Clear();
        matchCardsUs = matchCardsThem = matchRedUs = matchRedThem = 0;
        suspendedAtStart.Clear();
        foreach (PlayerData p in data.players) if (p.suspended > 0) suspendedAtStart.Add(p);
        EnsureTakers();
        matchXI.Clear();
        foreach (PlayerData p in StartingXI()) matchXI.Add(p);

        if (dioramaRoot != null) dioramaRoot.SetActive(false);
        BuildMatchScene();
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 34f, -33f);
            cam.transform.LookAt(new Vector3(0f, 0f, 1f));
        }

        ClearUI();
        Panel(uiRoot, 0f, 0.905f, 1f, 1f, BgPanel, false);
        Panel(uiRoot, 0f, 0.901f, 1f, 0.905f, Emas, false);
        matchScoreText = Label(uiRoot, "", 0.03f, 0.905f, 0.97f, 1f, 50, Putih,
            TextAnchor.MiddleCenter, true);

        Panel(uiRoot, 0f, 0f, 1f, 0.215f, BgPanel, false);
        Panel(uiRoot, 0f, 0.215f, 1f, 0.219f, Emas, false);
        matchStatsText = Label(uiRoot, "", 0.03f, 0.168f, 0.97f, 0.212f, 36, Emas,
            TextAnchor.MiddleCenter, true);
        matchCommentText = Label(uiRoot,
            (matchIsCup ? "PIALA " + CupRoundName(data.cupRound) + " — Kick-off! " : "Kick-off! ") +
            data.clubs[0].name + " vs " + data.clubs[opponentIdx].name,
            0.04f, 0.105f, 0.96f, 0.168f, 42, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "MENYERANG", 0.03f, 0.018f, 0.34f, 0.095f, Merah, Putih, 42,
            delegate { data.style = 2; Comment("Instruksi: menyerang habis-habisan!"); });
        MakeButton(uiRoot, "BERTAHAN", 0.355f, 0.018f, 0.645f, 0.095f, Biru, Putih, 42,
            delegate { data.style = 0; Comment("Instruksi: rapatkan pertahanan!"); });
        MakeButton(uiRoot, "GANTI PEMAIN", 0.66f, 0.018f, 0.97f, 0.095f, Hijau, Putih, 42,
            delegate { MakeSub(); });

        UpdateScoreText();
        UpdateStatsText();
        matchRunning = true;
    }

    void PruneSceneLists()
    {
        flags.RemoveAll(delegate (Transform t) { return t == null; });
        for (int i = crowd.Count - 1; i >= 0; i--)
            if (crowd[i] == null) { crowd.RemoveAt(i); crowdBaseY.RemoveAt(i); }
        adBoards.RemoveAll(delegate (Renderer r) { return r == null; });
    }

    void BuildMatchScene()
    {
        if (matchRoot != null) Destroy(matchRoot);
        PruneSceneLists();
        matchRoot = new GameObject("Match");
        Transform root = matchRoot.transform;
        matchPlayers.Clear(); matchHome.Clear(); matchIsUs.Clear();
        limbL.Clear(); limbR.Clear(); armL.Clear(); armR.Clear(); runPhase.Clear();

        Prim(root, PrimitiveType.Cube, new Vector3(0f, -0.65f, 0f),
            new Vector3(64f, 1f, 78f), new Color(0.12f, 0.40f, 0.19f));
        BuildPitch(root, 24f, 36f);
        BuildStadium(root, false);

        ClubData us = data.clubs[0];
        ClubData them = data.clubs[opponentIdx];
        Vector2[] pts = FormationPoints(data.formation);
        Vector2[] ptsThem = FormationPoints("4-4-2");
        for (int i = 0; i < 11; i++)
        {
            Vector3 home = new Vector3(pts[i].x * 10f, 0f, pts[i].y * 15.5f);
            matchPlayers.Add(BuildPlayerFigure(root, home,
                new Color(us.r, us.g, us.b), i == 0, i));
            matchHome.Add(home);
            matchIsUs.Add(true);
        }
        for (int i = 0; i < 11; i++)
        {
            Vector3 home = new Vector3(-ptsThem[i].x * 10f, 0f, -ptsThem[i].y * 15.5f);
            matchPlayers.Add(BuildPlayerFigure(root, home,
                new Color(them.r, them.g, them.b), i == 0, i + 11));
            matchHome.Add(home);
            matchIsUs.Add(false);
        }
        ball = BuildBall(root, new Vector3(0f, 0.34f, 0f));
        ballTarget = new Vector3(0f, 0.34f, 0f);
    }

    void Comment(string text)
    {
        if (matchCommentText != null) matchCommentText.text = text;
    }

    void UpdateScoreText()
    {
        if (matchScoreText == null || data == null) return;
        int min = Mathf.Min(90, Mathf.FloorToInt(matchMinute));
        matchScoreText.text = data.clubs[0].name + "  " + scoreUs + " - " + scoreThem + "  " +
            data.clubs[opponentIdx].name + "   " + min + "'";
    }

    void UpdateStatsText()
    {
        if (matchStatsText == null) return;
        matchStatsText.text = "Bola " + statPossUs + "%-" + (100 - statPossUs) +
            "%  •  Tembakan " + statShotsUs + "-" + statShotsThem +
            "  •  Kartu " + matchCardsUs + "-" + matchCardsThem +
            (matchRedUs + matchRedThem > 0 ? "  •  Merah " + matchRedUs + "-" + matchRedThem : "");
    }

    void MakeSub()
    {
        if (!matchRunning) return;
        if (subsLeft <= 0) { Comment("Pergantian pemain sudah habis."); return; }
        // ganti pemain inti paling lelah (bukan kiper) dengan cadangan seposisi terbaik
        PlayerData tired = null;
        foreach (PlayerData p in matchXI)
            if (p.pos != "GK" && (tired == null || p.fitness < tired.fitness)) tired = p;
        PlayerData fresh = null;
        if (tired != null)
            foreach (PlayerData p in data.players)
                if (!matchXI.Contains(p) && p.injuredWeeks <= 0 && p.suspended <= 0 && p.pos == tired.pos &&
                    (fresh == null || PlayerForm(p) > PlayerForm(fresh)))
                    fresh = p;
        if (tired == null || fresh == null)
        {
            Comment("Tidak ada cadangan seposisi yang siap.");
            return;
        }
        subsLeft--;
        matchXI.Remove(tired);
        matchXI.Add(fresh);
        fresh.moral = Mathf.Min(100, fresh.moral + 3);
        tired.moral = Mathf.Max(5, tired.moral - 1);
        Comment(fresh.name + " masuk menggantikan " + tired.name +
            ". Sisa pergantian: " + subsLeft);
    }

    void UpdateMatch(float dt)
    {
        matchMinute += dt; // 1 menit laga = 1 detik nyata, total ±90 detik
        if (matchMinute >= 90f)
        {
            matchMinute = 90f;
            UpdateScoreText();
            EndMatch();
            return;
        }
        UpdateScoreText();
        if (ball != null && cam != null)
        {
            Vector3 camPos = new Vector3(ball.position.x * 0.30f, 34f,
                -33f + ball.position.z * 0.16f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, camPos, dt * 2.2f);
            cam.transform.LookAt(new Vector3(ball.position.x * 0.45f, 0f,
                1f + ball.position.z * 0.22f));
        }

        ballTimer -= dt;
        if (ballTimer <= 0f && matchPlayers.Count > 0)
        {
            ballTimer = 0.9f + (float)rng.NextDouble() * 0.9f;
            int idx = rng.Next(matchPlayers.Count);
            if (matchPlayers[idx] != null)
                ballTarget = matchPlayers[idx].position + new Vector3(0f, 0.34f, 0f);
        }
        if (ball != null)
        {
            Vector3 before = ball.position;
            ball.position = Vector3.MoveTowards(ball.position, ballTarget, dt * 15f);
            Vector3 delta = ball.position - before;
            if (delta.sqrMagnitude > 0.0001f)
                ball.Rotate(Vector3.Cross(Vector3.up, delta.normalized),
                    delta.magnitude * 90f, Space.World);
        }

        Vector3 ballPos = ball != null ? ball.position : Vector3.zero;
        int chaseA = -1, chaseB = -1;
        float bestA = 1e9f, bestB = 1e9f;
        for (int i = 0; i < matchPlayers.Count; i++)
        {
            if (matchPlayers[i] == null) continue;
            float d = Vector3.Distance(matchPlayers[i].position, ballPos);
            if (matchIsUs[i] && d < bestA) { bestA = d; chaseA = i; }
            if (!matchIsUs[i] && d < bestB) { bestB = d; chaseB = i; }
        }
        for (int i = 0; i < matchPlayers.Count; i++)
        {
            Transform tr = matchPlayers[i];
            if (tr == null) continue;
            Vector3 home = matchHome[i];
            Vector3 target = new Vector3(home.x + ballPos.x * 0.18f, 0f,
                home.z + ballPos.z * 0.30f);
            float speed = 3.4f;
            if (i == chaseA || i == chaseB)
            {
                target = new Vector3(ballPos.x, 0f, ballPos.z);
                speed = 6.8f;
            }
            Vector3 prev = tr.position;
            Vector3 next = Vector3.MoveTowards(prev, target, dt * speed);
            float moved = Vector3.Distance(prev, next);
            runPhase[i] += dt * (4f + speed * 1.6f) * (moved > 0.001f ? 1f : 0.25f);
            float swing = Mathf.Sin(runPhase[i]) * (moved > 0.001f ? 38f : 4f);
            if (i < limbL.Count && limbL[i] != null)
            {
                limbL[i].localRotation = Quaternion.Euler(swing, 0f, 0f);
                limbR[i].localRotation = Quaternion.Euler(-swing, 0f, 0f);
                armL[i].localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 10f);
                armR[i].localRotation = Quaternion.Euler(swing * 0.7f, 0f, -10f);
            }
            next.y = Mathf.Abs(Mathf.Sin(runPhase[i])) * (moved > 0.001f ? 0.09f : 0.015f);
            Vector3 dir = target - prev;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.16f)
                tr.rotation = Quaternion.Slerp(tr.rotation,
                    Quaternion.LookRotation(dir), dt * 8f);
            tr.position = next;
        }

        eventTimer -= dt;
        if (eventTimer <= 0f)
        {
            eventTimer = 3.2f + (float)rng.NextDouble() * 3.2f;
            if (data.autoSub && matchMinute >= 58f && subsLeft > 0)
            {
                PlayerData tired = null;
                foreach (PlayerData p in matchXI)
                    if (p.pos != "GK" && p.fitness - matchMinute * 0.28f < 42f &&
                        (tired == null || p.fitness < tired.fitness)) tired = p;
                if (tired != null) { MakeSub(); UpdateStatsText(); return; }
            }
            MatchEvent();
        }
    }

    float AttackStrength(bool us)
    {
        if (us)
        {
            float s = TeamStrength();
            if (data.style == 2) s += 2.6f;
            if (data.style == 0) s -= 1.6f;
            if (data.training == 0) s += 2.2f;   // latihan menyerang
            if (data.training == 4) s -= 0.6f;   // istirahat
            s -= matchRedUs * 4.5f;              // main 10 orang
            return s;
        }
        float t = data.clubs[opponentIdx].strength;
        if (data.style == 0) t -= 2.2f;
        if (data.style == 2) t += 1.6f;
        if (data.training == 1) t -= 2.2f;       // latihan bertahan
        t -= matchRedThem * 4.5f;
        return t;
    }

    PlayerData PickScorer()
    {
        // penyerang & gelandang inti paling berpeluang
        List<PlayerData> pool = new List<PlayerData>();
        foreach (PlayerData p in matchXI)
        {
            int w = p.pos == "FW" ? 5 : p.pos == "MF" ? 3 : p.pos == "DF" ? 1 : 0;
            for (int i = 0; i < w; i++) pool.Add(p);
        }
        if (pool.Count == 0) return matchXI.Count > 0 ? matchXI[0] : null;
        return pool[rng.Next(pool.Count)];
    }

    void RecordScorer(string name, string club) { RecordScorer(name, club, false); }

    void RecordScorer(string name, string club, bool assist)
    {
        bool found = false;
        foreach (ScorerData s in data.scorers)
            if (s.name == name && s.club == club)
            { if (assist) s.assists++; else s.goals++; found = true; break; }
        if (!found)
        {
            ScorerData ns = new ScorerData();
            ns.name = name; ns.club = club;
            if (assist) ns.assists = 1; else ns.goals = 1;
            data.scorers.Add(ns);
        }
        if (club == data.clubs[0].name)
        {
            bool foundAll = false;
            foreach (ScorerData s in data.allTimeScorers)
                if (s.name == name)
                { if (assist) s.assists++; else s.goals++; s.club = club; foundAll = true; break; }
            if (!foundAll)
            {
                ScorerData ns = new ScorerData();
                ns.name = name; ns.club = club;
                if (assist) ns.assists = 1; else ns.goals = 1;
                data.allTimeScorers.Add(ns);
            }
        }
    }

    void BumpRating(PlayerData p, float delta)
    {
        if (p == null) return;
        float cur;
        if (!matchRatings.TryGetValue(p.name, out cur)) cur = 6.5f;
        matchRatings[p.name] = Mathf.Clamp(cur + delta, 6.0f, 10.0f);
    }

    PlayerData PickAssister(PlayerData scorer)
    {
        List<PlayerData> pool = new List<PlayerData>();
        foreach (PlayerData p in matchXI)
        {
            if (p == scorer || p.pos == "GK") continue;
            int w = p.pos == "MF" ? 4 : p.pos == "FW" ? 3 : 1;
            for (int i = 0; i < w; i++) pool.Add(p);
        }
        return pool.Count > 0 ? pool[rng.Next(pool.Count)] : null;
    }

    void OurGoal(PlayerData scorer, string how)
    {
        scoreUs++; statShotsUs++; statOnUs++;
        string scorerName = scorer != null ? scorer.name : "Pemain kita";
        if (scorer != null) { scorer.goals++; scorer.allGoals++; BumpRating(scorer, 0.8f); }
        RecordScorer(scorerName, data.clubs[0].name);
        string assistText = "";
        if (rng.NextDouble() < 0.75)
        {
            PlayerData ast = PickAssister(scorer);
            if (ast != null)
            {
                ast.assists++; ast.allAssists++;
                RecordScorer(ast.name, data.clubs[0].name, true);
                BumpRating(ast, 0.5f);
                assistText = " Assist " + ast.name + ".";
            }
        }
        matchScorers.Add(scorerName + " " + Mathf.FloorToInt(matchMinute) + "'");
        Comment("GOOOL! " + scorerName + " " + how + " untuk " + data.clubs[0].name + "!" + assistText);
        ResetKickoff(false);
        UpdateScoreText();
    }

    void TheirGoal(string how)
    {
        scoreThem++; statShotsThem++; statOnThem++;
        string scorerName = OpponentScorerName();
        RecordScorer(scorerName, data.clubs[opponentIdx].name);
        if (rng.NextDouble() < 0.7)
            RecordScorer(OpponentScorerName(), data.clubs[opponentIdx].name, true);
        matchScorers.Add(scorerName + " " + Mathf.FloorToInt(matchMinute) + "'");
        Comment("Gol " + scorerName + " " + how + " untuk " + data.clubs[opponentIdx].name + ". Ayo balas!");
        ResetKickoff(true);
        UpdateScoreText();
    }

    void CardEvent(bool us)
    {
        double foulBias = data.style == 2 ? 0.35 : data.style == 0 ? 0.2 : 0.25;
        if (us)
        {
            List<PlayerData> pool = new List<PlayerData>();
            foreach (PlayerData p in matchXI)
            {
                int w = p.pos == "DF" ? 4 : p.pos == "MF" ? 3 : p.pos == "FW" ? 1 : 0;
                for (int i = 0; i < w; i++) pool.Add(p);
            }
            if (pool.Count == 0) return;
            PlayerData p = pool[rng.Next(pool.Count)];
            bool secondYellow = matchCards.Contains(p.name);
            bool directRed = rng.NextDouble() < 0.10 + foulBias * 0.1;
            matchCardsUs++;
            if (secondYellow || directRed)
            {
                p.red++; p.suspended = Mathf.Max(p.suspended, 1);
                matchRedUs++;
                BumpRating(p, -1.5f);
                matchXI.Remove(p);
                Comment("KARTU MERAH! " + p.name + (secondYellow ? " kuning kedua" : " pelanggaran keras") +
                        ". Kita main " + (11 - matchRedUs) + " orang!");
            }
            else
            {
                p.yellow++;
                matchCards.Add(p.name);
                BumpRating(p, -0.4f);
                if (p.yellow >= 3) { p.suspended = Mathf.Max(p.suspended, 1); p.yellow = 0; }
                Comment("Kartu kuning untuk " + p.name + " (pelanggaran taktis)." +
                        (p.suspended > 0 ? " Akumulasi: skorsing laga berikut!" : ""));
            }
        }
        else
        {
            string name = OpponentScorerName();
            matchCardsThem++;
            if (rng.NextDouble() < 0.14)
            {
                matchRedThem++;
                Comment("KARTU MERAH untuk " + name + " (" + data.clubs[opponentIdx].name +
                        ")! Lawan main " + (11 - matchRedThem) + " orang, manfaatkan!");
            }
            else Comment("Kartu kuning untuk " + name + " (" + data.clubs[opponentIdx].name + ").");
        }
        UpdateStatsText();
    }

    void SetPieceEvent(bool us)
    {
        int kind = rng.Next(0, 3); // 0 penalti 1 tendangan bebas 2 corner
        if (us)
        {
            PlayerData taker = TakerFor(kind);
            string tname = taker != null ? taker.name : "Eksekutor kita";
            int skill = taker != null ? (kind == 2 ? Attr(taker, 2) : Attr(taker, 1)) : 65;
            double pGoal = kind == 0 ? 0.62 + skill * 0.003
                         : kind == 1 ? 0.10 + skill * 0.0022
                         : 0.08 + skill * 0.0018;
            string label = kind == 0 ? "PENALTI untuk kita! " + tname + " maju sebagai eksekutor..."
                         : kind == 1 ? "Tendangan bebas berbahaya, " + tname + " mengambilnya..."
                         : "Sepak pojok, " + tname + " mengangkat bola ke kotak...";
            if (rng.NextDouble() < pGoal)
            {
                PlayerData scorer = kind == 2 ? PickScorer() : taker;
                OurGoal(scorer, kind == 0 ? "dari titik penalti" :
                        kind == 1 ? "lewat tendangan bebas" : "menyambut corner " + tname);
            }
            else
            {
                statShotsUs++;
                if (rng.NextDouble() < 0.5) statOnUs++;
                Comment(label + (kind == 0 ? " GAGAL! Kiper lawan membaca arahnya!" : " Masih belum gol!"));
            }
        }
        else
        {
            double pGoal = kind == 0 ? 0.72 : kind == 1 ? 0.20 : 0.16;
            string label = kind == 0 ? "PENALTI untuk lawan! Wasit menunjuk titik putih..."
                         : kind == 1 ? "Tendangan bebas lawan di posisi berbahaya..."
                         : "Sepak pojok untuk lawan, bola melambung ke kotak kita...";
            if (rng.NextDouble() < pGoal)
                TheirGoal(kind == 0 ? "dari titik penalti" : kind == 1 ? "lewat tendangan bebas" : "dari sepak pojok");
            else
            {
                statShotsThem++;
                if (rng.NextDouble() < 0.5) statOnThem++;
                Comment(label + " Selamat! Bola diamankan.");
            }
        }
        UpdateStatsText();
    }

    string OpponentScorerName()
    {
        return MarketFirst[rng.Next(MarketFirst.Length)] + " " +
               MarketLast[rng.Next(MarketLast.Length)];
    }

    void MatchEvent()
    {
        float usStr = AttackStrength(true);
        float themStr = AttackStrength(false);
        float pUs = usStr / Mathf.Max(1f, usStr + themStr);
        statPossUs = Mathf.Clamp(Mathf.RoundToInt(pUs * 100f) + rng.Next(-4, 5), 25, 75);
        bool usAttack = rng.NextDouble() < pUs;
        double roll = rng.NextDouble();

        string[] usChances =
        {
            "Serangan cepat dari sayap kanan!", "Umpan terobosan cantik!",
            "Tembakan keras dari luar kotak!", "Sundulan menyambut sepak pojok!",
            "Kombinasi satu-dua di depan gawang!"
        };
        string[] themChances =
        {
            "Lawan menekan lewat serangan balik!", "Tembakan lawan dari jarak jauh!",
            "Umpan silang berbahaya ke kotak penalti!", "Lawan dapat ruang tembak!",
            "Serangan lawan menembus lini tengah!"
        };

        if (roll < 0.10) // pelanggaran -> kartu
        {
            CardEvent(rng.NextDouble() < (data.style == 2 ? 0.58 : 0.5));
        }
        else if (roll < 0.23) // bola mati: penalti / tendangan bebas / corner
        {
            SetPieceEvent(usAttack);
        }
        else if (roll < 0.45) // peluang jadi gol
        {
            if (usAttack) OurGoal(PickScorer(), "mencetak gol");
            else TheirGoal("mencetak gol");
        }
        else if (roll < 0.68)
        {
            if (usAttack)
            {
                statShotsUs++;
                if (rng.NextDouble() < 0.5) statOnUs++;
                Comment(usChances[rng.Next(usChances.Length)] + " Masih melebar!");
            }
            else
            {
                statShotsThem++;
                if (rng.NextDouble() < 0.5) statOnThem++;
                Comment(themChances[rng.Next(themChances.Length)] + " Penyelamatan kiper!");
            }
        }
        else if (roll < 0.86)
        {
            Comment(usAttack ? "Penguasaan bola di kaki kita, cari celah..."
                             : "Lawan menguasai bola, kita bertahan rapat.");
        }
        else
        {
            Comment("Tempo laga " + (data.style == 2 ? "tinggi, jual beli serangan!"
                                   : data.style == 0 ? "pelan, kita sabar menunggu."
                                   : "seimbang, kedua tim hati-hati."));
        }
        UpdateStatsText();
    }

    void ResetKickoff(bool usBall)
    {
        for (int i = 0; i < matchPlayers.Count; i++)
            if (matchPlayers[i] != null) matchPlayers[i].position = matchHome[i];
        if (ball != null) ball.position = new Vector3(0f, 0.34f, 0f);
        ballTarget = new Vector3(0f, 0.34f, usBall ? -2f : 2f);
        ballTimer = 1f;
    }

    void ApplyResult(int home, int away, int hg, int ag)
    {
        ClubData h = data.clubs[home], a = data.clubs[away];
        h.played++; a.played++;
        h.gf += hg; h.ga += ag;
        a.gf += ag; a.ga += hg;
        if (hg > ag) { h.won++; a.lost++; h.points += 3; }
        else if (hg < ag) { a.won++; h.lost++; a.points += 3; }
        else { h.drawn++; a.drawn++; h.points++; a.points++; }
    }

    int SimGoals(float strength, float oppStrength)
    {
        double lambda = 1.25 + (strength - oppStrength) * 0.06;
        if (lambda < 0.25) lambda = 0.25;
        if (lambda > 3.2) lambda = 3.2;
        int goals = 0;
        double p = Math.Exp(-lambda);
        double cdf = p;
        double u = rng.NextDouble();
        while (u > cdf && goals < 6)
        {
            goals++;
            p *= lambda / goals;
            cdf += p;
        }
        return goals;
    }

    string PostMatchPlayers()
    {
        int moralDelta = scoreUs > scoreThem ? 6 : scoreUs == scoreThem ? 1 : -5;
        string injuryNews = "";
        foreach (PlayerData p in data.players)
        {
            bool played = matchXI.Contains(p);
            p.moral = Mathf.Clamp(p.moral + moralDelta + (data.klinik - 1), 5, 100);
            if (p.injuredWeeks > 0)
            {
                p.injuredWeeks = Mathf.Max(0, p.injuredWeeks - (data.training == 4 ? 2 : 1));
                p.fitness = Mathf.Clamp(p.fitness + 8 + data.klinik * 2, 10, 100);
                continue;
            }
            if (played)
            {
                int drain = 13 + (data.style == 2 ? 4 : 0) + (data.training == 0 ? 3 : 0);
                p.fitness = Mathf.Clamp(p.fitness - drain, 10, 100);
                double injuryChance = p.fitness < 55 ? 0.07 : p.fitness < 70 ? 0.03 : 0.012;
                if (rng.NextDouble() < injuryChance)
                {
                    p.injuredWeeks = 1 + rng.Next(0, 3);
                    injuryNews = p.name + " cedera " + p.injuredWeeks + " pekan. ";
                }
            }
            else
            {
                p.fitness = Mathf.Clamp(p.fitness + 10 + data.klinik * 2 +
                    (data.training == 4 ? 12 : 0), 10, 100);
            }
            if (data.training == 2) p.fitness = Mathf.Clamp(p.fitness + 5, 10, 100);
            // perkembangan: akademi + latihan fisik/taktik, pemain muda
            double growChance = 0.02 + data.akademi * 0.012 +
                (data.training == 2 || data.training == 3 ? 0.02 : 0.0);
            if (p.age <= 26 && rng.NextDouble() < growChance)
                p.rating = Mathf.Min(92, p.rating + 1);
            p.value = ValueFor(p.rating, p.age);
            p.wage = WageFor(p.rating);
        }

        // skorsing yang sudah dijalani laga ini berkurang
        foreach (PlayerData p in suspendedAtStart)
            if (!matchXI.Contains(p)) p.suspended = Mathf.Max(0, p.suspended - 1);
        FinalizeRatings();
        return injuryNews;
    }

    void FinalizeRatings()
    {
        bool win = scoreUs > scoreThem;
        List<PlayerData> rated = new List<PlayerData>(matchXI);
        foreach (PlayerData p in data.players)
            if (matchRatings.ContainsKey(p.name) && !rated.Contains(p)) rated.Add(p);
        foreach (PlayerData p in rated)
        {
            float r;
            if (!matchRatings.TryGetValue(p.name, out r)) r = 6.5f;
            if (win) r += 0.3f;
            if (scoreThem == 0 && (p.pos == "GK" || p.pos == "DF")) r += 0.4f;
            r = Mathf.Clamp(r, 6.0f, 10.0f);
            matchRatings[p.name] = r;
            p.ratingSum += r;
            p.ratingCount++;
        }
    }

    string TopRatingsText()
    {
        List<KeyValuePair<string, float>> list =
            new List<KeyValuePair<string, float>>(matchRatings);
        list.Sort(delegate (KeyValuePair<string, float> a, KeyValuePair<string, float> b)
        { return b.Value.CompareTo(a.Value); });
        string t = "";
        for (int i = 0; i < list.Count && i < 3; i++)
            t += (i > 0 ? "  •  " : "Nilai terbaik: ") + ShortName(list[i].Key) + " " +
                 list[i].Value.ToString("0.0");
        return t;
    }

    void EndCupMatch()
    {
        int wageBill = 0;
        foreach (PlayerData p in data.players) wageBill += p.wage;
        int roundPrize = data.cupRound == 3 ? 300 : data.cupRound == 2 ? 180 :
                         data.cupRound == 1 ? 120 : 70;
        int prize = (scoreUs > scoreThem ? roundPrize : scoreUs == scoreThem ? roundPrize / 2 : 30)
            + data.sponsorIncome + (data.stadion - 1) * 15;
        data.funds = Mathf.Max(0, data.funds + prize - wageBill);
        int loanPaid = PayLoanWeekly();
        string injuryNews = PostMatchPlayers();
        bool win = scoreUs > scoreThem, draw = scoreUs == scoreThem;
        data.boardTrust = Mathf.Clamp(data.boardTrust + (win ? 6 : draw ? 1 : -5), 0, 100);
        data.cupHistory.Add(CupRoundName(data.cupRound) + ": " + data.clubs[0].name + " " +
            scoreUs + "-" + scoreThem + " " + data.clubs[opponentIdx].name +
            (draw ? " (adu penalti)" : ""));
        lastMatchSummary = "Piala " + CupRoundName(data.cupRound) + ": " +
            (win ? "MENANG" : draw ? "SERI" : "KALAH") + " " + scoreUs + "-" + scoreThem +
            " vs " + data.clubs[opponentIdx].name;
        if (draw)
        {
            Save();
            ShowShootout(prize, wageBill, injuryNews);
            return;
        }
        AdvanceCup(win ? 0 : opponentIdx);
        if (!data.cupAlive && data.cupRound < 4)
            data.news = injuryNews + "Langkah piala terhenti di " +
                        CupRoundName(Mathf.Max(0, data.cupRound - 1)) + ". Fokus ke liga!";
        else if (data.cupRound < 4)
            data.news = injuryNews + "Lolos ke " + CupRoundName(data.cupRound) + " Piala Nusantara!";
        if (loanPaid > 0) data.news += " Cicilan bank -" + loanPaid + " jt.";
        CheckFired();
        Save();
        ShowResult(win ? "MENANG" : "KALAH", prize, wageBill, false);
    }

    void ShowShootout(int prize, int wageBill, string injuryNews)
    {
        screen = "shootout";
        shootUs = 0; shootThem = 0; shootRound = 0; shootLog = "";
        OpaqueScreen();
        Header("ADU PENALTI", null);
        Label(uiRoot, "Skor imbang " + scoreUs + "-" + scoreThem + ". Lima penendang tiap tim.\n" +
            "Eksekutor pertama: " + data.penTaker,
            0.05f, 0.78f, 0.95f, 0.915f, 44, Emas, TextAnchor.MiddleCenter, true);
        CardPanel(uiRoot, 0.05f, 0.30f, 0.95f, 0.76f, Card);
        Text log = Label(uiRoot, "Tekan TENDANG untuk memulai...", 0.08f, 0.32f, 0.92f, 0.74f,
            42, Putih, TextAnchor.UpperCenter, false);
        Text score = Label(uiRoot, data.clubs[0].name + "  0 - 0  " + data.clubs[opponentIdx].name,
            0.05f, 0.20f, 0.95f, 0.29f, 48, Emas, TextAnchor.MiddleCenter, true);
        MakeButton(uiRoot, "TENDANG", 0.14f, 0.055f, 0.86f, 0.165f, Emas, HijauGelap, 56,
            delegate
            {
                if (shootRound >= 5 && shootUs != shootThem) return;
                shootRound++;
                List<PlayerData> takers = new List<PlayerData>();
                PlayerData first = TakerFor(0);
                if (first != null) takers.Add(first);
                foreach (PlayerData p in matchXI)
                    if (p.pos != "GK" && !takers.Contains(p)) takers.Add(p);
                PlayerData taker = takers.Count > 0 ? takers[(shootRound - 1) % takers.Count] : null;
                int skill = taker != null ? Attr(taker, 1) : 65;
                bool goalUs = rng.NextDouble() < 0.55 + skill * 0.0035;
                bool goalThem = rng.NextDouble() < 0.72;
                if (goalUs) shootUs++;
                if (goalThem) shootThem++;
                shootLog += "Ronde " + shootRound + ": " + (taker != null ? taker.name : "Kita") +
                    (goalUs ? " GOL!" : " gagal!") + "  •  Lawan " + (goalThem ? "GOL" : "gagal") + "\n";
                log.text = shootLog;
                score.text = data.clubs[0].name + "  " + shootUs + " - " + shootThem + "  " +
                             data.clubs[opponentIdx].name;
                bool decided = (shootRound >= 5 && shootUs != shootThem) ||
                    (shootRound < 5 && Math.Abs(shootUs - shootThem) > 5 - shootRound);
                if (decided)
                {
                    bool win = shootUs > shootThem;
                    AdvanceCup(win ? 0 : opponentIdx);
                    data.news = injuryNews + (win
                        ? "Menang adu penalti " + shootUs + "-" + shootThem + "! Lolos piala!"
                        : "Kalah adu penalti " + shootUs + "-" + shootThem + ". Piala berakhir.");
                    if (win) data.boardTrust = Mathf.Clamp(data.boardTrust + 4, 0, 100);
                    CheckFired();
                    Save();
                    ShowResult(win ? "MENANG" : "KALAH", prize, wageBill, false);
                }
            });
    }

    void CheckFired()
    {
        if (data.boardTrust > 0 || data.pendingFired) return;
        data.pendingFired = true;
        // tawaran penyelamat: klub terlemah selain kita
        int weakest = -1;
        for (int i = 1; i < data.clubs.Count; i++)
            if (weakest < 0 || data.clubs[i].strength < data.clubs[weakest].strength) weakest = i;
        data.pendingOfferClub = weakest;
        data.pendingOfferFunds = 350;
        data.pendingOfferTarget = 9;
        data.careerHistory.Add("Musim " + data.season + ": DIPECAT " + data.clubs[0].name +
            " (kepercayaan direksi habis).");
        data.reputation = Mathf.Clamp(data.reputation - 12, 0, 100);
    }

    void EndMatch()
    {
        if (matchEnded) return;
        matchEnded = true;
        matchRunning = false;
        if (matchIsCup) { EndCupMatch(); return; }
        int weekPlayed = data.week;
        List<string> weekResults = new List<string>();
        foreach (int[] pair in FixturesForWeek(weekPlayed))
        {
            int hg, ag;
            if (pair[0] == 0 || pair[1] == 0)
            {
                if (pair[0] == 0) { hg = scoreUs; ag = scoreThem; }
                else { hg = scoreThem; ag = scoreUs; }
            }
            else
            {
                hg = SimGoals(data.clubs[pair[0]].strength + 1.5f, data.clubs[pair[1]].strength);
                ag = SimGoals(data.clubs[pair[1]].strength, data.clubs[pair[0]].strength + 1.5f);
                // pencetak gol laga lain dicatat ringkas untuk top skor
                for (int g = 0; g < hg; g++)
                    RecordScorer(OpponentScorerName(), data.clubs[pair[0]].name);
                for (int g = 0; g < ag; g++)
                    RecordScorer(OpponentScorerName(), data.clubs[pair[1]].name);
            }
            ApplyResult(pair[0], pair[1], hg, ag);
            weekResults.Add(data.clubs[pair[0]].name + " " + hg + "-" + ag + " " +
                data.clubs[pair[1]].name);
        }
        foreach (string r in weekResults)
            data.resultsHistory.Add("Pekan " + weekPlayed + ": " + r);

        // keuangan: hadiah + sponsor + stadion - gaji tim
        int wageBill = 0;
        foreach (PlayerData p in data.players) wageBill += p.wage;
        int prize = (scoreUs > scoreThem ? 120 : scoreUs == scoreThem ? 60 : 25)
            + data.sponsorIncome + (data.stadion - 1) * 15;
        int net = prize - wageBill;
        data.funds = Mathf.Max(0, data.funds + net);
        int loanPaid = PayLoanWeekly();
        net -= loanPaid;

        string injuryNews = PostMatchPlayers();
        // kepercayaan direksi vs ekspektasi lawan
        bool win = scoreUs > scoreThem, draw = scoreUs == scoreThem;
        int trustDelta = win ? 7 : draw ? 1 : -7;
        if (data.clubs[opponentIdx].strength >= 75 && !win && draw) trustDelta = 3;
        if (data.clubs[opponentIdx].strength <= 66 && !win) trustDelta -= 4;
        data.boardTrust = Mathf.Clamp(data.boardTrust + trustDelta, 0, 100);

        string resultWord = win ? "MENANG" : draw ? "SERI" : "KALAH";
        data.news = injuryNews + (win
            ? "Kemenangan " + scoreUs + "-" + scoreThem + " atas " + data.clubs[opponentIdx].name + "! Suporter berpesta."
            : draw
            ? "Hasil imbang " + scoreUs + "-" + scoreThem + " lawan " + data.clubs[opponentIdx].name + ". Satu poin berharga."
            : "Kekalahan " + scoreUs + "-" + scoreThem + " dari " + data.clubs[opponentIdx].name + ". Direksi minta evaluasi.");
        lastMatchSummary = "Pekan " + weekPlayed + ": " + resultWord + " " + scoreUs + "-" + scoreThem +
            " vs " + data.clubs[opponentIdx].name + "  (" + (net >= 0 ? "+" : "") + net + " jt)";

        if (loanPaid > 0) data.news += " Cicilan bank -" + loanPaid + " jt.";
        CheckFired();
        pendingSeasonNote = "";
        bool seasonDone = weekPlayed >= 11;
        if (seasonDone) FinishSeason();
        else data.week = weekPlayed + 1;
        Save();
        ShowResult(resultWord, prize, wageBill, seasonDone);
    }

    void FinishSeason()
    {
        int pos = OurPosition();
        string champ = data.clubs[TableOrder()[0]].name;
        if (pos == 1) { pendingSeasonNote = "JUARA MUSIM " + data.season + "! Promosi!"; data.funds += 500; }
        else if (pos <= data.boardTarget)
        {
            pendingSeasonNote = "Finis posisi " + pos + ", target direksi tercapai!";
            data.funds += 250;
        }
        else if (pos >= 11) { pendingSeasonNote = "Finis posisi " + pos + ". Degradasi, bangkit lagi!"; }
        else { pendingSeasonNote = "Finis posisi " + pos + ". Juara: " + champ + "."; data.funds += 100; }
        // arsip musim + reputasi + trofi liga
        SeasonRecord rec = new SeasonRecord();
        rec.season = data.season;
        rec.club = data.clubs[0].name;
        rec.position = pos;
        rec.champion = champ;
        rec.cupWinner = string.IsNullOrEmpty(data.cupWinner) ? "-" : data.cupWinner;
        PlayerData top = null;
        foreach (PlayerData p in data.players)
            if (top == null || p.goals > top.goals) top = p;
        rec.note = top != null && top.goals > 0
            ? "Top skor kita: " + top.name + " " + top.goals + " gol, " + top.assists + " assist."
            : "Belum ada pencetak gol menonjol.";
        data.seasonRecords.Add(rec);
        if (pos == 1)
        {
            data.trophies++;
            data.trophyCabinet.Add("Juara Liga Musim " + data.season);
        }
        data.reputation = Mathf.Clamp(data.reputation +
            (pos == 1 ? 10 : pos <= 3 ? 6 : pos <= data.boardTarget ? 3 : pos >= 11 ? -8 : -3), 0, 100);
        data.careerHistory.Add("Musim " + data.season + ": " + data.clubs[0].name +
            " finis #" + pos + " (reputasi " + data.reputation + ").");
        data.boardTrust = Mathf.Clamp(data.boardTrust + (pos <= data.boardTarget ? 12 : -12), 0, 100);
        CheckFired();
        if (!data.pendingFired && data.boardTrust < 20)
        {
            pendingSeasonNote += " Direksi memberi kesempatan terakhir!";
            data.boardTrust = 35;
        }
        // tawaran klub lain: posisi bagus / kepercayaan tinggi
        if (!data.pendingFired && (pos <= 6 || data.boardTrust >= 75))
        {
            int best = -1;
            for (int i = 1; i < data.clubs.Count; i++)
                if (data.clubs[i].strength > data.clubs[0].strength &&
                    (best < 0 || data.clubs[i].strength > data.clubs[best].strength)) best = i;
            if (best > 0 && rng.NextDouble() < 0.75)
            {
                data.pendingOfferClub = best;
                data.pendingOfferFunds = 300 + data.clubs[best].strength * 8;
                data.pendingOfferTarget = data.clubs[best].strength >= 75 ? 3 : 5;
            }
        }
        data.season++;
        data.week = 1;
        data.boardTarget = pos <= 3 ? 3 : pos <= 6 ? 5 : 6;
        foreach (ClubData c in data.clubs)
        {
            c.played = c.won = c.drawn = c.lost = c.gf = c.ga = c.points = 0;
            if (c != data.clubs[0])
                c.strength = Mathf.Clamp(c.strength + rng.Next(-2, 3), 60, 85);
        }
        foreach (PlayerData p in data.players)
        {
            p.age++;
            p.goals = 0;
            p.assists = 0;
            p.yellow = 0;
            p.red = 0;
            p.suspended = 0;
            p.fitness = 92;
            p.injuredWeeks = 0;
            p.moral = 70;
            if (p.contractYears > 0) p.contractYears--;
            if (p.contractYears <= 0) { p.contractYears = 2; p.wage = WageFor(p.rating) + 2; }
            if (p.age <= 27 && rng.NextDouble() < 0.45 + data.akademi * 0.05)
                p.rating = Mathf.Min(92, p.rating + 1);
            if (p.age >= 33 && rng.NextDouble() < 0.6)
                p.rating = Mathf.Max(50, p.rating - 1);
            p.value = ValueFor(p.rating, p.age);
        }
        data.scorers.Clear();
        InitCup();
        EnsureTakers();
        GenerateMarket();
    }

    void ShowOffer()
    {
        screen = "offer";
        OpaqueScreen();
        Header(data.pendingFired ? "DIPECAT!" : "TAWARAN KLUB", null);
        int idx = data.pendingOfferClub;
        if (idx <= 0 || idx >= data.clubs.Count) { ShowMarkas(); return; }
        ClubData club = data.clubs[idx];
        CardPanel(uiRoot, 0.05f, 0.42f, 0.95f, 0.90f, Card);
        Label(uiRoot, data.pendingFired
                ? "Direksi " + data.clubs[0].name + " memecatmu.\nTapi karier belum berakhir!"
                : club.name + " menginginkanmu jadi bos mereka!",
            0.08f, 0.76f, 0.92f, 0.885f, 48, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, club.name + "  •  Kekuatan " + club.strength +
            "\nDana awal " + MoneyText(data.pendingOfferFunds) +
            "\nTarget direksi: " + data.pendingOfferTarget + " besar" +
            "\nReputasimu: " + data.reputation + "/100" +
            (data.pendingFired ? "" : "\nMenolak = kepercayaan direksi sekarang naik."),
            0.08f, 0.45f, 0.92f, 0.75f, 44, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "TERIMA — PINDAH KLUB", 0.10f, 0.27f, 0.90f, 0.37f,
            Emas, HijauGelap, 48, delegate { AcceptOffer(); });
        if (!data.pendingFired)
            MakeButton(uiRoot, "TOLAK, SETIA DI SINI", 0.10f, 0.15f, 0.90f, 0.24f,
                Hijau, Putih, 46, delegate
                {
                    data.pendingOfferClub = -1;
                    data.boardTrust = Mathf.Clamp(data.boardTrust + 8, 0, 100);
                    data.news = "Bos menolak tawaran " + club.name + ". Suporter makin cinta!";
                    Save(); ShowMarkas();
                });
        else
            Label(uiRoot, "Klub penyelamat ini satu-satunya jalan melanjutkan karier.",
                0.05f, 0.16f, 0.95f, 0.24f, 38, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    List<PlayerData> GenerateSquad(int strength)
    {
        List<PlayerData> squad = new List<PlayerData>();
        string[] poss = { "GK", "GK", "DF", "DF", "DF", "DF", "DF", "DF",
                          "MF", "MF", "MF", "MF", "MF", "MF", "FW", "FW", "FW", "FW" };
        HashSet<string> used = new HashSet<string>();
        for (int i = 0; i < poss.Length; i++)
        {
            PlayerData p = new PlayerData();
            int guard = 0;
            do
            {
                p.name = MarketFirst[rng.Next(MarketFirst.Length)] + " " +
                         MarketLast[rng.Next(MarketLast.Length)];
            } while (used.Contains(p.name) && guard++ < 30);
            if (used.Contains(p.name)) p.name += " " + (i + 1);
            used.Add(p.name);
            p.pos = poss[i];
            p.rating = Mathf.Clamp(strength + rng.Next(-6, 7), 52, 90);
            p.age = 19 + rng.Next(0, 15);
            p.moral = 70;
            p.fitness = 90;
            NormalizePlayer(p);
            squad.Add(p);
        }
        return squad;
    }

    void AcceptOffer()
    {
        int idx = data.pendingOfferClub;
        if (idx <= 0 || idx >= data.clubs.Count) { ShowMarkas(); return; }
        string oldClub = data.clubs[0].name;
        // tukar posisi klub: jadwal/klasemen/bracket tetap utuh (indeks piala diremap)
        ClubData tmp = data.clubs[0];
        data.clubs[0] = data.clubs[idx];
        data.clubs[idx] = tmp;
        for (int i = 0; i < data.cupPairs.Count; i++)
        {
            int a, b;
            if (!ParsePair(data.cupPairs[i], out a, out b)) continue;
            if (a == 0) a = idx; else if (a == idx) a = 0;
            if (b == 0) b = idx; else if (b == idx) b = 0;
            data.cupPairs[i] = a + "-" + b;
        }
        for (int i = 0; i < data.cupBye.Count; i++)
        {
            if (data.cupBye[i] == 0) data.cupBye[i] = idx;
            else if (data.cupBye[i] == idx) data.cupBye[i] = 0;
        }
        RefreshCupPending();
        data.players = GenerateSquad(data.clubs[0].strength);
        data.funds = data.pendingOfferFunds;
        data.boardTarget = data.pendingOfferTarget;
        data.boardTrust = 60;
        data.stadion = data.clubs[0].strength >= 75 ? 3 : data.clubs[0].strength >= 70 ? 2 : 1;
        data.akademi = 1; data.klinik = 1;
        data.sponsor = "Belum ada"; data.sponsorIncome = 0;
        data.loanBalance = 0; data.loanWeekly = 0;
        data.penTaker = ""; data.fkTaker = ""; data.cornerTaker = "";
        EnsureTakers();
        data.careerHistory.Add("Musim " + data.season + ": pindah dari " + oldClub +
            " ke " + data.clubs[0].name + ".");
        data.news = "Era baru! Bos resmi menangani " + data.clubs[0].name +
                    ". Target: " + data.boardTarget + " besar.";
        data.pendingOfferClub = -1;
        data.pendingFired = false;
        GenerateMarket();
        Save();
        ShowMarkas();
    }

    void ShowResult(string resultWord, int prize, int wageBill, bool seasonDone)
    {
        screen = "result";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, new Color(0.01f, 0.07f, 0.04f, 0.72f), false);
        CardPanel(uiRoot, 0.05f, 0.24f, 0.95f, 0.78f, Card);
        Label(uiRoot, resultWord + "!", 0.08f, 0.685f, 0.92f, 0.77f, 88,
            scoreUs > scoreThem ? Emas : Putih, TextAnchor.MiddleCenter, true);
        Label(uiRoot, data.clubs[0].name + "  " + scoreUs + " - " + scoreThem + "  " +
            data.clubs[opponentIdx].name,
            0.08f, 0.615f, 0.92f, 0.685f, 46, Putih, TextAnchor.MiddleCenter, true);
        string detail = "Bola " + statPossUs + "%  •  Tembakan " + statShotsUs + "-" + statShotsThem +
            "  •  Tepat " + statOnUs + "-" + statOnThem + "\n";
        if (matchScorers.Count > 0)
            detail += "Gol: " + string.Join(", ", matchScorers.ToArray()) + "\n";
        detail += "Kartu kuning " + matchCardsUs + "-" + matchCardsThem +
            "  •  Merah " + matchRedUs + "-" + matchRedThem + "\n";
        string topR = TopRatingsText();
        if (topR.Length > 0) detail += topR + "\n";
        detail += "Hadiah " + MoneyText(prize) + "  •  Gaji -" + MoneyText(wageBill) +
            "  •  Dana " + FundsText() + "\n" +
            (matchIsCup ? "Piala Nusantara" : "Posisi klasemen: " + OurPosition()) +
            "  •  Direksi " + data.boardTrust + "%";
        if (seasonDone)
            detail += "\n" + pendingSeasonNote + "\nMusim " + data.season + " dimulai!";
        Label(uiRoot, detail, 0.09f, 0.345f, 0.91f, 0.61f, 40, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "LANJUT", 0.14f, 0.26f, 0.86f, 0.335f, Emas, HijauGelap, 50,
            delegate { ShowPress(); });
    }

    // Wartawan/event pilihan sesudah laga (jiwa My Legacy, kursi bos).
    void ShowPress()
    {
        screen = "press";
        OpaqueScreen();
        Header("WARTAWAN", null);
        bool win = scoreUs > scoreThem, draw = scoreUs == scoreThem;
        string question;
        string[] choices;
        if (win)
        {
            question = "\"Kemenangan meyakinkan, Bos! Apa rahasianya?\"";
            choices = new string[]
            {
                "Puji pemain di depan media",
                "Tetap rendah hati, fokus laga berikut",
                "Sesumbar: kami incar juara!"
            };
        }
        else if (draw)
        {
            question = "\"Hasil imbang ini cukup, Bos?\"";
            choices = new string[]
            {
                "Kami harusnya menang, evaluasi total",
                "Satu poin berharga, tetap positif",
                "Salahkan wasit di depan kamera"
            };
        }
        else
        {
            question = "\"Kekalahan menyakitkan. Direksi mulai gelisah, Bos?\"";
            choices = new string[]
            {
                "Ambil tanggung jawab penuh",
                "Janji belanja pemain baru",
                "Kritik pemain secara terbuka"
            };
        }
        CardPanel(uiRoot, 0.04f, 0.62f, 0.96f, 0.90f, new Color(0.93f, 0.90f, 0.80f));
        Label(uiRoot, "KONFERENSI PERS", 0.08f, 0.825f, 0.92f, 0.895f, 50, HijauGelap,
            TextAnchor.MiddleCenter, true);
        Label(uiRoot, question, 0.09f, 0.635f, 0.91f, 0.82f, 48,
            new Color(0.10f, 0.12f, 0.10f), TextAnchor.MiddleCenter, false);
        for (int i = 0; i < choices.Length; i++)
        {
            int choice = i;
            float y1 = 0.585f - i * 0.135f;
            MakeButton(uiRoot, choices[i], 0.06f, y1 - 0.115f, 0.94f, y1, Hijau, Putih, 42,
                delegate { ApplyPressChoice(win, draw, choice); });
        }
        Label(uiRoot, "Pilihanmu berpengaruh ke moral tim, dana, dan kepercayaan direksi.",
            0.05f, 0.06f, 0.95f, 0.14f, 38, TeksLembut, TextAnchor.MiddleCenter, false);
    }

    void ApplyPressChoice(bool win, bool draw, int choice)
    {
        string note;
        if (win && choice == 0)
        {
            foreach (PlayerData p in data.players) p.moral = Mathf.Min(100, p.moral + 4);
            note = "Pemain senang dipuji Bos. Moral tim naik!";
        }
        else if (win && choice == 1)
        {
            data.boardTrust = Mathf.Clamp(data.boardTrust + 4, 0, 100);
            note = "Direksi suka sikap tenangmu. Kepercayaan naik.";
        }
        else if (win)
        {
            data.funds += 40;
            data.boardTrust = Mathf.Clamp(data.boardTrust - 3, 0, 100);
            note = "Sesumbarmu viral! Sponsor bonus +40 jt, direksi waswas.";
        }
        else if (draw && choice == 0)
        {
            data.boardTrust = Mathf.Clamp(data.boardTrust + 3, 0, 100);
            foreach (PlayerData p in data.players) p.moral = Mathf.Max(5, p.moral - 2);
            note = "Direksi puas ambisimu, pemain sedikit tertekan.";
        }
        else if (draw && choice == 1)
        {
            foreach (PlayerData p in data.players) p.moral = Mathf.Min(100, p.moral + 3);
            note = "Suasana ruang ganti tetap positif. Moral naik.";
        }
        else if (draw)
        {
            data.funds = Mathf.Max(0, data.funds - 30);
            note = "Federasi mendenda klub 30 jt karena komentar wasit.";
        }
        else if (choice == 0)
        {
            data.boardTrust = Mathf.Clamp(data.boardTrust + 5, 0, 100);
            foreach (PlayerData p in data.players) p.moral = Mathf.Min(100, p.moral + 2);
            note = "Direksi menghargai tanggung jawabmu.";
        }
        else if (choice == 1)
        {
            data.boardTrust = Mathf.Clamp(data.boardTrust - 4, 0, 100);
            note = "Direksi menagih janji belanjamu. Buktikan di pasar transfer!";
        }
        else
        {
            foreach (PlayerData p in data.players) p.moral = Mathf.Max(5, p.moral - 6);
            note = "Pemain tersinggung dikritik terbuka. Moral turun.";
        }
        data.news = note;
        Save();
        if (data.pendingOfferClub > 0) ShowOffer();
        else ShowMarkas();
    }
}
