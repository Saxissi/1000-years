using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Map views (after the Info Views and Watch It mods): every building coloured by one fact about it. I steps through
/// them. Age shows the century each building went up in, so a town's history can be read off the map: the
/// medieval core, the Georgian streets, the Victorian terraces, the 20th-century edge.
/// </summary>
public class InfoViews : MonoBehaviour
{
    public static int Mode;   // 0 = off
    static readonly string[] Names = { "Off", "Age", "Condition", "Heritage", "Smoke" };

    readonly Dictionary<Renderer, Material[]> saved = new Dictionary<Renderer, Material[]>();
    readonly Dictionary<int, Material> flat = new Dictionary<int, Material>();
    float timer;

    // the age ramp: one colour per period, oldest darkest
    static readonly int[] AgeFrom = { 0, 1200, 1350, 1485, 1714, 1837, 1901, 1945, 2000 };
    static readonly string[] AgeNames = { "Before 1200", "1200–1349", "1350–1484", "Tudor 1485–1713", "Georgian 1714–1836", "Victorian 1837–1900", "1901–1944", "1945–1999", "Since 2000" };
    static readonly Color[] AgeCols =
    {
        new Color(0.30f, 0.12f, 0.38f), new Color(0.40f, 0.20f, 0.62f), new Color(0.22f, 0.36f, 0.80f), new Color(0.12f, 0.58f, 0.70f),
        new Color(0.22f, 0.70f, 0.38f), new Color(0.80f, 0.80f, 0.25f), new Color(0.95f, 0.62f, 0.18f), new Color(0.92f, 0.38f, 0.18f), new Color(0.85f, 0.16f, 0.20f)
    };
    static readonly Color Unknown = new Color(0.6f, 0.6f, 0.62f);

    float devAt = -1f;

    void Start() { if (DevSettings.Has("infoview.txt")) devAt = 30f; }

