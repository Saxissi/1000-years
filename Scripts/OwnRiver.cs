using UnityEngine;

/// <summary>
/// The working river (docs/research/12_STREETS_RIVER.md): the quay and its storehouse, the Georgian wharf and
/// warehouse, the Victorian docks, and warehouses turned into flats; the embankment; and the weir that holds the
/// water for the mill. The buildings are made like other public buildings (facing the road); the quay walls,
/// cranes, moored boats, weirs and embankment walls are laid out in world space along the real river bank by
/// RiverWorks, after the building has been placed.
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>The storehouse or warehouse of a quay, wharf or dock, in the style of its era.</summary>
    static GameObject Wharf(int era)
    {
        EarlyInit(); VicInit();
        var r = new System.Random(31 + era);
        var b = new Builder();
        if (era <= 2)
        {
            // a timber-framed storehouse: two storeys over a stone undercroft, a loading door in the gable and a hoist beam
            float h = 6.4f;
            b.Box(new Vector3(-6f, -1.5f, -4f), new Vector3(6f, 1.2f, 4f), 2, -1);
            b.Box(new Vector3(-6f, 1.2f, -4f), new Vector3(6f, h, 4f), 0, -1);
            b.Gable(new Vector3(-6f, 1.2f, -4f), new Vector3(6f, h, 4f), 3.4f, 0.35f);
            Frame(b, new Vector3(0f, 1.2f, 4f), SF, SR, 6f, h - 1.2f, 1.1f, true, true);
            Frame(b, new Vector3(0f, 1.2f, -4f), SB, SL, 6f, h - 1.2f, 1.1f, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                // loading doors one above the other in each gable end
                SlabBox(b, new Vector3(s * 6f, 2.4f, 0f), s > 0 ? SR : SL, s > 0 ? SB : SF, 0.75f, 1.0f, 0f, 0.08f, 4);
                SlabBox(b, new Vector3(s * 6f, 5.0f, 0f), s > 0 ? SR : SL, s > 0 ? SB : SF, 0.6f, 0.8f, 0f, 0.08f, 4);
                b.Box(new Vector3(s * 6f - (s > 0 ? 0f : 1.6f), 7.6f, -0.12f), new Vector3(s * 6f + (s > 0 ? 1.6f : 0f), 7.85f, 0.12f), 4, 4);   // hoist beam
            }
            PlankDoor(b, new Vector3(0f, 1.2f, 4f), SF, SR, -2.5f, 2.1f, 0.7f);
            Leaded(b, new Vector3(2.5f, 3.2f, 4f), SF, SR, 0.5f, 0.45f);
            var go = CivicFinish(era == 0 ? "Quay storehouse" : "Quay storehouse", b, eaPlaster, eaTile, new Color(1.18f, 1.12f, 1.0f), new Color(1.0f, 0.88f, 0.8f), new Color(1.05f, 1.02f, 0.95f), new Color(0.75f, 0.62f, 0.5f), new Color(0.35f, 0.25f, 0.18f), new Color(0.5f, 0.5f, 0.52f));
            return go;
        }
        bool vic = era >= 4;
        bool flats = era >= Eras.Modern;
        float H = vic ? 13.5f : 10f, W = vic ? 7f : 6.5f, D = 5f;
        // a brick warehouse: small windows with iron bars, loading doors stacked in the middle bay, a lucam (the
        // projecting hoist housing) at the top on Victorian warehouses
        Body(b, -W, W, -D, D, H, 0);
        if (vic) { TerraceRoof(b, W, -D, D, H, 2.2f, 0.25f, 0); }
        else Hip(b, -W, W, -D, D, H, 2.6f, 0.3f);
        float floor = vic ? 2.6f : 3f;
        for (float y = 1.4f; y < H - 0.8f; y += floor)
        {
            foreach (float x in vic ? new[] { -5.2f, -3.2f, 3.2f, 5.2f } : new[] { -4.4f, -2.4f, 2.4f, 4.4f })
            {
                if (flats) { SlabBox(b, new Vector3(x, y + 0.9f, D), SF, SR, 0.75f, 0.85f, 0f, 0.03f, 3); SlabBox(b, new Vector3(x, y + 0.05f, D), SF, SR, 0.9f, 0.05f, 0f, 0.7f, 4); }
                else VicSash(b, r, new Vector3(x, y + 0.9f, D), SF, SR, 0.5f, 0.6f, true, 2, era == 4);
            }
            // the loading bay: doors on every floor (glazed in when the warehouse became flats)
            SlabBox(b, new Vector3(0f, y + 1.0f, D), SF, SR, 0.9f, 1.05f, 0f, 0.06f, flats ? 3 : 6);
            SlabBox(b, new Vector3(0f, y + 2.1f, D), SF, SR, 1.05f, 0.08f, 0f, 0.12f, 2);
        }
        if (vic)
        {
            // the lucam: a timber box sticking out at the top over the loading bay, with its hoist
            b.Box(new Vector3(-1.4f, H - 2.2f, D), new Vector3(1.4f, H + 1.2f, D + 1.6f), 6, 6);
            Prism(b, new Vector3(0f, H + 1.2f, D + 1.6f), SF, SR, 1.5f, 1.0f, -1.7f, 0.02f, 1);
        }
        else b.Box(new Vector3(-0.12f, H - 0.4f, D), new Vector3(0.12f, H - 0.15f, D + 1.6f), 4, 4);   // hoist beam
        string name = flats ? "Warehouse flats" : vic ? "Dock warehouse" : "Wharf warehouse";
        var g = ServiceFinish(name, b, vic ? viBrick : geoBrick, VBrick, VSlate, new Color(0.18f, 0.22f, 0.2f), new Color(0.45f, 0.3f, 0.2f));
        if (!flats) Sign(g, vic ? "BONDED STORES" : "WHARF", new Vector3(0f, H - 0.5f + (vic ? -2.6f : 0f), D + 0.05f), vic ? 3.6f : 1.8f, 0.42f, Color.white, new Color(0.2f, 0.15f, 0.12f), 0f, false);
        return g;
    }

    /// <summary>The embankment's keeper's lodge: Victorian granite steps and a small pumping lodge; later, a concrete
    /// flood-control kiosk. (The wall itself is laid along the bank by RiverWorks.)</summary>
    static GameObject EmbankmentLodge(int era)
    {
        EarlyInit(); VicInit();
        var b = new Builder();
        if (era <= 4)
        {
            Body(b, -3f, 3f, -2.5f, 2.5f, 4.2f, 2);
            Hip(b, -3f, 3f, -2.5f, 2.5f, 4.2f, 1.6f, 0.3f);
            var r = new System.Random(7);
            VicSash(b, r, new Vector3(-1.5f, 2.2f, 2.5f), SF, SR, 0.45f, 0.75f, true, 2, false);
            VicDoor(b, new Vector3(1.4f, 0f, 2.5f), SF, SR, 0f, false);
            return ServiceFinish("Embankment lodge", b, geoAshlar, new Color(1.05f, 1.02f, 0.96f), VSlate, new Color(0.12f, 0.2f, 0.16f), new Color(0.3f, 0.3f, 0.3f));
        }
        Body(b, -2.6f, 2.6f, -2f, 2f, 3.2f, 0);
        b.Box(new Vector3(-2.8f, 3.2f, -2.2f), new Vector3(2.8f, 3.45f, 2.2f), 2, 2);
        SlabBox(b, new Vector3(0f, 1.1f, 2f), SF, SR, 0.55f, 1.1f, 0f, 0.05f, 6);
        return ServiceFinish("Flood-control station", b, ownPlaster, new Color(0.78f, 0.78f, 0.76f), Tile, new Color(0.15f, 0.3f, 0.45f), new Color(0.3f, 0.3f, 0.3f));
    }
}

