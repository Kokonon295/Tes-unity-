using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

// BOS KLUB — Bos Tim Bola v0.1.0
// Game manajer bola pribadi: semua prosedural dari kode (primitif + uGUI),
// tanpa aset eksternal. Satu scene, semua layar dibangun di sini.

[Serializable]
public class PlayerData
{
    public string name;
    public string pos;      // GK / DF / MF / FW
    public int rating;
    public int age;
    public int moral;       // 0..100
}

[Serializable]
public class ClubData
{
    public string name;
    public int strength;
    public float r, g, b;   // warna jersey
    public int played, won, drawn, lost, gf, ga, points;
}

[Serializable]
public class SaveData
{
    public int funds;       // juta rupiah
    public int week;        // 1..11
    public int season;
    public string formation;
    public int style;       // 0 bertahan, 1 seimbang, 2 menyerang
    public List<PlayerData> players = new List<PlayerData>();
    public List<ClubData> clubs = new List<ClubData>();
    public int stadion = 1;
    public int akademi = 1;
    public int klinik = 1;
    public string sponsor = "Belum ada";
    public int sponsorIncome = 0;
    public string news = "";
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
    // ---------- warna ----------
    static readonly Color HijauGelap = new Color(0.04f, 0.23f, 0.12f);
    static readonly Color Hijau = new Color(0.10f, 0.45f, 0.22f);
    static readonly Color HijauMuda = new Color(0.18f, 0.62f, 0.30f);
    static readonly Color Emas = new Color(0.95f, 0.76f, 0.25f);
    static readonly Color Putih = Color.white;
    static readonly Color PanelGelap = new Color(0.03f, 0.14f, 0.08f, 0.94f);
    static readonly Color PanelTerang = new Color(1f, 1f, 1f, 0.10f);

    static readonly Color[] AdPalette =
    {
        new Color(0.95f, 0.76f, 0.25f), new Color(0.15f, 0.45f, 0.90f),
        new Color(0.85f, 0.20f, 0.20f), new Color(0.15f, 0.70f, 0.35f),
        new Color(0.60f, 0.30f, 0.85f), new Color(0.95f, 0.50f, 0.15f)
    };
    static readonly string[] Formations = { "4-4-2", "4-3-3", "3-5-2", "5-3-2" };
    static readonly string[] StyleNames = { "Bertahan", "Seimbang", "Menyerang" };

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

    // ---------- pertandingan ----------
    bool matchRunning;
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
    Text matchScoreText;
    Text matchCommentText;
    string lastMatchSummary = "";
    LeagueData league;
    readonly List<Transform> flags = new List<Transform>();
    readonly List<Transform> crowd = new List<Transform>();
    readonly List<float> crowdBaseY = new List<float>();
    readonly List<Renderer> adBoards = new List<Renderer>();
    Image fadeOverlay;
    float fadeTimer;

