using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The town's name and its four districts, each with its own building character.</summary>
public static class Town
{
    public static readonly string[] DistrictNames = { "Old Town", "Garden Quarter", "Market Quarter", "Modern Quarter" };

    static string name;
    static int nameSeed = int.MinValue;

    /// <summary>A town name made from the map seed, so every map has its own.</summary>
    public static string Name
    {
        get
        {
            if (nameSeed != GameState.seed || name == null)
            {
                nameSeed = GameState.seed;
                string[] a = { "Alder", "Brook", "Elm", "Mill", "Stone", "Fair", "Linden", "Oak", "Rose", "Silver", "Wester", "North", "Haven", "Kirk", "Wyn", "Aspen", "Marl", "Bell" };
                string[] b = { "burg", "ford", "ham", "stadt", "bridge", "wick", "by", "dorf", "ton", "mere", "haven", "berg" };
                var r = new System.Random(GameState.seed * 7919 + 17);
                name = a[r.Next(a.Length)] + b[r.Next(b.Length)];
            }
            return name;
        }
    }

    /// <summary>Which district a spot belongs to (smooth noise, so districts are contiguous blobs).</summary>
    public static int District(Vector3 p)
    {
        float o = GameState.seed * 13.7f;
        float n = Mathf.PerlinNoise(p.x / 150f + 37.1f + o, p.z / 150f + 11.3f - o);
        return n < 0.40f ? 0 : n < 0.55f ? 1 : n < 0.68f ? 2 : 3;
    }
}

/// <summary>
/// Photo mode (P): hides the interface, slowly orbits the camera and saves a postcard with a caption
/// (Enter) to the Pictures folder.
/// </summary>
public class PhotoMode : MonoBehaviour
{
    RtsCamera rc;
    bool capturing;
    string savedMsg = ""; float savedUntil;
    float autoCapture = -1f;

    void Start()
    {
        if (DevSettings.Has("photo.txt")) { GameState.photoMode = true; if (DevSettings.Has("postcard.txt")) autoCapture = 30f; }
    }