/// <summary>
/// Structures laid along the real river bank in world space: quay walls, cranes and moored boats for wharves, the
/// embankment wall with its railings and lamps, and the weir by the watermill.
/// </summary>
public static class RiverWorks
{
    static Material stone, timber, iron, concrete, foam, hull, sail;

    static void Init()
    {
        if (stone != null) return;
        stone = Mats.Make(new Color(0.58f, 0.55f, 0.50f));
        timber = Mats.Make(new Color(0.36f, 0.25f, 0.16f));
        iron = Mats.Make(new Color(0.12f, 0.13f, 0.13f));
        concrete = Mats.Make(new Color(0.66f, 0.65f, 0.62f));
        foam = Mats.Make(new Color(0.72f, 0.78f, 0.8f));
        hull = Mats.Make(new Color(0.22f, 0.15f, 0.1f));
        sail = Mats.Make(new Color(0.62f, 0.32f, 0.2f));     // the tan sails of river barges
    }

    /// <summary>The distance from the river's centre line to the water's edge, on one side (sign) at this z.</summary>
    public static float EdgeDist(float z, int sign)
    {
        float x0 = Terra.RiverX(z);
        for (float e = 2f; e < 70f; e += 0.5f)
            if (Terra.Height(x0 + sign * e, z) > Terra.WaterLevel + 0.15f) return e;
        return 30f;
    }

