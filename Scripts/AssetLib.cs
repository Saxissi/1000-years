using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Loads models from the imported asset packs (Pandazole, Low Poly City, Cartoon City...).
/// Works in the Unity Editor (Play mode). Everything falls back to the code-made models
/// when a pack is missing, so the game never breaks.
/// </summary>
public static class AssetLib
{
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

    public static GameObject Prefab(string name)
    {
        if (cache.TryGetValue(name, out GameObject hit)) return hit;
        GameObject found = null;
#if UNITY_EDITOR
        // "Kit/model" loads Assets/Kenney/Kit/FBX/model.fbx
        int slash = name.IndexOf('/');
        if (slash > 0)
        {
            found = AssetDatabase.LoadAssetAtPath<GameObject>(KitFolder(name.Substring(0, slash)) + "/" + name.Substring(slash + 1) + ".fbx");
            cache[name] = found;
            return found;
        }
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
            {
                found = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                break;
            }
        }
#else
        // a built game has no AssetDatabase: models come from the catalog stored in Resources
        if (catalog == null) catalog = Resources.Load<AssetCatalog>("AssetCatalog");
        if (catalog != null) found = catalog.Find(name);
#endif
        cache[name] = found;
        return found;
    }

    static AssetCatalog catalog;

    static bool IsKenney(string kit)
    {
        return kit == "Industrial" || kit == "Commercial" || kit == "Suburban" || kit == "Roads" || kit == "Car" || kit == "Nature" || kit == "People";
    }

    static string KitFolder(string kit) { return (IsKenney(kit) ? "Assets/Kenney/" : "Assets/Quaternius/") + kit + "/FBX"; }

    /// <summary>Names of all models in a kit, like "Women/Casual" (empty if the kit is not installed).</summary>
    public static System.Collections.Generic.List<string> Names(string kit)
    {
#if UNITY_EDITOR
        var l = new System.Collections.Generic.List<string>();
        string dir = KitFolder(kit);
        if (!System.IO.Directory.Exists(dir)) return l;
        foreach (string f in System.IO.Directory.GetFiles(dir, "*.fbx")) l.Add(kit + "/" + System.IO.Path.GetFileNameWithoutExtension(f));
        return l;
#else
        if (catalog == null) catalog = Resources.Load<AssetCatalog>("AssetCatalog");
        return catalog != null ? catalog.NamesWithPrefix(kit + "/") : new System.Collections.Generic.List<string>();
#endif
    }

    /// <summary>A walking animation from the model's file, if it has one.</summary>
    public static AnimationClip WalkClip(string name)
    {
#if UNITY_EDITOR
        int slash = name.IndexOf('/');
        if (slash <= 0) return null;
        string path = KitFolder(name.Substring(0, slash)) + "/" + name.Substring(slash + 1) + ".fbx";
        AnimationClip best = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var c = o as AnimationClip;
            if (c == null || c.name.StartsWith("__preview")) continue;
            string n = c.name.ToLowerInvariant();
            if (n.Contains("walk") && !n.Contains("run")) return c;
            if (best == null && n.Contains("walk")) best = c;
        }
        return best;
#else
        if (catalog == null) catalog = Resources.Load<AssetCatalog>("AssetCatalog");
        return catalog != null ? catalog.FindClip(name) : null;
#endif
    }

    /// <summary>Makes a material that renders correctly in the Universal Render Pipeline.</summary>
    public static Material ToUrp(Material src)
    {
        if (src == null) return Mats.Make(Color.magenta);
        if (converted.TryGetValue(src, out Material done)) return done;

        string sn = src.shader != null ? src.shader.name : "";
        Material result;
        if (sn.StartsWith("Universal Render Pipeline/") || sn.StartsWith("Shader Graphs/"))
        {
            result = new Material(src);
        }
        else
        {
            Color c = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            Texture tex = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            result = Mats.Make(c);
            if (tex != null)
            {
                result.SetTexture("_BaseMap", tex);
                if (src.HasProperty("_MainTex"))
                {
                    result.SetTextureScale("_BaseMap", src.GetTextureScale("_MainTex"));
                    result.SetTextureOffset("_BaseMap", src.GetTextureOffset("_MainTex"));
                }
            }
            if (result.HasProperty("_Smoothness")) result.SetFloat("_Smoothness", 0.12f);
        }
        result.enableInstancing = true;
        converted[src] = result;
        return result;
    }

    /// <summary>
    /// Creates an instance of a pack prefab, shrunk or grown to fit inside the given footprint,
    /// bottom sunk slightly into the ground, centred on the returned root. Null if the pack is missing.
    /// </summary>
    public static GameObject Spawn(string name, float maxFootprint, float maxHeight, float sink = 1.2f)
    {
        GameObject prefab = Prefab(name);
        if (prefab == null) return null;

        var root = new GameObject(name);
        var g = Object.Instantiate(prefab, root.transform);
        g.transform.localPosition = Vector3.zero;
        g.transform.localRotation = Quaternion.identity;

        foreach (var col in g.GetComponentsInChildren<Collider>()) Object.Destroy(col);
        foreach (var r in g.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = ToUrp(mats[i]);
            r.sharedMaterials = mats;
        }

        Bounds b = WorldBounds(g);
        float foot = Mathf.Max(b.size.x, b.size.z);
        if (foot < 0.01f || b.size.y < 0.01f) { Object.Destroy(root); return null; }
        float s = Mathf.Min(maxFootprint / foot, maxHeight / b.size.y);
        g.transform.localScale = g.transform.localScale * s;

        b = WorldBounds(g);
        Vector3 pos = root.transform.position;
        g.transform.position += new Vector3(pos.x - b.center.x, pos.y - sink - b.min.y, pos.z - b.center.z);
        return root;
    }

    static Bounds WorldBounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}