    void Update()
    {
        if (rc == null && Camera.main != null) rc = Camera.main.GetComponent<RtsCamera>();
        var kb = Keyboard.current;
        if (kb == null || GameState.menuOpen) return;
        if (kb.pKey.wasPressedThisFrame) { GameState.photoMode = !GameState.photoMode; }
        if (!GameState.photoMode) return;
        if (kb.escapeKey.wasPressedThisFrame) GameState.photoMode = false;

        float dt = Time.unscaledDeltaTime;
        var pt = PhotoTools.Instance;
        if (pt != null)
        {
            if (kb.fKey.wasPressedThisFrame) pt.NextFilter();
            if (kb.kKey.wasPressedThisFrame) { pt.AddKey(); savedMsg = "Keyframe " + pt.KeyCount + " added (L plays the path)"; savedUntil = Time.unscaledTime + 2f; }
            if (kb.lKey.wasPressedThisFrame) pt.Play();
            if (kb.tKey.wasPressedThisFrame) pt.GrandTour();
            if (kb.backspaceKey.wasPressedThisFrame) { pt.Clear(); savedMsg = "Camera path cleared"; savedUntil = Time.unscaledTime + 2f; }
        }
        bool onPath = pt != null && pt.playing;
        if (rc != null && !onPath)
        {
            bool moving = kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed || kb.qKey.isPressed || kb.eKey.isPressed;
            if (!moving) rc.yaw += 3.5f * dt;                                       // slow drift around the town
            rc.pitch = Mathf.Lerp(rc.pitch, 27f, 1f - Mathf.Exp(-0.8f * dt));
            rc.distance = Mathf.Min(rc.distance, 160f);
        }
        if (autoCapture > 0f) { autoCapture -= dt; if (autoCapture <= 0f) { autoCapture = -1f; StartCoroutine(Capture()); } }
        if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && !capturing) StartCoroutine(Capture());
    }

    IEnumerator Capture()
    {
        capturing = true;
        yield return null; yield return null;          // let the hint disappear from the picture
        yield return new WaitForEndOfFrame();
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        string path = null;
        try
        {
            var card = Compose(shot);
            string dir = Chronicle.PostcardFolder;
            System.IO.Directory.CreateDirectory(dir);
            path = System.IO.Path.Combine(dir, "postcard_" + Town.Name + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            System.IO.File.WriteAllBytes(path, card.EncodeToPNG());
            Destroy(card);
        }
        catch (System.Exception e) { Debug.LogWarning("Postcard failed: " + e.Message); }
        Destroy(shot);
        savedMsg = path != null ? "Postcard saved to your Pictures folder: " + System.IO.Path.GetFileName(path) : "Could not save the postcard";
        if (path != null) Chronicle.AttachPostcard(System.IO.Path.GetFileName(path));
        savedUntil = Time.unscaledTime + 4f;
        capturing = false;
    }

    // ---- postcard: white border, caption band, hand-drawn pixel lettering ----
    Texture2D Compose(Texture2D shot)
    {
        int w = shot.width, h = shot.height;
        int border = Mathf.RoundToInt(h * 0.035f), band = Mathf.RoundToInt(h * 0.11f);
        int W = w + border * 2, H = h + border + band;
        var card = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var px = new Color32[W * H];
        var paper = new Color32(246, 240, 226, 255);
        for (int i = 0; i < px.Length; i++) px[i] = paper;
        var src = shot.GetPixels32();
        for (int y = 0; y < h; y++)
            System.Array.Copy(src, y * w, px, (y + band) * W + border, w);
        // thin dark rule under the picture
        var ink = new Color32(70, 52, 40, 255);

        string pop = GameState.population.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        string line = Town.Name + "  -  " + Seasons.Names[Mathf.Clamp(GameState.season, 0, 3)] + (Eras.On ? " " + TimeLapse.ShownYear : ", day " + GameState.day) + "  -  " + pop + " residents";
        int k = Mathf.Max(1, Mathf.Min(Mathf.RoundToInt(h / 170f), Mathf.FloorToInt(W * 0.92f / (line.Length * 6f))));
        PixelFont.Draw(px, W, H, line.ToUpperInvariant(), W / 2, Mathf.RoundToInt(band * 0.5f) - 4 * k, k, ink, true);
        card.SetPixels32(px);
        card.Apply();
        return card;
    }

    void OnGUI()
    {
        if (!GameState.photoMode || capturing) return;
        GUI.matrix = Matrix4x4.identity;
        float s = Screen.height / 900f;
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
        var pt = PhotoTools.Instance;
        string filt = pt != null ? PhotoTools.FilterNames[pt.filter] + (pt.filter == 1 ? " (" + PhotoTools.FilterNames[pt.Shown] + ")" : "") : "";
        string msg = Time.unscaledTime < savedUntil ? savedMsg : "PHOTO MODE    Enter: postcard    F: filter (" + filt + ")    K: keyframe    L: play path    T: grand tour    P/Esc: back";
        GUI.Label(new Rect(0, Screen.height - 36 * s, Screen.width, 28 * s), msg, style);
    }
}

/// <summary>Tiny 5x7 pixel font used to letter the postcard caption.</summary>
public static class PixelFont
{
    static readonly Dictionary<char, string[]> glyphs = Build();

