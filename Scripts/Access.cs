using UnityEngine;

/// <summary>
/// How vehicles get into a lot: a short paved driveway from the building front to the road, with a dropped kerb
/// where it crosses the pavement (a wide hatched loading apron for industry). Lots are only 8 m across and the
/// building fills most of it, so vehicles don't park on the lot; the access point is where the driveway meets the
/// road, and trips start and end there.
/// </summary>
public static class Access
{
    public enum Kind { Home, Shop, Industry, Civic }

    const float PavementOuter = 6.2f, RoadEdge = 4.0f;
    static Material drive, apron, hatch, yard;

    static void Init()
    {
        if (drive != null) return;
        drive = Mats.MakeTex(TexGen.Sidewalk(), 0.1f);
        if (drive.HasProperty("_BaseColor")) drive.SetColor("_BaseColor", new Color(0.78f, 0.74f, 0.68f));
        apron = Mats.MakeTex(TexGen.Asphalt(false), 0.2f);
        hatch = Mats.Make(new Color(0.92f, 0.76f, 0.18f));
        yard = Mats.MakeTex(TexGen.Sidewalk(), 0.1f);                              // before tarmac: a worn stone-sett yard
        if (yard.HasProperty("_BaseColor")) yard.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.44f));
    }

    /// <summary>The point on the road a lot at 'centre' uses (driving lane side), and the direction from the lot to it.</summary>
    public static Vector3 RoadPoint(Vector3 centre, out Vector3 toRoad)
    {
        Vector3 r = GameState.NearestRoadPoint(centre);
        toRoad = r - centre; toRoad.y = 0f;
        if (toRoad.sqrMagnitude < 0.01f) toRoad = Vector3.forward;
        toRoad.Normalize();
        return r;
    }

    /// <summary>Builds the driveway for a lot or service and parents it to 'owner'. Returns the access point on the road.</summary>
    public static Vector3 Build(GameObject owner, Vector3 centre, float halfDepth, Kind kind)
    {
        Init();
        Vector3 road = RoadPoint(centre, out Vector3 dir);
        Vector3 side = new Vector3(dir.z, 0f, -dir.x);
        float dist = Vector3.Distance(new Vector3(centre.x, 0f, centre.z), new Vector3(road.x, 0f, road.z));
        float width = kind == Kind.Industry ? 5.0f : kind == Kind.Civic ? 4.0f : 2.6f;
        // homes and shops drive in at one side of the building; industry and civic in the middle
        float lateral = kind == Kind.Home || kind == Kind.Shop ? (Mathf.Abs(centre.x * 13.1f + centre.z * 7.7f) % 2f < 1f ? 1.9f : -1.9f) : 0f;
        Vector3 start = centre + dir * halfDepth + side * lateral;               // building front
        float frontToPave = dist - PavementOuter - halfDepth;                   // lot ground between building and pavement
        Vector3 paveOuter = centre + dir * (dist - PavementOuter) + side * lateral;
        Vector3 paveInner = centre + dir * (dist - RoadEdge) + side * lateral;

        // a lot in the second row has another lot between it and the road: it shares that lot's driveway, so draw nothing
        if (frontToPave > 5.5f) return road;

        var go = new GameObject("Access");
        go.transform.SetParent(owner.transform, true);
        bool modern = !Eras.On || BuildingFactory.CurrentEra >= Eras.Twentieth;
        if (Eras.On && BuildingFactory.CurrentEra == 0 && kind != Kind.Civic) return road;   // Norman houses: no made path, just the trodden ground
        if (frontToPave > 0.2f)
            Piece(go, start, paveOuter, side, width, false, !modern ? yard : kind == Kind.Industry ? apron : drive);
        Piece(go, paveOuter, paveInner, side, width + 0.6f, true, modern ? apron : yard);          // dropped kerb across the pavement
        if (kind == Kind.Industry && modern)
        {
            // yellow hatching marks the loading apron
            for (int i = -2; i <= 2; i++)
            {
                Vector3 c = Vector3.Lerp(start, paveOuter, 0.5f) + side * (i * 0.9f);
                Piece(go, c - dir * 0.9f, c + dir * 0.9f, side, 0.22f, frontToPave <= 0.2f, hatch, 0.02f);
            }
        }
        return road;
    }

    /// <summary>A flat paved strip from a to b. On the pavement it sits just above the kerb; on the lot just above the ground.</summary>
    static void Piece(GameObject parent, Vector3 a, Vector3 b, Vector3 side, float width, bool onPavement, Material m, float lift = 0f)
    {
        Vector3 hw = side * (width * 0.5f);
        Vector3[] p = { a - hw, a + hw, b + hw, b - hw };
        for (int i = 0; i < 4; i++)
            p[i].y = (onPavement ? Terra.RoadHeight(p[i].x, p[i].z) + 0.5f : Terra.Height(p[i].x, p[i].z) + 0.07f) + lift;
        var mesh = new Mesh();
        mesh.vertices = p;
        mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
        mesh.triangles = n.y >= 0f ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var g = new GameObject("Drive");
        g.transform.SetParent(parent.transform, true);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