    void Awake()
    {
        Application.targetFrameRate = 30;
        Screen.orientation = ScreenOrientation.Portrait;
        savePath = Path.Combine(Application.persistentDataPath, "bosklub-save.json");
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.72f, 0.92f);
        }
        Light[] lights = FindObjectsOfType<Light>();
        foreach (Light l in lights) l.shadows = LightShadows.None;

        BuildCanvas();
        BuildDiorama();
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Label(uiRoot, "BOS KLUB", 0.05f, 0.48f, 0.95f, 0.60f, 110, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Memuat data liga...", 0.05f, 0.40f, 0.95f, 0.48f, 44, Putih, TextAnchor.MiddleCenter, false);
        StartCoroutine(LoadLeagueThenMenu());
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (screen == "squad" || screen == "formation" || screen == "table" || screen == "facilities" || screen == "sponsor" || screen == "news") ShowMarkas();
            else if (screen == "markas") ShowMenu();
        }
        if (screen == "markas" && dioramaRoot != null && dioramaRoot.activeSelf)
        {
            float t = Time.time * 0.05f;
            cam.transform.position = new Vector3(Mathf.Sin(t) * 6f, 26f, -34f);
            cam.transform.LookAt(new Vector3(0f, 0f, 2f));
        }
        if (matchRunning) UpdateMatch(Time.deltaTime);
        for (int i = 0; i < flags.Count; i++)
            if (flags[i] != null)
                flags[i].rotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 3f + i) * 28f, 0f);
        for (int i = 0; i < crowd.Count; i++)
            if (crowd[i] != null && crowd[i].gameObject.activeInHierarchy)
            {
                Vector3 cp = crowd[i].localPosition;
                crowd[i].localPosition = new Vector3(cp.x,
                    Mathf.Abs(Mathf.Sin(Time.time * 4f + i * 0.9f)) * 0.18f + crowdBaseY[i], cp.z);
            }
        if (adBoards.Count > 0)
        {
            int step = Mathf.FloorToInt(Time.time * 0.7f);
            for (int i = 0; i < adBoards.Count; i++)
                if (adBoards[i] != null)
                    adBoards[i].sharedMaterial = Mat(AdPalette[(step + i) % AdPalette.Length]);
        }
        if (fadeOverlay != null && fadeTimer > 0f)
        {
            fadeTimer -= Time.deltaTime;
            Color c = fadeOverlay.color;
            c.a = Mathf.Clamp01(fadeTimer / 0.35f) * 0.9f;
            fadeOverlay.color = c;
            if (fadeTimer <= 0f) { Destroy(fadeOverlay.gameObject); fadeOverlay = null; }
        }
    }

    // ================= data & save =================

    IEnumerator LoadLeagueThenMenu()
    {
        // 1) override eksternal di persistentDataPath (paket data liga asli)
        string overridePath = Path.Combine(Application.persistentDataPath, "liga.json");
        if (File.Exists(overridePath))
        {
            try { league = JsonUtility.FromJson<LeagueData>(File.ReadAllText(overridePath)); }
            catch { league = null; }
        }
        // 2) bawaan StreamingAssets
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
        if (!ValidLeague(league)) league = null; // fallback fiktif bawaan kode
        ShowMenu();
    }

    bool ValidLeague(LeagueData l)
    {
        return l != null && l.clubs != null && l.clubs.Count == 12
            && l.players != null && l.players.Count >= 11;
    }

    SaveData NewGameData()
    {
        SaveData d = new SaveData();
        d.funds = 500;
        d.week = 1;
        d.season = 1;
        d.formation = "4-4-2";
        d.style = 1;

        d.news = "Selamat datang, Bos! Bawa klub ini jadi juara.";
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
            return d;
        }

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
            "GK", "GK",
            "DF", "DF", "DF", "DF", "DF", "DF",
            "MF", "MF", "MF", "MF", "MF", "MF",
            "FW", "FW", "FW", "FW"
        };
        int[] ratings = { 72, 66, 70, 69, 71, 67, 65, 64, 73, 70, 68, 67, 65, 63, 76, 72, 69, 66 };
        for (int i = 0; i < names.Length; i++)
        {
            PlayerData p = new PlayerData();
            p.name = names[i];
            p.pos = poss[i];
            p.rating = ratings[i];
            p.age = 19 + (i * 3) % 15;
            p.moral = 70;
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
        return d;
    }

    void AddClub(SaveData d, string name, int strength, float r, float g, float b)
    {
        ClubData c = new ClubData();
        c.name = name;
        c.strength = strength;
        c.r = r; c.g = g; c.b = b;
        d.clubs.Add(c);
    }

    void Save()
    {
        try { File.WriteAllText(savePath, JsonUtility.ToJson(data)); }
        catch (Exception e) { Debug.LogWarning("Save gagal: " + e.Message); }
    }

    bool HasSave() { return File.Exists(savePath); }

    bool Load()
    {
        try
        {
            if (!HasSave()) return false;
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            if (data != null)
            {
                if (data.stadion < 1) data.stadion = 1;
                if (data.akademi < 1) data.akademi = 1;
                if (data.klinik < 1) data.klinik = 1;
                if (data.sponsor == null) data.sponsor = "Belum ada";
                if (data.news == null) data.news = "";
                if (data.formation == null) data.formation = "4-4-2";
            }
            return data != null && data.clubs != null && data.clubs.Count == 12
                && data.players != null && data.players.Count > 0;
        }
        catch { return false; }
    }

    // Jadwal satu putaran 12 klub (circle method), 11 pekan.
    // Mengembalikan pasangan indeks klub untuk pekan tertentu (1..11).
    List<int[]> FixturesForWeek(int week)
    {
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
        return order.IndexOf(0) + 1;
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

    float TeamStrength()
    {
        // rata-rata 11 rating terbaik + bonus moral
        List<int> ratings = new List<int>();
        int moralSum = 0;
        foreach (PlayerData p in data.players) { ratings.Add(p.rating); moralSum += p.moral; }
        ratings.Sort();
        ratings.Reverse();
        float sum = 0f;
        int take = Mathf.Min(11, ratings.Count);
        for (int i = 0; i < take; i++) sum += ratings[i];
        float avgMoral = data.players.Count > 0 ? (float)moralSum / data.players.Count : 70f;
        return sum / take + (avgMoral - 70f) * 0.05f + (data.akademi - 1) * 0.7f;
    }

    string FundsText()
    {
        if (data.funds >= 1000) return "Rp " + (data.funds / 1000f).ToString("0.00") + " M";
        return "Rp " + data.funds + " jt";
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
        fadeOverlay = Panel(uiRoot, 0f, 0f, 1f, 1f, new Color(0.02f, 0.10f, 0.05f, 0.9f));
        fadeOverlay.raycastTarget = false;
        fadeTimer = 0.35f;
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

    Image Panel(Transform parent, float x0, float y0, float x1, float y1, Color color)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    Text Label(Transform parent, string text, float x0, float y0, float x1, float y1,
               int size, Color color, TextAnchor align, bool bold)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    Button MakeButton(Transform parent, string text, float x0, float y0, float x1, float y1,
                      Color bg, Color fg, int size, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = MakeRect(parent, x0, y0, x1, y1);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = bg;
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = bg;
        cb.highlightedColor = bg * 1.15f;
        cb.pressedColor = bg * 0.8f;
        cb.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.7f);
        btn.colors = cb;
        Label(rt, text, 0.02f, 0f, 0.98f, 1f, size, fg, TextAnchor.MiddleCenter, true);
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    void Header(string title, UnityEngine.Events.UnityAction back)
    {
        Panel(uiRoot, 0f, 0.925f, 1f, 1f, HijauGelap);
        Label(uiRoot, title, 0.20f, 0.925f, 0.98f, 1f, 52, Putih, TextAnchor.MiddleLeft, true);
        if (back != null)
            MakeButton(uiRoot, "<", 0.02f, 0.935f, 0.16f, 0.992f, Hijau, Putih, 56, back);
    }

    // ================= menu utama =================

    void ShowMenu()
    {
        screen = "menu";
        matchRunning = false;
        if (dioramaRoot != null) dioramaRoot.SetActive(true);
        if (matchRoot != null) matchRoot.SetActive(false);
        cam.transform.position = new Vector3(0f, 26f, -34f);
        cam.transform.LookAt(new Vector3(0f, 0f, 2f));

        ClearUI();
        Panel(uiRoot, 0f, 0.62f, 1f, 1f, new Color(0.03f, 0.14f, 0.08f, 0.88f));
        Label(uiRoot, "BOS KLUB", 0.05f, 0.84f, 0.95f, 0.98f, 130, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Bos Tim Bola", 0.05f, 0.76f, 0.95f, 0.84f, 64, Putih, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Bangun klubmu dari divisi bawah jadi juara!", 0.08f, 0.68f, 0.92f, 0.76f, 40, Putih, TextAnchor.MiddleCenter, false);

        Panel(uiRoot, 0f, 0f, 1f, 0.30f, new Color(0.03f, 0.14f, 0.08f, 0.88f));
        bool hasSave = HasSave();
        Button lanjut = MakeButton(uiRoot, "LANJUT", 0.12f, 0.19f, 0.88f, 0.27f,
            hasSave ? Emas : new Color(0.4f, 0.4f, 0.4f), HijauGelap, 56,
            delegate { if (Load()) ShowMarkas(); });
        lanjut.interactable = hasSave;
        MakeButton(uiRoot, "MAIN BARU", 0.12f, 0.09f, 0.88f, 0.17f, Hijau, Putih, 56,
            delegate { ConfirmNewGame(); });
        Label(uiRoot, "v0.1.0", 0.05f, 0.01f, 0.95f, 0.06f, 34, Putih, TextAnchor.MiddleCenter, false);
    }

    void ConfirmNewGame()
    {
        if (!HasSave())
        {
            data = NewGameData();
            Save();
            ShowMarkas();
            return;
        }
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.72f));
        Panel(uiRoot, 0.08f, 0.36f, 0.92f, 0.64f, PanelGelap);
        Label(uiRoot, "Mulai baru?", 0.12f, 0.54f, 0.88f, 0.62f, 64, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Save lama akan dihapus.", 0.12f, 0.47f, 0.88f, 0.54f, 42, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "YA, MULAI BARU", 0.14f, 0.39f, 0.86f, 0.46f, new Color(0.75f, 0.20f, 0.15f), Putih, 44,
            delegate { data = NewGameData(); Save(); ShowMarkas(); });
        MakeButton(uiRoot, "BATAL", 0.14f, 0.30f, 0.86f, 0.37f, Hijau, Putih, 44,
            delegate { ShowMenu(); });
    }

    // ================= markas =================

    void ShowMarkas()
    {
        screen = "markas";
        matchRunning = false;
        if (dioramaRoot != null) dioramaRoot.SetActive(true);
        if (matchRoot != null) matchRoot.SetActive(false);

        ClearUI();
        Panel(uiRoot, 0f, 0.90f, 1f, 1f, HijauGelap);
        Label(uiRoot, data.clubs[0].name, 0.04f, 0.945f, 0.70f, 1f, 54, Emas, TextAnchor.MiddleLeft, true);
        Label(uiRoot, FundsText(), 0.66f, 0.945f, 0.97f, 1f, 46, Putih, TextAnchor.MiddleRight, true);
        Label(uiRoot, "Musim " + data.season + "  •  Pekan " + data.week + "/11  •  Posisi " + OurPosition(),
            0.04f, 0.90f, 0.97f, 0.945f, 40, Putih, TextAnchor.MiddleLeft, false);

        Panel(uiRoot, 0f, 0f, 1f, 0.44f, PanelGelap);
        int opp = OpponentThisWeek();
        string info = lastMatchSummary.Length > 0 ? lastMatchSummary + "\n" : "";
        info += "Laga berikutnya: vs " + data.clubs[opp].name + " (kekuatan " + data.clubs[opp].strength + ")";
        Label(uiRoot, info, 0.05f, 0.355f, 0.95f, 0.435f, 40, Putih, TextAnchor.MiddleCenter, false);

        MakeButton(uiRoot, "SKUAD", 0.04f, 0.260f, 0.48f, 0.340f, Hijau, Putih, 50,
            delegate { ShowSquad(); });
        MakeButton(uiRoot, "FORMASI", 0.52f, 0.260f, 0.96f, 0.340f, Hijau, Putih, 50,
            delegate { ShowFormation(); });
        MakeButton(uiRoot, "KLASEMEN", 0.04f, 0.165f, 0.48f, 0.245f, Hijau, Putih, 50,
            delegate { ShowTable(); });
        MakeButton(uiRoot, "FASILITAS", 0.52f, 0.165f, 0.96f, 0.245f, Hijau, Putih, 50,
            delegate { ShowFacilities(); });
        MakeButton(uiRoot, "SPONSOR", 0.04f, 0.070f, 0.48f, 0.150f, Hijau, Putih, 50,
            delegate { ShowSponsor(); });
        MakeButton(uiRoot, "BERITA", 0.52f, 0.070f, 0.96f, 0.150f, Hijau, Putih, 50,
            delegate { ShowNews(); });
        MakeButton(uiRoot, "MAIN LAGA", 0.04f, 0.008f, 0.96f, 0.062f, Emas, HijauGelap, 54,
            delegate { StartMatch(); });
    }

    // ================= diorama 3D =================

    readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();

    Material Mat(Color c)
    {
        Material m;
        if (matCache.TryGetValue(c, out m)) return m;
        Shader sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
        matCache[c] = m;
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

    void Label3D(Transform parent, string text, Vector3 pos, Color color)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = 0.14f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
    }

    void BuildPitch(Transform parent, float w, float l)
    {
        // rumput + garis
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, -0.11f, 0f), new Vector3(w, 0.2f, l), HijauMuda);
        Color line = new Color(1f, 1f, 1f, 1f);
        float t = 0.18f, y = 0.02f;
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, l / 2f), new Vector3(w, 0.04f, t), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, -l / 2f), new Vector3(w, 0.04f, t), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(w / 2f, y, 0f), new Vector3(t, 0.04f, l), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(-w / 2f, y, 0f), new Vector3(t, 0.04f, l), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(w, 0.04f, t), line);
        // lingkaran tengah (cincin dari segmen kecil)
        for (int i = 0; i < 24; i++)
        {
            float a = i / 24f * Mathf.PI * 2f;
            Prim(parent, PrimitiveType.Cube,
                new Vector3(Mathf.Cos(a) * w * 0.16f, y, Mathf.Sin(a) * w * 0.16f),
                new Vector3(0.5f, 0.04f, 0.5f), line);
        }
        // kotak penalti
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, l / 2f - l * 0.14f), new Vector3(w * 0.55f, 0.04f, t), line);
        Prim(parent, PrimitiveType.Cube, new Vector3(0f, y, -l / 2f + l * 0.14f), new Vector3(w * 0.55f, 0.04f, t), line);
        // gawang
        BuildGoal(parent, new Vector3(0f, 0f, l / 2f), 1f);
        BuildGoal(parent, new Vector3(0f, 0f, -l / 2f), -1f);
    }

    void BuildGoal(Transform parent, Vector3 pos, float dir)
    {
        Color white = Color.white;
        float gw = 5f, gh = 1.8f;
        Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(-gw / 2f, gh / 2f, 0f), new Vector3(0.16f, gh / 2f, 0.16f), white);
        Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(gw / 2f, gh / 2f, 0f), new Vector3(0.16f, gh / 2f, 0.16f), white);
        GameObject bar = Prim(parent, PrimitiveType.Cylinder, pos + new Vector3(0f, gh, 0f), new Vector3(0.16f, gw / 2f, 0.16f), white);
        bar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, gh / 2f, dir * 0.9f),
            new Vector3(gw, gh, 0.08f), new Color(1f, 1f, 1f, 0.35f));
    }

    void BuildDiorama()
    {
        dioramaRoot = new GameObject("Diorama");
        Transform root = dioramaRoot.transform;

        Prim(root, PrimitiveType.Cube, new Vector3(0f, -0.6f, 0f), new Vector3(70f, 1f, 84f),
            new Color(0.13f, 0.42f, 0.20f));
        BuildPitch(root, 24f, 36f);

        // tribun 4 sisi bertingkat
        Color[] standColors = { new Color(0.80f, 0.20f, 0.18f), new Color(0.20f, 0.35f, 0.80f),
                                new Color(0.95f, 0.75f, 0.25f), new Color(0.25f, 0.65f, 0.40f) };
        for (int side = 0; side < 4; side++)
        {
            for (int step = 0; step < 3; step++)
            {
                float h = 1.2f + step * 1.1f;
                Vector3 pos, scale;
                if (side == 0) { pos = new Vector3(0f, h / 2f, 21f + step * 1.6f); scale = new Vector3(30f, h, 1.6f); }
                else if (side == 1) { pos = new Vector3(0f, h / 2f, -21f - step * 1.6f); scale = new Vector3(30f, h, 1.6f); }
                else if (side == 2) { pos = new Vector3(15.5f + step * 1.6f, h / 2f, 0f); scale = new Vector3(1.6f, h, 40f); }
                else { pos = new Vector3(-15.5f - step * 1.6f, h / 2f, 0f); scale = new Vector3(1.6f, h, 40f); }
                Prim(root, PrimitiveType.Cube, pos, scale, standColors[side]);
            }
        }
        // atap tribun utama
        Prim(root, PrimitiveType.Cube, new Vector3(0f, 6.4f, 24.5f), new Vector3(32f, 0.4f, 6f),
            new Color(0.15f, 0.30f, 0.55f));

        // lampu stadion
        Vector3[] lampPos = { new Vector3(-16f, 0f, 20f), new Vector3(16f, 0f, 20f),
                              new Vector3(-16f, 0f, -20f), new Vector3(16f, 0f, -20f) };
        foreach (Vector3 p in lampPos)
        {
            Prim(root, PrimitiveType.Cylinder, p + new Vector3(0f, 4.5f, 0f),
                new Vector3(0.35f, 4.5f, 0.35f), new Color(0.35f, 0.38f, 0.42f));
            Prim(root, PrimitiveType.Cube, p + new Vector3(0f, 9.2f, 0f),
                new Vector3(2.6f, 1.2f, 0.4f), new Color(1f, 0.98f, 0.80f));
        }

        // bangunan: akademi, klinik, kantor
        BuildBuilding(root, new Vector3(-24f, 0f, 14f), new Color(0.95f, 0.85f, 0.60f),
            new Color(0.75f, 0.30f, 0.20f), "AKADEMI");
        BuildBuilding(root, new Vector3(24f, 0f, 14f), new Color(0.90f, 0.95f, 0.98f),
            new Color(0.20f, 0.60f, 0.75f), "KLINIK");
        BuildBuilding(root, new Vector3(24f, 0f, -14f), new Color(0.85f, 0.88f, 0.92f),
            new Color(0.15f, 0.30f, 0.55f), "KANTOR");
        BuildBuilding(root, new Vector3(-24f, 0f, -14f), new Color(0.92f, 0.80f, 0.65f),
            new Color(0.35f, 0.55f, 0.25f), "MESS");

        // papan iklan keliling lapangan
        for (int i = 0; i < 8; i++)
        {
            float x = -14f + i * 4f;
            GameObject ad1 = Prim(root, PrimitiveType.Cube, new Vector3(x, 0.55f, 19.6f),
                new Vector3(3.8f, 1.1f, 0.25f), Emas);
            GameObject ad2 = Prim(root, PrimitiveType.Cube, new Vector3(x, 0.55f, -19.6f),
                new Vector3(3.8f, 1.1f, 0.25f), Emas);
            adBoards.Add(ad1.GetComponent<Renderer>());
            adBoards.Add(ad2.GetComponent<Renderer>());
        }
        // kerumunan penonton (titik-titik melompat)
        Color[] crowdColors = { Color.white, Emas, new Color(0.85f, 0.2f, 0.2f),
                                new Color(0.2f, 0.4f, 0.9f), new Color(0.2f, 0.8f, 0.4f) };
        for (int i = 0; i < 90; i++)
        {
            int side = i % 2;
            float x = -13f + (i / 2) % 15 * 1.85f;
            float row = (i / 30) % 3;
            float z = (side == 0 ? 1f : -1f) * (21f + row * 1.6f);
            float y = 1.7f + row * 1.1f;
            GameObject fan = Prim(root, PrimitiveType.Sphere, new Vector3(x, y, z),
                new Vector3(0.55f, 0.7f, 0.55f), crowdColors[i % crowdColors.Length]);
            crowd.Add(fan.transform);
            crowdBaseY.Add(y);
        }
        // bendera klub berkibar
        Vector3[] flagPos = { new Vector3(-13f, 0f, 18f), new Vector3(13f, 0f, 18f),
                              new Vector3(-13f, 0f, -18f), new Vector3(13f, 0f, -18f) };
        foreach (Vector3 fp in flagPos)
        {
            Prim(root, PrimitiveType.Cylinder, fp + new Vector3(0f, 3f, 0f),
                new Vector3(0.14f, 3f, 0.14f), Color.white);
            GameObject flag = Prim(root, PrimitiveType.Cube, fp + new Vector3(0.9f, 5.4f, 0f),
                new Vector3(1.8f, 1f, 0.08f), new Color(0.85f, 0.15f, 0.15f));
            flags.Add(flag.transform);
        }

        // pohon
        for (int i = 0; i < 14; i++)
        {
            float x = -30f + (i % 7) * 10f;
            float z = i < 7 ? 30f : -30f;
            Prim(root, PrimitiveType.Cylinder, new Vector3(x, 0.8f, z),
                new Vector3(0.4f, 0.8f, 0.4f), new Color(0.45f, 0.30f, 0.18f));
            Prim(root, PrimitiveType.Sphere, new Vector3(x, 2.4f, z),
                new Vector3(2.2f, 2.2f, 2.2f), new Color(0.12f, 0.50f, 0.22f));
        }
    }

    void BuildBuilding(Transform parent, Vector3 pos, Color wall, Color roof, string label)
    {
        Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 2f, 0f), new Vector3(8f, 4f, 7f), wall);
        GameObject roofGo = Prim(parent, PrimitiveType.Cube, pos + new Vector3(0f, 4.6f, 0f),
            new Vector3(9f, 0.5f, 8f), roof);
        roofGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        for (int i = -1; i <= 1; i++)
            Prim(parent, PrimitiveType.Cube, pos + new Vector3(i * 2.2f, 2.4f, -3.55f),
                new Vector3(1.2f, 1.4f, 0.1f), new Color(0.55f, 0.80f, 0.95f));
        Label3D(parent, label, pos + new Vector3(0f, 5.6f, 0f), Emas);
    }

    // ================= skuad =================

    void ShowSquad()
    {
        screen = "squad";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("SKUAD", delegate { ShowMarkas(); });
        Label(uiRoot, "Kekuatan tim: " + Mathf.RoundToInt(TeamStrength()),
            0.05f, 0.875f, 0.95f, 0.92f, 42, Emas, TextAnchor.MiddleCenter, true);

        // area scroll
        RectTransform view = MakeRect(uiRoot, 0.03f, 0.03f, 0.97f, 0.87f);
        Image viewImg = view.gameObject.AddComponent<Image>();
        viewImg.color = new Color(0f, 0f, 0f, 0.25f);
        view.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        RectTransform content = MakeRect(view, 0f, 0f, 1f, 1f);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = view;
        scroll.content = content;

        foreach (PlayerData p in data.players)
        {
            GameObject row = new GameObject("Row");
            row.transform.SetParent(content, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(0f, 108f);
            Image rowImg = row.AddComponent<Image>();
            rowImg.color = PanelTerang;
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 108f;

            Color posColor = p.pos == "GK" ? Emas :
                             p.pos == "DF" ? new Color(0.45f, 0.75f, 1f) :
                             p.pos == "MF" ? new Color(0.55f, 0.95f, 0.60f) :
                                             new Color(1f, 0.60f, 0.45f);
            Label(rowRt, p.pos, 0.02f, 0f, 0.14f, 1f, 44, posColor, TextAnchor.MiddleCenter, true);
            Label(rowRt, p.name, 0.15f, 0.45f, 0.78f, 1f, 44, Putih, TextAnchor.MiddleLeft, true);
            Label(rowRt, "Umur " + p.age + "  •  Moral " + p.moral,
                0.15f, 0f, 0.78f, 0.48f, 36, new Color(0.85f, 0.90f, 0.85f), TextAnchor.MiddleLeft, false);
            Label(rowRt, p.rating.ToString(), 0.79f, 0f, 0.98f, 1f, 64, Emas, TextAnchor.MiddleCenter, true);
        }
    }

    // ================= formasi =================

    // Titik formasi: x = lebar (-1..1), y = panjang (-1 gawang sendiri .. 1 gawang lawan)
    Vector2[] FormationPoints(string formation)
    {
        if (formation == "4-3-3") return new Vector2[]
        {
            new Vector2(0f, -0.92f),
            new Vector2(-0.75f, -0.62f), new Vector2(-0.25f, -0.70f),
            new Vector2(0.25f, -0.70f), new Vector2(0.75f, -0.62f),
            new Vector2(-0.5f, -0.25f), new Vector2(0f, -0.32f), new Vector2(0.5f, -0.25f),
            new Vector2(-0.65f, 0.45f), new Vector2(0f, 0.58f), new Vector2(0.65f, 0.45f)
        };
        if (formation == "3-5-2") return new Vector2[]
        {
            new Vector2(0f, -0.92f),
            new Vector2(-0.55f, -0.66f), new Vector2(0f, -0.72f), new Vector2(0.55f, -0.66f),
            new Vector2(-0.82f, -0.20f), new Vector2(-0.40f, -0.28f), new Vector2(0f, -0.18f),
            new Vector2(0.40f, -0.28f), new Vector2(0.82f, -0.20f),
            new Vector2(-0.32f, 0.52f), new Vector2(0.32f, 0.52f)
        };
        if (formation == "5-3-2") return new Vector2[]
        {
            new Vector2(0f, -0.92f),
            new Vector2(-0.82f, -0.52f), new Vector2(-0.42f, -0.66f), new Vector2(0f, -0.72f),
            new Vector2(0.42f, -0.66f), new Vector2(0.82f, -0.52f),
            new Vector2(-0.5f, -0.18f), new Vector2(0f, -0.26f), new Vector2(0.5f, -0.18f),
            new Vector2(-0.32f, 0.50f), new Vector2(0.32f, 0.50f)
        };
        return new Vector2[] // 4-4-2
        {
            new Vector2(0f, -0.92f),
            new Vector2(-0.75f, -0.62f), new Vector2(-0.25f, -0.70f),
            new Vector2(0.25f, -0.70f), new Vector2(0.75f, -0.62f),
            new Vector2(-0.75f, -0.15f), new Vector2(-0.25f, -0.22f),
            new Vector2(0.25f, -0.22f), new Vector2(0.75f, -0.15f),
            new Vector2(-0.32f, 0.52f), new Vector2(0.32f, 0.52f)
        };
    }

    void ShowFormation()
    {
        screen = "formation";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("FORMASI", delegate { ShowMarkas(); });

        // lapangan mini
        RectTransform pitch = MakeRect(uiRoot, 0.10f, 0.30f, 0.90f, 0.90f);
        Image pitchImg = pitch.gameObject.AddComponent<Image>();
        pitchImg.color = Hijau;
        Panel(pitch, 0f, 0.495f, 1f, 0.505f, new Color(1f, 1f, 1f, 0.8f));
        Panel(pitch, 0.30f, 0.90f, 0.70f, 0.905f, new Color(1f, 1f, 1f, 0.8f));
        Panel(pitch, 0.30f, 0.095f, 0.70f, 0.10f, new Color(1f, 1f, 1f, 0.8f));

        Vector2[] pts = FormationPoints(data.formation);
        for (int i = 0; i < pts.Length; i++)
        {
            float cx = 0.5f + pts[i].x * 0.42f;
            float cy = 0.5f + pts[i].y * 0.44f;
            RectTransform dot = MakeRect(pitch, cx - 0.045f, cy - 0.028f, cx + 0.045f, cy + 0.028f);
            Image dotImg = dot.gameObject.AddComponent<Image>();
            dotImg.color = i == 0 ? Emas : new Color(0.85f, 0.15f, 0.15f);
            Label(dot, (i + 1).ToString(), 0f, 0f, 1f, 1f, 34, Putih, TextAnchor.MiddleCenter, true);
        }

        // tombol formasi
        for (int i = 0; i < Formations.Length; i++)
        {
            string f = Formations[i];
            float x0 = 0.04f + i * 0.24f;
            MakeButton(uiRoot, f, x0, 0.205f, x0 + 0.21f, 0.275f,
                data.formation == f ? Emas : Hijau,
                data.formation == f ? HijauGelap : Putih, 46,
                delegate { data.formation = f; Save(); ShowFormation(); });
        }
        // tombol gaya
        for (int i = 0; i < StyleNames.Length; i++)
        {
            int s = i;
            float x0 = 0.04f + i * 0.315f;
            MakeButton(uiRoot, StyleNames[i], x0, 0.105f, x0 + 0.285f, 0.185f,
                data.style == s ? Emas : Hijau,
                data.style == s ? HijauGelap : Putih, 44,
                delegate { data.style = s; Save(); ShowFormation(); });
        }
        Label(uiRoot, "Formasi " + data.formation + "  •  " + StyleNames[data.style],
            0.05f, 0.03f, 0.95f, 0.09f, 42, Emas, TextAnchor.MiddleCenter, true);
    }

    // ================= klasemen =================

    void ShowTable()
    {
        screen = "table";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("KLASEMEN", delegate { ShowMarkas(); });
        Label(uiRoot, "Musim " + data.season + "  •  Pekan " + Mathf.Max(0, data.week - 1) + "/11",
            0.05f, 0.875f, 0.95f, 0.92f, 42, Emas, TextAnchor.MiddleCenter, true);

        // kepala kolom
        float top = 0.865f;
        Label(uiRoot, "#", 0.03f, top - 0.035f, 0.09f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Klub", 0.10f, top - 0.035f, 0.52f, top, 36, Emas, TextAnchor.MiddleLeft, true);
        Label(uiRoot, "M", 0.53f, top - 0.035f, 0.60f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "S", 0.61f, top - 0.035f, 0.68f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "K", 0.69f, top - 0.035f, 0.76f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "SG", 0.77f, top - 0.035f, 0.86f, top, 36, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, "Poin", 0.87f, top - 0.035f, 0.98f, top, 36, Emas, TextAnchor.MiddleCenter, true);

        List<int> order = TableOrder();
        float rowH = 0.062f;
        for (int i = 0; i < order.Count; i++)
        {
            ClubData c = data.clubs[order[i]];
            float y1 = top - 0.04f - i * rowH;
            float y0 = y1 - rowH + 0.006f;
            Color bg = order[i] == 0 ? new Color(0.95f, 0.76f, 0.25f, 0.35f)
                     : i == 0 ? new Color(0.20f, 0.70f, 0.30f, 0.35f)
                     : i >= order.Count - 2 ? new Color(0.80f, 0.20f, 0.15f, 0.30f)
                     : PanelTerang;
            Panel(uiRoot, 0.02f, y0, 0.98f, y1, bg);
            int sg = c.gf - c.ga;
            Label(uiRoot, (i + 1).ToString(), 0.03f, y0, 0.09f, y1, 40, Putih, TextAnchor.MiddleCenter, true);
            Label(uiRoot, c.name, 0.10f, y0, 0.52f, y1, 38, Putih, TextAnchor.MiddleLeft, order[i] == 0);
            Label(uiRoot, c.won.ToString(), 0.53f, y0, 0.60f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.drawn.ToString(), 0.61f, y0, 0.68f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.lost.ToString(), 0.69f, y0, 0.76f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, (sg > 0 ? "+" + sg : sg.ToString()), 0.77f, y0, 0.86f, y1, 40, Putih, TextAnchor.MiddleCenter, false);
            Label(uiRoot, c.points.ToString(), 0.87f, y0, 0.98f, y1, 44, Emas, TextAnchor.MiddleCenter, true);
        }
        Label(uiRoot, "Juara di puncak  •  2 terbawah degradasi",
            0.05f, 0.015f, 0.95f, 0.06f, 36, Putih, TextAnchor.MiddleCenter, false);
    }

    // ================= pertandingan =================

    void StartMatch()
    {
        screen = "match";
        opponentIdx = OpponentThisWeek();
        scoreUs = 0;
        scoreThem = 0;
        matchMinute = 0f;
        subsLeft = 3;
        eventTimer = 2.5f;
        ballTimer = 0f;

        if (dioramaRoot != null) dioramaRoot.SetActive(false);
        BuildMatchScene();
        cam.transform.position = new Vector3(0f, 30f, -30f);
        cam.transform.LookAt(new Vector3(0f, 0f, 1f));

        ClearUI();
        Panel(uiRoot, 0f, 0.905f, 1f, 1f, HijauGelap);
        matchScoreText = Label(uiRoot, "", 0.03f, 0.905f, 0.97f, 1f, 48, Putih, TextAnchor.MiddleCenter, true);

        Panel(uiRoot, 0f, 0f, 1f, 0.20f, PanelGelap);
        matchCommentText = Label(uiRoot, "Kick-off! " + data.clubs[0].name + " vs " +
            data.clubs[opponentIdx].name, 0.04f, 0.115f, 0.96f, 0.195f, 42, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "MENYERANG", 0.03f, 0.025f, 0.34f, 0.105f, new Color(0.80f, 0.25f, 0.15f), Putih, 42,
            delegate { data.style = 2; Comment("Instruksi: menyerang habis-habisan!"); });
        MakeButton(uiRoot, "BERTAHAN", 0.355f, 0.025f, 0.645f, 0.105f, new Color(0.15f, 0.35f, 0.75f), Putih, 42,
            delegate { data.style = 0; Comment("Instruksi: rapatkan pertahanan!"); });
        MakeButton(uiRoot, "GANTI PEMAIN", 0.66f, 0.025f, 0.97f, 0.105f, Hijau, Putih, 42,
            delegate { MakeSub(); });

        UpdateScoreText();
        matchRunning = true;
    }

    void BuildMatchScene()
    {
        if (matchRoot != null) Destroy(matchRoot);
        matchRoot = new GameObject("Match");
        Transform root = matchRoot.transform;
        matchPlayers.Clear();
        matchHome.Clear();
        matchIsUs.Clear();

        Prim(root, PrimitiveType.Cube, new Vector3(0f, -0.6f, 0f), new Vector3(56f, 1f, 72f),
            new Color(0.13f, 0.42f, 0.20f));
        BuildPitch(root, 24f, 36f);
        // tribun ringkas dua sisi
        for (int step = 0; step < 3; step++)
        {
            float h = 1.4f + step * 1.2f;
            Prim(root, PrimitiveType.Cube, new Vector3(16f + step * 1.7f, h / 2f, 0f),
                new Vector3(1.7f, h, 42f), new Color(0.20f, 0.35f, 0.80f));
            Prim(root, PrimitiveType.Cube, new Vector3(-16f - step * 1.7f, h / 2f, 0f),
                new Vector3(1.7f, h, 42f), new Color(0.80f, 0.20f, 0.18f));
        }

        ClubData us = data.clubs[0];
        ClubData them = data.clubs[opponentIdx];
        Vector2[] pts = FormationPoints(data.formation);
        Vector2[] ptsThem = FormationPoints("4-4-2");
        for (int i = 0; i < 11; i++)
        {
            Vector3 home = new Vector3(pts[i].x * 10f, 0f, pts[i].y * 15.5f);
            matchPlayers.Add(BuildPlayerFigure(root, home, new Color(us.r, us.g, us.b), i == 0));
            matchHome.Add(home);
            matchIsUs.Add(true);
        }
        for (int i = 0; i < 11; i++)
        {
            Vector3 home = new Vector3(-ptsThem[i].x * 10f, 0f, -ptsThem[i].y * 15.5f);
            matchPlayers.Add(BuildPlayerFigure(root, home, new Color(them.r, them.g, them.b), i == 0));
            matchHome.Add(home);
            matchIsUs.Add(false);
        }

        GameObject ballGo = Prim(root, PrimitiveType.Sphere, new Vector3(0f, 0.35f, 0f),
            new Vector3(0.7f, 0.7f, 0.7f), Color.white);
        ball = ballGo.transform;
        ballTarget = Vector3.zero;
    }

    Transform BuildPlayerFigure(Transform parent, Vector3 pos, Color jersey, bool keeper)
    {
        GameObject go = new GameObject("Pemain");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        Color shirt = keeper ? Emas : jersey;
        Prim(go.transform, PrimitiveType.Capsule, new Vector3(0f, 0.85f, 0f),
            new Vector3(0.75f, 0.85f, 0.75f), shirt);
        Prim(go.transform, PrimitiveType.Sphere, new Vector3(0f, 1.85f, 0f),
            new Vector3(0.55f, 0.55f, 0.55f), new Color(0.92f, 0.72f, 0.55f));
        Prim(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f),
            new Vector3(0.65f, 0.55f, 0.65f), new Color(0.12f, 0.12f, 0.16f));
        return go.transform;
    }

    void Comment(string text)
    {
        if (matchCommentText != null) matchCommentText.text = text;
    }

    void UpdateScoreText()
    {
        if (matchScoreText == null) return;
        int min = Mathf.Min(90, Mathf.FloorToInt(matchMinute));
        matchScoreText.text = data.clubs[0].name + "  " + scoreUs + " - " + scoreThem + "  " +
            data.clubs[opponentIdx].name + "   " + min + "'";
    }

    void MakeSub()
    {
        if (!matchRunning) return;
        if (subsLeft <= 0) { Comment("Pergantian pemain sudah habis."); return; }
        subsLeft--;
        foreach (PlayerData p in data.players) p.moral = Mathf.Min(100, p.moral + 2);
        Comment("Pemain segar masuk! Sisa pergantian: " + subsLeft);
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
            Vector3 camPos = new Vector3(ball.position.x * 0.35f, 30f, -30f + ball.position.z * 0.18f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, camPos, dt * 2.5f);
            cam.transform.LookAt(new Vector3(ball.position.x * 0.5f, 0f, 1f + ball.position.z * 0.25f));
        }

        // bola berpindah antar pemain
        ballTimer -= dt;
        if (ballTimer <= 0f)
        {
            ballTimer = 0.9f + (float)rng.NextDouble() * 0.9f;
            int idx = rng.Next(matchPlayers.Count);
            ballTarget = matchPlayers[idx].position + new Vector3(0f, 0.35f, 0f);
        }
        if (ball != null)
            ball.position = Vector3.MoveTowards(ball.position, ballTarget, dt * 16f);

        // pemain bergerak: posisi dasar bergeser mengikuti bola, 2 terdekat mengejar
        Vector3 ballPos = ball != null ? ball.position : Vector3.zero;
        int chaseA = -1, chaseB = -1;
        float bestA = 1e9f, bestB = 1e9f;
        for (int i = 0; i < matchPlayers.Count; i++)
        {
            float d = Vector3.Distance(matchPlayers[i].position, ballPos);
            if (matchIsUs[i] && d < bestA) { bestA = d; chaseA = i; }
            if (!matchIsUs[i] && d < bestB) { bestB = d; chaseB = i; }
        }
        for (int i = 0; i < matchPlayers.Count; i++)
        {
            Vector3 home = matchHome[i];
            Vector3 target = new Vector3(
                home.x + ballPos.x * 0.18f, 0f,
                home.z + ballPos.z * (matchIsUs[i] ? 0.30f : 0.30f));
            float speed = 3.2f;
            if (i == chaseA || i == chaseB)
            {
                target = new Vector3(ballPos.x, 0f, ballPos.z);
                speed = 6.5f;
            }
            Transform tr = matchPlayers[i];
            Vector3 next = Vector3.MoveTowards(tr.position, target, dt * speed);
            next.y = Mathf.Abs(Mathf.Sin(Time.time * 7f + i * 1.7f)) * 0.12f;
            if (Vector3.Distance(tr.position, target) > 0.4f)
                tr.rotation = Quaternion.LookRotation(target - tr.position);
            tr.position = next;
        }

        // kejadian laga
        eventTimer -= dt;
        if (eventTimer <= 0f)
        {
            eventTimer = 3.5f + (float)rng.NextDouble() * 3.5f;
            MatchEvent();
        }
    }

    void MatchEvent()
    {
        float usStr = TeamStrength() + (data.style == 2 ? 2.5f : data.style == 0 ? -1.5f : 0f);
        float themStr = data.clubs[opponentIdx].strength + (data.style == 0 ? -2f : data.style == 2 ? 1.5f : 0f);
        float pUs = usStr / (usStr + themStr);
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

        if (roll < 0.30) // peluang jadi gol
        {
            if (usAttack)
            {
                scoreUs++;
                string scorer = data.players[14 + rng.Next(4)].name;
                Comment("GOOOL! " + scorer + " mencetak gol untuk " + data.clubs[0].name + "!");
                ResetKickoff(false);
            }
            else
            {
                scoreThem++;
                Comment("Gol untuk " + data.clubs[opponentIdx].name + ". Ayo balas!");
                ResetKickoff(true);
            }
            UpdateScoreText();
        }
        else if (roll < 0.62)
        {
            Comment(usAttack ? usChances[rng.Next(usChances.Length)] + " Masih melebar!"
                             : themChances[rng.Next(themChances.Length)] + " Penyelamatan kiper!");
        }
        else if (roll < 0.80)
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
    }

    void ResetKickoff(bool usBall)
    {
        for (int i = 0; i < matchPlayers.Count; i++)
            matchPlayers[i].position = matchHome[i];
        if (ball != null) ball.position = new Vector3(0f, 0.35f, 0f);
        ballTarget = new Vector3(0f, 0.35f, usBall ? -2f : 2f);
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

    void EndMatch()
    {
        matchRunning = false;
        int weekPlayed = data.week;
        List<int[]> fixtures = FixturesForWeek(weekPlayed);
        foreach (int[] pair in fixtures)
        {
            if (pair[0] == 0 || pair[1] == 0)
            {
                if (pair[0] == 0) ApplyResult(0, opponentIdx, scoreUs, scoreThem);
                else ApplyResult(opponentIdx, 0, scoreThem, scoreUs);
            }
            else
            {
                int hg = SimGoals(data.clubs[pair[0]].strength + 1.5f, data.clubs[pair[1]].strength);
                int ag = SimGoals(data.clubs[pair[1]].strength, data.clubs[pair[0]].strength + 1.5f);
                ApplyResult(pair[0], pair[1], hg, ag);
            }
        }

        int prize = (scoreUs > scoreThem ? 120 : scoreUs == scoreThem ? 60 : 25)
            + data.sponsorIncome + (data.stadion - 1) * 15;
        data.funds += prize;
        int moralDelta = scoreUs > scoreThem ? 6 : scoreUs == scoreThem ? 1 : -5;
        foreach (PlayerData p in data.players)
            p.moral = Mathf.Clamp(p.moral + moralDelta + (data.klinik - 1), 5, 100);

        string resultWord = scoreUs > scoreThem ? "MENANG" : scoreUs == scoreThem ? "SERI" : "KALAH";
        data.news = scoreUs > scoreThem
            ? "Kemenangan " + scoreUs + "-" + scoreThem + " atas " + data.clubs[opponentIdx].name + "! Suporter berpesta."
            : scoreUs == scoreThem
            ? "Hasil imbang " + scoreUs + "-" + scoreThem + " lawan " + data.clubs[opponentIdx].name + ". Satu poin berharga."
            : "Kekalahan " + scoreUs + "-" + scoreThem + " dari " + data.clubs[opponentIdx].name + ". Direksi minta evaluasi.";
        lastMatchSummary = "Pekan " + weekPlayed + ": " + resultWord + " " + scoreUs + "-" + scoreThem +
            " vs " + data.clubs[opponentIdx].name + "  (+" + prize + " jt)";

        bool seasonDone = weekPlayed >= 11;
        string seasonNote = "";
        if (seasonDone)
        {
            int pos = OurPosition();
            string champ = data.clubs[TableOrder()[0]].name;
            if (pos == 1) { seasonNote = "JUARA MUSIM " + data.season + "! Promosi!"; data.funds += 500; }
            else if (pos <= 3) { seasonNote = "Finis posisi " + pos + ". Musim hebat!"; data.funds += 250; }
            else if (pos >= 11) { seasonNote = "Finis posisi " + pos + ". Degradasi, bangkit lagi!"; }
            else { seasonNote = "Finis posisi " + pos + ". Juara: " + champ + "."; data.funds += 100; }
            // musim baru
            data.season++;
            data.week = 1;
            foreach (ClubData c in data.clubs)
            {
                c.played = c.won = c.drawn = c.lost = c.gf = c.ga = c.points = 0;
                if (c.name != data.clubs[0].name)
                    c.strength = Mathf.Clamp(c.strength + rng.Next(-2, 3), 60, 85);
            }
            foreach (PlayerData p in data.players)
            {
                p.age++;
                if (p.age <= 27 && rng.NextDouble() < 0.5) p.rating = Mathf.Min(92, p.rating + 1);
                if (p.age >= 33 && rng.NextDouble() < 0.6) p.rating = Mathf.Max(50, p.rating - 1);
                p.moral = 70;
            }
        }
        else
        {
            data.week = weekPlayed + 1;
        }
        Save();

        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, new Color(0f, 0f, 0f, 0.55f));
        Panel(uiRoot, 0.07f, 0.30f, 0.93f, 0.72f, PanelGelap);
        Label(uiRoot, resultWord + "!", 0.10f, 0.615f, 0.90f, 0.71f, 84,
            scoreUs > scoreThem ? Emas : Putih, TextAnchor.MiddleCenter, true);
        Label(uiRoot, data.clubs[0].name + "  " + scoreUs + " - " + scoreThem + "  " + data.clubs[opponentIdx].name,
            0.10f, 0.53f, 0.90f, 0.61f, 44, Putih, TextAnchor.MiddleCenter, true);
        string detail = "Hadiah: Rp " + prize + " jt  •  Dana: " + FundsText() +
            "\nPosisi klasemen: " + OurPosition();
        if (seasonDone) detail += "\n" + seasonNote + "\nMusim " + data.season + " dimulai!";
        Label(uiRoot, detail, 0.10f, 0.40f, 0.90f, 0.53f, 42, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "KEMBALI KE MARKAS", 0.14f, 0.315f, 0.86f, 0.39f, Emas, HijauGelap, 46,
            delegate { ShowMarkas(); });
    }

    // ================= fasilitas / sponsor / berita =================

    int UpgradeCost(int level) { return level * 200; }

    void ShowFacilities()
    {
        screen = "facilities";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("FASILITAS", delegate { ShowMarkas(); });
        Label(uiRoot, "Dana: " + FundsText(), 0.05f, 0.875f, 0.95f, 0.92f, 46, Emas, TextAnchor.MiddleCenter, true);

        FacilityRow(0.70f, "STADION", data.stadion,
            "Tiket + hadiah laga naik", delegate { UpgradeFacility(0); });
        FacilityRow(0.50f, "AKADEMI", data.akademi,
            "Pemain makin kuat", delegate { UpgradeFacility(1); });
        FacilityRow(0.30f, "KLINIK", data.klinik,
            "Moral pulih lebih cepat", delegate { UpgradeFacility(2); });
        Label(uiRoot, "Upgrade pakai dana klub. Maks level 5.",
            0.05f, 0.16f, 0.95f, 0.24f, 40, Putih, TextAnchor.MiddleCenter, false);
    }

    void FacilityRow(float y, string name, int level, string desc,
                     UnityEngine.Events.UnityAction onUpgrade)
    {
        Panel(uiRoot, 0.04f, y, 0.96f, y + 0.16f, PanelTerang);
        Label(uiRoot, name, 0.07f, y + 0.085f, 0.60f, y + 0.155f, 52, Putih, TextAnchor.MiddleLeft, true);
        string stars = "";
        for (int i = 0; i < 5; i++) stars += i < level ? "★" : "☆";
        Label(uiRoot, stars, 0.07f, y + 0.02f, 0.60f, y + 0.085f, 44, Emas, TextAnchor.MiddleLeft, false);
        Label(uiRoot, desc, 0.32f, y + 0.02f, 0.68f, y + 0.085f, 34, Putih, TextAnchor.MiddleLeft, false);
        if (level >= 5)
        {
            Label(uiRoot, "MAKS", 0.70f, y + 0.03f, 0.94f, y + 0.13f, 46, Emas, TextAnchor.MiddleCenter, true);
        }
        else
        {
            int cost = UpgradeCost(level);
            Button b = MakeButton(uiRoot, "UPGRADE\nRp " + cost + " jt",
                0.70f, y + 0.02f, 0.94f, y + 0.14f, Emas, HijauGelap, 40, onUpgrade);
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
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("SPONSOR", delegate { ShowMarkas(); });
        Label(uiRoot, "Sponsor sekarang: " + data.sponsor +
            (data.sponsorIncome > 0 ? " (+" + data.sponsorIncome + " jt/laga)" : ""),
            0.05f, 0.83f, 0.95f, 0.92f, 44, Emas, TextAnchor.MiddleCenter, true);

        SponsorRow(0.62f, "Kopi Nusantara", 20, "Aman, bayaran kecil");
        SponsorRow(0.42f, "Bank Garuda", 45, "Bayaran sedang");
        SponsorRow(0.22f, "Sultan Bet88", 90, "Bayaran besar, citra berisiko");
        Label(uiRoot, "Sponsor membayar tiap laga selesai.",
            0.05f, 0.10f, 0.95f, 0.18f, 40, Putih, TextAnchor.MiddleCenter, false);
    }

    void SponsorRow(float y, string name, int income, string desc)
    {
        bool active = data.sponsor == name;
        Panel(uiRoot, 0.04f, y, 0.96f, y + 0.16f, active ? new Color(0.95f, 0.76f, 0.25f, 0.35f) : PanelTerang);
        Label(uiRoot, name, 0.07f, y + 0.085f, 0.66f, y + 0.155f, 50, Putih, TextAnchor.MiddleLeft, true);
        Label(uiRoot, desc, 0.07f, y + 0.02f, 0.66f, y + 0.085f, 36, Putih, TextAnchor.MiddleLeft, false);
        if (active)
            Label(uiRoot, "AKTIF", 0.70f, y + 0.03f, 0.94f, y + 0.13f, 46, Emas, TextAnchor.MiddleCenter, true);
        else
            MakeButton(uiRoot, "AMBIL\n+" + income + " jt/laga", 0.70f, y + 0.02f, 0.94f, y + 0.14f,
                Emas, HijauGelap, 40,
                delegate
                {
                    data.sponsor = name;
                    data.sponsorIncome = income;
                    if (name == "Sultan Bet88")
                        foreach (PlayerData p in data.players) p.moral = Mathf.Max(5, p.moral - 4);
                    data.news = "Sponsor baru: " + name + " resmi mendukung klub!";
                    Save();
                    ShowSponsor();
                });
    }

    void ShowNews()
    {
        screen = "news";
        ClearUI();
        Panel(uiRoot, 0f, 0f, 1f, 1f, PanelGelap);
        Header("BERITA", delegate { ShowMarkas(); });
        Panel(uiRoot, 0.05f, 0.58f, 0.95f, 0.88f, PanelTerang);
        Label(uiRoot, "KORAN KLUB", 0.08f, 0.80f, 0.92f, 0.87f, 52, Emas, TextAnchor.MiddleCenter, true);
        Label(uiRoot, data.news != null && data.news.Length > 0 ? data.news : "Belum ada berita.",
            0.09f, 0.60f, 0.91f, 0.79f, 46, Putih, TextAnchor.MiddleCenter, false);
        int pos = OurPosition();
        Label(uiRoot, "Posisi " + pos + "  •  Dana " + FundsText() +
            "\nStadion Lv" + data.stadion + "  •  Akademi Lv" + data.akademi + "  •  Klinik Lv" + data.klinik +
            "\nSponsor: " + data.sponsor,
            0.05f, 0.34f, 0.95f, 0.54f, 44, Putih, TextAnchor.MiddleCenter, false);
        MakeButton(uiRoot, "KEMBALI", 0.14f, 0.16f, 0.86f, 0.26f, Hijau, Putih, 50,
            delegate { ShowMarkas(); });
    }

}
