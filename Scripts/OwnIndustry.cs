using UnityEngine;

/// <summary>
/// European industrial buildings made in code: red-brick workshops and sawtooth-roofed factory halls
/// with tall brick chimneys, loading doors, rows of tall windows and storage silos.
/// Uses the same nine mesh parts as the other hand-built buildings.
/// </summary>
public static partial class BuildingFactory
{
    static GameObject CreateOwnIndustrial(int level, int seed)
    {
        OwnInit();
        var r = new System.Random(seed * 29 + level * 11 + 5);
        var b = new Builder();
        const float below = -1.5f, S = 3.7f;
        float h = level == 1 ? 5.2f : level == 2 ? 7.2f : 9.0f;
        int kind = Goods.IndustryKind(seed);
        if (kind == Goods.Fuel) return FuelDepot(level, r);
        bool sawtooth = level >= 2 && kind != Goods.Bread;

        // hall and plinth
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), 0, -1);
        b.Box(new Vector3(-S - 0.06f, 0f, -S - 0.06f), new Vector3(S + 0.06f, 0.6f, S + 0.06f), 2, 2);
        b.Box(new Vector3(-S - 0.04f, h - 0.3f, -S - 0.04f), new Vector3(S + 0.04f, h, S + 0.04f), 2, 2);   // eaves band

        Vector3[] normals = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 n = normals[side];
            Vector3 t = new Vector3(n.z, 0f, -n.x);
            bool front = side == 0;
            int cols = 4;
            for (int rowI = 0; rowI < (level == 1 ? 1 : 2); rowI++)
                for (int i = 0; i < cols; i++)
                {
                    float x = (i - (cols - 1) * 0.5f) * 1.75f;
                    if (front && rowI == 0 && i >= 1 && i <= 2) continue;     // space for the loading door
                    float wy = (rowI == 0 ? 3.2f : 5.7f);
                    if (wy + 0.9f > h - 0.4f) continue;
                    Window(b, r, n * S + t * x + Vector3.up * wy, n, t, 0.34f, 0.85f, false);
                }
            if (front)
            {
                // big loading door with a trim frame and a canopy
                Vector3 dc = n * S + Vector3.up * 1.5f;
                SlabBox(b, dc, n, t, 1.45f, 1.5f, -0.03f, 0.06f, 6);
                for (int k = -2; k <= 2; k++) SlabBox(b, dc + t * (k * 0.55f), n, t, 0.02f, 1.45f, 0.05f, 0.09f, 4);
                SlabBox(b, dc + Vector3.up * 1.6f, n, t, 1.65f, 0.1f, 0f, 0.2f, 2);
                SlabBox(b, dc + t * 1.55f, n, t, 0.1f, 1.5f, 0f, 0.14f, 2);
                SlabBox(b, dc - t * 1.55f, n, t, 0.1f, 1.5f, 0f, 0.14f, 2);
                SlabBox(b, dc + Vector3.down * 1.35f + n * 0.7f, n, t, 1.2f, 0.12f, 0f, 1.0f, 2);          // loading ramp
            }
        }

        // roof: a low pitched gable on the workshop, a sawtooth roof on the halls
        if (!sawtooth)
        {
            b.Gable(new Vector3(-S, below, -S), new Vector3(S, h, S), 1.8f, 0.4f);
        }
        else
        {
            int teeth = level == 2 ? 3 : 4;
            float dz = 2f * S / teeth, rise = 1.7f;
            b.Box(new Vector3(-S + 0.1f, h, -S + 0.1f), new Vector3(S - 0.1f, h + 0.12f, S - 0.1f), 1, 1);
            for (int k = 0; k < teeth; k++)
            {
                float z0 = -S + k * dz, z1 = z0 + dz;
                // sloped roof panel rising toward +z
                b.Quad(new Vector3(-S, h + rise, z1), new Vector3(S, h + rise, z1), new Vector3(S, h, z0), new Vector3(-S, h, z0), new Vector3(0f, dz, -rise), 1);
                // glazed vertical face on the high side
                b.Quad(new Vector3(-S, h, z1), new Vector3(S, h, z1), new Vector3(S, h + rise, z1), new Vector3(-S, h + rise, z1), Vector3.forward, 8);
                // little end walls
                b.Tri(new Vector3(S, h, z0), new Vector3(S, h, z1), new Vector3(S, h + rise, z1), Vector3.right, 0);
                b.Tri(new Vector3(-S, h, z1), new Vector3(-S, h, z0), new Vector3(-S, h + rise, z1), Vector3.left, 0);
            }
        }

        // tall brick chimney with white bands
        float cx = r.NextDouble() < 0.5 ? S - 1.0f : -S + 1.0f, cz = -S + 1.1f;
        float top = h + (level == 1 ? 3.5f : level == 2 ? 8.5f : 12.5f);
        bool stack = r.NextDouble() < (level == 1 ? 0.5 : 0.3);      // only some buildings get a chimney
        if (stack)
        {
            b.Cyl(new Vector3(cx, 0f, cz), level == 1 ? 0.45f : 0.6f, h - 0.5f, top, 10, 0, 2);
            b.Cyl(new Vector3(cx, 0f, cz), level == 1 ? 0.55f : 0.72f, top - 0.9f, top, 10, 2, 2);
            if (level >= 2) b.Cyl(new Vector3(cx, 0f, cz), 0.66f, top - 2.6f, top - 2.1f, 10, 5, 5);
        }

        // what the works makes shows outside: copper brewing tanks, grain or flour silos
        if (kind == Goods.Drinks)
            foreach (float x in new[] { -2.95f, 2.95f })
                b.Cyl(new Vector3(x, 0f, S + 0.55f), 0.55f, 0f, 3.0f + level * 0.6f, 12, 7, 7);
        if ((kind == Goods.Food || kind == Goods.Bread) && level < 3)
            b.Cyl(new Vector3(-cx, 0f, -S + 1.2f), 0.9f, below, h + 1.8f, 12, 5, 2);
        // storage silos beside the biggest halls
        if (level == 3 && !stack)
        {
            b.Cyl(new Vector3(-cx, 0f, -S + 1.3f), 1.0f, below, h + 2.2f, 12, 5, 2);
            b.Cyl(new Vector3(-cx + (cx > 0 ? 2.1f : -2.1f), 0f, -S + 1.3f), 0.9f, below, h + 1.4f, 12, 5, 2);
        }
        // a small pipe stack and vent boxes on the roof
        b.Box(new Vector3(-0.4f, h + (sawtooth ? 0.1f : 1.2f), S * 0.3f), new Vector3(0.4f, h + 1.4f + (sawtooth ? 0.6f : 0f), S * 0.3f + 0.8f), 4, 2);

        var go = new GameObject("Factory L" + level);
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { ownBrick, ownSlate, ownTrim, ownGlass, ownFrame, ownPlaster, ownAccent, ownAccent, ownGlassDark };

        Color[] bricks = { new Color(1.25f, 0.66f, 0.50f), new Color(1.10f, 0.58f, 0.46f), new Color(1.0f, 0.72f, 0.55f) };
        Color[] doors = { new Color(0.16f, 0.34f, 0.24f), new Color(0.18f, 0.26f, 0.44f), new Color(0.50f, 0.14f, 0.16f), new Color(0.30f, 0.32f, 0.34f) };
        mpb.Clear(); mpb.SetColor("_BaseColor", kind == Goods.Bread ? new Color(1.12f, 1.06f, 0.92f) : bricks[r.Next(bricks.Length)]); mr.SetPropertyBlock(mpb, 0);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(1.15f, 0.62f, 0.36f)); mr.SetPropertyBlock(mpb, 7);
        mpb.Clear(); mpb.SetColor("_BaseColor", level == 1 ? new Color(1.7f, 1.7f, 1.8f) : new Color(1.3f, 1.4f, 1.5f)); mr.SetPropertyBlock(mpb, 1);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.80f)); mr.SetPropertyBlock(mpb, 2);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.30f, 0.38f, 0.46f)); mr.SetPropertyBlock(mpb, 3);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.18f)); mr.SetPropertyBlock(mpb, 4);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.95f, 0.95f, 0.92f)); mr.SetPropertyBlock(mpb, 5);
        mpb.Clear(); mpb.SetColor("_BaseColor", doors[r.Next(doors.Length)]); mr.SetPropertyBlock(mpb, 6);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.24f, 0.30f, 0.37f)); mr.SetPropertyBlock(mpb, 8);
        string[] names = { "FOOD WORKS", "BREWERY", "BAKERY WORKS", "MANUFACTURING", "FUEL DEPOT" };
        Sign(go, names[kind], new Vector3(0f, h - 0.95f, S + 0.06f), 4.6f, 0.62f, new Color(0.95f, 0.93f, 0.86f), new Color(0.2f, 0.16f, 0.12f));
        return go;
    }

    /// <summary>Fuel depot: round white storage tanks, pipes and a small office.</summary>
    static GameObject FuelDepot(int level, System.Random r)
    {
        var b = new Builder();
        const float below = -1.5f, S = 3.7f;
        b.Box(new Vector3(-S - 0.1f, -0.6f, -S - 0.1f), new Vector3(S + 0.1f, 0.08f, S + 0.1f), 2, 2);       // concrete yard
        float th = 3.2f + level * 1.3f;
        var tanks = level == 1 ? new[] { new Vector3(-1.6f, 0f, -1.4f) } : level == 2 ? new[] { new Vector3(-1.8f, 0f, -1.6f), new Vector3(1.8f, 0f, -1.6f) }
                  : new[] { new Vector3(-1.9f, 0f, -1.7f), new Vector3(1.9f, 0f, -1.7f), new Vector3(-1.9f, 0f, 1.9f) };
        foreach (var c in tanks)
        {
            b.Cyl(c, 1.6f, below, th, 16, 5, 5);
            b.Cyl(c, 1.65f, th - 0.25f, th, 16, 2, 2);
            b.Box(c + new Vector3(1.45f, 0f, -0.08f), c + new Vector3(1.6f, th, 0.08f), 4, 4);               // ladder
        }
        b.Box(new Vector3(-3.6f, 0.9f, 0.1f), new Vector3(3.6f, 1.05f, 0.3f), 4, 4);                         // pipe rack
        b.Box(new Vector3(-3.6f, 0f, 0.1f), new Vector3(-3.45f, 0.9f, 0.3f), 4, 4);
        b.Box(new Vector3(3.45f, 0f, 0.1f), new Vector3(3.6f, 0.9f, 0.3f), 4, 4);
        b.Box(new Vector3(0.6f, below, 1.2f), new Vector3(3.6f, 3.0f, 3.6f), 0, 1);                           // office
        SlabBox(b, new Vector3(2.1f, 1.5f, 3.6f), Vector3.forward, Vector3.right, 1.1f, 0.6f, -0.03f, 0.05f, 3);
        var go = Finish(b, "Fuel depot", ownFlatRoof, new Color(1.1f, 0.66f, 0.5f), new Color(0.7f, 0.7f, 0.7f), new Color(0.85f, 0.85f, 0.85f), GlassC, DarkFrame,
                        new Color(1.12f, 1.12f, 1.1f), new Color(0.8f, 0.2f, 0.15f), Color.white);
        Sign(go, "FUEL DEPOT", new Vector3(2.1f, 2.6f, 3.66f), 2.8f, 0.45f, new Color(0.8f, 0.2f, 0.15f), Color.white);
        return go;
    }
}
