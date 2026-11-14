using UnityEngine;

/// <summary>
/// Little details around each building: bushes, a young tree, flower beds, bins, plants, barrels.
/// Everything is parented to the building, so it disappears when the lot is cleared or upgraded.
/// </summary>
public static class LotDecor
{
    static readonly string[] Shrubs = { "SM_LPC_Park_BushRoundMedium_01", "Prop_Bush_01", "Prop_Bush_02" };
    static readonly string[] Trees = { "SM_LPC_Park_TreeBroadleafYoung_01", "Prop_Tree_03", "Prop_Tree_05", "Prop_Tree_02" };

    static void Put(GameObject building, string name, float footprint, float height, float lx, float lz, float yaw)
    {
        var g = AssetLib.Spawn(name, footprint, height, 0.05f);
        if (g == null) return;
        Vector3 w = building.transform.TransformPoint(new Vector3(lx, 0f, lz));
        w.y = Terra.Height(w.x, w.z);
        g.transform.SetParent(building.transform, true);
        g.transform.position = w;
        g.transform.rotation = building.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
    }

    /// <summary>A realistic tree or bush on the lot (local position, ground height looked up).</summary>
    static void PutNature(GameObject building, Nature.Kind k, float height, float lx, float lz, float yaw, int variant)
    {
        var g = Nature.Spawn(k, height, variant);
        Vector3 w = building.transform.TransformPoint(new Vector3(lx, 0f, lz));
        w.y = Terra.Height(w.x, w.z);
        g.transform.SetParent(building.transform, true);
        g.transform.position = w;
        g.transform.rotation = building.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
    }

    static Material soil, greens, fence;

