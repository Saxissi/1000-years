using UnityEngine;

/// <summary>
/// Public services in the style of their time (docs/research/07_SERVICES.md). Tudor: a grammar-school schoolroom and
/// a round stone lock-up. Georgian: a parish fire-engine house, a waterworks engine house with its cistern, a charity
/// school with a cupola, a subscription library and a flood-pump house. Victorian: a generating station with a tall
/// chimney, a brick water tower, a sewage pumping station, a cottage hospital, a board school, a police station with
/// its blue lamp, a fire station with a drill tower and a free library. Later buildings keep the original designs.
/// Footprints stay within the originals' (about 16 x 12 m). Parts as OwnCivicEarly.
/// </summary>
public static partial class BuildingFactory
{
    static GameObject ServiceForEra(Tool kind, int era)
    {
        // Edwardian and interwar public buildings carried on the late-Victorian red-brick designs (Carnegie libraries,
        // fire stations with drill towers, police stations); after 1940 the town builds in the modern style
        if (era == Eras.Twentieth && CurrentYear > 0 && CurrentYear < 1940) era = Eras.Victorian;
        if (era >= Eras.Twentieth || era < 2) return null;
        switch (kind)
        {
            case Tool.School: case Tool.HighSchool: return era == 2 ? GrammarSchool() : era == 3 ? CharitySchool() : BoardSchool(kind == Tool.HighSchool);
            case Tool.Police: return era <= 3 ? LockUp() : PoliceStation();
            case Tool.Fire: return era == 3 ? EngineHouse() : era == 4 ? FireStation() : null;
            case Tool.Water: return era == 3 ? Waterworks() : era == 4 ? WaterTower() : null;
            case Tool.Library: return era == 3 ? SubscriptionLibrary() : era == 4 ? FreeLibrary() : null;
            case Tool.Pump: return era >= 3 ? PumpHouse(era) : null;
            case Tool.Power: return era == 4 ? GeneratingStation() : null;
            case Tool.Sewage: return era == 4 ? PumpingStation() : null;
            case Tool.Health: return era == 4 ? CottageHospital() : null;
        }
        return null;
    }

    static readonly Vector3 SF = Vector3.forward, SR = Vector3.right, SB = Vector3.back, SL = Vector3.left;

    /// <summary>A plain brick (or other) body with a plinth.</summary>
    static void Body(Builder b, float x0, float x1, float z0, float z1, float h, int part)
    {
        b.Box(new Vector3(x0, -1.5f, z0), new Vector3(x1, h, z1), part, -1);
        b.Box(new Vector3(x0 - 0.05f, -1.5f, z0 - 0.05f), new Vector3(x1 + 0.05f, 0.45f, z1 + 0.05f), 2, 2);
    }

    /// <summary>A tall round chimney in narrowing stages, from a square base.</summary>
    static void RoundChimney(Builder b, float x, float z, float height, float rad)
    {
        b.Box(new Vector3(x - rad - 0.25f, -1.5f, z - rad - 0.25f), new Vector3(x + rad + 0.25f, 2.6f, z + rad + 0.25f), 0, 2);
        float y = 2.6f, step = (height - 2.6f) / 4f;
        for (int k = 0; k < 4; k++) { b.Cyl(new Vector3(x, 0f, z), rad - k * 0.1f, y, y + step, 12, 0, 0); y += step; }
        b.Cyl(new Vector3(x, 0f, z), rad - 0.2f, y, y + 0.45f, 12, 2, 2);
    }

