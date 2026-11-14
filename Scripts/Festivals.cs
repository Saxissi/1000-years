using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seasonal traditions. A few days after each season begins, the town holds its festival in the square in front
/// of the town hall (or, before there is one, the busiest shopping street): a spring market, a summer fair, an
/// autumn harvest festival and winter lights. While it lasts the square is dressed for it, people are happier,
/// and the first of each kind goes into the Town Chronicle. Needs 300 residents.
/// </summary>
public class Festivals : MonoBehaviour
{
    public static readonly string[] Names = { "Spring market", "Summer fair", "Harvest festival", "Winter lights" };
    const float Length = 45f;                 // seconds of play
    const float StartAfter = 25f;             // seconds into the season

    public static bool Running { get; private set; }
    public static int Current = -1;
    float seasonTime, left;
    int lastSeason = -1;
    bool heldThisSeason;
    GameObject dressing;
    Material[] bunting;
    Material glow, straw, pumpkin, canvas;

    void Update()
    {
        if (GameState.menuOpen) return;
        if (GameState.season != lastSeason) { lastSeason = GameState.season; seasonTime = 0f; heldThisSeason = false; }
        seasonTime += Time.deltaTime;

        if (Running)
        {
            left -= Time.deltaTime;
            if (left <= 0f) End();
            return;
        }
        if (heldThisSeason || seasonTime < StartAfter || (GameState.population < 300 && !GameState.demo && !DevSettings.Has("festival.txt"))) return;
        if (!FindSquare(out Vector3 at, out Vector3 facing)) return;
        Begin(at, facing);
    }

    /// <summary>The town hall's forecourt, or failing that a point on the road nearest the most shops.</summary>
    static bool FindSquare(out Vector3 at, out Vector3 facing)
    {
        at = facing = Vector3.zero;
        foreach (var s in GameState.services)
        {
            if (s.kind != Tool.TownHall) continue;
            Vector3 road = GameState.NearestRoadPoint(s.pos);
            Vector3 d = road - s.pos; d.y = 0f;
            if (d.sqrMagnitude < 1f) d = Vector3.forward;
            facing = d.normalized;
            // the green between the hall's steps and the pavement
            at = s.pos + facing * Mathf.Max(9f, d.magnitude - 9f);
            return true;
        }
        if (ZoneSystem.Instance != null && ZoneSystem.Instance.RandomLot(Tool.Commercial, out Vector3 acc, out Vector3 lot))
        {
            Vector3 d = acc - lot; d.y = 0f;
            facing = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
            at = lot;
            return true;
        }
        return false;
    }

    void Begin(Vector3 at, Vector3 facing)
    {
        Running = true; heldThisSeason = true; left = Length;
        Current = GameState.season;
        dressing = new GameObject("Festival");
        dressing.transform.SetParent(transform, false);
        dressing.transform.position = new Vector3(at.x, Terra.Height(at.x, at.z), at.z);
        dressing.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
        Dress(Current);
        GameState.Toast(Names[Current] + " in " + Town.Name + " today!");
        GameState.banner = Names[Current] + " in " + Town.Name;
        GameState.bannerUntil = Time.unscaledTime + 3.5f;
        string[] first =
        {
            Town.Name + " held its first spring market. Stalls of flowers and seedlings filled the square.",
            "The first summer fair came to " + Town.Name + ", with bunting across the square and music until dusk.",
            Town.Name + " celebrated its first harvest festival among hay bales and pumpkins.",
            "Winter lights were strung across the square for the first time, and the whole town came out to see them."
        };
        Chronicle.AddFirst(Chronicle.FirstFestival << Current, Chronicle.Kind.Season, first[Current]);
    }

    void End()
    {
        Running = false;
        if (dressing != null) Destroy(dressing);
        GameState.Toast(Names[Mathf.Max(0, Current)] + " is over. Until next year!");
        Current = -1;
    }

