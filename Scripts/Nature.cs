using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Realistic trees and bushes built from photo-scanned leaves (CC0, ambientCG): a textured trunk and a crown of
/// alpha-cut foliage cards, lit with soft "crown" normals so the canopy shades like a real tree from above.
/// Cheap enough to draw tens of thousands with GPU instancing. Falls back to plain colours if the textures are missing.
/// Mesh sub-mesh 0 = foliage, 1 = bark.
/// </summary>
public static class Nature
{
    public enum Kind { Broadleaf, Conifer, Bush }

    static Material broadMat, coniferMat, barkMat;
    static readonly Dictionary<long, Mesh> meshes = new Dictionary<long, Mesh>();

    static Texture2D Tex(string n) { return Resources.Load<Texture2D>("PBR/" + n); }

    static Material Leaf(string tex, Color tint)
    {
        var m = Mats.Make(tint);
        var t = Tex(tex);
        if (t != null)
        {
            m.SetTexture("_BaseMap", t);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.42f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);          // leaves are seen from both sides
        m.SetFloat("_Smoothness", 0.12f);
        m.enableInstancing = true;
        return m;
    }

    static void Init()
    {
        if (broadMat != null) return;
        broadMat = Leaf("F_Broadleaf_BaseColor", new Color(1.30f, 1.36f, 1.18f));
        coniferMat = Leaf("F_Conifer_BaseColor", new Color(1.25f, 1.38f, 1.28f));
        barkMat = Mats.Make(new Color(0.75f, 0.72f, 0.68f));
        var b = Tex("F_Bark_BaseColor");
        if (b != null) { barkMat.SetTexture("_BaseMap", b); barkMat.SetTextureScale("_BaseMap", new Vector2(1f, 3f)); }
        var bn = Tex("F_Bark_Normal");
        if (bn != null) { barkMat.SetTexture("_BumpMap", bn); barkMat.SetTextureScale("_BumpMap", new Vector2(1f, 3f)); barkMat.EnableKeyword("_NORMALMAP"); }
        barkMat.SetFloat("_Smoothness", 0.08f);
        if (barkMat.HasProperty("_Cull")) barkMat.SetFloat("_Cull", 0f);
        barkMat.enableInstancing = true;
    }

    public static Material[] Materials(Kind k)
    {
        Init();
        return new[] { k == Kind.Conifer ? coniferMat : broadMat, barkMat };
    }

    /// <summary>A tree or bush mesh, standing on y = 0 at its natural size (broadleaf ~10 m, conifer ~15 m, bush ~1.8 m).</summary>
    public static Mesh Mesh(Kind k, int variant)
    {
        long key = (long)k * 1000 + variant;
        if (meshes.TryGetValue(key, out var m)) return m;
        var b = new MB();
        var r = new System.Random(variant * 7919 + (int)k * 131 + 3);
        if (k == Kind.Conifer) BuildConifer(b, r);
        else if (k == Kind.Bush) BuildCrown(b, r, new Vector3(0f, 0.9f, 0f), new Vector3(1.2f, 0.9f, 1.2f), 14, 1.3f, 1.8f);
        else BuildBroadleaf(b, r);
        m = b.ToMesh();
        meshes[key] = m;
        return m;
    }

    /// <summary>A standalone tree or bush object (for parks and gardens), scaled to the given height.</summary>
    public static GameObject Spawn(Kind k, float height, int variant)
    {
        var go = new GameObject(k.ToString());
        var mesh = Mesh(k, variant % 4);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = Materials(k);
        float s = height / Mathf.Max(0.1f, mesh.bounds.max.y);
        go.transform.localScale = new Vector3(s, s, s);
        return go;
    }

    // ---------- shapes ----------
    static float R(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

    static void BuildBroadleaf(MB b, System.Random r)
    {
        float trunkH = R(r, 4.2f, 5.4f);
        b.Trunk(Vector3.zero, Vector3.up * trunkH, 0.3f, 0.17f);
        // three main limbs reaching into the crown
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f + R(r, -0.4f, 0.4f);
            Vector3 tip = new Vector3(Mathf.Cos(a) * 1.8f, trunkH + R(r, 1.6f, 2.6f), Mathf.Sin(a) * 1.8f);
            b.Trunk(Vector3.up * (trunkH - 0.8f), tip, 0.13f, 0.05f);
        }
        Vector3 c = new Vector3(0f, trunkH + 2.6f, 0f);
        BuildCrown(b, r, c, new Vector3(R(r, 3.2f, 3.9f), R(r, 2.8f, 3.4f), R(r, 3.2f, 3.9f)), 34, 2.4f, 3.4f);
    }