    static GameObject ServiceFinish(string name, Builder b, Material wall, Color wallC, Color roofC, Color doorC, Color extraC)
    {
        EarlyInit(); VicInit();
        var go = MakeLod(name, b, new[] { wall, ownSlate, geoAshlar, ownGlass, ownFrame, viStock, ownAccent, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer far);
        SetPart(mr, 0, wallC); SetPart(mr, 1, roofC); SetPart(mr, 2, new Color(1.02f, 1.02f, 1.04f)); SetPart(mr, 3, new Color(0.24f, 0.28f, 0.33f));
        SetPart(mr, 4, new Color(0.88f, 0.88f, 0.85f)); SetPart(mr, 5, new Color(1.35f, 1.22f, 0.88f)); SetPart(mr, 6, doorC); SetPart(mr, 7, extraC); SetPart(mr, 8, new Color(0.08f, 0.08f, 0.09f));
        CopyColours(mr, far);
        return go;
    }

    static readonly Color VBrick = new Color(1.32f, 1.12f, 1.0f), VSlate = new Color(1.3f, 1.36f, 1.5f), Tile = new Color(0.74f, 0.73f, 0.74f);

    // ---------------- Tudor ----------------

    static GameObject GrammarSchool()
    {
        EarlyInit();
        var b = new Builder();
        // one long schoolroom of brick with stone-mullioned windows, a porch and a bellcote; the master's house at one end
        Body(b, -7f, 4f, -3.4f, 3.4f, 4.8f, 5);
        Body(b, 4f, 7.5f, -3.8f, 3.8f, 6.2f, 5);
        b.Gable(new Vector3(-7f, -1.5f, -3.4f), new Vector3(4f, 4.8f, 3.4f), 3.2f, 0.3f);
        RoofZ(b, 1.75f, -3.8f, 3.8f, 6.2f, 2.6f, 0.25f, 5);
        foreach (float x in new[] { -5.2f, -2.4f, 0.4f, 2.8f })
            foreach (var sz in new[] { 1f, -1f }) Leaded(b, new Vector3(x - 1.5f + 1.5f, 2.4f, sz * 3.4f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.75f, 0.85f);
        Leaded(b, new Vector3(5.75f, 2.0f, 3.8f), SF, SR, 0.6f, 0.55f); Leaded(b, new Vector3(5.75f, 4.6f, 3.8f), SF, SR, 0.55f, 0.5f);
        b.Box(new Vector3(-6.2f, -1.5f, 3.4f), new Vector3(-4.2f, 3.3f, 5.0f), 5, -1);
        RoofZ(b, 1.0f, 3.4f, 5.0f, 3.3f, 1.3f, 0.15f, 5);
        PlankDoor(b, new Vector3(-5.2f, 0f, 5.0f), SF, SR, 0f, 1.0f, 0.42f);
        b.Box(new Vector3(-7.3f, 7.0f, -0.6f), new Vector3(-6.7f, 8.6f, 0.6f), 2, 2);                       // bellcote on the end gable
        b.Gable(new Vector3(-7.4f, 8.6f, -0.7f), new Vector3(-6.6f, 8.6f, 0.7f), 0.6f, 0.05f);
        BrickStack(b, 6.5f, 0f, 5f, 10.2f, 2);
        var go = MakeLod("Grammar school", b, new[] { eaBrick, eaTile, geoAshlar, ownGlass, eaOak, eaBrick, eaOak, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer far);
        SetPart(mr, 1, Tile); SetPart(mr, 2, new Color(1.02f, 1.0f, 0.95f)); SetPart(mr, 3, new Color(0.2f, 0.22f, 0.26f)); SetPart(mr, 4, new Color(1.3f, 1.22f, 1.12f));
        SetPart(mr, 5, new Color(1.3f, 1.12f, 1.02f)); SetPart(mr, 6, new Color(1.1f, 1.0f, 0.92f)); SetPart(mr, 8, new Color(0.08f, 0.07f, 0.06f));
        CopyColours(mr, far);
        return go;
    }

    static GameObject LockUp()
    {
        EarlyInit();
        var b = new Builder();
        // a small round stone lock-up with a domed (beehive) roof and a stout door: "the blind house"
        b.Cyl(Vector3.zero, 1.7f, -1.5f, 2.8f, 16, 0, -1);
        b.Cyl(Vector3.zero, 1.85f, 2.8f, 3.05f, 16, 2, -1);
        for (int k = 0; k < 4; k++)
        {
            float y0 = 3.05f + k * 0.42f, r0 = 1.8f * Mathf.Cos(k * 0.36f), r1 = 1.8f * Mathf.Cos((k + 1) * 0.36f);
            b.Cyl(Vector3.zero, (r0 + r1) * 0.5f, y0, y0 + 0.42f, 16, 0, 0);
        }
        Cone(b, Vector3.zero, 0.9f, 4.7f, 0.7f, 16, 0);
        b.Box(new Vector3(-0.12f, 5.3f, -0.12f), new Vector3(0.12f, 5.7f, 0.12f), 2, 2);                  // finial
        SlabBox(b, new Vector3(0f, 0.95f, 1.7f), SF, SR, 0.42f, 0.95f, 0.02f, 0.12f, 6);
        SlabBox(b, new Vector3(0f, 2.05f, 1.7f), SF, SR, 0.55f, 0.12f, 0f, 0.14f, 2);
        var go = MakeLod("Lock-up", b, new[] { eaRubble, ownSlate, geoAshlar, ownGlass, eaOak, eaBrick, eaOak, ownAccent, ownGlassDark }, out MeshRenderer mr, out MeshRenderer far);
        SetPart(mr, 0, new Color(1.15f, 1.1f, 1.02f)); SetPart(mr, 2, new Color(1.02f, 1.0f, 0.95f)); SetPart(mr, 6, new Color(0.9f, 0.8f, 0.7f));
        CopyColours(mr, far);
        return go;
    }

    // ---------------- Georgian ----------------

    static GameObject EngineHouse()
    {
        var b = new Builder();
        // the parish fire engine's house: a small brick building with wide double doors and a painted board
        Body(b, -3.5f, 3.5f, -2.8f, 2.8f, 3.8f, 0);
        TerraceRoof(b, 3.5f, -2.8f, 2.8f, 3.8f, 2.0f, 0.25f, 0);
        SlabBox(b, new Vector3(0f, 1.45f, 2.8f), SF, SR, 1.35f, 1.45f, -0.02f, 0.05f, 6);
        SlabBox(b, new Vector3(0f, 1.45f, 2.8f), SF, SR, 0.03f, 1.45f, 0.05f, 0.08f, 4);
        HalfDisc(b, new Vector3(0f, 2.9f, 2.8f), SF, SR, 1.45f, 0.02f, 2, 10);
        SlabBox(b, new Vector3(0f, 3.25f, 2.81f), SF, SR, 1.2f, 0.18f, 0.02f, 0.05f, 7);
        var go = ServiceFinish("Fire-engine house", b, geoBrick, new Color(1.4f, 1.3f, 1.24f), VSlate, new Color(0.45f, 0.08f, 0.07f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "FIRE ENGINE", new Vector3(0f, 3.25f, 2.88f), 2.2f, 0.3f, new Color(0.12f, 0.12f, 0.13f), new Color(1f, 0.85f, 0.4f), 0f, false);
        return go;
    }

    static GameObject Waterworks()
    {
        var r = new System.Random(5);
        var b = new Builder();
        // a beam-engine house (tall, round-arched windows), its square brick chimney, and a raised cistern on piers
        Body(b, -6f, 1f, -3.5f, 3.5f, 8.5f, 0);
        b.Gable(new Vector3(-6f, -1.5f, -3.5f), new Vector3(1f, 8.5f, 3.5f), 2.4f, 0.25f);
        foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -4.5f, -2.5f, -0.5f }) RoundWindow(b, new Vector3(x, 3.6f, sz * 3.5f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.45f, 1.6f);
        Stack(b, -5.2f, -2.6f, 0f, 16f, 0.6f, 0.6f, 0);
        foreach (float x in new[] { 3f, 7f }) foreach (float z in new[] { -2.5f, 2.5f }) b.Box(new Vector3(x - 0.4f, -1.5f, z - 0.4f), new Vector3(x + 0.4f, 4.5f, z + 0.4f), 0, 2);
        b.Box(new Vector3(2.3f, 4.5f, -3.2f), new Vector3(7.7f, 6.4f, 3.2f), 7, 7);                         // iron cistern
        for (float x = 2.6f; x < 7.6f; x += 1.0f) b.Box(new Vector3(x - 0.04f, 4.5f, 3.2f), new Vector3(x + 0.04f, 6.4f, 3.26f), 2, 2);
        return ServiceFinish("Waterworks", b, geoBrick, new Color(1.4f, 1.3f, 1.24f), VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.2f, 0.22f, 0.24f));
    }

    static GameObject CharitySchool()
    {
        var r = new System.Random(9);
        var b = new Builder();
        // a two-storey brick charity school: symmetrical, a central door under a niche with a figure, a cupola
        Body(b, -6.5f, 6.5f, -4f, 4f, 7.2f, 0);
        b.Box(new Vector3(-6.7f, 6.9f, -4.2f), new Vector3(6.7f, 7.2f, 4.2f), 2, 2);
        Hip(b, -6.5f, 6.5f, -4f, 4f, 7.2f, 2.4f, 0.3f);
        foreach (var sz in new[] { 1f, -1f })
            foreach (float x in new[] { -4.6f, -2.3f, 2.3f, 4.6f })
            {
                Sash(b, r, new Vector3(x, 1.8f, sz * 4f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.5f, 0.9f, true, false);
                Sash(b, r, new Vector3(x, 5.0f, sz * 4f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.5f, 0.9f, true, false);
            }
        GDoor(b, new Vector3(0f, 0f, 4f), SF, SR, 0f, 2);
        SlabBox(b, new Vector3(0f, 5.0f, 4f), SF, SR, 0.5f, 0.9f, 0f, 0.02f, 2);                          // niche
        b.Cyl(new Vector3(0f, 0f, 4.12f), 0.22f, 4.3f, 5.6f, 8, 7, 7);                                        // the charity child in the niche
        b.Box(new Vector3(-1f, 9.4f, -1f), new Vector3(1f, 10.4f, 1f), 4, 4);
        Cone(b, Vector3.zero, 1.15f, 10.4f, 1.3f, 8, 1, Mathf.PI / 8f);
        return ServiceFinish("Charity school", b, geoBrick, new Color(1.4f, 1.3f, 1.24f), VSlate, new Color(0.1f, 0.12f, 0.22f), new Color(0.18f, 0.3f, 0.55f));
    }

    static GameObject SubscriptionLibrary()
    {
        var b = new Builder();
        // a small classical stone library: a pediment over the door, tall round-headed windows, a parapet
        Body(b, -5.5f, 5.5f, -4f, 4f, 6.5f, 2);
        b.Box(new Vector3(-5.7f, 6.5f, -4.2f), new Vector3(5.7f, 7.3f, 4.2f), 2, 2);
        TerraceRoof(b, 5.4f, -3.8f, 3.8f, 7.1f, 1.4f, 0f, 2);
        foreach (float x in new[] { -3.6f, 3.6f }) RoundWindow(b, new Vector3(x, 2.4f, 4f), SF, SR, 0.6f, 1.6f);
        foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -3.6f, 0f, 3.6f }) if (sz < 0) RoundWindow(b, new Vector3(x, 2.4f, -4f), SB, SL, 0.6f, 1.6f);
        GDoor(b, new Vector3(0f, 0f, 4f), SF, SR, 0f, 3);
        Prism(b, new Vector3(0f, 7.3f, 4.2f), SF, SR, 2.6f, 1.2f, -0.4f, 0.02f, 2);
        var go = ServiceFinish("Subscription library", b, geoAshlar, new Color(1.02f, 1.0f, 0.96f), VSlate, new Color(0.1f, 0.12f, 0.13f), new Color(0.2f, 0.2f, 0.22f));
        Sign(go, "LIBRARY", new Vector3(0f, 6.85f, 4.25f), 3f, 0.4f, Color.white, new Color(0.2f, 0.2f, 0.22f), 0f, false);
        return go;
    }

    static GameObject PumpHouse(int era)
    {
        var b = new Builder();
        Body(b, -3.5f, 3.5f, -3f, 3f, 3.6f, 0);
        TerraceRoof(b, 3.5f, -3f, 3f, 3.6f, 1.8f, 0.25f, 0);
        SlabBox(b, new Vector3(-1.4f, 1.1f, 3f), SF, SR, 0.5f, 1.1f, -0.02f, 0.05f, 6);
        RoundWindow(b, new Vector3(1.4f, 1.6f, 3f), SF, SR, 0.45f, 0.6f);
        if (era >= 4) RoundChimney(b, 2.6f, -2.2f, 11f, 0.45f);
        else Stack(b, 2.6f, -2.2f, 0f, 8f, 0.4f, 0.4f, 0);
        return ServiceFinish("Pump house", b, era >= 4 ? viBrick : geoBrick, era >= 4 ? VBrick : new Color(1.4f, 1.3f, 1.24f), VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.12f, 0.12f, 0.13f));
    }

    // ---------------- Victorian ----------------

    static GameObject GeneratingStation()
    {
        var r = new System.Random(3);
        var b = new Builder();
        // the engine hall: tall round-arched windows, a roof lantern; a boiler house and a tall round chimney
        Body(b, -8f, 2.5f, -5.5f, 5.5f, 9f, 0);
        b.Gable(new Vector3(-8f, -1.5f, -5.5f), new Vector3(2.5f, 9f, 5.5f), 3.2f, 0.3f);
        foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -6.2f, -3.4f, -0.6f })
            {
                RoundWindow(b, new Vector3(x, 3.8f, sz * 5.5f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.75f, 2.4f);
                for (float y = 1.5f; y < 7f; y += 0.9f) SlabBox(b, new Vector3(x, y, sz * 5.5f + sz * 0.04f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.75f, 0.015f, 0f, 0.03f, 4);
            }
        for (float y = 1.0f; y < 9f; y += 1.6f) SlabBox(b, new Vector3(-2.75f, y, 5.5f), SF, SR, 5.25f, 0.06f, 0f, 0.03f, 5);   // yellow bands
        b.Box(new Vector3(-6.5f, 12.2f, -0.8f), new Vector3(1f, 12.9f, 0.8f), 3, 1);                            // roof lantern
        Body(b, 2.5f, 7.5f, -5f, 2f, 5.5f, 0);
        b.Gable(new Vector3(2.5f, -1.5f, -5f), new Vector3(7.5f, 5.5f, 2f), 1.6f, 0.2f);
        RoundChimney(b, 5.5f, 3.6f, 26f, 1.05f);
        var go = ServiceFinish("Generating station", b, viBrick, VBrick, VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "ELECTRIC LIGHT CO.", new Vector3(-2.75f, 8.3f, 5.58f), 6f, 0.45f, new Color(0.12f, 0.12f, 0.13f), new Color(1f, 0.9f, 0.6f), 0f, false);
        return go;
    }

    static GameObject WaterTower()
    {
        var r = new System.Random(11);
        var b = new Builder();
        // a tall brick tower in stages with arched openings and yellow-brick bands, an iron tank, a pyramid cap
        float w = 3.2f, h = 20f;
        b.Box(new Vector3(-w, -1.5f, -w), new Vector3(w, h, w), 0, -1);
        foreach (float y in new[] { 0.45f, 6.5f, 13f }) b.Box(new Vector3(-w - 0.1f, y - 0.2f, -w - 0.1f), new Vector3(w + 0.1f, y + 0.15f, w + 0.1f), 2, 2);
        foreach (var face in new[] { (SF, SR, SF * w), (SR, SB, SR * w), (SB, SL, SB * w), (SL, SF, SL * w) })
        {
            foreach (float x in new[] { -1.4f, 1.4f }) RoundWindow(b, face.Item3 + face.Item2 * x + Vector3.up * 9f, face.Item1, face.Item2, 0.4f, 1.8f);
            RoundWindow(b, face.Item3 + Vector3.up * 15.5f, face.Item1, face.Item2, 0.5f, 1.6f);
            for (float y = 2.2f; y < h; y += 3.3f) SlabBox(b, face.Item3 + Vector3.up * y, face.Item1, face.Item2, w, 0.07f, 0f, 0.03f, 5);
        }
        SlabBox(b, SF * w + Vector3.up * 1.1f, SF, SR, 0.55f, 1.1f, 0.02f, 0.05f, 6);
        b.Box(new Vector3(-w - 0.5f, h, -w - 0.5f), new Vector3(w + 0.5f, h + 3.2f, w + 0.5f), 7, 7);          // the tank
        for (float x = -w; x <= w; x += 1.1f)
            foreach (var sz in new[] { -1f, 1f }) b.Box(new Vector3(x - 0.05f, h, sz * (w + 0.5f) - 0.04f), new Vector3(x + 0.05f, h + 3.2f, sz * (w + 0.5f) + 0.04f), 2, 2);
        b.Box(new Vector3(-w - 0.7f, h + 3.2f, -w - 0.7f), new Vector3(w + 0.7f, h + 3.5f, w + 0.7f), 2, 2);
        Cone(b, Vector3.zero, (w + 0.7f) * 1.414f, h + 3.5f, 3.2f, 4, 1, Mathf.PI / 4f);
        return ServiceFinish("Water tower", b, viBrick, VBrick, VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.22f, 0.24f, 0.26f));
    }