    // ---------- dressing the square ----------
    void InitMats()
    {
        if (glow != null) return;
        Color[] cols = { new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.8f, 0.15f), new Color(0.15f, 0.45f, 0.8f), new Color(0.2f, 0.65f, 0.3f), Color.white };
        bunting = new Material[cols.Length];
        for (int i = 0; i < cols.Length; i++) bunting[i] = Mats.Make(cols[i]);
        glow = Mats.Make(new Color(1f, 0.85f, 0.5f));
        glow.EnableKeyword("_EMISSION");
        if (glow.HasProperty("_EmissionColor")) glow.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.4f) * 3f);
        straw = Mats.Make(new Color(0.85f, 0.72f, 0.38f));
        pumpkin = Mats.Make(new Color(0.92f, 0.45f, 0.1f));
        canvas = Mats.Make(new Color(0.97f, 0.95f, 0.9f));
    }

    GameObject Prim(PrimitiveType t, Vector3 local, Vector3 scale, Material m, float yaw = 0f)
    {
        var g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(dressing.transform, false);
        g.transform.localPosition = local;
        g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    /// <summary>A string of little flags (or lights) between two poles.</summary>
    void Garland(Vector3 a, Vector3 b, bool lights)
    {
        Prim(PrimitiveType.Cylinder, a + Vector3.up * 2.5f, new Vector3(0.15f, 2.5f, 0.15f), bunting[4]);
        Prim(PrimitiveType.Cylinder, b + Vector3.up * 2.5f, new Vector3(0.15f, 2.5f, 0.15f), bunting[4]);
        int n = Mathf.Max(6, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.8f));
        for (int i = 1; i < n; i++)
        {
            float t = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * (4.8f - Mathf.Sin(t * Mathf.PI) * 1.2f);
            if (lights) Prim(PrimitiveType.Sphere, p, Vector3.one * 0.32f, glow);
            else Prim(PrimitiveType.Cube, p - Vector3.up * 0.25f, new Vector3(0.45f, 0.5f, 0.05f), bunting[i % 4], Vector3.SignedAngle(Vector3.forward, b - a, Vector3.up) + 90f);
        }
    }

    void Stall(Vector3 at, int colour)
    {
        foreach (float dx in new[] { -1.2f, 1.2f })
            foreach (float dz in new[] { -0.8f, 0.8f })
                Prim(PrimitiveType.Cube, at + new Vector3(dx, 1.1f, dz), new Vector3(0.1f, 2.2f, 0.1f), bunting[4]);
        Prim(PrimitiveType.Cube, at + new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 1.0f), straw);
        Prim(PrimitiveType.Cube, at + new Vector3(0f, 2.25f, 0f), new Vector3(2.8f, 0.12f, 2.0f), bunting[colour % 4]);
    }

    void Dress(int season)
    {
        InitMats();
        var rnd = new System.Random(GameState.day * 7 + season);
        switch (season)
        {
            case 0:     // spring market: rows of stalls and flower tubs
                for (int i = -2; i <= 2; i++) Stall(new Vector3(i * 3.4f, 0f, 2f), rnd.Next(4));
                for (int i = -3; i <= 3; i++) Prim(PrimitiveType.Cylinder, new Vector3(i * 2.4f, 0.35f, -1.5f), new Vector3(0.8f, 0.35f, 0.8f), bunting[rnd.Next(4)]);
                Garland(new Vector3(-8.5f, 0f, -3f), new Vector3(8.5f, 0f, -3f), false);
                break;
            case 1:     // summer fair: a bandstand, bunting and a carousel
                Prim(PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(5.5f, 0.3f, 5.5f), canvas);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    Prim(PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 2.5f, 1.8f, Mathf.Sin(a) * 2.5f), new Vector3(0.12f, 1.5f, 0.12f), bunting[4]);
                }
                Prim(PrimitiveType.Cylinder, new Vector3(0f, 3.4f, 0f), new Vector3(6f, 0.25f, 6f), bunting[0]);
                Garland(new Vector3(-9f, 0f, -5f), new Vector3(9f, 0f, 5f), false);
                Garland(new Vector3(-9f, 0f, 5f), new Vector3(9f, 0f, -5f), false);
                break;
            case 2:     // harvest festival: hay bales, pumpkins and a long table
                for (int i = 0; i < 9; i++)
                    Prim(PrimitiveType.Cylinder, new Vector3(-7f + i * 1.75f, 0.6f, -3f + (i % 2) * 0.6f), new Vector3(1.2f, 0.6f, 1.2f), straw, 90f).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (int i = 0; i < 14; i++) Prim(PrimitiveType.Sphere, new Vector3((float)rnd.NextDouble() * 14f - 7f, 0.35f, (float)rnd.NextDouble() * 3f - 1f), new Vector3(0.8f, 0.6f, 0.8f), pumpkin);
                Prim(PrimitiveType.Cube, new Vector3(0f, 0.75f, 3f), new Vector3(10f, 0.12f, 1.2f), straw);
                Garland(new Vector3(-8.5f, 0f, 5f), new Vector3(8.5f, 0f, 5f), false);
                break;
            default:    // winter lights: strings of warm lights and a tree
                Garland(new Vector3(-9f, 0f, -4f), new Vector3(9f, 0f, -4f), true);
                Garland(new Vector3(-9f, 0f, 4f), new Vector3(9f, 0f, 4f), true);
                Garland(new Vector3(-9f, 0f, -4f), new Vector3(9f, 0f, 4f), true);
                var tree = Nature.Spawn(Nature.Kind.Conifer, 9f, 2);
                tree.transform.SetParent(dressing.transform, false);
                tree.transform.localPosition = Vector3.zero;
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 2.4f, h = 1.5f + i * 0.38f, r = Mathf.Lerp(2.6f, 0.4f, i / 18f);
                    Prim(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), Vector3.one * 0.3f, glow);
                }
                break;
        }
    }
}
