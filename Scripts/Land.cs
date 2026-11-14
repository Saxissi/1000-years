using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Map tiles, as in Cities: Skylines. The valley is a 5x5 grid of 240 m tiles. The town starts with the centre tile and
/// the river tile beside it; more can be bought when they touch owned land and the town passes the next population
/// milestone. Roads, zones and buildings only go on owned land. Prices rise with every tile and with hills; owned tiles
/// beyond the first two cost a small upkeep. The 20-minute challenge and the showcase town own everything.
/// </summary>
public class Land : MonoBehaviour
{
    public const int N = 5;
    public const float TileSize = 240f;
    static readonly int[] Milestones = { 150, 400, 900, 1600, 2500, 4000, 6000, 9000, 13000, 18000, 24000, 31000, 40000, 50000, 62000, 75000, 90000, 110000, 130000, 150000, 175000, 200000, 230000 };

    public static int Owned;            // bit per tile (x + z * 5); 0 = everything (old saves, challenge, showcase)
    public static bool AllOwned { get { return Owned == 0 || GameState.demo || GameState.mode == 1 || OwnEverything; } }
    public static bool OwnEverything;   // sandbox option

    public static Vector2Int TileOf(Vector3 p)
    {
        return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x + N * TileSize * 0.5f) / TileSize), 0, N - 1),
                              Mathf.Clamp(Mathf.FloorToInt((p.z + N * TileSize * 0.5f) / TileSize), 0, N - 1));
    }

    static int Bit(Vector2Int t) { return 1 << (t.x + t.y * N); }
    public static bool IsOwned(Vector2Int t) { return AllOwned || (Owned & Bit(t)) != 0; }
    public static bool IsOwned(Vector3 p) { return IsOwned(TileOf(p)); }

    public static Vector3 Centre(Vector2Int t)
    {
        float x = (t.x + 0.5f) * TileSize - N * TileSize * 0.5f, z = (t.y + 0.5f) * TileSize - N * TileSize * 0.5f;
        return new Vector3(x, Terra.Height(x, z), z);
    }

    public static int Count()
    {
        int c = 0;
        for (int i = 0; i < N * N; i++) if ((Owned & (1 << i)) != 0) c++;
        return c;
    }

    /// <summary>A new game starts with the centre tile and the one west of it (the river and the highway bridge).</summary>
    public static void StartNew()
    {
        Owned = Bit(new Vector2Int(2, 2)) | Bit(new Vector2Int(1, 2));
    }

    /// <summary>How many tiles the town may own at its current size.</summary>
    public static int Allowed()
    {
        int n = 2;
        foreach (int m in Milestones) if (GameState.population >= m) n++;
        return Mathf.Min(n, N * N);
    }

    public static int NextMilestone()
    {
        foreach (int m in Milestones) if (GameState.population < m) return m;
        return -1;
    }

    static bool Touches(Vector2Int t)
    {
        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
        {
            var o = t + d;
            if (o.x >= 0 && o.x < N && o.y >= 0 && o.y < N && (Owned & Bit(o)) != 0) return true;
        }
        return false;
    }

    /// <summary>Price of a tile: grows with the number owned, more on hills (terracing), less on river meadow (it floods).</summary>
    public static float Price(Vector2Int t)
    {
        float h = 0f, river = 0f; int n = 0;
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                Vector3 c = Centre(t) + new Vector3((i - 2) * 48f, 0f, (j - 2) * 48f);
                h += Mathf.Max(0f, Terra.Height(c.x, c.z)); n++;
                if (Terra.RiverDist(c.x, c.z) < 40f) river++;
            }
        h /= n;
        float terrain = 1f + Mathf.Clamp01(h / 30f) * 0.8f - Mathf.Clamp01(river / n) * 0.3f;
        return Mathf.Round(6000f * Mathf.Pow(Mathf.Max(1, Count() - 1), 1.25f) * terrain * Laws.LandPrice * Charters.LandPrice / 100f) * 100f;
    }

    /// <summary>Why a tile can't be bought right now ("" when it can).</summary>
    public static string WhyNot(Vector2Int t)
    {
        if ((Owned & Bit(t)) != 0) return "Already yours";
        if (!Touches(t)) return "Buy the land next to it first";
        if (Count() >= Allowed()) { int m = NextMilestone(); return m > 0 ? "Needs " + m.ToString("N0") + " residents" : "No more land"; }
        if (GameState.money < Price(t)) return "Not enough money";
        return "";
    }

    public static bool Buy(Vector2Int t)
    {
        string why = WhyNot(t);
        if (why != "") { GameState.Toast(why); return false; }
        float price = Price(t);
        GameState.money -= price;
        Owned |= Bit(t);
        GameState.Toast("Land bought: " + Count() + " of " + (N * N) + " tiles");
        if (Count() == 3) Chronicle.Add(Chronicle.Kind.Milestone, Town.Name + " bought its first land beyond the old parish bounds.");
        return true;
    }

    /// <summary>Daily upkeep (rates) for tiles beyond the first two.</summary>
    public static float Upkeep()
    {
        if (AllOwned) return 0f;
        int extra = Mathf.Max(0, Count() - 2);
        return extra * (15f + extra * 3f);
    }

    /// <summary>Are all these points on owned land? (roads, bridges)</summary>
    public static bool AllOn(List<Vector3> pts)
    {
        if (AllOwned) return true;
        foreach (var p in pts) if (!IsOwned(p)) return false;
        return true;
    }

    // ---------- the Land tool: grid overlay and buying ----------
    GameObject gridGo;
    Material ownedMat, buyMat, lockedMat;
    readonly List<GameObject> lines = new List<GameObject>();
    int shownMask = -1, shownPop = -1;
    GUIStyle priceStyle;

    void Update()
    {
        bool show = GameState.tool == Tool.Land && !GameState.photoMode;
        if (gridGo != null) gridGo.SetActive(show);
        if (!show) return;
        if (gridGo == null || shownMask != Owned || shownPop != Allowed()) Redraw();
        var mouse = Mouse.current; var cam = Camera.main;
        if (mouse != null && cam != null && mouse.leftButton.wasPressedThisFrame && !GameState.PointerOverUI(mouse.position.ReadValue()))
            if (Physics.Raycast(cam.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit, 3000f)) Buy(TileOf(hit.point));
    }

    void Redraw()
    {
        shownMask = Owned; shownPop = Allowed();
        if (gridGo != null) Destroy(gridGo);
        gridGo = new GameObject("LandGrid");
        gridGo.transform.SetParent(transform, false);
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material M(Color c) { var m = sh != null ? new Material(sh) : Mats.Make(c); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); return m; }
        if (ownedMat == null) { ownedMat = M(new Color(0.95f, 0.95f, 0.9f)); buyMat = M(new Color(0.35f, 0.85f, 0.45f)); lockedMat = M(new Color(0.55f, 0.5f, 0.45f)); }
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
            {
                var t = new Vector2Int(x, z);
                bool own = (Owned & Bit(t)) != 0, can = !own && WhyNot(t) == "";
                Outline(t, own ? ownedMat : can ? buyMat : lockedMat, own ? 1.6f : can ? 2.4f : 0.8f);
            }
    }

    void Outline(Vector2Int t, Material m, float width)
    {
        float x0 = t.x * TileSize - N * TileSize * 0.5f + 3f, z0 = t.y * TileSize - N * TileSize * 0.5f + 3f, s = TileSize - 6f;
        var v = new List<Vector3>(); var tri = new List<int>();
        void Edge(Vector3 a, Vector3 b)
        {
            Vector3 d = (b - a); d.y = 0f;
            int steps = Mathf.CeilToInt(d.magnitude / 8f);
            Vector3 side = new Vector3(-d.z, 0f, d.x).normalized * width * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                Vector3 p = a + d * (i / (float)steps), q = a + d * ((i + 1) / (float)steps);
                p.y = Mathf.Max(Terra.Height(p.x, p.z), Terra.WaterLevel) + 0.7f; q.y = Mathf.Max(Terra.Height(q.x, q.z), Terra.WaterLevel) + 0.7f;
                int k = v.Count;
                v.Add(p - side); v.Add(p + side); v.Add(q + side); v.Add(q - side);
                tri.Add(k); tri.Add(k + 1); tri.Add(k + 2); tri.Add(k); tri.Add(k + 2); tri.Add(k + 3);
                tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); tri.Add(k); tri.Add(k + 3); tri.Add(k + 2);
            }
        }
        Edge(new Vector3(x0, 0f, z0), new Vector3(x0 + s, 0f, z0)); Edge(new Vector3(x0 + s, 0f, z0), new Vector3(x0 + s, 0f, z0 + s));
        Edge(new Vector3(x0 + s, 0f, z0 + s), new Vector3(x0, 0f, z0 + s)); Edge(new Vector3(x0, 0f, z0 + s), new Vector3(x0, 0f, z0));
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
        var g = new GameObject("Tile");
        g.transform.SetParent(gridGo.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnGUI()
    {
        if (GameState.tool != Tool.Land || GameState.photoMode || GameState.menuOpen || Camera.main == null) return;
        GUI.matrix = Matrix4x4.identity;
        if (priceStyle == null) { priceStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, richText = true }; priceStyle.normal.textColor = Color.white; }
        float s = Screen.height / 900f * GameState.uiScale;
        priceStyle.fontSize = Mathf.RoundToInt(13 * s);
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
            {
                var t = new Vector2Int(x, z);
                if ((Owned & Bit(t)) != 0) continue;
                Vector3 sp = Camera.main.WorldToScreenPoint(Centre(t) + Vector3.up * 4f);
                if (sp.z <= 0f) continue;
                string why = WhyNot(t);
                string txt = why == "" || why == "Not enough money" ? Money.Format(Price(t)) + (why == "" ? "\n<size=" + Mathf.RoundToInt(11 * s) + ">click to buy</size>" : "\n<size=" + Mathf.RoundToInt(11 * s) + ">not enough money</size>") : why;
                var size = priceStyle.CalcSize(new GUIContent(txt));
                GUI.Box(new Rect(sp.x - size.x / 2f - 8 * s, Screen.height - sp.y - size.y / 2f, size.x + 16 * s, size.y + 6 * s), txt, priceStyle);
            }
    }
}