    static GameObject PumpingStation()
    {
        var r = new System.Random(13);
        var b = new Builder();
        // an ornate engine house of polychrome brick: tall arched windows, a hipped slate roof with a lantern, twin chimneys
        Body(b, -7f, 7f, -4.5f, 4.5f, 9.5f, 0);
        for (float y = 1.0f; y < 9.5f; y += 1.2f) b.Box(new Vector3(-7.02f, y, -4.52f), new Vector3(7.02f, y + 0.12f, 4.52f), 5, 5);
        foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f }) RoundWindow(b, new Vector3(x, 4.2f, sz * 4.5f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.7f, 2.6f);
        b.Box(new Vector3(-7.2f, 9.3f, -4.7f), new Vector3(7.2f, 9.7f, 4.7f), 2, 2);
        Hip(b, -7.2f, 7.2f, -4.7f, 4.7f, 9.7f, 3.4f, 0.2f);
        b.Box(new Vector3(-2f, 12.6f, -1f), new Vector3(2f, 13.8f, 1f), 3, -1);
        Hip(b, -2.3f, 2.3f, -1.3f, 1.3f, 13.8f, 0.8f, 0.1f);
        SlabBox(b, new Vector3(0f, 1.5f, 4.5f), SF, SR, 0.9f, 1.5f, 0.02f, 0.05f, 6);
        HalfDisc(b, new Vector3(0f, 3.0f, 4.5f), SF, SR, 0.9f, 0.05f, 3, 10);
        foreach (float x in new[] { -5.5f, 5.5f }) RoundChimney(b, x, -5.8f, 22f, 0.75f);
        return ServiceFinish("Pumping station", b, viBrick, VBrick, VSlate, new Color(0.35f, 0.08f, 0.1f), new Color(0.12f, 0.12f, 0.13f));
    }

    static GameObject CottageHospital()
    {
        var r = new System.Random(17);
        var b = new Builder();
        // a cottage hospital: brick ground floor, tile-hung and half-timbered gables, a verandah for the patients
        Body(b, -7.5f, 7.5f, -4f, 4f, 6f, 0);
        TerraceRoof(b, 7.5f, -4f, 4f, 6f, 3.2f, 0.35f, 0);
        foreach (float x in new[] { -4.5f, 4.5f })
        {
            b.Box(new Vector3(x - 1.8f, -1.5f, 4f), new Vector3(x + 1.8f, 6f, 5.6f), 0, -1);
            RoofZ(b, 1.8f, 4f, 5.6f, 6f, 2.4f, 0.25f, 4);
            Frame(b, new Vector3(x, 3.4f, 5.6f), SF, SR, 1.8f, 2.6f, 0.45f, true, false);
            VicSash(b, r, new Vector3(x, 1.6f, 5.6f), SF, SR, 0.8f, 0.75f, true, 5, false);
            VicSash(b, r, new Vector3(x, 4.6f, 5.6f), SF, SR, 0.6f, 0.6f, false, 5, false);
        }
        b.Box(new Vector3(-2.7f, 2.9f, 4f), new Vector3(2.7f, 3.05f, 6.2f), 1, 1);                             // verandah roof
        for (float x = -2.5f; x <= 2.6f; x += 1.25f) b.Box(new Vector3(x - 0.06f, 0f, 6.05f), new Vector3(x + 0.06f, 2.9f, 6.17f), 4, 4);
        VicDoor(b, new Vector3(0f, 0f, 4f), SF, SR, 0f, true);
        foreach (float x in new[] { -1.6f, 1.6f }) VicSash(b, r, new Vector3(x, 1.5f, 4f), SF, SR, 0.5f, 0.8f, true, 5, false);
        Stack(b, 0f, -0.5f, 6f, 10.2f, 0.4f, 0.5f, 3);
        var go = ServiceFinish("Cottage hospital", b, viBrick, VBrick, new Color(0.74f, 0.73f, 0.74f) * 1.6f, new Color(0.1f, 0.18f, 0.13f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "COTTAGE HOSPITAL", new Vector3(0f, 3.3f, 6.25f), 4.6f, 0.36f, new Color(0.95f, 0.93f, 0.88f), new Color(0.25f, 0.15f, 0.1f), 0f, false);
        return go;
    }

    static GameObject BoardSchool(bool large)
    {
        var r = new System.Random(19);
        var b = new Builder();
        // a board school: tall brick block, very tall windows under steep gables, a bell flèche, separate BOYS and GIRLS doors
        float h = large ? 10f : 7.5f;
        Body(b, -7.5f, 7.5f, -4.5f, 4.5f, h, 0);
        TerraceRoof(b, 7.5f, -4.5f, 4.5f, h, 3.6f, 0.3f, 0);
        foreach (float x in new[] { -4.2f, 0f, 4.2f })
        {
            b.Box(new Vector3(x - 1.6f, h - 0.1f, 3.3f), new Vector3(x + 1.6f, h + 1.4f, 4.5f), 0, -1);         // gabled dormer bay
            Prism(b, new Vector3(x, h + 1.4f, 4.5f), SF, SR, 1.6f, 1.9f, -1.3f, 0.02f, 0);
            b.Quad(new Vector3(x - 1.8f, h + 1.25f, 4.7f), new Vector3(x, h + 3.35f, 4.7f), new Vector3(x, h + 3.35f, 3.1f), new Vector3(x - 1.8f, h + 1.25f, 3.1f), new Vector3(-1f, 1f, 0f), 1);
            b.Quad(new Vector3(x + 1.8f, h + 1.25f, 3.1f), new Vector3(x, h + 3.35f, 3.1f), new Vector3(x, h + 3.35f, 4.7f), new Vector3(x + 1.8f, h + 1.25f, 4.7f), new Vector3(1f, 1f, 0f), 1);
            VicSash(b, r, new Vector3(x, h * 0.42f, 4.5f), SF, SR, 1.1f, h * 0.3f, true, 5, false);
            if (large) VicSash(b, r, new Vector3(x, h * 0.85f, 4.5f), SF, SR, 0.9f, 1.1f, true, 5, false);
            for (float y = 1.2f; y < h; y += 1.6f) SlabBox(b, new Vector3(x, y, 4.5f), SF, SR, 1.6f, 0.06f, 0f, 0.02f, 5);
        }
        foreach (int s in new[] { -1, 1 })
        {
            b.Box(new Vector3(s * 7.5f - (s > 0 ? 1.8f : 0f), -1.5f, 4.5f), new Vector3(s * 7.5f + (s < 0 ? 1.8f : 0f), 3.4f, 6.0f), 0, -1);
            RoofZ(b, 0.9f, 4.5f, 6.0f, 3.4f, 1.2f, 0.15f, 0);
            VicDoor(b, new Vector3(s * 6.6f, 0f, 6.0f), SF, SR, 0f, true);
        }
        b.Box(new Vector3(-0.5f, h + 3.4f, -0.5f), new Vector3(0.5f, h + 4.6f, 0.5f), 4, 4);                    // bell flèche
        Cone(b, Vector3.zero, 0.75f, h + 4.6f, 2.4f, 4, 1, Mathf.PI / 4f);
        var go = ServiceFinish(large ? "Higher grade school" : "Board school", b, viBrick, VBrick, VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "BOYS", new Vector3(-6.6f, 2.95f, 6.05f), 1.2f, 0.3f, Color.white, new Color(0.25f, 0.2f, 0.18f), 0f, false);
        Sign(go, "GIRLS", new Vector3(6.6f, 2.95f, 6.05f), 1.2f, 0.3f, Color.white, new Color(0.25f, 0.2f, 0.18f), 0f, false);
        return go;
    }

    static GameObject PoliceStation()
    {
        var r = new System.Random(23);
        var b = new Builder();
        // a two-storey brick police station: stone dressings, POLICE carved over the door, the blue lamp
        Body(b, -6.5f, 6.5f, -4.5f, 4.5f, 7f, 0);
        b.Box(new Vector3(-6.7f, 6.7f, -4.7f), new Vector3(6.7f, 7.1f, 4.7f), 2, 2);
        Hip(b, -6.5f, 6.5f, -4.5f, 4.5f, 7.1f, 2.6f, 0.3f);
        foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -4.4f, -2.2f, 2.2f, 4.4f })
            {
                VicSash(b, r, new Vector3(x, 1.7f, sz * 4.5f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.48f, 0.85f, true, 2, false);
                VicSash(b, r, new Vector3(x, 5.0f, sz * 4.5f), sz > 0 ? SF : SB, sz > 0 ? SR : SL, 0.48f, 0.8f, true, 2, false);
            }
        VicDoor(b, new Vector3(0f, 0f, 4.5f), SF, SR, 0f, false);
        SlabBox(b, new Vector3(0f, 3.4f, 4.5f), SF, SR, 1.3f, 0.25f, 0f, 0.05f, 2);
        b.Box(new Vector3(-0.05f, 2.95f, 4.5f), new Vector3(0.05f, 3.05f, 5.2f), 7, 7);
        b.Box(new Vector3(-0.18f, 2.55f, 5.05f), new Vector3(0.18f, 3.0f, 5.4f), 3, 7);                         // the blue lamp
        foreach (int s in new[] { -1, 1 }) Stack(b, s * 4.5f, 0f, 7f, 11.3f, 0.35f, 0.5f, 2);
        var go = ServiceFinish("Police station", b, viBrick, VBrick, VSlate, new Color(0.08f, 0.1f, 0.2f), new Color(0.15f, 0.25f, 0.7f));
        Sign(go, "POLICE", new Vector3(0f, 3.4f, 4.58f), 2.2f, 0.4f, Color.white, new Color(0.2f, 0.2f, 0.22f), 0f, false);
        return go;
    }

    static GameObject FireStation()
    {
        var r = new System.Random(29);
        var b = new Builder();
        // a brick fire station: two round-arched appliance doors, the firemen's rooms above, a drill tower for the hoses
        Body(b, -7.5f, 4.5f, -5f, 5f, 7.5f, 0);
        b.Gable(new Vector3(-7.5f, -1.5f, -5f), new Vector3(4.5f, 7.5f, 5f), 2.6f, 0.3f);
        foreach (float x in new[] { -4.6f, -0.4f })
        {
            SlabBox(b, new Vector3(x, 1.6f, 5f), SF, SR, 1.5f, 1.6f, -0.02f, 0.05f, 6);
            HalfDisc(b, new Vector3(x, 3.2f, 5f), SF, SR, 1.5f, 0.05f, 6, 10);
            HalfDisc(b, new Vector3(x, 3.2f, 5f), SF, SR, 1.75f, 0.02f, 5, 10);
            for (int k = -1; k <= 1; k += 2) SlabBox(b, new Vector3(x + k * 0.75f, 2.2f, 5f), SF, SR, 0.02f, 2.0f, 0.05f, 0.08f, 4);
        }
        foreach (float x in new[] { -5.4f, -2.5f, 0.4f, 3.0f }) VicSash(b, r, new Vector3(x, 5.6f, 5f), SF, SR, 0.5f, 0.8f, true, 5, false);
        b.Box(new Vector3(4.5f, -1.5f, -4f), new Vector3(7.5f, 15f, -1f), 0, -1);                                // drill tower
        b.Box(new Vector3(4.35f, 15f, -4.15f), new Vector3(7.65f, 15.4f, -0.85f), 2, 2);
        Cone(b, new Vector3(6f, 0f, -2.5f), 2.25f, 15.4f, 1.8f, 4, 1, Mathf.PI / 4f);
        for (float y = 3f; y < 14f; y += 3.2f) RoundWindow(b, new Vector3(6f, y, -1f), SF, SR, 0.35f, 0.55f);
        var go = ServiceFinish("Fire station", b, viBrick, VBrick, VSlate, new Color(0.5f, 0.06f, 0.05f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "FIRE STATION", new Vector3(-2.5f, 4.2f, 5.07f), 4.5f, 0.4f, new Color(0.95f, 0.93f, 0.88f), new Color(0.45f, 0.06f, 0.05f), 0f, false);
        return go;
    }

    static GameObject FreeLibrary()
    {
        var r = new System.Random(31);
        var b = new Builder();
        // a free library: red brick and buff terracotta, a big arched reading-room window, a corner turret
        Body(b, -6.5f, 6.5f, -4.5f, 4.5f, 8f, 0);
        for (float y = 1.0f; y < 8f; y += 1.4f) b.Box(new Vector3(-6.52f, y, -4.52f), new Vector3(6.52f, y + 0.14f, 4.52f), 5, 5);
        TerraceRoof(b, 6.5f, -4.5f, 4.5f, 8f, 3.4f, 0.3f, 0);
        RoundWindow(b, new Vector3(-1.8f, 3.2f, 4.5f), SF, SR, 1.5f, 2.6f);
        for (int k = -1; k <= 1; k++) SlabBox(b, new Vector3(-1.8f + k * 0.75f, 3.2f, 4.53f), SF, SR, 0.03f, 2.6f, 0f, 0.05f, 2);
        VicDoor(b, new Vector3(3.2f, 0f, 4.5f), SF, SR, 0f, true);
        VicSash(b, r, new Vector3(3.2f, 5.6f, 4.5f), SF, SR, 0.55f, 0.9f, true, 5, false);
        b.Cyl(new Vector3(6.5f, 0f, 4.5f), 1.3f, -1.5f, 10.5f, 10, 0, -1);                                      // corner turret
        Cone(b, new Vector3(6.5f, 0f, 4.5f), 1.5f, 10.5f, 3.2f, 10, 1);
        var go = ServiceFinish("Free library", b, viBrick, VBrick, VSlate, new Color(0.1f, 0.18f, 0.13f), new Color(0.12f, 0.12f, 0.13f));
        Sign(go, "FREE LIBRARY", new Vector3(-1.8f, 6.9f, 4.58f), 4f, 0.4f, new Color(1.0f, 0.9f, 0.7f), new Color(0.35f, 0.15f, 0.1f), 0f, false);
        return go;
    }
}