    static Dictionary<char, string[]> Build()
    {
        string[] defs =
        {
            "A:.###./#...#/#...#/#####/#...#/#...#/#...#", "B:####./#...#/#...#/####./#...#/#...#/####.",
            "C:.####/#..../#..../#..../#..../#..../.####", "D:####./#...#/#...#/#...#/#...#/#...#/####.",
            "E:#####/#..../#..../####./#..../#..../#####", "F:#####/#..../#..../####./#..../#..../#....",
            "G:.####/#..../#..../#.###/#...#/#...#/.###.", "H:#...#/#...#/#...#/#####/#...#/#...#/#...#",
            "I:#####/..#../..#../..#../..#../..#../#####", "J:..###/...#./...#./...#./...#./#..#./.##..",
            "K:#...#/#..#./#.#../##.../#.#../#..#./#...#", "L:#..../#..../#..../#..../#..../#..../#####",
            "M:#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#", "N:#...#/##..#/#.#.#/#..##/#...#/#...#/#...#",
            "O:.###./#...#/#...#/#...#/#...#/#...#/.###.", "P:####./#...#/#...#/####./#..../#..../#....",
            "Q:.###./#...#/#...#/#...#/#.#.#/#..#./.##.#", "R:####./#...#/#...#/####./#.#../#..#./#...#",
            "S:.####/#..../#..../.###./....#/....#/####.", "T:#####/..#../..#../..#../..#../..#../..#..",
            "U:#...#/#...#/#...#/#...#/#...#/#...#/.###.", "V:#...#/#...#/#...#/#...#/#...#/.#.#./..#..",
            "W:#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#", "X:#...#/#...#/.#.#./..#../.#.#./#...#/#...#",
            "Y:#...#/#...#/.#.#./..#../..#../..#../..#..", "Z:#####/....#/...#./..#../.#.../#..../#####",
            "0:.###./#...#/#..##/#.#.#/##..#/#...#/.###.", "1:..#../.##../..#../..#../..#../..#../.###.",
            "2:.###./#...#/....#/...#./..#../.#.../#####", "3:####./....#/....#/.###./....#/....#/####.",
            "4:...#./..##./.#.#./#..#./#####/...#./...#.", "5:#####/#..../####./....#/....#/#...#/.###.",
            "6:.###./#..../#..../####./#...#/#...#/.###.", "7:#####/....#/...#./..#../.#.../.#.../.#...",
            "8:.###./#...#/#...#/.###./#...#/#...#/.###.", "9:.###./#...#/#...#/.####/....#/....#/.###.",
            "-:...../...../...../#####/...../...../.....", ".:...../...../...../...../...../...../..#..",
            ",:...../...../...../...../..#../..#../.#...", ":::...../..#../...../...../..#../...../.....",
            " :...../...../...../...../...../...../....."
        };
        var d = new Dictionary<char, string[]>();
        foreach (var s in defs) d[s[0]] = s.Substring(2).Split('/');
        return d;
    }

    public static int Width(string text, int k) { return text.Length * 6 * k - k; }

    /// <summary>Draws text into a pixel array (origin bottom-left). (cx, y) is the centre-x and bottom-y of the text.</summary>
    public static void Draw(Color32[] px, int W, int H, string text, int cx, int y, int k, Color32 col, bool centre)
    {
        int x0 = centre ? cx - Width(text, k) / 2 : cx;
        for (int i = 0; i < text.Length; i++)
        {
            if (!glyphs.TryGetValue(text[i], out var g)) g = glyphs[' '];
            for (int row = 0; row < 7; row++)
                for (int c = 0; c < 5; c++)
                {
                    if (g[row][c] != '#') continue;
                    for (int dy = 0; dy < k; dy++)
                        for (int dx = 0; dx < k; dx++)
                        {
                            int px_ = x0 + i * 6 * k + c * k + dx, py = y + (6 - row) * k + dy;
                            if (px_ >= 0 && px_ < W && py >= 0 && py < H) px[py * W + px_] = col;
                        }
                }
        }
    }
}

/// <summary>
/// Click a citizen to follow them through their day: a name, a job and a little story. A town diary at
/// the bottom left tells small stories about the town as things happen.
/// </summary>
public class StoryTeller : MonoBehaviour
{
    static readonly string[] First = { "Marta", "Jonas", "Elsa", "Lukas", "Ines", "Matteo", "Clara", "Henrik", "Sofia", "Pavel", "Anke", "Tomas", "Lena", "Giulia", "Oskar", "Nora", "Pieter", "Camille", "Luca", "Ingrid" };
    static readonly string[] Last = { "Weber", "Dubois", "Rossi", "Novak", "Jansen", "Keller", "Moreau", "Larsen", "Silva", "Fischer", "Costa", "Horvat", "Bauer", "Lindqvist", "Hoffmann" };
    static readonly string[] Jobs = { "baker", "bus driver", "teacher", "nurse", "shopkeeper", "factory foreman", "florist", "postman", "cafe owner", "mechanic", "student", "retired clockmaker", "architect", "gardener", "cheesemonger" };

