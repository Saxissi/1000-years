using UnityEngine;

/// <summary>
/// Everyday places made in code: supermarkets, pubs, cafés, bakeries, petrol stations with EV chargers,
/// little shops and offices; and the civic buildings: town hall, library, high school, sports ground,
/// bus stops. Also the town's buses. Signs use real lettering.
/// </summary>
public static partial class BuildingFactory
{
    // ------------------------------------------------------------ signs
    static Font signFont;
    static Material boardMat;

    /// <summary>A flat sign board with lettering, facing +Z (towards the street) unless turned by yaw.</summary>
    static void Sign(GameObject parent, string text, Vector3 pos, float width, float height, Color board, Color ink, float yaw = 0f, bool withBoard = true)
    {
        if (signFont == null) signFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var holder = new GameObject("Sign");
        holder.transform.SetParent(parent.transform, false);
        holder.transform.localPosition = pos;
        holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (withBoard)
        {
            var bd = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(bd.GetComponent<Collider>());
            bd.transform.SetParent(holder.transform, false);
            bd.transform.localScale = new Vector3(width, height, 0.06f);
            var r = bd.GetComponent<Renderer>();
            if (boardMat == null) boardMat = Mats.Make(Color.white);
            r.sharedMaterial = boardMat;
            var pb = new MaterialPropertyBlock(); pb.SetColor("_BaseColor", board); r.SetPropertyBlock(pb);
        }
        if (signFont == null) return;
        var tgo = new GameObject("Text");
        tgo.transform.SetParent(holder.transform, false);
        tgo.transform.localPosition = new Vector3(0f, 0f, 0.045f);
        var tm = tgo.AddComponent<TextMesh>();
        tm.font = signFont; tm.fontSize = 64; tm.characterSize = 0.1f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.text = text; tm.color = ink;
        var mr = tgo.GetComponent<MeshRenderer>();
        mr.sharedMaterial = signFont.material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // shrink the lettering to fit the board
        var b = mr.bounds;
        float sx = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(b.size.x), Mathf.Abs(b.size.z)));
        float s = Mathf.Min(width * 0.86f / sx, height * 0.62f / Mathf.Max(0.001f, b.size.y));
        tgo.transform.localScale = Vector3.one * s;
    }

    static GameObject Finish(Builder b, string name, Material roof, Color brick, Color roofC, Color trim, Color glass, Color frame, Color plaster, Color accent, Color awning)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { ownBrick, roof, ownTrim, ownGlass, ownFrame, ownPlaster, ownAccent, ownAccent, ownGlassDark };
        Color[] c = { brick, roofC, trim, glass, frame, plaster, accent, awning, new Color(0.24f, 0.30f, 0.37f) };
        for (int i = 0; i < c.Length; i++) { mpb.Clear(); mpb.SetColor("_BaseColor", c[i]); mr.SetPropertyBlock(mpb, i); }
        return go;
    }

    static readonly Color Cream = new Color(1.05f, 1.02f, 0.96f), DarkFrame = new Color(0.16f, 0.17f, 0.18f), GlassC = new Color(0.30f, 0.38f, 0.46f);
    static readonly Color[] Brands = { new Color(0.15f, 0.45f, 0.28f), new Color(0.70f, 0.14f, 0.14f), new Color(0.14f, 0.28f, 0.58f), new Color(0.92f, 0.55f, 0.10f) };
    static string Pick(System.Random r, params string[] a) { return a[r.Next(a.Length)]; }

    /// <summary>A shop lot: which kind of shop comes from the seed.</summary>
    static GameObject CreateShop(int level, int seed)
    {
        OwnInit();
        int kind = Goods.ShopKind(seed);
        var r = new System.Random(seed * 7 + 3);
        Color brand = Brands[r.Next(Brands.Length)];

        if (kind == Goods.Office)
        {
            if (level == 3) { forceOffice = true; var t = CreateOwn(Tool.Commercial, 3, seed); forceOffice = false; return t; }
            var o = OfficeBlock(level == 1 ? 2 : 4, r);
            Sign(o, Pick(r, "NORDA", "VELA & CO", "ATLAS", "LUMEN", "KESTREL", "ORBIS", "HALDEN"), new Vector3(1.7f, 3.0f, 3.38f), 2.6f, 0.5f, DarkFrame, Color.white);
            return o;
        }
        if (level == 1 || (level == 2 && kind != Goods.Store && kind != Goods.Supermarket))
        {
            switch (kind)
            {
                case Goods.Supermarket: return Supermarket(r, brand);
                case Goods.Pub: return Pub(r, level);
                case Goods.Cafe: return Cafe(r, level);
                case Goods.Bakery: return BakeryShop(r, level);
                case Goods.Petrol: return PetrolStation(r, brand);
            }
        }
        // larger shops: the shop with flats above (level 2) or a block with a department store (level 3)
        var go = CreateOwn(Tool.Commercial, level, seed);
        string name = kind == Goods.Supermarket ? (level == 3 ? Pick(r, "DEPARTMENT STORE", "GALLERIA", "GRAND MAGASIN") : Pick(r, "SUPERMARKET", "SUPERMERCATO", "SUPERMARCHÉ"))
                    : Pick(r, "BOUTIQUE", "LIBRAIRIE", "FLOWERS", "PHARMACY", "HARDWARE", "SHOES", "TOYS", "OPTICIAN", "GELATERIA");
        if (level <= 2) Sign(go, name, new Vector3(0f, 2.9f, 3.48f), 5.6f, 0.42f, DarkFrame, new Color(1f, 0.92f, 0.7f), 0f, false);
        else Sign(go, name, new Vector3(0f, 3.6f, 3.42f), 5.4f, 0.55f, brand, Color.white);
        return go;
    }

    static bool forceOffice;

    /// <summary>A modern office building with ribbon windows.</summary>
    static GameObject OfficeBlock(int floors, System.Random r)
    {
        var b = new Builder();
        const float S = 3.3f, below = -1.5f, FH = 3.3f;
        float h = floors * FH;
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), 5, -1);
        Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 n = ns[side], t = new Vector3(n.z, 0f, -n.x);
            for (int f = 0; f < floors; f++)
            {
                Vector3 c = n * S + Vector3.up * (f * FH + 1.7f);
                SlabBox(b, c, n, t, S - 0.35f, 0.75f, -0.03f, 0.04f, (f + side) % 3 == 0 ? 3 : 8);
                for (int m = -3; m <= 3; m++) SlabBox(b, c + t * (m * 0.95f), n, t, 0.03f, 0.75f, 0f, 0.08f, 4);
                SlabBox(b, n * S + Vector3.up * (f * FH + 0.5f), n, t, S, 0.12f, 0f, 0.1f, 2);
            }
        }
        b.Box(new Vector3(-S - 0.1f, h, -S - 0.1f), new Vector3(S + 0.1f, h + 0.35f, S + 0.1f), 2, 1);
        b.Box(new Vector3(-1.2f, 0f, S), new Vector3(1.2f, 2.6f, S + 1.4f), 2, 2);                  // entrance canopy
        b.Box(new Vector3(-1.0f, h + 0.35f, -1.0f), new Vector3(1.0f, h + 1.4f, 1.0f), 4, 2);         // plant room
        Color wall = Pick(r, "a", "b", "c") == "a" ? new Color(1.08f, 1.06f, 1.02f) : new Color(0.86f, 0.88f, 0.92f);
        return Finish(b, "Offices", ownFlatRoof, wall, new Color(0.7f, 0.7f, 0.7f), Cream, new Color(0.62f, 0.76f, 0.86f), DarkFrame, wall, DarkFrame, DarkFrame);
    }

    static GameObject Supermarket(System.Random r, Color brand)
    {
        var b = new Builder();
        const float below = -1.5f;
        Vector3 n = Vector3.forward, t = Vector3.right;
        b.Box(new Vector3(-3.8f, below, -3.4f), new Vector3(3.8f, 4.4f, 3.2f), 5, -1);
        b.Box(new Vector3(-3.9f, 4.4f, -3.5f), new Vector3(3.9f, 4.7f, 3.3f), 2, 1);
        SlabBox(b, new Vector3(-0.7f, 1.55f, 3.2f), n, t, 2.7f, 1.3f, -0.03f, 0.05f, 3);                 // shop window
        for (int m = -2; m <= 2; m++) SlabBox(b, new Vector3(-0.7f + m * 1.08f, 1.55f, 3.2f), n, t, 0.04f, 1.3f, 0f, 0.09f, 4);
        SlabBox(b, new Vector3(2.85f, 1.25f, 3.2f), n, t, 0.7f, 1.25f, -0.03f, 0.05f, 8);                // automatic doors
        SlabBox(b, new Vector3(0f, 3.55f, 3.2f), n, t, 3.85f, 0.55f, 0f, 0.16f, 6);                     // sign band
        b.Box(new Vector3(1.9f, 2.7f, 3.2f), new Vector3(3.8f, 2.85f, 4.5f), 2, 2);                      // canopy
        for (int i = 0; i < 4; i++) b.Box(new Vector3(-3.6f + i * 0.35f, 0f, 3.5f), new Vector3(-3.55f + i * 0.35f, 0.9f, 4.3f), 4, 4);   // trolley bay
        var go = Finish(b, "Supermarket", ownFlatRoof, Cream, new Color(0.7f, 0.7f, 0.7f), Cream, GlassC, DarkFrame, new Color(1.08f, 1.06f, 1.0f), brand, brand);
        Sign(go, Pick(r, "SUPERMARKET", "SUPERMERCATO", "SUPERMARCHÉ", "MARKT", "FRESH MARKET"), new Vector3(0f, 3.55f, 3.38f), 7.4f, 0.95f, brand, Color.white, 0f, false);
        return go;
    }

    static GameObject Pub(System.Random r, int level)
    {
        var b = new Builder();
        const float S = 3.3f, below = -1.5f, FH = 3.1f;
        int floors = level + 1; float h = floors * FH;
        Vector3 n = Vector3.forward, t = Vector3.right;
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), 0, -1);
        b.Box(new Vector3(-S - 0.06f, 0f, -S - 0.06f), new Vector3(S + 0.06f, 0.4f, S + 0.06f), 2, 2);
        SlabBox(b, new Vector3(0f, 1.55f, S), n, t, S - 0.05f, 1.45f, 0f, 0.12f, 6);                     // painted timber front
        foreach (float x in new[] { -1.9f, 0.3f })
        {
            SlabBox(b, new Vector3(x, 1.45f, S), n, t, 0.85f, 0.85f, 0.1f, 0.16f, 3);
            SlabBox(b, new Vector3(x, 1.45f, S), n, t, 0.85f, 0.03f, 0.12f, 0.2f, 2);                   // glazing bars
            SlabBox(b, new Vector3(x, 1.45f, S), n, t, 0.03f, 0.85f, 0.12f, 0.2f, 2);
        }
        SlabBox(b, new Vector3(2.3f, 1.1f, S), n, t, 0.45f, 1.05f, 0.1f, 0.18f, 7);                      // door
        SlabBox(b, new Vector3(0f, 2.75f, S), n, t, S - 0.05f, 0.28f, 0.12f, 0.26f, 6);                  // fascia
        SlabBox(b, new Vector3(2.3f, 2.35f, S), n, t, 0.12f, 0.15f, 0.12f, 0.35f, 3);                    // lantern
        Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 sn = ns[side], st = new Vector3(sn.z, 0f, -sn.x);
            for (int f = (side == 0 ? 1 : 0); f < floors; f++)
                for (int i = -1; i <= 1; i++)
                    Window(b, r, sn * S + st * (i * 2.2f) + Vector3.up * (f * FH + 1.5f), sn, st, 0.42f, 0.62f, false);
        }
        // hanging sign on an iron bracket
        b.Box(new Vector3(-S + 0.35f, 3.55f, S), new Vector3(-S + 0.42f, 3.62f, S + 1.15f), 4, 4);
        b.Box(new Vector3(-S + 0.36f, 2.75f, S + 0.4f), new Vector3(-S + 0.42f, 3.5f, S + 1.05f), 6, 6);
        // barrels by the door
        b.Cyl(new Vector3(-2.95f, 0f, S + 0.45f), 0.3f, 0f, 0.85f, 8, 7, 7);
        b.Cyl(new Vector3(2.95f, 0f, S + 0.45f), 0.3f, 0f, 0.85f, 8, 7, 7);
        b.Gable(new Vector3(-S, below, -S), new Vector3(S, h, S), 2.4f, 0.4f);
        b.Box(new Vector3(1.6f, h, -0.6f), new Vector3(2.3f, h + 3.0f, 0.1f), 0, 2);
        Color paint = Pick(r, "g", "r", "b", "k") switch { "g" => new Color(0.10f, 0.28f, 0.18f), "r" => new Color(0.42f, 0.08f, 0.10f), "b" => new Color(0.10f, 0.16f, 0.32f), _ => new Color(0.08f, 0.08f, 0.09f) };
        var go = Finish(b, "Pub", ownSlate, new Color(1.15f, 0.62f, 0.48f), new Color(1.6f, 1.6f, 1.7f), Cream, new Color(0.95f, 0.75f, 0.45f), DarkFrame, Cream, paint, new Color(0.45f, 0.28f, 0.16f));
        Sign(go, Pick(r, "THE RED LION", "THE CROWN", "THE ANCHOR", "THE OLD OAK", "THE FOX & HOUND", "THE BELL", "THE SHIP", "THE PLOUGH", "THE BLACK SWAN"),
             new Vector3(0f, 2.75f, S + 0.27f), 6.2f, 0.5f, paint, new Color(0.95f, 0.8f, 0.4f), 0f, false);
        return go;
    }

    static GameObject Cafe(System.Random r, int level)
    {
        var b = new Builder();
        const float S = 3.3f, below = -1.5f, FH = 3.1f;
        int floors = level + 1; float h = floors * FH;
        Vector3 n = Vector3.forward, t = Vector3.right;
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), 5, -1);
        b.Box(new Vector3(-S - 0.06f, 0f, -S - 0.06f), new Vector3(S + 0.06f, 0.45f, S + 0.06f), 2, 2);
        SlabBox(b, new Vector3(-0.9f, 1.4f, S), n, t, 1.75f, 0.95f, -0.03f, 0.05f, 3);
        for (int m = -1; m <= 1; m++) SlabBox(b, new Vector3(-0.9f + m * 1.15f, 1.4f, S), n, t, 0.04f, 0.95f, 0f, 0.09f, 4);
        SlabBox(b, new Vector3(2.2f, 1.1f, S), n, t, 0.5f, 1.05f, -0.03f, 0.07f, 8);
        SlabBox(b, new Vector3(0f, 2.95f, S), n, t, S - 0.1f, 0.25f, 0f, 0.14f, 6);
        for (int k = 0; k < 6; k++)                                                                     // striped awning
            SlabBox(b, new Vector3(-2.75f + k * 1.1f, 2.6f, S), n, t, 0.55f, 0.07f, 0f, 1.5f, k % 2 == 0 ? 7 : 2);
        // tables and chairs on the pavement
        foreach (float x in new[] { -2.2f, -0.2f, 1.9f })
        {
            b.Cyl(new Vector3(x, 0f, S + 0.95f), 0.05f, 0f, 0.72f, 6, 4, 4);
            b.Cyl(new Vector3(x, 0f, S + 0.95f), 0.36f, 0.72f, 0.76f, 10, 4, 4);
            b.Box(new Vector3(x - 0.75f, 0f, S + 0.75f), new Vector3(x - 0.4f, 0.45f, S + 1.1f), 4, 4);
            b.Box(new Vector3(x + 0.4f, 0f, S + 0.75f), new Vector3(x + 0.75f, 0.45f, S + 1.1f), 4, 4);
        }
        Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 sn = ns[side], st = new Vector3(sn.z, 0f, -sn.x);
            for (int f = (side == 0 ? 1 : 0); f < floors; f++)
                for (int i = -1; i <= 1; i++)
                    Window(b, r, sn * S + st * (i * 2.2f) + Vector3.up * (f * FH + 1.6f), sn, st, 0.42f, 0.72f, side == 0);
        }
        b.Gable(new Vector3(-S, below, -S), new Vector3(S, h, S), 2.2f, 0.4f);
        Color[] pastel = { new Color(1.15f, 0.92f, 0.86f), new Color(0.90f, 1.02f, 1.14f), new Color(1.15f, 1.10f, 0.95f), new Color(0.92f, 1.08f, 0.92f) };
        Color stripe = Pick(r, "r", "g", "b") switch { "r" => new Color(0.75f, 0.12f, 0.14f), "g" => new Color(0.14f, 0.40f, 0.26f), _ => new Color(0.16f, 0.28f, 0.55f) };
        var go = Finish(b, "Cafe", ownSlate, Cream, new Color(2.1f, 1.05f, 0.80f), Cream, new Color(0.95f, 0.78f, 0.5f), DarkFrame, pastel[r.Next(pastel.Length)], DarkFrame, stripe);
        Sign(go, Pick(r, "CAFÉ", "CAFFÈ", "KAFFEEHAUS", "CAFÉ DE LA PLACE", "ESPRESSO BAR", "KONDITOREI"), new Vector3(0f, 2.95f, S + 0.15f), 5.6f, 0.46f, DarkFrame, new Color(1f, 0.95f, 0.85f), 0f, false);
        return go;
    }

    static GameObject BakeryShop(System.Random r, int level)
    {
        var b = new Builder();
        const float S = 3.3f, below = -1.5f, FH = 3.1f;
        int floors = level + 1; float h = floors * FH;
        Vector3 n = Vector3.forward, t = Vector3.right;
        b.Box(new Vector3(-S, below, -S), new Vector3(S, h, S), 5, -1);
        b.Box(new Vector3(-S - 0.06f, 0f, -S - 0.06f), new Vector3(S + 0.06f, 0.45f, S + 0.06f), 2, 2);
        // bay display window with shelves of bread
        b.Box(new Vector3(-2.6f, 0.45f, S), new Vector3(0.6f, 0.75f, S + 0.55f), 2, 2);
        SlabBox(b, new Vector3(-1.0f, 1.55f, S), n, t, 1.6f, 0.8f, 0.0f, 0.55f, 3);
        for (int i = 0; i < 5; i++) b.Box(new Vector3(-2.3f + i * 0.6f, 0.75f, S + 0.1f), new Vector3(-1.95f + i * 0.6f, 0.95f, S + 0.4f), 7, 7);
        b.Box(new Vector3(-2.65f, 2.35f, S), new Vector3(0.65f, 2.45f, S + 0.6f), 2, 2);
        SlabBox(b, new Vector3(2.1f, 1.1f, S), n, t, 0.5f, 1.05f, -0.03f, 0.07f, 6);
        SlabBox(b, new Vector3(0f, 2.95f, S), n, t, S - 0.1f, 0.25f, 0f, 0.14f, 6);
        SlabBox(b, new Vector3(0f, 2.62f, S), n, t, S - 0.2f, 0.06f, 0f, 1.1f, 6);                       // plain awning
        Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
        for (int side = 0; side < 4; side++)
        {
            Vector3 sn = ns[side], st = new Vector3(sn.z, 0f, -sn.x);
            for (int f = (side == 0 ? 1 : 0); f < floors; f++)
                for (int i = -1; i <= 1; i++)
                    Window(b, r, sn * S + st * (i * 2.2f) + Vector3.up * (f * FH + 1.6f), sn, st, 0.42f, 0.72f, true);
        }
        b.Gable(new Vector3(-S, below, -S), new Vector3(S, h, S), 2.4f, 0.4f);
        Color paint = Pick(r, "a", "b") == "a" ? new Color(0.45f, 0.24f, 0.12f) : new Color(0.16f, 0.28f, 0.45f);
        var go = Finish(b, "Bakery", ownSlate, Cream, new Color(2.1f, 1.05f, 0.80f), Cream, new Color(1.0f, 0.82f, 0.55f), DarkFrame, new Color(1.15f, 0.98f, 0.72f), paint, new Color(0.95f, 0.70f, 0.30f));
        Sign(go, Pick(r, "BAKERY", "BOULANGERIE", "BÄCKEREI", "PANETTERIA", "PANADERÍA"), new Vector3(0f, 2.95f, S + 0.15f), 5.6f, 0.46f, paint, new Color(1f, 0.88f, 0.55f), 0f, false);
        return go;
    }

    static GameObject PetrolStation(System.Random r, Color brand)
    {
        var b = new Builder();
        const float below = -1.5f;
        Vector3 n = Vector3.forward, t = Vector3.right;
        b.Box(new Vector3(-3.95f, -0.6f, -3.95f), new Vector3(3.95f, 0.07f, 3.95f), 2, 2);              // forecourt
        // kiosk shop at the back
        b.Box(new Vector3(-3.9f, below, -3.9f), new Vector3(1.0f, 3.2f, -1.7f), 5, 1);
        SlabBox(b, new Vector3(-1.5f, 1.35f, -1.7f), n, t, 2.0f, 0.95f, -0.03f, 0.05f, 3);
        SlabBox(b, new Vector3(-1.45f, 2.75f, -1.7f), n, t, 2.45f, 0.3f, 0f, 0.14f, 6);
        // canopy on pillars
        b.Box(new Vector3(-3.0f, 4.3f, -0.9f), new Vector3(3.6f, 4.45f, 3.6f), 2, 2);
        b.Box(new Vector3(-3.05f, 4.45f, -0.95f), new Vector3(3.65f, 4.85f, 3.65f), 6, 2);
        foreach (float x in new[] { -1.6f, 1.6f })
        {
            b.Box(new Vector3(x - 0.45f, 0.07f, 0.1f), new Vector3(x + 0.45f, 0.25f, 2.6f), 2, 2);      // island
            b.Box(new Vector3(x - 0.12f, 0.25f, 1.25f), new Vector3(x + 0.12f, 4.3f, 1.45f), 2, 2);     // pillar
        }
        // fuel pumps on the left island
        foreach (float z in new[] { 0.55f, 2.15f })
        {
            b.Box(new Vector3(-1.9f, 0.25f, z - 0.2f), new Vector3(-1.3f, 1.75f, z + 0.2f), 4, 4);
            b.Box(new Vector3(-1.85f, 1.25f, z - 0.21f), new Vector3(-1.35f, 1.6f, z + 0.21f), 3, 3);
        }
        // EV chargers on the right island, with green painted bays
        foreach (float z in new[] { 0.55f, 2.15f })
        {
            b.Box(new Vector3(1.42f, 0.25f, z - 0.16f), new Vector3(1.78f, 1.65f, z + 0.16f), 7, 7);
            b.Box(new Vector3(1.46f, 1.05f, z - 0.17f), new Vector3(1.74f, 1.45f, z + 0.17f), 3, 3);
        }
        b.Box(new Vector3(2.15f, 0.07f, -0.4f), new Vector3(3.8f, 0.085f, 3.4f), 7, 7);
        // price pylon
        b.Box(new Vector3(-3.85f, 0f, 3.25f), new Vector3(-2.85f, 5.6f, 3.5f), 6, 2);
        var go = Finish(b, "Petrol station", ownFlatRoof, Cream, new Color(0.7f, 0.7f, 0.7f), new Color(0.95f, 0.95f, 0.95f), new Color(0.95f, 0.95f, 0.9f), DarkFrame, new Color(1.08f, 1.06f, 1.0f), brand, new Color(0.25f, 0.75f, 0.42f));
        Sign(go, "FUEL\nEV", new Vector3(-3.35f, 4.4f, 3.52f), 0.9f, 1.6f, brand, Color.white, 0f, false);
        Sign(go, Pick(r, "SHOP", "KIOSK", "24/7"), new Vector3(-1.45f, 2.75f, -1.54f), 3.0f, 0.5f, brand, Color.white, 0f, false);
        Sign(go, "EV CHARGING", new Vector3(0.3f, 4.65f, 3.67f), 3.2f, 0.36f, brand, Color.white, 0f, false);
        return go;
    }

    // ------------------------------------------------------------ civic buildings
    static GameObject CreateCivic(Tool kind)
    {
        OwnInit();
        var r = new System.Random((int)kind * 97);
        var b = new Builder();
        const float below = -1.5f;
        Vector3 n = Vector3.forward, t = Vector3.right;
        Color stone = new Color(1.08f, 1.04f, 0.95f);
        switch (kind)
        {
            case Tool.TownHall:
            {
                float h = 9.3f;
                b.Box(new Vector3(-9f, below, -5.5f), new Vector3(9f, h, 5.5f), 5, -1);
                b.Box(new Vector3(-9.08f, 0f, -5.58f), new Vector3(9.08f, 0.7f, 5.58f), 2, 2);
                foreach (float y in new[] { 3.1f, 6.2f }) b.Box(new Vector3(-9.05f, y - 0.08f, -5.55f), new Vector3(9.05f, y + 0.08f, 5.55f), 2, 2);
                for (int f = 0; f < 3; f++)
                    for (float x = -7.6f; x <= 7.7f; x += 2.5f)
                    {
                        if (Mathf.Abs(x) < 3.2f) continue;
                        Window(b, r, new Vector3(x, f * 3.1f + 1.65f, 5.5f), n, t, 0.45f, 0.95f, false);
                        Window(b, r, new Vector3(x, f * 3.1f + 1.65f, -5.5f), Vector3.back, Vector3.left, 0.45f, 0.95f, false);
                    }
                // portico with columns and a pediment
                b.Box(new Vector3(-3.2f, below, 5.5f), new Vector3(3.2f, h + 0.6f, 6.6f), 5, 2);
                for (int f = 1; f < 3; f++) Window(b, r, new Vector3(0f, f * 3.1f + 1.65f, 6.6f), n, t, 0.6f, 1.0f, false);
                SlabBox(b, new Vector3(0f, 1.6f, 6.6f), n, t, 0.8f, 1.4f, -0.03f, 0.06f, 6);
                foreach (float x in new[] { -2.4f, -0.8f, 0.8f, 2.4f }) b.Cyl(new Vector3(x, 0f, 7.35f), 0.3f, 0.55f, 5.9f, 10, 2, 2);
                b.Box(new Vector3(-3.1f, 5.9f, 6.6f), new Vector3(3.1f, 6.6f, 7.8f), 2, 2);
                b.Box(new Vector3(-3.5f, 0f, 6.6f), new Vector3(3.5f, 0.28f, 8.5f), 2, 2);
                b.Box(new Vector3(-3.3f, 0.28f, 6.6f), new Vector3(3.3f, 0.55f, 8.0f), 2, 2);
                float pz = 6.65f, py = h + 0.6f;
                b.Tri(new Vector3(-3.3f, py, pz), new Vector3(3.3f, py, pz), new Vector3(0f, py + 1.6f, pz), Vector3.forward, 2);
                b.Quad(new Vector3(-3.3f, py, pz), new Vector3(0f, py + 1.6f, pz), new Vector3(0f, py + 1.6f, 5.4f), new Vector3(-3.3f, py, 5.4f), new Vector3(-1.6f, 3.3f, 0f), 1);
                b.Quad(new Vector3(0f, py + 1.6f, pz), new Vector3(3.3f, py, pz), new Vector3(3.3f, py, 5.4f), new Vector3(0f, py + 1.6f, 5.4f), new Vector3(1.6f, 3.3f, 0f), 1);
                b.Gable(new Vector3(-9f, below, -5.5f), new Vector3(9f, h, 5.5f), 3.0f, 0.3f);
                // clock tower with a copper spire and a flag
                float tb = h + 2.4f, tt = tb + 5.2f;
                b.Box(new Vector3(-1.6f, h, -1.6f), new Vector3(1.6f, tt, 1.6f), 5, -1);
                b.Box(new Vector3(-1.8f, tt, -1.8f), new Vector3(1.8f, tt + 0.3f, 1.8f), 2, 2);
                Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
                foreach (var sn in ns)
                {
                    Vector3 st = new Vector3(sn.z, 0f, -sn.x);
                    Vector3 cc = sn * 1.6f + Vector3.up * (tt - 1.5f);
                    SlabBox(b, cc, sn, st, 0.95f, 0.95f, 0f, 0.06f, 2);
                    SlabBox(b, cc + Vector3.up * 0.35f, sn, st, 0.05f, 0.4f, 0.06f, 0.1f, 4);
                    SlabBox(b, cc + st * 0.25f, sn, st, 0.3f, 0.05f, 0.06f, 0.1f, 4);
                }
                Vector3 apex = new Vector3(0f, tt + 4.2f, 0f);
                Vector3[] q = { new Vector3(-1.7f, tt + 0.3f, 1.7f), new Vector3(1.7f, tt + 0.3f, 1.7f), new Vector3(1.7f, tt + 0.3f, -1.7f), new Vector3(-1.7f, tt + 0.3f, -1.7f) };
                for (int i = 0; i < 4; i++) { Vector3 a = q[i], c = q[(i + 1) % 4]; Vector3 nn = Vector3.Cross(c - a, apex - a); if (Vector3.Dot(nn, (a + c) * 0.5f) < 0f) nn = -nn; b.Tri(a, c, apex, nn, 7); }
                b.Cyl(apex, 0.05f, apex.y, apex.y + 2.2f, 6, 4, 4);
                b.Box(new Vector3(0.05f, apex.y + 1.5f, -0.03f), new Vector3(1.2f, apex.y + 2.15f, 0.03f), 6, 6);
                var go = Finish(b, "Town hall", ownSlate, stone, new Color(1.45f, 1.55f, 1.7f), Cream, GlassC, new Color(0.93f, 0.93f, 0.9f), stone, new Color(0.18f, 0.25f, 0.55f), new Color(0.45f, 0.75f, 0.62f));
                Sign(go, "TOWN HALL", new Vector3(0f, 6.25f, 7.84f), 5.6f, 0.55f, Color.white, new Color(0.25f, 0.2f, 0.15f), 0f, false);
                return go;
            }
            case Tool.Library:
            {
                float h = 7.2f;
                b.Box(new Vector3(-8f, below, -5f), new Vector3(8f, h, 5f), 0, -1);
                b.Box(new Vector3(-8.08f, 0f, -5.08f), new Vector3(8.08f, 0.7f, 5.08f), 2, 2);
                b.Box(new Vector3(-8.25f, h - 0.1f, -5.25f), new Vector3(8.25f, h + 0.4f, 5.25f), 2, 1);
                for (float x = -6.4f; x <= 6.5f; x += 2.1f)
                {
                    if (Mathf.Abs(x) < 1.5f) continue;
                    Window(b, r, new Vector3(x, 3.4f, 5f), n, t, 0.55f, 2.0f, false);
                    Window(b, r, new Vector3(x, 3.4f, -5f), Vector3.back, Vector3.left, 0.55f, 2.0f, false);
                }
                foreach (float x in new[] { -1.2f, 1.2f }) b.Cyl(new Vector3(x, 0f, 5.7f), 0.28f, 0.6f, 5.2f, 10, 2, 2);
                b.Box(new Vector3(-1.8f, 5.2f, 5f), new Vector3(1.8f, 5.8f, 6.2f), 2, 2);
                SlabBox(b, new Vector3(0f, 1.7f, 5f), n, t, 0.75f, 1.5f, -0.03f, 0.06f, 6);
                b.Box(new Vector3(-2.2f, 0f, 5f), new Vector3(2.2f, 0.3f, 7f), 2, 2);
                // copper dome over the reading room
                float y0 = h + 0.4f;
                b.Cyl(Vector3.zero, 2.6f, y0, y0 + 1.2f, 16, 5, -1);
                for (int i = 0; i < 5; i++) { float a = i / 5f, a2 = (i + 1) / 5f; b.Cyl(Vector3.zero, 2.7f * Mathf.Cos(a * 1.4f), y0 + 1.2f + 2.2f * Mathf.Sin(a * 1.4f), y0 + 1.2f + 2.2f * Mathf.Sin(a2 * 1.4f), 16, 7, i == 4 ? 7 : -1); }
                var go = Finish(b, "Library", ownFlatRoof, new Color(1.15f, 0.66f, 0.52f), new Color(0.7f, 0.7f, 0.7f), Cream, GlassC, new Color(0.93f, 0.93f, 0.9f), stone, new Color(0.3f, 0.2f, 0.14f), new Color(0.45f, 0.75f, 0.62f));
                Sign(go, "PUBLIC LIBRARY", new Vector3(0f, 5.5f, 6.24f), 3.4f, 0.45f, Color.white, new Color(0.25f, 0.2f, 0.15f), 0f, false);
                return go;
            }
            case Tool.HighSchool:
            {
                float h = 9.6f;
                b.Box(new Vector3(-10f, below, -5f), new Vector3(10f, h, 5f), 0, -1);
                b.Box(new Vector3(-10.1f, h, -5.1f), new Vector3(10.1f, h + 0.5f, 5.1f), 2, 1);
                for (int f = 0; f < 3; f++)
                {
                    b.Box(new Vector3(-10.05f, f * 3.2f + 0.45f, -5.05f), new Vector3(10.05f, f * 3.2f + 0.6f, 5.05f), 2, 2);
                    for (float x = -8.4f; x <= 8.5f; x += 2.1f)
                    {
                        if (f == 0 && Mathf.Abs(x) < 1.5f) continue;
                        Window(b, r, new Vector3(x, f * 3.2f + 1.8f, 5f), n, t, 0.7f, 0.85f, false);
                        Window(b, r, new Vector3(x, f * 3.2f + 1.8f, -5f), Vector3.back, Vector3.left, 0.7f, 0.85f, false);
                    }
                }
                b.Box(new Vector3(-2.2f, 0f, 5f), new Vector3(2.2f, 3.0f, 6.6f), 2, 2);
                SlabBox(b, new Vector3(0f, 1.3f, 5f), n, t, 1.2f, 1.2f, -0.03f, 0.06f, 8);
                // games court at the side
                b.Box(new Vector3(10.3f, -0.6f, -5f), new Vector3(16.3f, 0.06f, 5f), 6, 6);
                b.Box(new Vector3(10.6f, 0.06f, -0.04f), new Vector3(16.0f, 0.08f, 0.04f), 2, 2);
                foreach (float z in new[] { -4.4f, 4.4f }) { b.Box(new Vector3(13.2f, 0f, z - 0.08f), new Vector3(13.4f, 3.0f, z + 0.08f), 4, 4); b.Box(new Vector3(12.8f, 2.8f, z - 0.05f), new Vector3(13.8f, 3.5f, z + 0.05f), 2, 2); }
                var go = Finish(b, "High school", ownFlatRoof, new Color(1.2f, 0.62f, 0.48f), new Color(0.7f, 0.7f, 0.7f), Cream, GlassC, new Color(0.93f, 0.93f, 0.9f), stone, new Color(0.75f, 0.38f, 0.25f), new Color(0.3f, 0.4f, 0.6f));
                Sign(go, "HIGH SCHOOL", new Vector3(0f, 2.6f, 6.64f), 4.2f, 0.5f, new Color(0.15f, 0.25f, 0.45f), Color.white);
                return go;
            }
            case Tool.Sports:
            {
                b.Box(new Vector3(-11.5f, -0.6f, -7f), new Vector3(11.5f, 0.08f, 7f), 7, 7);                 // pitch
                void Line(float x0, float z0, float x1, float z1) { b.Box(new Vector3(x0, 0.08f, z0), new Vector3(x1, 0.1f, z1), 2, 2); }
                Line(-10.5f, -6.1f, 10.5f, -5.95f); Line(-10.5f, 5.95f, 10.5f, 6.1f);
                Line(-10.5f, -6.1f, -10.35f, 6.1f); Line(10.35f, -6.1f, 10.5f, 6.1f); Line(-0.07f, -6.1f, 0.07f, 6.1f);
                Line(-10.5f, -2.6f, -8.2f, -2.45f); Line(-10.5f, 2.45f, -8.2f, 2.6f); Line(-8.35f, -2.6f, -8.2f, 2.6f);
                Line(8.2f, -2.6f, 10.5f, -2.45f); Line(8.2f, 2.45f, 10.5f, 2.6f); Line(8.2f, -2.6f, 8.35f, 2.6f);
                b.Cyl(Vector3.zero, 1.8f, 0.08f, 0.1f, 20, 2, 2); b.Cyl(Vector3.zero, 1.65f, 0.1f, 0.105f, 20, 7, 7);
                foreach (float x in new[] { -10.45f, 10.45f })
                {
                    b.Box(new Vector3(x - 0.06f, 0f, -1.25f), new Vector3(x + 0.06f, 1.8f, -1.13f), 2, 2);
                    b.Box(new Vector3(x - 0.06f, 0f, 1.13f), new Vector3(x + 0.06f, 1.8f, 1.25f), 2, 2);
                    b.Box(new Vector3(x - 0.06f, 1.7f, -1.25f), new Vector3(x + 0.06f, 1.82f, 1.25f), 2, 2);
                }
                // stand along the back with coloured seats and a roof
                for (int i = 0; i < 4; i++)
                {
                    float z0 = -7.6f - i * 0.8f;
                    b.Box(new Vector3(-9f, -0.5f, z0 - 0.8f), new Vector3(9f, 0.5f + i * 0.55f, z0), 2, 6);
                }
                b.Box(new Vector3(-9.3f, -0.5f, -11.2f), new Vector3(9.3f, 4.6f, -10.8f), 0, 2);
                b.Box(new Vector3(-9.5f, 4.6f, -11.3f), new Vector3(9.5f, 4.8f, -7.2f), 1, 1);
                foreach (float x in new[] { -8.8f, 0f, 8.8f }) b.Box(new Vector3(x - 0.1f, 2.1f, -7.4f), new Vector3(x + 0.1f, 4.6f, -7.2f), 4, 4);
                // floodlights
                foreach (var c in new[] { new Vector3(-12.2f, 0f, -7.6f), new Vector3(12.2f, 0f, -7.6f), new Vector3(-12.2f, 0f, 7.6f), new Vector3(12.2f, 0f, 7.6f) })
                {
                    b.Cyl(c, 0.18f, 0f, 12f, 8, 4, 4);
                    b.Box(c + new Vector3(-0.8f, 11.6f, -0.3f), c + new Vector3(0.8f, 12.6f, 0.3f), 3, 4);
                }
                var go = Finish(b, "Sports ground", ownFlatRoof, new Color(0.8f, 0.82f, 0.85f), new Color(0.55f, 0.6f, 0.68f), new Color(1.1f, 1.1f, 1.1f), new Color(1f, 1f, 0.9f), DarkFrame, stone, new Color(0.75f, 0.15f, 0.15f), new Color(0.32f, 0.62f, 0.28f));
                Sign(go, Town.Name.ToUpperInvariant() + " FC", new Vector3(0f, 3.6f, -10.76f), 8f, 1.2f, new Color(0.75f, 0.15f, 0.15f), Color.white);
                return go;
            }
            case Tool.WindPower:
            {
                b.Box(new Vector3(-2.2f, -0.6f, -2.2f), new Vector3(2.2f, 0.4f, 2.2f), 2, 2);                 // foundation
                b.Cyl(Vector3.zero, 0.85f, 0f, 20f, 12, 5, -1);
                b.Cyl(Vector3.zero, 0.6f, 20f, 40f, 12, 5, 5);
                b.Box(new Vector3(-1.0f, 39.4f, -1.4f), new Vector3(1.0f, 41.4f, 3.0f), 5, 5);               // nacelle
                var go = Finish(b, "Wind turbine", ownFlatRoof, Cream, Cream, new Color(0.85f, 0.85f, 0.85f), GlassC, DarkFrame, new Color(1.08f, 1.08f, 1.1f), DarkFrame, DarkFrame);
                // the rotor turns slowly
                var hub = new GameObject("Rotor");
                hub.transform.SetParent(go.transform, false);
                hub.transform.localPosition = new Vector3(0f, 40.4f, 3.2f);
                var mat = Mats.Make(new Color(0.95f, 0.95f, 0.96f));
                for (int i = 0; i < 3; i++)
                {
                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(blade.GetComponent<Collider>());
                    blade.transform.SetParent(hub.transform, false);
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
                    blade.transform.localPosition = blade.transform.localRotation * new Vector3(0f, 9f, 0f);
                    blade.transform.localScale = new Vector3(1.1f, 18f, 0.25f);
                    blade.GetComponent<Renderer>().sharedMaterial = mat;
                }
                var nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(nose.GetComponent<Collider>());
                nose.transform.SetParent(hub.transform, false);
                nose.transform.localScale = Vector3.one * 1.5f;
                nose.GetComponent<Renderer>().sharedMaterial = mat;
                hub.AddComponent<Spin>().speed = 40f + r.Next(20);
                return go;
            }
            case Tool.SolarPower:
            {
                b.Box(new Vector3(-10f, -0.6f, -8f), new Vector3(10f, 0.06f, 8f), 7, 7);                       // gravel ground
                for (int row = 0; row < 5; row++)
                {
                    float z = -6.5f + row * 3.2f;
                    for (float x = -9f; x < 9f; x += 3.6f)
                    {
                        // a panel tilted towards the sun
                        Vector3 a0 = new Vector3(x, 0.6f, z), a1 = new Vector3(x + 3.4f, 0.6f, z);
                        Vector3 b1 = new Vector3(x + 3.4f, 1.9f, z - 1.7f), b0 = new Vector3(x, 1.9f, z - 1.7f);
                        b.Quad(a0, a1, b1, b0, new Vector3(0f, 1.7f, 1.3f), 8);
                        b.Quad(a1, a0, b0, b1, new Vector3(0f, -1.7f, -1.3f), 4);
                        b.Box(new Vector3(x + 1.6f, 0f, z - 1.0f), new Vector3(x + 1.8f, 1.3f, z - 0.8f), 4, 4);
                    }
                }
                b.Box(new Vector3(7.5f, below, 6.0f), new Vector3(9.8f, 2.6f, 7.8f), 5, 1);                  // inverter hut
                return Finish(b, "Solar farm", ownFlatRoof, Cream, new Color(0.7f, 0.7f, 0.7f), Cream, GlassC, new Color(0.75f, 0.77f, 0.8f), new Color(0.95f, 0.95f, 0.92f), DarkFrame, new Color(0.62f, 0.60f, 0.55f));
            }
            case Tool.WaterPump:
            {
                b.Box(new Vector3(-4f, below, -3f), new Vector3(4f, 4.6f, 3f), 0, -1);                        // brick pump house
                b.Gable(new Vector3(-4f, below, -3f), new Vector3(4f, 4.6f, 3f), 2.2f, 0.35f);
                for (float x = -2.6f; x <= 2.7f; x += 2.6f) Window(b, r, new Vector3(x, 2.4f, 3f), n, t, 0.5f, 1.0f, false);
                SlabBox(b, new Vector3(0f, 1.2f, 3f), n, t, 0.7f, 1.2f, -0.03f, 0.08f, 6);
                b.Cyl(new Vector3(-7.5f, 0f, -1f), 3.0f, below, 2.6f, 18, 2, -1);                            // settling tank
                b.Cyl(new Vector3(-7.5f, 0f, -1f), 2.8f, 2.0f, 2.3f, 18, 8, 8);
                b.Box(new Vector3(4f, 0.6f, -0.3f), new Vector3(10f, 1.2f, 0.3f), 4, 4);                       // pipes
                b.Box(new Vector3(4f, 1.6f, -1.3f), new Vector3(10f, 2.1f, -0.8f), 4, 4);
                var go = Finish(b, "Pumping station", ownSlate, new Color(1.15f, 0.62f, 0.48f), new Color(1.6f, 1.6f, 1.7f), Cream, GlassC, DarkFrame, stone, new Color(0.15f, 0.3f, 0.5f), DarkFrame);
                Sign(go, "WATERWORKS", new Vector3(0f, 3.9f, 3.05f), 4.2f, 0.5f, new Color(0.15f, 0.3f, 0.5f), Color.white);
                return go;
            }
            case Tool.Sewage:
            {
                b.Box(new Vector3(-11f, -0.6f, -7f), new Vector3(11f, 0.06f, 7f), 2, 2);                      // concrete yard
                foreach (float x in new[] { -5.5f, 5.0f })
                {
                    b.Cyl(new Vector3(x, 0f, -1f), 4.6f, 0f, 1.6f, 24, 2, -1);                              // clarifier rim
                    b.Cyl(new Vector3(x, 0f, -1f), 4.3f, 1.2f, 1.35f, 24, 7, 7);                            // water
                    b.Box(new Vector3(x - 0.2f, 1.6f, -5.4f), new Vector3(x + 0.2f, 2.0f, 3.4f), 4, 4);   // bridge
                    b.Cyl(new Vector3(x, 0f, -1f), 0.5f, 1.3f, 2.4f, 8, 4, 4);
                }
                b.Box(new Vector3(-3.0f, below, 4.0f), new Vector3(3.0f, 3.6f, 6.8f), 5, 1);                 // control building
                SlabBox(b, new Vector3(-1.5f, 2.0f, 6.8f), n, t, 1.0f, 0.6f, -0.03f, 0.05f, 3);
                var go = Finish(b, "Sewage works", ownFlatRoof, Cream, new Color(0.7f, 0.7f, 0.7f), new Color(0.78f, 0.77f, 0.74f), GlassC, DarkFrame, stone, DarkFrame, new Color(0.30f, 0.33f, 0.22f));
                Sign(go, "SEWAGE WORKS", new Vector3(1.4f, 2.8f, 6.86f), 2.8f, 0.42f, new Color(0.3f, 0.32f, 0.3f), Color.white);
                return go;
            }
            case Tool.Recycling:
            {
                b.Box(new Vector3(-10f, -0.6f, -7f), new Vector3(10f, 0.06f, 7f), 2, 2);
                b.Box(new Vector3(-9f, below, -6.5f), new Vector3(3f, 6.5f, 2.5f), 0, -1);                     // sorting hall
                b.Gable(new Vector3(-9f, below, -6.5f), new Vector3(3f, 6.5f, 2.5f), 1.6f, 0.3f);
                for (float x = -7f; x < 2.5f; x += 4f) SlabBox(b, new Vector3(x, 2.2f, 2.5f), n, t, 1.5f, 2.2f, -0.03f, 0.06f, 6);
                // skips and bales in the yard
                for (int i = 0; i < 4; i++) b.Box(new Vector3(4.5f, 0.06f, -6f + i * 3.1f), new Vector3(9f, 1.8f, -4f + i * 3.1f), i % 2 == 0 ? 7 : 4, i % 2 == 0 ? 7 : 4);
                for (int i = 0; i < 6; i++) b.Box(new Vector3(-8.5f + i * 1.3f, 0.06f, 3.6f), new Vector3(-7.4f + i * 1.3f, 1.1f, 4.7f), 2, 2);
                var go = Finish(b, "Recycling centre", ownSlate, new Color(0.85f, 0.88f, 0.86f), new Color(1.3f, 1.4f, 1.5f), new Color(0.85f, 0.8f, 0.65f), GlassC, new Color(0.2f, 0.35f, 0.6f), stone, new Color(0.2f, 0.45f, 0.25f), new Color(0.15f, 0.5f, 0.3f));
                Sign(go, "RECYCLING CENTRE", new Vector3(-3f, 5.6f, 2.56f), 5.6f, 0.6f, new Color(0.15f, 0.5f, 0.3f), Color.white);
                return go;
            }
            case Tool.Woodcutter: case Tool.ReedBed: case Tool.ClayPit: case Tool.Quarry: case Tool.Kiln:
            case Tool.Brickworks: case Tool.Glassworks: case Tool.Foundry: case Tool.CementWorks:
                return Yard(kind, r);
            case Tool.Castle:
            {
                // motte and bailey: an earth mound with a square stone keep, a curtain wall and a gatehouse
                for (int i = 0; i < 4; i++) b.Cyl(new Vector3(0f, 0f, -3f), 11f - i * 2.2f, below + i * 1.6f, i * 1.6f + 1.6f, 20, 7, i == 3 ? 7 : -1);
                float kb = 6.4f, kt = kb + 13f;
                b.Box(new Vector3(-4.5f, kb - 1f, -7.5f), new Vector3(4.5f, kt, 1.5f), 5, 2);
                for (int i = -2; i <= 2; i++)                                                                    // battlements
                    foreach (float z in new[] { -7.5f, 1.5f })
                        b.Box(new Vector3(i * 1.8f - 0.5f, kt, z - 0.3f), new Vector3(i * 1.8f + 0.5f, kt + 1.1f, z + 0.3f), 5, 2);
                foreach (var c in new[] { new Vector3(-4.5f, 0f, -7.5f), new Vector3(4.5f, 0f, -7.5f), new Vector3(-4.5f, 0f, 1.5f), new Vector3(4.5f, 0f, 1.5f) })
                    b.Box(c + new Vector3(-0.9f, kb - 1f, -0.9f), c + new Vector3(0.9f, kt + 1.6f, 0.9f), 5, 2);        // corner turrets
                for (int f = 0; f < 3; f++) Window(b, r, new Vector3(0f, kb + 3f + f * 3.6f, 1.5f), Vector3.forward, Vector3.right, 0.25f, 0.7f, false);
                // curtain wall round the bailey, with a gatehouse facing the road
                for (int i = 0; i < 16; i++)
                {
                    float a0 = i / 16f * Mathf.PI * 2f, a1 = (i + 1) / 16f * Mathf.PI * 2f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * 16f, 0f, Mathf.Sin(a0) * 13f - 1f), p1 = new Vector3(Mathf.Cos(a1) * 16f, 0f, Mathf.Sin(a1) * 13f - 1f);
                    if (i == 4) continue;                                                                       // the gate gap at the front
                    Vector3 d = (p1 - p0).normalized, side = new Vector3(d.z, 0f, -d.x) * 0.6f;
                    b.Quad(p0 - side + Vector3.up * below, p1 - side + Vector3.up * below, p1 - side + Vector3.up * 5f, p0 - side + Vector3.up * 5f, -side, 5);
                    b.Quad(p1 + side + Vector3.up * below, p0 + side + Vector3.up * below, p0 + side + Vector3.up * 5f, p1 + side + Vector3.up * 5f, side, 5);
                    b.Quad(p0 - side + Vector3.up * 5f, p1 - side + Vector3.up * 5f, p1 + side + Vector3.up * 5f, p0 + side + Vector3.up * 5f, Vector3.up, 2);
                }
                b.Box(new Vector3(-3f, below, 10.5f), new Vector3(-1.4f, 7f, 13f), 5, 2);
                b.Box(new Vector3(1.4f, below, 10.5f), new Vector3(3f, 7f, 13f), 5, 2);
                b.Box(new Vector3(-3f, 4.5f, 10.5f), new Vector3(3f, 7f, 13f), 5, 2);
                SlabBox(b, new Vector3(0f, 2.2f, 13f), Vector3.forward, Vector3.right, 1.4f, 2.2f, -0.02f, 0.06f, 6);
                return Finish(b, "Castle", ownSlate, stone, new Color(1.2f, 1.2f, 1.25f), new Color(0.95f, 0.92f, 0.84f), new Color(0.2f, 0.2f, 0.2f), DarkFrame,
                              new Color(0.92f, 0.88f, 0.8f), new Color(0.3f, 0.2f, 0.12f), new Color(0.38f, 0.5f, 0.25f));
            }
            case Tool.Station:
            {
                // brick station building with a clock, an iron-and-glass train shed, a platform and rails
                float h = 7f;
                b.Box(new Vector3(-12f, below, 2f), new Vector3(12f, h, 7f), 0, -1);
                b.Gable(new Vector3(-12f, below, 2f), new Vector3(12f, h, 7f), 2.2f, 0.4f);
                b.Box(new Vector3(-2.5f, below, 6.5f), new Vector3(2.5f, h + 5f, 7.5f), 0, 2);                    // central clock gable
                SlabBox(b, new Vector3(0f, h + 2.8f, 7.5f), Vector3.forward, Vector3.right, 1.1f, 1.1f, 0f, 0.08f, 2);
                SlabBox(b, new Vector3(0f, h + 3.2f, 7.5f), Vector3.forward, Vector3.right, 0.06f, 0.5f, 0.08f, 0.14f, 4);
                for (float x = -10f; x <= 10.1f; x += 2.5f)
                {
                    if (Mathf.Abs(x) < 3f) continue;
                    Window(b, r, new Vector3(x, 2.2f, 7f), Vector3.forward, Vector3.right, 0.5f, 1.2f, false);
                    Window(b, r, new Vector3(x, 5.2f, 7f), Vector3.forward, Vector3.right, 0.45f, 0.8f, false);
                }
                SlabBox(b, new Vector3(0f, 1.8f, 7.5f), Vector3.forward, Vector3.right, 1.6f, 1.8f, -0.02f, 0.06f, 6);
                b.Box(new Vector3(-14f, 0f, -2f), new Vector3(14f, 0.9f, 2f), 2, 2);                               // platform
                for (int i = -5; i <= 5; i++) b.Cyl(new Vector3(i * 2.6f, 0f, 0f), 0.15f, 0.9f, 6.5f, 8, 4, 4);   // iron columns
                for (int k = 0; k < 6; k++)                                                                        // glass canopy, ridged
                {
                    float z0 = -2.5f - k * 1.2f, z1 = z0 - 1.2f;
                    b.Quad(new Vector3(-14f, 6.5f + (k % 2) * 0.6f, z0), new Vector3(14f, 6.5f + (k % 2) * 0.6f, z0), new Vector3(14f, 6.5f + ((k + 1) % 2) * 0.6f, z1), new Vector3(-14f, 6.5f + ((k + 1) % 2) * 0.6f, z1), Vector3.up, k % 2 == 0 ? 8 : 4);
                }
                foreach (float z in new[] { -4.2f, -5.6f, -8.2f, -9.6f }) b.Box(new Vector3(-16f, 0f, z - 0.08f), new Vector3(16f, 0.25f, z + 0.08f), 4, 4);   // rails
                for (float x = -15.5f; x <= 15.6f; x += 0.9f) b.Box(new Vector3(x - 0.15f, -0.05f, -10.2f), new Vector3(x + 0.15f, 0.12f, -3.6f), 7, 7);   // sleepers
                var go = Finish(b, "Railway station", ownSlate, new Color(1.15f, 0.6f, 0.45f), new Color(1.5f, 1.55f, 1.7f), new Color(1.0f, 0.95f, 0.85f), GlassC, new Color(0.18f, 0.28f, 0.24f),
                                Cream, new Color(0.35f, 0.18f, 0.12f), new Color(0.4f, 0.32f, 0.25f));
                Sign(go, Town.Name.ToUpperInvariant(), new Vector3(0f, h - 0.6f, 7.55f), 6f, 0.7f, new Color(0.15f, 0.25f, 0.45f), Color.white);
                return go;
            }
            case Tool.MarketHall:
            {
                // open market hall: brick end walls, iron columns, a long slate roof with a lantern on the ridge
                float h = 6.5f;
                foreach (float x in new[] { -9f, 9f })
                {
                    b.Box(new Vector3(x - 0.5f, below, -5f), new Vector3(x + 0.5f, h, 5f), 0, 2);
                    b.Tri(new Vector3(x + (x < 0 ? -0.5f : 0.5f), h, -5f), new Vector3(x + (x < 0 ? -0.5f : 0.5f), h, 5f), new Vector3(x + (x < 0 ? -0.5f : 0.5f), h + 3.2f, 0f), x < 0 ? Vector3.left : Vector3.right, 0);
                    SlabBox(b, new Vector3(x + (x < 0 ? -0.5f : 0.5f), 2.4f, 0f), x < 0 ? Vector3.left : Vector3.right, x < 0 ? Vector3.forward : Vector3.back, 1.4f, 2.4f, -0.03f, 0.06f, 3);
                }
                for (float x = -6f; x <= 6.1f; x += 3f)
                    foreach (float z in new[] { -4.6f, 4.6f })
                        b.Cyl(new Vector3(x, 0f, z), 0.18f, 0f, h, 8, 4, 4);
                b.Box(new Vector3(-9.6f, h - 0.4f, -5.2f), new Vector3(9.6f, h, 5.2f), 4, 4);
                b.Gable(new Vector3(-9.5f, below, -5.2f), new Vector3(9.5f, h, 5.2f), 3.2f, 0.6f);
                b.Box(new Vector3(-5f, h + 3.0f, -1.0f), new Vector3(5f, h + 4.2f, 1.0f), 8, 1);           // glazed lantern
                b.Box(new Vector3(-9.3f, -0.6f, -5.3f), new Vector3(9.3f, 0.1f, 5.3f), 2, 2);
                for (int i = 0; i < 6; i++) b.Box(new Vector3(-6.5f + i * 2.6f, 0.1f, -1.2f), new Vector3(-5f + i * 2.6f, 1.0f, 1.2f), 7, 6);   // stalls inside
                var go = Finish(b, "Market hall", ownSlate, new Color(1.15f, 0.62f, 0.48f), new Color(1.5f, 1.55f, 1.7f), Cream, GlassC, new Color(0.2f, 0.32f, 0.28f), stone, new Color(0.75f, 0.2f, 0.15f), new Color(0.55f, 0.4f, 0.25f));
                Sign(go, "MARKET HALL", new Vector3(0f, h - 0.2f, 5.25f), 5f, 0.55f, new Color(0.2f, 0.32f, 0.28f), new Color(1f, 0.92f, 0.7f));
                return go;
            }
            case Tool.Cathedral:
            {
                // stone nave running along the street (so its roof ridge runs the right way), lower side aisles with
                // buttresses, and a tall tower with a spire at one end; the great door faces the road
                float h = 14f;
                b.Box(new Vector3(-13f, below, -5.5f), new Vector3(8f, h, 5.5f), 5, -1);
                b.Gable(new Vector3(-13f, below, -5.5f), new Vector3(8f, h, 5.5f), 6f, 0.5f);
                b.Box(new Vector3(-12f, below, 5.5f), new Vector3(7f, h * 0.55f, 9f), 5, 1);
                b.Box(new Vector3(-12f, below, -9f), new Vector3(7f, h * 0.55f, -5.5f), 5, 1);
                for (float x = -10.5f; x <= 5.6f; x += 3.4f)
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        Vector3 sn = sz > 0 ? Vector3.forward : Vector3.back, st = sz > 0 ? Vector3.right : Vector3.left;
                        Window(b, r, new Vector3(x, 4.2f, sz * 9f), sn, st, 0.6f, 2.0f, false);
                        Window(b, r, new Vector3(x, h - 3.2f, sz * 5.5f), sn, st, 0.55f, 1.8f, false);
                        b.Box(new Vector3(x + 1.4f, below, sz * 9f - 0.4f), new Vector3(x + 2.0f, h * 0.55f + 1.2f, sz * 9f + 0.4f), 5, 2);
                    }
                // the tower at the east end
                float tw = 4.4f, tt = h + 13f;
                b.Box(new Vector3(8f, below, -tw), new Vector3(8f + tw * 2f, tt, tw), 5, -1);
                b.Box(new Vector3(7.7f, tt, -tw - 0.3f), new Vector3(8.3f + tw * 2f, tt + 0.6f, tw + 0.3f), 2, 2);
                Vector3 apex = new Vector3(8f + tw, tt + 17f, 0f), centre = new Vector3(8f + tw, tt + 0.6f, 0f);
                Vector3[] q = { new Vector3(8f, tt + 0.6f, -tw), new Vector3(8f + tw * 2f, tt + 0.6f, -tw), new Vector3(8f + tw * 2f, tt + 0.6f, tw), new Vector3(8f, tt + 0.6f, tw) };
                for (int i = 0; i < 4; i++) { Vector3 a0 = q[i], c0 = q[(i + 1) % 4]; Vector3 nn = Vector3.Cross(c0 - a0, apex - a0); if (Vector3.Dot(nn, (a0 + c0) * 0.5f - centre) < 0f) nn = -nn; b.Tri(a0, c0, apex, nn, 1); }
                Vector3 front = Vector3.forward, across = Vector3.right;
                Vector3 face = new Vector3(8f + tw, 0f, tw);
                SlabBox(b, face + Vector3.up * 3.0f, front, across, 1.6f, 3.0f, -0.03f, 0.08f, 6);                 // great door
                SlabBox(b, face + Vector3.up * 10f, front, across, 2.0f, 2.0f, -0.03f, 0.06f, 3);                  // rose window
                SlabBox(b, face + Vector3.up * 10f, front, across, 0.08f, 2.0f, 0.0f, 0.1f, 2);
                SlabBox(b, face + Vector3.up * 10f, front, across, 2.0f, 0.08f, 0.0f, 0.1f, 2);
                for (int f = 0; f < 3; f++) Window(b, r, face + Vector3.up * (15f + f * 3.6f), front, across, 0.7f, 1.3f, false);
                return Finish(b, "Cathedral", ownSlate, stone, new Color(1.35f, 1.42f, 1.55f), new Color(0.95f, 0.92f, 0.85f), new Color(0.55f, 0.45f, 0.7f), new Color(0.3f, 0.3f, 0.32f), new Color(1.02f, 0.98f, 0.9f), new Color(0.35f, 0.22f, 0.14f), new Color(0.45f, 0.75f, 0.62f));
            }
            case Tool.ClockTower:
            {
                // a square square with a tall brick clock tower, stone quoins and a copper cupola
                b.Box(new Vector3(-8f, -0.6f, -8f), new Vector3(8f, 0.08f, 8f), 2, 2);
                float top = 26f;
                b.Box(new Vector3(-2.6f, below, -2.6f), new Vector3(2.6f, top, 2.6f), 0, -1);
                b.Box(new Vector3(-2.9f, 0f, -2.9f), new Vector3(2.9f, 1.2f, 2.9f), 2, 2);
                foreach (float y in new[] { 8f, 16f, top }) b.Box(new Vector3(-2.8f, y - 0.3f, -2.8f), new Vector3(2.8f, y, 2.8f), 2, 2);
                Vector3[] ns = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
                foreach (var sn in ns)
                {
                    Vector3 st = new Vector3(sn.z, 0f, -sn.x);
                    Window(b, r, sn * 2.6f + Vector3.up * 4.5f, sn, st, 0.4f, 1.0f, false);
                    Window(b, r, sn * 2.6f + Vector3.up * 12f, sn, st, 0.4f, 1.2f, false);
                    Vector3 cc = sn * 2.6f + Vector3.up * 21f;
                    SlabBox(b, cc, sn, st, 1.7f, 1.7f, 0f, 0.08f, 2);                                // clock face
                    SlabBox(b, cc + Vector3.up * 0.6f, sn, st, 0.08f, 0.7f, 0.08f, 0.14f, 4);       // hands
                    SlabBox(b, cc + st * 0.4f, sn, st, 0.45f, 0.08f, 0.08f, 0.14f, 4);
                }
                b.Cyl(new Vector3(0f, 0f, 0f), 2.2f, top, top + 2.5f, 8, 5, -1);
                for (int i = 0; i < 4; i++) { float a = i / 4f, a2 = (i + 1) / 4f; b.Cyl(Vector3.zero, 2.4f * Mathf.Cos(a * 1.4f), top + 2.5f + 3f * Mathf.Sin(a * 1.4f), top + 2.5f + 3f * Mathf.Sin(a2 * 1.4f), 8, 7, i == 3 ? 7 : -1); }
                b.Cyl(Vector3.zero, 0.08f, top + 5.5f, top + 8f, 6, 4, 4);
                // benches and lamp posts on the square
                foreach (var c in new[] { new Vector3(-5.5f, 0f, -5.5f), new Vector3(5.5f, 0f, -5.5f), new Vector3(-5.5f, 0f, 5.5f), new Vector3(5.5f, 0f, 5.5f) })
                {
                    b.Cyl(c, 0.08f, 0f, 3.6f, 6, 4, 4);
                    b.Box(c + new Vector3(-0.25f, 3.6f, -0.25f), c + new Vector3(0.25f, 4.0f, 0.25f), 3, 4);
                }
                return Finish(b, "Clock tower", ownSlate, new Color(1.15f, 0.62f, 0.48f), Cream, new Color(1.0f, 0.97f, 0.88f), new Color(1f, 0.9f, 0.6f), new Color(0.12f, 0.12f, 0.12f), stone, DarkFrame, new Color(0.45f, 0.75f, 0.62f));
            }
            case Tool.Mill:
            {
                // stone mill house with a slate roof; the water wheel turns on its river side
                var min = new Vector3(-4.5f, below, -3.5f); var max = new Vector3(4.5f, 6.2f, 3.5f);
                b.Box(min, max, 5, -1);
                b.Gable(min, max, 2.6f, 0.4f);
                b.Box(new Vector3(-4.6f, 0f, -3.6f), new Vector3(4.6f, 0.6f, 3.6f), 2, 2);
                for (float x = -2.5f; x <= 2.6f; x += 2.5f)
                {
                    Window(b, r, new Vector3(x, 1.7f, 3.5f), n, t, 0.45f, 0.65f, true);
                    Window(b, r, new Vector3(x, 4.5f, 3.5f), n, t, 0.45f, 0.6f, true);
                }
                SlabBox(b, new Vector3(0f, 1.1f, 3.5f), n, t, 0.6f, 1.1f, 0.0f, 0.1f, 6);
                b.Box(new Vector3(2.2f, 6.2f, -0.4f), new Vector3(3.0f, 9.4f, 0.4f), 5, 2);              // chimney
                b.Box(new Vector3(4.5f, -0.6f, -1.8f), new Vector3(8.0f, 0.15f, 1.8f), 2, 2);           // mill race walls
                var go = Finish(b, "Watermill", ownSlate, stone, new Color(1.6f, 1.6f, 1.7f), Cream, GlassC, new Color(0.93f, 0.93f, 0.9f), new Color(1.0f, 0.96f, 0.86f), new Color(0.35f, 0.22f, 0.14f), new Color(0.2f, 0.4f, 0.3f));
                // the wheel: a timber rim and paddles on a hub, turning slowly
                var wood = Mats.Make(new Color(0.42f, 0.28f, 0.18f));
                var wheel = new GameObject("Wheel");
                wheel.transform.SetParent(go.transform, false);
                wheel.transform.localPosition = new Vector3(6.4f, 2.6f, 0f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);          // its spin axis (local Z) runs across the race
                for (int i = 0; i < 12; i++)
                {
                    var paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(paddle.GetComponent<Collider>());
                    paddle.transform.SetParent(wheel.transform, false);
                    float a = i * 30f;
                    paddle.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                    paddle.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 3.2f, 0f);
                    paddle.transform.localScale = new Vector3(1.2f, 0.16f, 1.8f);
                    paddle.GetComponent<Renderer>().sharedMaterial = wood;
                    var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(spoke.GetComponent<Collider>());
                    spoke.transform.SetParent(wheel.transform, false);
                    spoke.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                    spoke.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 1.6f, 0f);
                    spoke.transform.localScale = new Vector3(0.16f, 3.2f, 0.16f);
                    spoke.GetComponent<Renderer>().sharedMaterial = wood;
                }
                wheel.AddComponent<Spin>().speed = 25f;
                Sign(go, "WATERMILL", new Vector3(0f, 3.2f, 3.56f), 3.4f, 0.5f, new Color(0.35f, 0.22f, 0.14f), new Color(1f, 0.9f, 0.7f));
                return go;
            }
            case Tool.Market:
            {
                b.Box(new Vector3(-10f, -0.6f, -6f), new Vector3(10f, 0.06f, 6f), 2, 2);                   // cobbled square
                int stall = 0;
                foreach (float x in new[] { -6.5f, -2.2f, 2.2f, 6.5f })
                    foreach (float z in new[] { -2.4f, 2.4f })
                    {
                        // a stall: four posts, a counter with produce, and a striped awning
                        foreach (float dx in new[] { -1.5f, 1.5f })
                            foreach (float dz in new[] { -1.0f, 1.0f })
                                b.Box(new Vector3(x + dx - 0.06f, 0f, z + dz - 0.06f), new Vector3(x + dx + 0.06f, 2.4f, z + dz + 0.06f), 4, 4);
                        b.Box(new Vector3(x - 1.4f, 0.06f, z - 0.4f), new Vector3(x + 1.4f, 0.9f, z + 0.5f), 7, 6);
                        for (int k = 0; k < 4; k++)
                            b.Box(new Vector3(x - 1.3f + k * 0.68f, 0.9f, z - 0.3f), new Vector3(x - 0.75f + k * 0.68f, 1.15f, z + 0.4f), (k + stall) % 2 == 0 ? 6 : 1, (k + stall) % 2 == 0 ? 6 : 1);
                        for (int k = 0; k < 6; k++)
                            b.Box(new Vector3(x - 1.7f + k * 0.567f, 2.4f, z - 1.2f), new Vector3(x - 1.133f + k * 0.567f, 2.55f, z + 1.2f), k % 2 == 0 ? 3 : 2, k % 2 == 0 ? 3 : 2);
                        stall++;
                    }
                var go = Finish(b, "Riverside market", ownFlatRoof, Cream, new Color(0.95f, 0.75f, 0.25f), Color.white, new Color(0.75f, 0.15f, 0.15f), DarkFrame, stone, new Color(0.8f, 0.25f, 0.2f), new Color(0.5f, 0.35f, 0.2f));
                Sign(go, "RIVERSIDE MARKET", new Vector3(0f, 3.4f, 5.6f), 6f, 0.7f, new Color(0.2f, 0.35f, 0.25f), Color.white);
                return go;
            }
            default: // bus stop
            {
                b.Box(new Vector3(-1.6f, 2.4f, -0.75f), new Vector3(1.6f, 2.55f, 0.75f), 4, 4);
                foreach (float x in new[] { -1.5f, 1.5f })
                {
                    b.Box(new Vector3(x - 0.05f, 0f, -0.7f), new Vector3(x + 0.05f, 2.4f, -0.6f), 4, 4);
                    b.Box(new Vector3(x - 0.05f, 0f, 0.6f), new Vector3(x + 0.05f, 2.4f, 0.7f), 4, 4);
                }
                b.Box(new Vector3(-1.45f, 0.2f, -0.68f), new Vector3(1.45f, 2.3f, -0.62f), 8, 8);         // glass back
                b.Box(new Vector3(-1.1f, 0.45f, -0.55f), new Vector3(1.1f, 0.52f, -0.15f), 7, 7);          // bench
                b.Cyl(new Vector3(2.2f, 0f, 0.4f), 0.05f, 0f, 2.8f, 6, 4, 4);
                b.Box(new Vector3(-1.8f, -0.4f, -1.0f), new Vector3(2.6f, 0.06f, 1.0f), 2, 2);              // kerb pad
                var go = Finish(b, "Bus stop", ownFlatRoof, Cream, Cream, new Color(0.8f, 0.8f, 0.8f), GlassC, DarkFrame, Cream, new Color(0.95f, 0.75f, 0.1f), new Color(0.5f, 0.32f, 0.18f));
                Sign(go, "BUS", new Vector3(2.2f, 2.55f, 0.43f), 0.6f, 0.45f, new Color(0.95f, 0.75f, 0.1f), new Color(0.1f, 0.12f, 0.2f));
                return go;
            }
        }
    }

    /// <summary>A materials yard: a work shed, the material piled up in its own colour, and one telling feature
    /// (a saw-pit and log stacks, reeds drying in sheaves, a clay pit, a cut rock face, a bottle kiln, a chimney).</summary>
    static GameObject Yard(Tool kind, System.Random r)
    {
        var b = new Builder();
        const float below = -1.5f;
        bool early = kind == Tool.Woodcutter || kind == Tool.ReedBed || kind == Tool.ClayPit || kind == Tool.Quarry || kind == Tool.Kiln;
        b.Box(new Vector3(-8f, -0.6f, -6f), new Vector3(8f, 0.06f, 6f), 7, 7);                                   // working ground
        // the shed: timber and thatch for the early trades, brick with a slate roof for the works
        var min = new Vector3(-7f, below, -5f); var max = new Vector3(-1f, early ? 3.2f : 5f, 0f);
        b.Box(min, max, early ? 5 : 0, -1);
        b.Gable(min, max, early ? 2.4f : 1.6f, 0.4f);
        SlabBox(b, new Vector3(-4f, 1.2f, 0f), Vector3.forward, Vector3.right, 0.8f, 1.2f, -0.02f, 0.06f, 6);
        switch (kind)
        {
            case Tool.Woodcutter:
                for (int i = 0; i < 4; i++) for (int k = 0; k < 3 - i % 2; k++)
                        b.Box(new Vector3(1f, 0.06f + i * 0.5f, -4f + k * 1.1f + (i % 2) * 0.5f), new Vector3(7f, 0.55f + i * 0.5f, -3.1f + k * 1.1f + (i % 2) * 0.5f), 6, 6);   // log stack
                b.Box(new Vector3(1f, 0.06f, 1f), new Vector3(5f, 0.9f, 2.2f), 4, 4);                                  // saw bench
                break;
            case Tool.ReedBed:
                for (int i = 0; i < 18; i++) { float x = 0.5f + (i % 6) * 1.2f, z = -4.5f + (i / 6) * 3f; b.Cyl(new Vector3(x, 0f, z), 0.35f, 0f, 1.6f, 6, 6, 6); }   // sheaves
                break;
            case Tool.ClayPit:
                b.Box(new Vector3(0.5f, -1.2f, -5f), new Vector3(7.5f, -0.2f, 4f), 6, 6);                             // the dug pit
                for (int i = 0; i < 3; i++) b.Box(new Vector3(1f + i * 2.2f, 0.06f, 4.3f), new Vector3(2.6f + i * 2.2f, 1.0f, 5.6f), 6, 6);   // clay heaps
                break;
            case Tool.Quarry:
                b.Box(new Vector3(1f, 0.06f, -5.5f), new Vector3(7.5f, 4.5f, -3.5f), 6, 6);                          // cut rock face
                for (int i = 0; i < 6; i++) b.Box(new Vector3(1f + (i % 3) * 2.1f, 0.06f + (i / 3) * 0.8f, -2f), new Vector3(2.8f + (i % 3) * 2.1f, 0.86f + (i / 3) * 0.8f, -0.4f), 6, 6);   // dressed blocks
                b.Box(new Vector3(4f, 0f, 1f), new Vector3(4.2f, 5f, 1.2f), 4, 4);                                    // crane post
                b.Box(new Vector3(4f, 4.8f, 1f), new Vector3(7f, 5f, 1.2f), 4, 4);
                break;
            case Tool.Kiln: case Tool.Brickworks: case Tool.Glassworks:
                // a bottle kiln
                for (int i = 0; i < 6; i++)
                {
                    float t0 = i / 6f, t1 = (i + 1) / 6f;
                    float r0 = Mathf.Lerp(2.6f, 0.9f, Mathf.Pow(t0, 0.8f)), r1 = Mathf.Lerp(2.6f, 0.9f, Mathf.Pow(t1, 0.8f));
                    b.Cyl(new Vector3(4f, 0f, -2f), (r0 + r1) * 0.5f, t0 * 8f, t1 * 8f, 14, 0, i == 5 ? 2 : -1);
                }
                for (int i = 0; i < 6; i++) b.Box(new Vector3(0.5f + (i % 3) * 1.6f, 0.06f, 2f + (i / 3) * 1.6f), new Vector3(1.8f + (i % 3) * 1.6f, 1.1f, 3.2f + (i / 3) * 1.6f), 6, 6);   // stacked product
                break;
            default:    // foundry and cement works: a tall chimney and a big shed
                b.Box(new Vector3(0f, below, -5f), new Vector3(7.5f, 7f, 3f), 0, 1);
                b.Cyl(new Vector3(6f, 0f, 4.5f), 0.9f, 0f, 18f, 10, 0, 2);
                break;
        }
        Color[] pile =
        {
            new Color(0.62f, 0.45f, 0.28f), new Color(0.9f, 0.78f, 0.45f), new Color(0.7f, 0.45f, 0.32f), new Color(0.85f, 0.83f, 0.78f),
            new Color(0.95f, 0.93f, 0.88f), new Color(0.8f, 0.4f, 0.28f), new Color(0.75f, 0.85f, 0.9f), new Color(0.3f, 0.3f, 0.32f), new Color(0.8f, 0.8f, 0.78f)
        };
        Tool[] order = { Tool.Woodcutter, Tool.ReedBed, Tool.ClayPit, Tool.Quarry, Tool.Kiln, Tool.Brickworks, Tool.Glassworks, Tool.Foundry, Tool.CementWorks };
        Color pc = pile[Mathf.Max(0, System.Array.IndexOf(order, kind))];
        Color ground = kind == Tool.ClayPit ? new Color(0.55f, 0.38f, 0.26f) : kind == Tool.Quarry ? new Color(0.7f, 0.68f, 0.62f) : new Color(0.5f, 0.42f, 0.3f);
        var go = Finish(b, ServiceSystem.Get(kind).name, early ? gravelRoof : ownSlate, kind == Tool.Kiln || kind == Tool.Brickworks || kind == Tool.Glassworks ? new Color(1.1f, 0.62f, 0.45f) : new Color(1.05f, 0.62f, 0.48f),
                        early ? new Color(1.25f, 1.02f, 0.58f) : new Color(1.5f, 1.55f, 1.7f), Cream, GlassC, new Color(0.28f, 0.19f, 0.12f), new Color(1.1f, 1.05f, 0.92f), pc, ground);
        Sign(go, ServiceSystem.Get(kind).name.ToUpperInvariant(), new Vector3(-4f, 2.7f, 0.06f), 3.6f, 0.45f, new Color(0.3f, 0.2f, 0.12f), new Color(0.95f, 0.85f, 0.6f));
        return go;
    }

    // ------------------------------------------------------------ buses
    static readonly Color[] Liveries = { new Color(0.95f, 0.75f, 0.12f), new Color(0.78f, 0.14f, 0.14f), new Color(0.16f, 0.36f, 0.68f), new Color(0.2f, 0.55f, 0.32f) };

    /// <summary>A town bus about 9 m long, front facing +Z.</summary>
    public static GameObject CreateBus(int seed)
    {
        OwnInit();
        var b = new Builder();
        float L = 4.5f, W = 1.25f;
        b.Box(new Vector3(-W, 0.45f, -L), new Vector3(W, 2.9f, L), 5, 2);
        foreach (var sn in new[] { Vector3.right, Vector3.left })
        {
            Vector3 st = new Vector3(sn.z, 0f, -sn.x);
            SlabBox(b, sn * W + Vector3.up * 2.05f + Vector3.forward * 0.3f, sn, st, 3.9f, 0.55f, -0.02f, 0.03f, 8);
            SlabBox(b, sn * W + Vector3.up * 1.1f, sn, st, L, 0.1f, 0f, 0.03f, 6);
        }
        SlabBox(b, Vector3.forward * L + Vector3.up * 1.95f, Vector3.forward, Vector3.right, 1.1f, 0.75f, -0.02f, 0.03f, 8);
        SlabBox(b, Vector3.forward * L + Vector3.up * 2.7f, Vector3.forward, Vector3.right, 0.9f, 0.12f, 0f, 0.04f, 3);
        SlabBox(b, Vector3.back * L + Vector3.up * 2.1f, Vector3.back, Vector3.left, 1.0f, 0.5f, -0.02f, 0.03f, 8);
        foreach (float z in new[] { -3.0f, 3.0f })
            foreach (float x in new[] { -W - 0.02f, W - 0.28f })
                b.Box(new Vector3(x, 0f, z - 0.48f), new Vector3(x + 0.3f, 0.9f, z + 0.48f), 4, 4);
        var go = new GameObject("Bus");
        var body = new GameObject("Body");
        body.transform.SetParent(go.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = b.ToMesh();
        var mr = body.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { ownBrick, ownTrim, ownTrim, ownGlass, ownFrame, ownPlaster, ownAccent, ownAccent, ownGlassDark };
        Color liv = Liveries[Mathf.Abs(seed) % Liveries.Length];
        Color[] c = { liv, Color.white, new Color(0.9f, 0.9f, 0.9f), new Color(1f, 0.9f, 0.6f), new Color(0.1f, 0.1f, 0.1f), liv, Color.white, Color.white, new Color(0.2f, 0.25f, 0.3f) };
        for (int i = 0; i < c.Length; i++) { mpb.Clear(); mpb.SetColor("_BaseColor", c[i]); mr.SetPropertyBlock(mpb, i); }
        return go;
    }
}

/// <summary>Slowly turns an object around its local Z axis (wind turbine rotors).</summary>
public class Spin : MonoBehaviour
{
    public float speed = 45f;
    void Update() { transform.Rotate(0f, 0f, speed * Time.deltaTime, Space.Self); }
}