    /// <summary>Cards scattered through an ellipsoid; normals point away from its centre.</summary>
    static void BuildCrown(MB b, System.Random r, Vector3 c, Vector3 rad, int cards, float minSize, float maxSize)
    {
        for (int i = 0; i < cards; i++)
        {
            Vector3 d = new Vector3(R(r, -1f, 1f), R(r, -0.7f, 1f), R(r, -1f, 1f));
            if (d.sqrMagnitude < 0.01f) d = Vector3.up;
            d.Normalize();
            float shell = i < cards / 5 ? R(r, 0.2f, 0.5f) : R(r, 0.6f, 1.0f);   // a few cards fill the middle
            Vector3 p = c + Vector3.Scale(d, rad) * shell;
            float size = R(r, minSize, maxSize);
            // card faces roughly outward, with a random twist
            Vector3 n = (d + new Vector3(R(r, -0.5f, 0.5f), R(r, -0.2f, 0.6f), R(r, -0.5f, 0.5f))).normalized;
            Vector3 t = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Quaternion twist = Quaternion.AngleAxis(R(r, 0f, 360f), n);
            t = twist * t;
            Vector3 u = Vector3.Cross(t, n).normalized;
            Vector3 normal = (Vector3.Scale(p - c, new Vector3(1f / rad.x, 1f / rad.y, 1f / rad.z)).normalized + Vector3.up * 0.35f).normalized;
            b.Card(p, t * size * 0.5f, u * size * 0.5f, normal, r.Next(4), false);
        }
    }

    static void BuildConifer(MB b, System.Random r)
    {
        float h = R(r, 13f, 17f);
        b.Trunk(Vector3.zero, Vector3.up * h, 0.32f, 0.04f);
        int tiers = 10;
        for (int k = 0; k < tiers; k++)
        {
            float t = k / (float)(tiers - 1);
            float y = Mathf.Lerp(2.0f, h - 1.2f, t);
            float rad = Mathf.Lerp(3.3f, 0.5f, Mathf.Pow(t, 0.85f)) * R(r, 0.9f, 1.1f);
            int around = k < tiers - 2 ? 6 : 4;
            float start = R(r, 0f, 6.28f);
            for (int i = 0; i < around; i++)
            {
                float a = start + i * Mathf.PI * 2f / around + R(r, -0.25f, 0.25f);
                Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
                Vector3 droop = (radial - Vector3.up * R(r, 0.25f, 0.5f)).normalized;      // branches hang down a little
                float len = rad * 1.15f, wid = rad * 1.25f + 0.4f;
                Vector3 centre = new Vector3(0f, y, 0f) + droop * len * 0.5f;
                Vector3 normal = (radial * 0.55f + Vector3.up * 0.85f).normalized;
                // narrow end of the spray at the trunk, wide end outward
                b.Card(centre, tangent * wid * 0.5f, -droop * len * 0.5f, normal, r.Next(4), false);
            }
        }
        // a spike at the very top
        b.Card(new Vector3(0f, h - 0.6f, 0f), Vector3.right * 0.6f, -Vector3.up * 1.2f, Vector3.up, r.Next(4), false);
        b.Card(new Vector3(0f, h - 0.6f, 0f), Vector3.forward * 0.6f, -Vector3.up * 1.2f, Vector3.up, r.Next(4), false);
    }

    // ---------- mesh building ----------
    class MB
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> leaves = new List<int>(), wood = new List<int>();

        /// <summary>A foliage card: centre, half-width axis, half-height axis ("up" in the texture), shared normal, atlas tile 0..3.</summary>
        public void Card(Vector3 c, Vector3 halfW, Vector3 halfUp, Vector3 normal, int tile, bool unused)
        {
            float u0 = (tile % 2) * 0.5f, v0 = (tile / 2) == 0 ? 0.5f : 0f;   // PNG rows: top row = tiles 0,1
            int s = v.Count;
            v.Add(c - halfW - halfUp); v.Add(c + halfW - halfUp); v.Add(c + halfW + halfUp); v.Add(c - halfW + halfUp);
            uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u0 + 0.5f, v0)); uv.Add(new Vector2(u0 + 0.5f, v0 + 0.5f)); uv.Add(new Vector2(u0, v0 + 0.5f));
            for (int i = 0; i < 4; i++) n.Add(normal);
            leaves.Add(s); leaves.Add(s + 2); leaves.Add(s + 1); leaves.Add(s); leaves.Add(s + 3); leaves.Add(s + 2);
        }

        public void Trunk(Vector3 a, Vector3 b, float r0, float r1)
        {
            const int sides = 7;
            Vector3 axis = (b - a).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 side2 = Vector3.Cross(axis, side);
            float len = (b - a).magnitude;
            int s = v.Count;
            for (int i = 0; i <= sides; i++)
            {
                float ang = i * Mathf.PI * 2f / sides;
                Vector3 dir = side * Mathf.Cos(ang) + side2 * Mathf.Sin(ang);
                v.Add(a + dir * r0); n.Add(dir); uv.Add(new Vector2(i / (float)sides, 0f));
                v.Add(b + dir * r1); n.Add(dir); uv.Add(new Vector2(i / (float)sides, len / 3f));
            }
            for (int i = 0; i < sides; i++)
            {
                int i0 = s + i * 2;
                wood.Add(i0); wood.Add(i0 + 1); wood.Add(i0 + 3);
                wood.Add(i0); wood.Add(i0 + 3); wood.Add(i0 + 2);
            }
        }

        public Mesh ToMesh()
        {
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = 2;
            m.SetTriangles(leaves, 0);
            m.SetTriangles(wood, 1);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
