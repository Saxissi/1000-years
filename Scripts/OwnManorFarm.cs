using UnityEngine;

/// <summary>
/// The manor house and the farmland of each era (docs/research/08_MANOR_FARMS.md).
/// Manor: Norman, a stone first-floor hall over a vaulted undercroft with an outside stair (after Boothby Pagnell,
/// c.1180-1200); medieval, a stone open hall with a two-storey solar cross-wing; Tudor, a brick E-plan house with
/// gabled wings, a porch and clustered chimneys; Georgian and later, a Palladian house with a pedimented centre.
/// Farmland: medieval open-field strips ploughed into ridge and furrow (no hedges); Tudor sheep pasture behind new
/// hedges on some fields; Georgian and Victorian enclosed fields in hawthorn hedgerows growing a four-course
/// rotation, with haystacks; from 1901 the original modern fields.
/// </summary>
public static partial class BuildingFactory
{
    // ---------------- the manor house ----------------

    static GameObject ManorHouse(int era)
    {
        EarlyInit();
        var b = new Builder();
        const float below = -1.5f;
        Vector3 F = Vector3.forward, Rt = Vector3.right, Bk = Vector3.back, Lt = Vector3.left;
        var r = new System.Random(37);
        era = Mathf.Min(era, 3);

        if (era == 0)
        {
            // Norman: a two-storey stone block, a vaulted undercroft lit by slits, a first-floor hall and solar with
            // paired round-headed windows, reached by an outside stair to a round-headed door
            float W = 7f, D = 3.8f, uh = 3.0f, h = 6.6f;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 0, -1);
            b.Box(new Vector3(-W - 0.1f, uh - 0.1f, -D - 0.1f), new Vector3(W + 0.1f, uh + 0.12f, D + 0.1f), 2, 2);
            b.Gable(new Vector3(-W, below, -D), new Vector3(W, h, D), 3.8f, 0.3f);
            foreach (var sz in new[] { 1f, -1f })
            {
                Vector3 n = sz > 0 ? F : Bk, t = sz > 0 ? Rt : Lt;
                for (float x = -5f; x <= 5.1f; x += 3.4f)
                {
                    SlabBox(b, new Vector3(x, 1.5f, sz * D), n, t, 0.09f, 0.55f, 0f, 0.03f, 8);        // undercroft slits
                    if (sz > 0 && x > 1f) continue;                                                   // the stair is here
                    foreach (int k in new[] { -1, 1 }) RoundWindow(b, new Vector3(x + k * 0.42f, uh + 1.7f, sz * D), n, t, 0.24f, 0.55f);
                }
                foreach (float x in new[] { -W, W }) b.Box(new Vector3(x - 0.35f, below, sz * D - 0.25f), new Vector3(x + 0.35f, h, sz * D + 0.25f), 0, 2);   // flat clasping buttresses
            }
            // the outside stair, climbing along the front to the hall door
            for (int s = 0; s < 10; s++)
                b.Box(new Vector3(1.4f + s * 0.4f, -0.2f, D), new Vector3(W - 0.2f, 0.3f + s * 0.3f, D + 1.3f), 0, 2);
            b.Box(new Vector3(W - 1.8f, 0f, D), new Vector3(W - 0.2f, uh, D + 1.3f), 0, 2);
            HalfDisc(b, new Vector3(W - 1.0f, uh + 2.1f, D + 1.3f), F, Rt, 0.6f, 0.02f, 2, 10);
            SlabBox(b, new Vector3(W - 1.0f, uh + 1.05f, D), F, Rt, 0.5f, 1.05f, -0.01f, 0.06f, 6);
            HalfDisc(b, new Vector3(W - 1.0f, uh + 2.1f, D), F, Rt, 0.5f, 0.06f, 6, 10);
            b.Cyl(new Vector3(-W + 1.2f, 0f, -0.8f), 0.45f, h + 1.0f, h + 3.3f, 10, 0, 2);                       // round chimney shaft
            return CivicFinish("Norman manor house", b, eaRubble, ownSlate, new Color(1.12f, 1.08f, 1.02f), new Color(1.25f, 1.18f, 1.08f), new Color(1.02f, 1.0f, 0.95f), new Color(1.2f, 1.1f, 1.0f), new Color(0.9f, 0.82f, 0.74f), new Color(0.6f, 0.62f, 0.65f));
        }
        if (era == 1)
        {
            // medieval: a stone hall open to the roof (tall windows, a louvre), a two-storey solar cross-wing at one end
            Material wall = PbrOr("Sandstone", new Vector2(1.5f, 3f), eaRubble);
            b.Box(new Vector3(-7f, below, -3.6f), new Vector3(2f, 5.2f, 3.6f), 0, -1);
            b.Gable(new Vector3(-7f, below, -3.6f), new Vector3(2f, 5.2f, 3.6f), 4.0f, 0.3f);
            foreach (var sz in new[] { 1f, -1f }) foreach (float x in new[] { -4.8f, -1.8f })
                    Lancet(b, new Vector3(x, 2.3f, sz * 3.6f), sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.55f, 1.4f);
            Louvre(b, -2.5f, 9.1f);
            b.Box(new Vector3(2f, below, -4.6f), new Vector3(7f, 7.2f, 4.6f), 0, -1);                              // solar wing
            RoofZ(b, 2.5f, -4.6f, 4.6f, 7.2f, 3.6f, 0.3f, 0);
            for (int f = 0; f < 2; f++) Lancet(b, new Vector3(4.5f, 1.6f + f * 3.4f, 4.6f), F, Rt, 0.45f, 0.8f);
            b.Box(new Vector3(-6.4f, below, 3.6f), new Vector3(-4.6f, 3.4f, 5.2f), 0, -1);                         // porch
            RoofZ(b, 0.9f, 3.6f, 5.2f, 3.4f, 1.3f, 0.15f, 0);
            Lancet(b, new Vector3(-5.5f, 1.2f, 5.2f), F, Rt, 0.5f, 1.0f);
            SlabBox(b, new Vector3(-5.5f, 1.2f, 5.2f), F, Rt, 0.45f, 1.0f, 0.035f, 0.05f, 6);
            return CivicFinish("Manor house", b, wall, eaTile, new Color(1.08f, 1.05f, 1.0f), new Color(0.74f, 0.73f, 0.74f), new Color(1.02f, 1.0f, 0.95f), new Color(1.2f, 1.1f, 1.0f), new Color(0.9f, 0.82f, 0.74f), new Color(0.6f, 0.62f, 0.65f));
        }
        if (era == 2)
        {
            // Tudor: a brick E-plan house: a long range, gabled wings at each end, a gabled porch in the middle,
            // stone-mullioned windows and tall clustered chimneys
            float h = 6.4f;
            b.Box(new Vector3(-7.5f, below, -2.8f), new Vector3(7.5f, h, 2.8f), 5, -1);
            TerraceRoof(b, 7.5f, -2.8f, 2.8f, h, 3.0f, 0.3f, 5);
            foreach (float x in new[] { -6f, 6f })
            {
                b.Box(new Vector3(x - 1.6f, below, 2.8f), new Vector3(x + 1.6f, h, 5.2f), 5, -1);
                RoofZ(b, 1.6f, -2.8f, 5.2f, h, 2.6f, 0.2f, 5);
                for (int f = 0; f < 2; f++) Leaded(b, new Vector3(x, 1.6f + f * 3.1f, 5.2f), F, Rt, 0.9f, 0.6f);
            }
            b.Box(new Vector3(-1.2f, below, 2.8f), new Vector3(1.2f, h, 4.4f), 5, -1);                             // porch
            RoofZ(b, 1.2f, 2.8f, 4.4f, h, 2.0f, 0.15f, 5);
            SlabBox(b, new Vector3(0f, 1.15f, 4.4f), F, Rt, 0.55f, 1.15f, -0.01f, 0.06f, 6);
            Leaded(b, new Vector3(0f, 4.6f, 4.4f), F, Rt, 0.6f, 0.55f);
            foreach (float x in new[] { -3.2f, 3.2f }) for (int f = 0; f < 2; f++) Leaded(b, new Vector3(x, 1.6f + f * 3.1f, 2.8f), F, Rt, 1.0f, 0.6f);
            for (float y = 1.0f; y < h; y += 1.2f) SlabBox(b, new Vector3(0f, y, 2.8f), F, Rt, 7.5f, 0.03f, 0f, 0.01f, 2);   // stone courses
            foreach (float x in new[] { -3.2f, 3.2f }) BrickStack(b, x, -1.0f, h - 1f, h + 5.2f, 3);
            return CivicFinish("Tudor manor house", b, eaBrick, eaTile, new Color(1.3f, 1.12f, 1.02f), new Color(0.74f, 0.73f, 0.74f), new Color(1.02f, 1.0f, 0.95f), new Color(1.2f, 1.1f, 1.0f), new Color(0.9f, 0.82f, 0.74f), new Color(0.6f, 0.62f, 0.65f));
        }
        {
            // Georgian: a Palladian house: seven bays of brick with stone dressings, a pedimented centre on columns,
            // a hipped roof, and low linked wings
            float h = 8.2f, W = 6.4f, D = 4.2f;
            b.Box(new Vector3(-W, below, -D), new Vector3(W, h, D), 5, -1);
            b.Box(new Vector3(-W - 0.15f, h - 0.3f, -D - 0.15f), new Vector3(W + 0.15f, h + 0.1f, D + 0.15f), 2, 2);
            Hip(b, -W, W, -D, D, h + 0.1f, 2.6f, 0.2f);
            Quoins(b, W, D, h);
            for (int i = 0; i < 7; i++)
            {
                float x = -W + (i + 0.5f) * (2f * W / 7f);
                foreach (var sz in new[] { 1f, -1f })
                {
                    if (sz > 0 && i == 3) continue;
                    Sash(b, r, new Vector3(x, 1.8f, sz * D), sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.45f, 0.95f, true, false);
                    Sash(b, r, new Vector3(x, 5.6f, sz * D), sz > 0 ? F : Bk, sz > 0 ? Rt : Lt, 0.45f, 0.8f, true, false);
                }
            }
            b.Box(new Vector3(-2.2f, 0f, D), new Vector3(2.2f, 0.7f, D + 2.2f), 2, 2);
            foreach (float x in new[] { -1.6f, -0.55f, 0.55f, 1.6f }) b.Cyl(new Vector3(x, 0f, D + 1.7f), 0.24f, 0.7f, 6.4f, 10, 2, 2);
            b.Box(new Vector3(-2.1f, 6.4f, D), new Vector3(2.1f, 7.1f, D + 2.1f), 2, 2);
            Prism(b, new Vector3(0f, 7.1f, D + 2.1f), F, Rt, 2.2f, 1.2f, -2.1f, 0.03f, 2);
            GDoor(b, new Vector3(0f, 0.7f, D), F, Rt, 0f, 2);
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(new Vector3(s * W - (s > 0 ? 0f : 1.6f), below, -1.6f), new Vector3(s * W + (s > 0 ? 1.6f : 0f), 4.2f, 1.6f), 5, 2);   // link
                Stack(b, s * (W - 1.2f), 0f, h, h + 3.8f, 0.4f, 0.6f, 3);
            }
            return CivicFinish("Georgian manor house", b, geoBrick, ownSlate, new Color(1.4f, 1.3f, 1.24f), new Color(1.35f, 1.42f, 1.58f), new Color(1.02f, 1.04f, 1.08f), new Color(1.2f, 1.1f, 1.0f), new Color(0.1f, 0.12f, 0.13f), new Color(0.6f, 0.62f, 0.65f));
        }
    }

    // ---------------- farmland ----------------

    static GameObject EraFarm(int seed, int era)
    {
        Init();
        var r = new System.Random(seed * 13 + 5 + era * 101);
        var b = new Builder();
        const float S = 3.95f;
        b.Box(new Vector3(-S, -1.2f, -S), new Vector3(S, 0.06f, S), 0, 0);                                     // soil
        Color[] grains = { new Color(0.86f, 0.72f, 0.30f), new Color(0.92f, 0.82f, 0.48f), new Color(0.78f, 0.74f, 0.42f) };   // wheat, barley, oats
        Color green = new Color(0.38f, 0.58f, 0.24f), pasture = new Color(0.42f, 0.6f, 0.28f), fallow = new Color(0.48f, 0.5f, 0.3f);
        Color crop = grains[r.Next(grains.Length)];
        bool pastureField = (era == 2 && r.NextDouble() < 0.35) || (era >= 3 && r.NextDouble() < 0.25);
        bool hedges = era >= 3 || pastureField;

        if (era <= 2 && !pastureField)
        {
            // open-field strips ploughed into ridge and furrow: each strip a long low ridge; strips belong to different
            // households, so neighbouring strips carry different crops (part 1 and part 4 alternate)
            int strips = 4;
            float w = 2f * S / strips;
            for (int i = 0; i < strips; i++)
            {
                float x0 = -S + i * w + 0.08f, x1 = -S + (i + 1) * w - 0.08f, xm = (x0 + x1) * 0.5f;
                int part = (i + seed) % 3 == 0 ? 4 : 1;
                b.Quad(new Vector3(x0, 0.08f, S), new Vector3(x0, 0.08f, -S), new Vector3(xm, 0.42f, -S), new Vector3(xm, 0.42f, S), new Vector3(-0.34f, w * 0.5f, 0f), part);
                b.Quad(new Vector3(x1, 0.08f, -S), new Vector3(x1, 0.08f, S), new Vector3(xm, 0.42f, S), new Vector3(xm, 0.42f, -S), new Vector3(0.34f, w * 0.5f, 0f), part);
            }
            if (r.NextDouble() < 0.25)
                for (int k = 0; k < 5; k++) b.Cyl(new Vector3(R(r, -3f, 3f), 0f, R(r, -3f, 3f)), 0.22f, 0.4f, 1.0f, 6, 3, 3);   // stooks of sheaves
            crop = r.NextDouble() < 0.2 ? fallow : crop;
            // now and then a barn, a granary or a pen at the field's corner
            if (era <= 1 && seed % 4 == 0) Steading(b, r, (seed / 4) % 3);
        }
        else if (pastureField)
        {
            crop = pasture;
            b.Box(new Vector3(-S + 0.3f, 0.06f, -S + 0.3f), new Vector3(S - 0.3f, 0.24f, S - 0.3f), 1, 1);   // grass, above the lot's soil pad
            int sheep = 3 + r.Next(4);
            for (int k = 0; k < sheep; k++)
            {
                float x = R(r, -2.8f, 2.8f), z = R(r, -2.8f, 2.8f);
                b.Box(new Vector3(x - 0.35f, 0.25f, z - 0.2f), new Vector3(x + 0.35f, 0.7f, z + 0.2f), 3, 3);         // fleece
                b.Box(new Vector3(x + 0.35f, 0.45f, z - 0.1f), new Vector3(x + 0.55f, 0.72f, z + 0.1f), 2, 2);        // head
                foreach (float lx in new[] { -0.25f, 0.25f }) b.Box(new Vector3(x + lx - 0.04f, 0.06f, z - 0.04f), new Vector3(x + lx + 0.04f, 0.26f, z + 0.04f), 2, 2);
            }
        }
        else
        {
            // an enclosed field in a four-course rotation: wheat, turnips, barley, clover
            int course = (seed / 5 + era) % 4;
            crop = course == 0 ? grains[0] : course == 1 ? new Color(0.24f, 0.42f, 0.2f) : course == 2 ? grains[1] : new Color(0.46f, 0.62f, 0.3f);
            float rowH = course == 0 || course == 2 ? 0.5f : 0.25f;
            for (int i = 0; i < 6; i++)
            {
                float z = -3.0f + i * 1.2f;
                b.Box(new Vector3(-3.3f, 0.06f, z - 0.4f), new Vector3(3.3f, 0.06f + rowH, z + 0.4f), 1, 1);
            }
            if (era >= 4 && r.NextDouble() < 0.3)
            {
                b.Cyl(new Vector3(2.2f, 0f, 2.2f), 1.0f, 0.06f, 1.6f, 10, 4, 4);                                    // haystack
                Cone(b, new Vector3(2.2f, 0f, 2.2f), 1.1f, 1.6f, 1.2f, 10, 4);
            }
        }
        if (hedges)
        {
            // hawthorn hedgerows on the field edges, with a gate gap, and the odd hedgerow tree
            float hh = 1.1f, t = 0.32f;
            b.Box(new Vector3(-S, 0f, S - t), new Vector3(S, hh, S), 2, 2);
            b.Box(new Vector3(-S, 0f, -S), new Vector3(S, hh, -S + t), 2, 2);
            b.Box(new Vector3(-S, 0f, -S), new Vector3(-S + t, hh, -0.8f), 2, 2);
            b.Box(new Vector3(-S, 0f, 0.8f), new Vector3(-S + t, hh, S), 2, 2);
            b.Box(new Vector3(S - t, 0f, -S), new Vector3(S, hh, S), 2, 2);
            if (r.NextDouble() < 0.35)
            {
                Vector3 tp = new Vector3(S - 0.2f, 0f, R(r, -2.5f, 2.5f));
                b.Cyl(tp, 0.18f, 0f, 2.4f, 6, 4, 4);
                b.Box(tp + new Vector3(-1.2f, 2.2f, -1.2f), tp + new Vector3(1.2f, 4.0f, 1.2f), 2, 2);
            }
        }
        var go = new GameObject("Field");
        var mesh = b.ToMesh();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        var mats = new Material[mesh.subMeshCount];                       // one material per part: extra ones would draw over the last part again
        for (int i = 0; i < mats.Length; i++) mats[i] = concrete;
        mr.sharedMaterials = mats;
        mpb.Clear(); mpb.SetColor("_BaseColor", pastureField ? pasture : new Color(0.40f, 0.29f, 0.18f)); mr.SetPropertyBlock(mpb, 0);
        mpb.Clear(); mpb.SetColor("_BaseColor", crop); mr.SetPropertyBlock(mpb, 1);
        mpb.Clear(); mpb.SetColor("_BaseColor", new Color(0.2f, 0.34f, 0.14f)); mr.SetPropertyBlock(mpb, 2);
        if (mats.Length > 3) { mpb.Clear(); mpb.SetColor("_BaseColor", pastureField ? new Color(0.92f, 0.9f, 0.84f) : new Color(0.82f, 0.72f, 0.42f)); mr.SetPropertyBlock(mpb, 3); }
        if (mats.Length > 4) { mpb.Clear(); mpb.SetColor("_BaseColor", crop == fallow ? green : (era <= 2 ? green : crop)); mr.SetPropertyBlock(mpb, 4); }
        return go;
    }
}