    static GameObject Block(Transform parent, Vector3 centre, Vector3 size, Quaternion rot, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(centre, rot);
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    /// <summary>River works sit beside the building, not inside it (the building rises from the ground when built);
    /// a link keeps them shown, hidden and removed with it.</summary>
    static Transform NewRoot(GameObject go, string name)
    {
        var root = new GameObject(name);
        root.transform.SetParent(go.transform.parent, false);
        root.transform.position = Vector3.zero; root.transform.rotation = Quaternion.identity;
        go.AddComponent<RiverWorksLink>().works = root;
        return root.transform;
    }

    /// <summary>Adds the river structures that belong with this public building, if any.</summary>
    public static void Attach(GameObject go, Tool kind, Vector3 pos, int era)
    {
        if (go == null) return;
        if (kind == Tool.Mill) Weir(go, pos, era);
        else if (kind == Tool.Wharf) Quay(go, pos, era);
        else if (kind == Tool.Embankment) Wall(go, pos, era);
    }

    static void Weir(GameObject go, Vector3 pos, int era)
    {
        Init();
        var root = NewRoot(go, "Weir");
        float z = pos.z + 14f, x0 = Terra.RiverX(z);
        float l = EdgeDist(z, -1), rr = EdgeDist(z, 1);
        float len = l + rr + 2f, cx = x0 + (rr - l) * 0.5f;
        float top = Terra.WaterLevel + 0.18f;
        var m = era <= 2 ? timber : era >= Eras.Twentieth ? concrete : stone;
        Block(root.transform, new Vector3(cx, top - 1.2f, z), new Vector3(len, 2.4f, 1.2f), Quaternion.identity, m);
        // the sloping apron below the sill, and a line of broken water where the river falls over it
        var apron = Block(root.transform, new Vector3(cx, top - 0.45f, z + 1.4f), new Vector3(len, 0.25f, 2.0f), Quaternion.Euler(-12f, 0f, 0f), m);
        Block(root.transform, new Vector3(cx, Terra.WaterLevel + 0.03f, z + 2.7f), new Vector3(len - 2f, 0.05f, 0.7f), Quaternion.identity, foam);
        apron.name = "Apron";
    }

    static void Quay(GameObject go, Vector3 pos, int era)
    {
        Init();
        var root = NewRoot(go, "Quay");
        int sign = pos.x >= Terra.RiverX(pos.z) ? 1 : -1;
        float top = Terra.WaterLevel + 1.6f;
        var wallM = era <= 1 ? timber : era >= Eras.Twentieth ? concrete : stone;
        const float step = 4f;
        for (float dz = -18f; dz < 18f; dz += step)
        {
            // the quay wall follows the bank in straight lengths, its face 1.5 m out into the water
            float z = pos.z + dz;
            float x = Terra.RiverX(z) + sign * (EdgeDist(z, sign) - 1.5f);
            float x2 = Terra.RiverX(z + step) + sign * (EdgeDist(z + step, sign) - 1.5f);
            var rot = Quaternion.LookRotation(new Vector3(x2 - x, 0f, step));
            float len = Mathf.Sqrt((x2 - x) * (x2 - x) + step * step) + 0.25f;
            Block(root.transform, new Vector3((x + x2) * 0.5f + sign * 1.8f, top - 2.6f, z + step * 0.5f), new Vector3(3.6f, 5.2f, len), rot, wallM);
            if (Mathf.RoundToInt(dz) % 8 == 0) Block(root.transform, new Vector3(x + sign * 0.4f, top + 0.35f, z), new Vector3(0.35f, 0.7f, 0.35f), Quaternion.identity, iron);  // bollard
        }
        // a crane at the quay's edge: a treadwheel crane in a timber house (medieval and Tudor), a timber jib crane
        // (Georgian), an iron crane (Victorian and after)
        float cz = pos.z - 6f, ce = EdgeDist(cz, sign);
        Vector3 cp = new Vector3(Terra.RiverX(cz) + sign * (ce - 0.6f), top, cz);
        var face = Quaternion.LookRotation(new Vector3(-sign, 0f, 0f));
        if (era <= 2)
        {
            Block(root.transform, cp + new Vector3(0f, 2.2f, 0f), new Vector3(3.6f, 4.4f, 3.6f), face, timber);
            Block(root.transform, cp + new Vector3(0f, 4.9f, 0f), new Vector3(4.0f, 1.0f, 4.0f), face * Quaternion.Euler(0f, 45f, 0f), timber);
            Block(root.transform, cp + new Vector3(-sign * 2.6f, 4.2f, 0f), new Vector3(3.4f, 0.3f, 0.3f), Quaternion.identity, timber);
        }
        else
        {
            var m = era >= 4 ? iron : timber;
            Block(root.transform, cp + new Vector3(0f, 2.6f, 0f), new Vector3(0.45f, 5.2f, 0.45f), Quaternion.identity, m);
            var jib = Block(root.transform, cp + new Vector3(-sign * 2.4f, 4.6f, 0f), new Vector3(5.2f, 0.28f, 0.28f), Quaternion.Euler(0f, 0f, sign * 24f), m);
            jib.name = "Jib";
            Block(root.transform, cp + new Vector3(-sign * 4.6f, 3.2f, 0f), new Vector3(0.04f, 3.2f, 0.04f), Quaternion.identity, iron);   // the rope
            Block(root.transform, cp + new Vector3(-sign * 4.6f, 1.5f, 0f), new Vector3(0.7f, 0.5f, 0.7f), Quaternion.identity, timber);  // a bale on the hook
        }
        // a moored barge (a tan-sailed river barge until the 20th century; a motor barge after)
        float bz = pos.z + 8f, be = EdgeDist(bz, sign);
        Vector3 bp = new Vector3(Terra.RiverX(bz) + sign * (be - 3.6f), Terra.WaterLevel + 0.25f, bz);
        Block(root.transform, bp, new Vector3(3.2f, 1.1f, 13f), Quaternion.identity, hull);
        Block(root.transform, bp + new Vector3(0f, 0.2f, 6.8f), new Vector3(2.2f, 0.9f, 1.2f), Quaternion.Euler(0f, 45f, 0f), hull);
        Block(root.transform, bp + new Vector3(0f, 0.62f, 0f), new Vector3(2.6f, 0.15f, 11f), Quaternion.identity, timber);
        if (era < Eras.Twentieth)
        {
            Block(root.transform, bp + new Vector3(0f, 5.2f, 1.5f), new Vector3(0.22f, 9.5f, 0.22f), Quaternion.identity, timber);
            Block(root.transform, bp + new Vector3(0f, 5.6f, -0.6f), new Vector3(0.05f, 7.0f, 4.0f), Quaternion.identity, sail);
        }
        else Block(root.transform, bp + new Vector3(0f, 1.3f, -4.6f), new Vector3(2.4f, 1.6f, 2.6f), Quaternion.identity, concrete);   // wheelhouse
    }

    static void Wall(GameObject go, Vector3 pos, int era)
    {
        Init();
        var root = NewRoot(go, "EmbankmentWall");
        int sign = pos.x >= Terra.RiverX(pos.z) ? 1 : -1;
        float top = Terra.WaterLevel + 2.5f;            // above the highest flood
        bool vic = era <= Eras.Victorian;
        var m = vic ? stone : concrete;
        float step = 4f;
        for (float dz = -EmbankmentHalf; dz <= EmbankmentHalf; dz += step)
        {
            float z = pos.z + dz;
            float e = EdgeDist(z, sign);
            float x = Terra.RiverX(z) + sign * (e - 0.6f);
            float x2 = Terra.RiverX(z + step) + sign * (EdgeDist(z + step, sign) - 0.6f);
            var rot = Quaternion.LookRotation(new Vector3(x2 - x, 0f, step));
            float len = Mathf.Sqrt((x2 - x) * (x2 - x) + step * step) + 0.3f;
            Block(root.transform, new Vector3((x + x2) * 0.5f, top - 3.2f, z + step * 0.5f), new Vector3(1.6f, 6.4f, len), rot, m);
            if (vic)
            {
                // cast-iron railings, and a lamp standard every 16 m (as on London's Victoria Embankment)
                Block(root.transform, new Vector3((x + x2) * 0.5f, top + 0.55f, z + step * 0.5f), new Vector3(0.08f, 1.1f, len), rot, iron);
                if (Mathf.RoundToInt(dz) % 16 == 0)
                {
                    Block(root.transform, new Vector3(x, top + 1.9f, z), new Vector3(0.18f, 3.8f, 0.18f), Quaternion.identity, iron);
                    Block(root.transform, new Vector3(x, top + 3.95f, z), new Vector3(0.4f, 0.5f, 0.4f), Quaternion.identity, foam);
                }
            }
            else Block(root.transform, new Vector3((x + x2) * 0.5f, top + 0.5f, z + step * 0.5f), new Vector3(0.5f, 1.0f, len), rot, m);   // the flood wall's parapet
        }
    }

    public const float EmbankmentHalf = 60f;


    /// <summary>True when an embankment protects this point from floods.</summary>
    public static bool Protected(Vector3 p)
    {
        foreach (var s in GameState.services)
        {
            if (s.kind != Tool.Embankment) continue;
            if (Mathf.Abs(p.z - s.pos.z) < EmbankmentHalf + 10f && Mathf.Sign(p.x - Terra.RiverX(p.z)) == Mathf.Sign(s.pos.x - Terra.RiverX(s.pos.z)) && Mathf.Abs(p.x - s.pos.x) < 160f) return true;
        }
        return false;
    }
}

/// <summary>Keeps a building's river works shown, hidden and removed with it.</summary>
public class RiverWorksLink : MonoBehaviour
{
    public GameObject works;
    void OnEnable() { if (works != null) works.SetActive(true); }
    void OnDisable() { if (works != null) works.SetActive(false); }
    void OnDestroy() { if (works != null) Destroy(works); }
}