    Transform followed;
    float zoomT;
    float diaryTimer = 18f;
    string diary = ""; float diaryUntil;
    Rect cardRect;
    float autoFollow = -1f;

    void Start() { if (DevSettings.Has("follow.txt")) autoFollow = 30f; }

    static System.Random Rng(Transform t) { return new System.Random(Mathf.Abs(t.GetInstanceID()) * 31 + 7); }

    static string NameOf(System.Random r) { return First[r.Next(First.Length)] + " " + Last[r.Next(Last.Length)]; }

    void Update()
    {
        var cam = Camera.main; var mouse = Mouse.current; var kb = Keyboard.current;
        if (cam == null || mouse == null || kb == null) return;
        var rc = cam.GetComponent<RtsCamera>();

        if (GameState.photoMode || GameState.menuOpen) followed = null;

        // pick a citizen
        if (!GameState.photoMode && !GameState.menuOpen && GameState.tool == Tool.None && mouse.leftButton.wasPressedThisFrame && Citizens.Instance != null)
        {
            Vector2 mp = mouse.position.ReadValue();
            if (!GameState.PointerOverUI(mp) && !CardContains(mp))
            {
                var pick = Citizens.Instance.Pick(mp, 40f * Screen.height / 900f);
                if (pick != null) { followed = pick; zoomT = 1.6f; GameState.Toast(""); }
            }
        }
        if (autoFollow > 0f)
        {
            autoFollow -= Time.unscaledDeltaTime;
            if (autoFollow <= 0f && Citizens.Instance != null)
            {
                var pick = Citizens.Instance.Pick(new Vector2(Screen.width * 0.5f, Screen.height * 0.45f), 4000f);
                if (pick != null) { followed = pick; zoomT = 1.6f; }
            }
        }

        if (followed != null)
        {
            bool manual = kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed || kb.escapeKey.isPressed || mouse.rightButton.isPressed;
            if (manual) followed = null;
            else if (rc != null)
            {
                rc.focus = new Vector3(followed.position.x, rc.focus.y, followed.position.z);
                if (zoomT > 0f) { zoomT -= Time.unscaledDeltaTime; { float k = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime); rc.distance = Mathf.Lerp(rc.distance, 52f, k); rc.pitch = Mathf.Lerp(rc.pitch, 62f, k); } }
            }
        }