    void Update()
    {
        if (devAt > 0f && Time.realtimeSinceStartup > devAt) { devAt = -1f; int.TryParse(DevSettings.Text("infoview.txt").Trim(), out int m); SetMode(Mathf.Clamp(m, 1, 4)); }
        var kb = Keyboard.current;
        if (kb != null && kb.iKey.wasPressedThisFrame && !GameState.menuOpen) SetMode((Mode + 1) % Names.Length);
        if (Mode == 0) return;
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f) { timer = 2.5f; Paint(); }      // new and rebuilt buildings join in
    }

    public void SetMode(int m)
    {
        Restore();
        Mode = m;
        timer = 0f;
        if (m > 0) GameState.Toast("Map view: " + Names[m] + "  (I for the next one)");
    }

    void Restore()
    {
        foreach (var kv in saved) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
        saved.Clear();
    }

    Material Flat(Color c)
    {
        int key = Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255);
        if (!flat.TryGetValue(key, out var m)) { m = Mats.Make(c); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f); flat[key] = m; }
        return m;
    }

    Color ColourFor(BuildingRecord rec, Tool zone, bool polluted)
    {
        switch (Mode)
        {
            case 1:
                if (rec == null || rec.built <= 0) return Unknown;
                for (int i = AgeFrom.Length - 1; i >= 0; i--) if (rec.built >= AgeFrom[i]) return AgeCols[i];
                return AgeCols[0];
            case 2:
                if (rec == null) return Unknown;
                return Color.Lerp(new Color(0.85f, 0.2f, 0.15f), new Color(0.25f, 0.75f, 0.3f), Mathf.Clamp01(rec.condition / 100f));
            case 3:
                if (rec == null || rec.listed <= 0) return new Color(0.72f, 0.72f, 0.74f);
                return rec.listed == 3 ? new Color(0.95f, 0.75f, 0.2f) : rec.listed == 2 ? new Color(0.85f, 0.55f, 0.25f) : new Color(0.65f, 0.45f, 0.3f);
            default:
                if (zone == Tool.Industrial) return new Color(0.25f, 0.22f, 0.22f);
                return polluted ? new Color(0.8f, 0.35f, 0.2f) : new Color(0.85f, 0.88f, 0.9f);
        }
    }

    void Paint()
    {
        Restore();
        if (ZoneSystem.Instance != null)
            ZoneSystem.Instance.EachPlot((go, zone, level, rec, polluted) => Tint(go, ColourFor(rec, zone, polluted)));
        foreach (var s in GameState.services)
            if (s.go != null) Tint(s.go, Mode == 4 ? new Color(0.85f, 0.88f, 0.9f) : ColourFor(s.record, s.kind, false));
    }

    void Tint(GameObject g, Color c)
    {
        var m = Flat(c);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer) continue;
            string n = r.gameObject.name;
            if (n == "Hedge" || n == "Wall" || n == "Croft" || n.StartsWith("Tree") || n.StartsWith("Bush") || n.StartsWith("Nature")) continue;
            if (saved.ContainsKey(r)) continue;
            if (r.bounds.size.y < 1.2f) continue;          // yard clutter, beds and fences keep their colours
            var mats = r.sharedMaterials;
            saved[r] = mats;
            var nm = new Material[mats.Length];
            for (int i = 0; i < nm.Length; i++) nm[i] = m;
            r.sharedMaterials = nm;
        }
    }

    void OnGUI()
    {
        if (GameState.photoMode || WalkCamera.Active) return;
        float s = GameUI.UiScale;
        var old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float vw = Screen.width / s;
        float top = GameState.tool == Tool.Place ? 300f : 140f;
        if (Mode == 0)
        {
            var b = new Rect(vw - 150, top, 140, 28);
            GameUI.Block(b);
            if (GUI.Button(b, "Map views (I)")) SetMode(1);
        }
        else
        {
            int rows = Mode == 1 ? AgeNames.Length : Mode == 2 ? 3 : Mode == 3 ? 4 : 3;
            var r = new Rect(vw - 330, top, 320, 70 + rows * 20);
            GUI.Box(r, ""); GameUI.Block(r);
            for (int i = 1; i < Names.Length; i++)
                if (GUI.Toggle(new Rect(r.x + 8 + (i - 1) * 76, r.y + 8, 74, 24), Mode == i, Names[i], GUI.skin.button)) { if (Mode != i) SetMode(i); }
            float y = r.y + 40;
            void Row(Color c, string label) { GUI.color = c; GUI.DrawTexture(new Rect(r.x + 12, y + 4, 14, 12), Texture2D.whiteTexture); GUI.color = Color.white; GUI.Label(new Rect(r.x + 32, y, 200, 20), label); y += 20; }
            if (Mode == 1) for (int i = AgeNames.Length - 1; i >= 0; i--) Row(AgeCols[i], AgeNames[i]);
            else if (Mode == 2) { Row(new Color(0.25f, 0.75f, 0.3f), "Good repair"); Row(new Color(0.55f, 0.48f, 0.22f), "Worn"); Row(new Color(0.85f, 0.2f, 0.15f), "Falling down"); }
            else if (Mode == 3) { Row(new Color(0.95f, 0.75f, 0.2f), "Listed grade I"); Row(new Color(0.85f, 0.55f, 0.25f), "Listed grade II*"); Row(new Color(0.65f, 0.45f, 0.3f), "Listed grade II"); Row(new Color(0.72f, 0.72f, 0.74f), "Not listed"); }
            else { Row(new Color(0.25f, 0.22f, 0.22f), "Works and factories"); Row(new Color(0.8f, 0.35f, 0.2f), "Homes in the smoke"); Row(new Color(0.85f, 0.88f, 0.9f), "Clean air"); }
            if (GUI.Button(new Rect(r.xMax - 60, r.yMax - 26, 52, 20), "Close")) SetMode(0);
        }
        GUI.matrix = old;
    }

    void OnDisable() { Restore(); }
}