    static void Slab(GameObject building, Vector3 local, Vector3 size, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "Croft";
        g.transform.SetParent(building.transform, false);
        Vector3 w = building.transform.TransformPoint(local);
        g.transform.position = new Vector3(w.x, Terra.Height(w.x, w.z) + size.y * 0.5f - 0.02f, w.z);
        g.transform.localScale = size;
        var rr = g.GetComponent<Renderer>(); rr.sharedMaterial = m; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Hedge(GameObject building, Vector3 la, Vector3 lb, float h, float w, bool dark)
    {
        Vector3 a = building.transform.TransformPoint(la), b = building.transform.TransformPoint(lb);
        a.y = Terra.Height(a.x, a.z); b.y = Terra.Height(b.x, b.z);
        Roadside.HedgeLine(building.transform, a, b, h, w, dark);
    }

    static Material wallBrick;
    static void GardenWalls(GameObject building, System.Random r)
    {
        if (wallBrick == null) wallBrick = BuildingFactory.Photo("BrickWeathered", new Vector2(1.25f, 2.5f), new Color(0.85f, 0.8f, 0.76f));
        float h = 1.6f + (float)r.NextDouble() * 0.4f;
        Vector3 W(float x, float z) { var p = building.transform.TransformPoint(new Vector3(x, 0f, z)); p.y = Terra.Height(p.x, p.z); return p; }
        foreach (float sx in new[] { -3.88f, 3.88f }) Roadside.WallLine(building.transform, W(sx, -1.2f), W(sx, -3.95f), h, 0.23f, wallBrick);
        Roadside.WallLine(building.transform, W(-3.95f, -3.88f), W(3.95f, -3.88f), h, 0.23f, wallBrick);
    }

    static void Croft(GameObject building, System.Random r)
    {
        if (soil == null) { soil = Mats.Make(new Color(0.33f, 0.24f, 0.16f)); greens = Mats.Make(new Color(0.27f, 0.42f, 0.16f)); }
        if (fence == null) fence = Mats.Make(new Color(0.42f, 0.32f, 0.2f));
        // the burgage plot: on a straight street with open land behind, the yard runs far back from the house, split
        // lengthwise into two narrow strips (burgages were often halved), each with its own croft. Only where no road
        // is near the far end, so the land behind can't be zoned later.
        float yaw = building.transform.eulerAngles.y;
        bool aligned = Mathf.Abs(Mathf.DeltaAngle(yaw, Mathf.Round(yaw / 90f) * 90f)) < 1f;
        float depth = 0f;
        if (aligned)
        {
            Vector3 far = building.transform.TransformPoint(new Vector3(0f, 0f, -18f)), mid = building.transform.TransformPoint(new Vector3(0f, 0f, -10f));
            bool open = GameState.DistToRoad(far) > 14f && GameState.DistToRoad(mid) > 9f && Terra.RiverDist(far.x, far.z) > 25f
                        && (ZoneSystem.Instance == null || !ZoneSystem.Instance.PlotNear(far, 2.5f));
            if (open) depth = 14f;
        }
        float back = 3.85f + depth;
        // a croft was bounded by a hedge (hawthorn, quickset), clipped and gappy
        bool dk = r.NextDouble() < 0.4;
        foreach (float sx in new[] { -3.7f, 3.7f }) Hedge(building, new Vector3(sx, 0f, -0.9f), new Vector3(sx, 0f, -back), 1.05f + (float)r.NextDouble() * 0.3f, 0.7f, dk);
        Hedge(building, new Vector3(-3.7f, 0f, -back), new Vector3(3.7f, 0f, -back), 1.1f + (float)r.NextDouble() * 0.3f, 0.7f, dk);
        if (depth > 0f)
        {
            Slab(building, new Vector3(0f, 0f, -(4f + back) * 0.5f), new Vector3(0.1f, 0.9f, back - 4f), fence);      // the strip between the halves
            foreach (float cx in new[] { -1.95f, 1.95f })
            {
                float cz = -back + 3.2f + (float)r.NextDouble() * 4f;
                Slab(building, new Vector3(cx, 0f, cz), new Vector3(3.0f, 0.12f, 4.2f), soil);
                for (int i = 0; i < 4; i++) Slab(building, new Vector3(cx - 1.1f + i * 0.73f, 0f, cz), new Vector3(0.26f, 0.24f, 3.8f), greens);
            }
            return;
        }
        float x = r.NextDouble() < 0.5 ? -2.2f : 2.2f;
        Slab(building, new Vector3(x, 0f, -3.1f), new Vector3(3.0f, 0.12f, 1.9f), soil);
        int rows = 3 + r.Next(2);
        for (int i = 0; i < rows; i++)
            Slab(building, new Vector3(x - 1.2f + i * (2.4f / (rows - 1)), 0f, -3.1f), new Vector3(0.28f, 0.24f, 1.6f), greens);
    }

    public static void Apply(GameObject building, Tool zone, int level, int seed)
    {
        if (building == null) return;
        if (zone == Tool.Commercial && level == 1 && (Goods.ShopKind(seed) == Goods.Petrol || Goods.ShopKind(seed) == Goods.Cafe || Goods.ShopKind(seed) == Goods.Supermarket)) return;   // these have their own forecourt
        var r = new System.Random(seed * 17 + level);
        string Pick(string[] a) { return a[r.Next(a.Length)]; }
        // street furniture belongs to its time: no wheelie bins, litter bins, benches or traffic cones before the 20th century
        bool modern = !Eras.On || BuildingFactory.CurrentEra >= Eras.Twentieth;
        float Yaw() { return (float)r.NextDouble() * 360f; }

        // a cottage's croft: the vegetable plot behind the house that fed the household (beans, peas, leeks, cabbages)
        if (zone == Tool.Residential && Eras.On && BuildingFactory.CurrentEra < Eras.Georgian && level <= 2) Croft(building, r);
        // Georgian and Victorian town houses: a walled back garden (brick, about head height, with a coping)
        if (zone == Tool.Residential && Eras.On && BuildingFactory.CurrentEra >= Eras.Georgian && BuildingFactory.CurrentEra < Eras.Twentieth) GardenWalls(building, r);

        if (zone == Tool.Residential && TreeSystem.Realistic)
        {
            PutNature(building, Nature.Kind.Bush, 1.1f, -3.7f, 3.7f, Yaw(), r.Next(3));
            if (r.NextDouble() < 0.7) PutNature(building, Nature.Kind.Bush, 1.0f, 3.7f, 3.7f, Yaw(), r.Next(3));
            if (level == 1 && r.NextDouble() < 0.8) PutNature(building, Nature.Kind.Broadleaf, 6.5f, 3.6f, -3.6f, Yaw(), r.Next(4));
            if (level == 1 && r.NextDouble() < 0.5) Put(building, "SM_LPC_Park_FlowerBedRound_01", 1.3f, 0.6f, 0f, 3.9f, 0f);
            if (modern && level >= 2 && r.NextDouble() < 0.6) Put(building, "SM_LPC_Dress_WheelieBinSingle_01", 0.7f, 1.0f, 3.7f, 3.7f, 0f);
        }
        else if (zone == Tool.Residential)
        {
            Put(building, Pick(Shrubs), 1.1f, 1.0f, -3.7f, 3.7f, Yaw());
            if (r.NextDouble() < 0.7) Put(building, Pick(Shrubs), 1.1f, 1.0f, 3.7f, 3.7f, Yaw());
            if (level == 1 && r.NextDouble() < 0.8) Put(building, Pick(Trees), 3.2f, 4.6f, 3.6f, -3.6f, Yaw());
            if (level == 1 && r.NextDouble() < 0.5) Put(building, "SM_LPC_Park_FlowerBedRound_01", 1.3f, 0.6f, 0f, 3.9f, 0f);
            if (modern && level >= 2 && r.NextDouble() < 0.6) Put(building, "SM_LPC_Dress_WheelieBinSingle_01", 0.7f, 1.0f, 3.7f, 3.7f, 0f);
        }
        else if (zone == Tool.Commercial && !modern)
        {
            // barrels and crates by the shop door
            if (r.NextDouble() < 0.6) Put(building, "Prop_OilBerrel_01", 0.8f, 0.9f, 3.6f, 3.9f, Yaw());
        }
        else if (zone == Tool.Industrial && !modern)
        {
            Put(building, "Prop_OilBerrel_01", 0.9f, 1.0f, 3.7f, 3.9f, Yaw());
            if (r.NextDouble() < 0.6) Put(building, "Prop_OilBerrel_01", 0.9f, 1.0f, 2.8f, 3.9f, Yaw());
        }
        else if (zone == Tool.Commercial)
        {
            Put(building, "SM_LPC_Street_StreetBinRound_01", 0.7f, 1.0f, 3.7f, 3.9f, 0f);
            Put(building, Pick(new[] { "Prop_Plant_01", "Prop_Plant_02", "Prop_Plant_03" }), 0.9f, 1.3f, -3.7f, 3.9f, Yaw());
            if (r.NextDouble() < 0.5) Put(building, "SM_LPC_Street_BenchStreetSlat_01", 1.8f, 1.0f, 0f, 4.0f, 0f);
        }
        else if (zone == Tool.Industrial)
        {
            Put(building, "Prop_OilBerrel_01", 1.0f, 1.2f, 3.7f, 3.9f, Yaw());
            if (r.NextDouble() < 0.6) Put(building, "Prop_OilBerrel_01", 1.0f, 1.2f, 2.7f, 3.9f, Yaw());
            Put(building, Pick(new[] { "Prop_RoadCone_01", "Prop_TrashBag_01", "Prop_TrashBag_02" }), 0.8f, 0.9f, -3.7f, 3.9f, Yaw());
        }
    }
}