        // town diary
        diaryTimer -= Time.deltaTime;
        if (diaryTimer <= 0f && GameState.population > 40 && Citizens.Instance != null)
        {
            diaryTimer = Random.Range(28f, 48f);
            var who = Citizens.Instance.AnyPerson();
            if (who != null)
            {
                var r = Rng(who);
                string n = First[r.Next(First.Length)]; string job = Jobs[r.Next(Jobs.Length)];
                if (Eras.On) { int h = r.Next(1 << 20); n = Households.HeadName(Eras.Current, h); job = Households.AnyTrade(Eras.Current, h / 3); }
                diary = Eras.On && Eras.Current < Eras.Modern ? PastStory(n, job, Town.DistrictNames[Town.District(who.position)]) : Story(n, job, Town.DistrictNames[Town.District(who.position)]);
                diaryUntil = Time.unscaledTime + 14f;
                GameState.Log(diary);
            }
        }
    }

    /// <summary>Everyday life in the town's past: what people of the era did (see docs/research/11_HOUSEHOLDS.md).</summary>
    static string PastStory(string n, string job, string district)
    {
        var l = new List<string>();
        int e = Eras.Current, y = Eras.Year;
        string t = Town.Name;
        if (GameState.floodState > 0) l.Add(n + " is carrying the household's things upstairs before the water arrives.");
        if (GameState.weather > 0) l.Add(n + " the " + job + " trudged through the mud of the " + district + " in the rain.");
        if (e <= 1)
        {
            l.Add(n + " the " + job + " took the grain to the lord's mill and grumbled at the miller's toll.");
            l.Add(n + " paid the reeve the household's dues: eggs at Easter and a hen at Christmas.");
            l.Add(n + " drove the pigs into the wood to fatten on acorns.");
            l.Add(n + " was fined at the manor court for letting the cows stray into the lord's corn.");
            l.Add(n + " went to mass and stayed for the church ale afterwards.");
            l.Add(n + " the " + job + " worked the lord's strips first, then the family's own.");
            if (e == 1) l.Add(n + " bought a pair of shoes from the cordwainer on market day.");
        }
        else if (e == 2)
        {
            l.Add(n + " the " + job + " heard the new English Bible read in church.");
            l.Add(n + " practised at the archery butts after church, as the law required.");
            l.Add(n + " bought ribbons from a pedlar at the " + t + " market.");
            l.Add(n + " the " + job + " paid the churchwardens for a seat in the new pews.");
            l.Add(n + " sang at a wedding feast in the " + district + " until dark.");
        }
        else if (e == 3)
        {
            l.Add(n + " the " + job + " read the London newspaper aloud in the coffee house.");
            l.Add(n + " waited at the inn for the mail coach, with a letter for London.");
            l.Add(n + " danced at the assembly rooms till two in the morning.");
            l.Add(n + " the " + job + " bought tea, dear as it was, from the grocer.");
            l.Add(n + " paid the turnpike toll and grumbled about the road all the same.");
        }
        else if (e == 4)
        {
            if (History.Railway) l.Add(n + " the " + job + " took the excursion train to the seaside for the day.");
            l.Add(n + " heard the brass band play in the park on Sunday afternoon.");
            l.Add(n + " went to the reading room at the Mechanics' Institute after work.");
            l.Add(n + " the " + job + " worked a twelve-hour day and walked home past the gas lamps.");
            if (GameState.waterPct < 90f) l.Add(n + " queued at the street pump for the household's water.");
            l.Add(n + " sent the children to Sunday school in their best clothes.");
        }
        else
        {
            if (y >= 1940 && y < 1954) l.Add(n + " queued at the grocer's with the family's ration books.");
            if (y >= 1953 && y < 1960) l.Add(n + " watched the coronation on a neighbour's television, with half the street.");
            if (y < 1960) l.Add(n + " the " + job + " went to the pictures on Saturday night.");
            else l.Add(n + " the " + job + " drove the family to the coast in the new car.");
            l.Add(n + " caught the bus into " + t + " for the shops.");
            l.Add(n + " listened to the wireless in the evening.");
        }
        if (GameState.approval < 45f) l.Add(n + " grumbles about the taxes in " + t + ".");
        return l[Random.Range(0, l.Count)];
    }

    static string Story(string n, string job, string district)
    {
        var l = new List<string>();
        if (GameState.blackout) { l.Add(n + " lit candles in the " + district + " during the power cut."); l.Add("The " + job + " " + n + " says the whole street is dark."); }
        if (GameState.floodState > 0) l.Add(n + " is carrying furniture upstairs before the water arrives.");
        if (GameState.pollutedPct > 40f) l.Add(n + " complains that factory smoke is dirtying the washing.");
        if (GameState.weather > 0) l.Add(n + " shares an umbrella with a stranger in the " + district + ".");
        if (DayNight.Hour > 21f || DayNight.Hour < 5f) l.Add(n + " the " + job + " watches the lit windows of " + Town.Name + " from the bridge.");
        else if (DayNight.Hour < 9f) l.Add(n + " the " + job + " opened up early in the " + district + ".");
        else l.Add(n + " the " + job + " stops for a coffee in the " + district + ".");
        l.Add(n + " found a lost cat near the " + district + ".");
        l.Add(n + " says the roads make the walk to work much shorter.");
        if (GameState.approval > 70f) l.Add(n + " thinks " + Town.Name + " is the nicest town around.");
        if (GameState.approval < 45f) l.Add(n + " grumbles about the taxes in " + Town.Name + ".");
        return l[Random.Range(0, l.Count)];
    }

    bool CardContains(Vector2 screenPos)
    {
        if (followed == null) return false;
        Vector2 g = new Vector2(screenPos.x, Screen.height - screenPos.y);
        return cardRect.Contains(g);
    }

    GUIStyle titleS, bodyS, tagS; Texture2D white; bool dbg;

    void OnGUI()
    {
        if (GameState.photoMode || GameState.menuOpen || TimeLapse.Active) return;
        GUI.matrix = Matrix4x4.identity;      // GameUI leaves its own scaling in place
        if (white == null) white = Texture2D.whiteTexture;
        float s = Screen.height / 900f * GameState.uiScale;
        if (titleS == null)
        {
            titleS = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, wordWrap = true };
            bodyS = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            tagS = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
            titleS.normal.textColor = bodyS.normal.textColor = new Color(0.22f, 0.17f, 0.12f);
            tagS.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
        }
        titleS.fontSize = Mathf.RoundToInt(16 * s); bodyS.fontSize = Mathf.RoundToInt(14 * s); tagS.fontSize = Mathf.RoundToInt(13 * s);
        var rc = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;

        // where we are
        if (rc != null)
        {
            string where = Town.Name + "  ·  " + Town.DistrictNames[Town.District(rc.focus)] + "      P: photo mode";
            var tag = new Rect(10 * s, Screen.height - 58 * s, Mathf.Min(420 * s, tagS.CalcSize(new GUIContent(where)).x + 18 * s), 22 * s);
            GUI.color = new Color(0f, 0f, 0f, 0.35f); GUI.DrawTexture(tag, white); GUI.color = Color.white;
            GUI.Label(new Rect(tag.x + 8 * s, tag.y, tag.width, tag.height), where, tagS);
        }

        // town diary
        if (Time.unscaledTime < diaryUntil && diary.Length > 0)
        {
            float a = Mathf.Clamp01((diaryUntil - Time.unscaledTime) / 2f);
            var d = new Rect(10 * s, Screen.height - 140 * s, 340 * s, 78 * s);
            GUI.color = new Color(0.96f, 0.93f, 0.86f, 0.95f * a); GUI.DrawTexture(d, white);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(d.x + 10 * s, d.y + 4 * s, d.width - 20 * s, 24 * s), "Town diary", titleS);
            GUI.Label(new Rect(d.x + 10 * s, d.y + 27 * s, d.width - 20 * s, 48 * s), diary, bodyS);
            GUI.color = Color.white;
        }

        // followed citizen
        if (followed != null)
        {
            var r = Rng(followed);
            string who = NameOf(r); int age = r.Next(19, 78); string job = Jobs[r.Next(Jobs.Length)];
            string dist = Town.DistrictNames[Town.District(followed.position)];
            float h = DayNight.Hour;
            string doing = h < 6.5f ? "can't sleep and is out for a walk" : h < 9f ? "is on the way to work" : h < 12f ? "is running errands" : h < 14f ? "is heading out for lunch"
                         : h < 17f ? "is taking the long way home" : h < 20f ? "is going home for dinner" : "is out for an evening stroll";
            string extra = GameState.blackout ? " Grumbling about the power cut." : GameState.pollutedPct > 40f ? " Coughing from the factory smoke." : GameState.weather > 0 ? " Out in the " + WeatherSystem.Names[GameState.weather].ToLowerInvariant() + "." : GameState.approval > 70f ? " Happy with the town today." : "";
            cardRect = new Rect((Screen.width - 420 * s) / 2f, Screen.height - 196 * s, 420 * s, 112 * s);
            GUI.color = new Color(0.96f, 0.93f, 0.86f, 0.96f); GUI.DrawTexture(cardRect, white); GUI.color = Color.white;
            GUI.Label(new Rect(cardRect.x + 12 * s, cardRect.y + 8 * s, cardRect.width - 24 * s, 22 * s), who + ", " + age + " - " + job, titleS);
            GUI.Label(new Rect(cardRect.x + 12 * s, cardRect.y + 32 * s, cardRect.width - 24 * s, 78 * s),
                "Lives in the " + dist + ". Right now " + who.Split(' ')[0] + " " + doing + "." + extra + "   (WASD or Esc to stop following)", bodyS);
        }
    }
}
