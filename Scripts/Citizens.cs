using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// People walking along the pavements. The number grows with the population.
/// They follow the roads like the cars do, switching to a connected road at the end.
/// </summary>
public class Citizens : MonoBehaviour
{
    class Person
    {
        public Transform t;
        public Vector3[] path;
        public int idx;
        public bool forward;
        public float speed, lateral, phase;
        public bool animated;
        public PlayableGraph graph;
        public AnimationClipPlayable clipP;
        public float clipLen, animT;
        public Transform legL, legR;     // period figures swing their legs
        public Transform armL, armR;     // ... and their arms, the other way
    }

    readonly List<Person> people = new List<Person>();
    Material skin, pants;
    Material[] shirts;
    float spawnTimer;
    readonly List<string> walkers = new List<string>();
    readonly Dictionary<string, AnimationClip> clipOf = new Dictionary<string, AnimationClip>();

    public static Citizens Instance;
    void Awake() { Instance = this; }

    /// <summary>The citizen nearest to a screen point (within maxPixels), or null.</summary>
    public Transform Pick(Vector2 screenPos, float maxPixels)
    {
        var cam = Camera.main;
        if (cam == null) return null;
        Transform best = null; float bd = maxPixels * maxPixels;
        foreach (var p in people)
        {
            if (p.t == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(p.t.position + Vector3.up * 0.9f);
            if (sp.z <= 0f) continue;
            float d = ((Vector2)sp - screenPos).sqrMagnitude;
            if (d < bd) { bd = d; best = p.t; }
        }
        return best;
    }

    public Transform AnyPerson()
    {
        if (people.Count == 0) return null;
        var p = people[Random.Range(0, people.Count)];
        return p.t;
    }

    void Start()
    {
        skin =Mats.Make(new Color(0.93f, 0.75f, 0.6f));
        pants = Mats.Make(new Color(0.2f, 0.22f, 0.3f));
        Color[] cols =
        {
            new Color(0.85f, 0.25f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.95f, 0.8f, 0.2f),
            new Color(0.3f, 0.7f, 0.4f), new Color(0.9f, 0.9f, 0.88f), new Color(0.6f, 0.3f, 0.7f)
        };
        shirts = new Material[cols.Length];
        for (int i = 0; i < cols.Length; i++) { shirts[i] = Mats.Make(cols[i]); shirts[i].enableInstancing = true; }
        skin.enableInstancing = true; pants.enableInstancing = true;

        // animated people from the Kenney Blocky Characters kit (falls back to simple figures)
        foreach (var n in AssetLib.Names("People"))
        {
            // the kit's zombie, robots, skeleton, alien, ninja and yellow cartoon figure don't belong in an English town
            string id = n.Length > 0 ? n.Substring(n.Length - 1) : "";
            if (id == "d" || id == "g" || id == "h" || id == "l" || id == "n" || id == "o" || id == "r") continue;
            var clip = AssetLib.WalkClip(n);
            if (clip != null) { walkers.Add(n); clipOf[n] = clip; }
        }
    }

    void OnDestroy()
    {
        foreach (var p in people) if (p.animated && p.graph.IsValid()) p.graph.Destroy();
    }

    bool historyHidden;

    void Update()
    {
        // the time-lapse shows the past: no traffic or people in it
        bool hide = ZoneSystem.HistoryYear > 0;
        if (hide != historyHidden)
        {
            historyHidden = hide;
            foreach (var x in people) if (x.t != null) x.t.gameObject.SetActive(!hide);
        }
        if (hide) return;
        int want = Mathf.RoundToInt(Mathf.Min(110, 6 + GameState.population / 60) * GameState.Bustle());
        if (people.Count > want + 3 && spawnTimer > 0.35f)
        {
            spawnTimer = 0f;
            var last = people[people.Count - 1];
            if (last.animated && last.graph.IsValid()) last.graph.Destroy();
            if (last.t != null) Destroy(last.t.gameObject);
            people.RemoveAt(people.Count - 1);
        }
        if (GameState.roadPaths.Count == 0) want = 0;
        spawnTimer += Time.deltaTime;
        if (people.Count < want && spawnTimer > 0.35f) { spawnTimer = 0f; Spawn(); }

        float dt = Time.deltaTime;
        for (int i = people.Count - 1; i >= 0; i--)
        {
            var p = people[i];
            if (p.t == null || !Exists(p.path) || Floods.RoadUnderWater(p.t.position)) { if (p.animated && p.graph.IsValid()) p.graph.Destroy(); if (p.t != null) Destroy(p.t.gameObject); people.RemoveAt(i); continue; }
            Walk(p, dt);
        }
    }

    static bool Exists(Vector3[] path)
    {
        var all = GameState.roadPaths;
        for (int i = 0; i < all.Count; i++) if (all[i] == path) return true;
        return false;
    }

    static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    void Spawn()
    {
        var path = GameState.roadPaths[Random.Range(0, GameState.roadPaths.Count)];
        if (path.Length < 3) return;
        GameObject root = null;
        AnimationClip walkClip = null;
        int era = Eras.On ? Eras.Current : Eras.Modern;
        Transform legL = null, legR = null;
        if (era < Eras.Twentieth) root = PeriodFigure(era, out legL, out legR);       // people of the age, not modern clothes
        else if (walkers.Count > 0)
        {
            string nm = walkers[Random.Range(0, walkers.Count)];
            root = AssetLib.Spawn(nm, 1.3f, 1.75f, 0f);
            if (root != null) walkClip = clipOf[nm];
        }
        if (root == null)
        {
            root = new GameObject("Citizen");
            Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.32f, 0.84f, 0.2f), pants);
            Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.42f, 0.6f, 0.26f), shirts[Random.Range(0, shirts.Length)]);
            Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.65f, 0f), new Vector3(0.27f, 0.3f, 0.27f), skin);
        }
        root.name = "Citizen";
        root.transform.SetParent(transform, false);

        var p = new Person
        {
            legL = legL, legR = legR, armL = era < Eras.Twentieth ? builtArmL : null, armR = era < Eras.Twentieth ? builtArmR : null,
            t = root.transform, path = path, forward = Random.value < 0.5f,
            speed = Random.Range(1.1f, 1.7f), phase = Random.value * 6f,
            lateral = (Random.value < 0.5f ? -1f : 1f) * Random.Range(4.9f, 5.3f)
        };
        if (walkClip != null)
        {
            var anim = root.GetComponentInChildren<Animator>();
            if (anim == null) anim = root.transform.GetChild(0).gameObject.AddComponent<Animator>();
            p.graph = PlayableGraph.Create("walk");
            p.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(p.graph, "walk", anim);
            p.clipP = AnimationClipPlayable.Create(p.graph, walkClip);
            output.SetSourcePlayable(p.clipP);
            p.graph.Play();
            p.clipLen = Mathf.Max(0.1f, walkClip.length);
            p.animT = Random.value * p.clipLen;
            p.animated = true;
        }
        p.idx = Random.Range(1, path.Length - 1);
        root.transform.position = At(p, path[p.idx]);
        people.Add(p);
    }

    // ------------------------------------------------------------------------------------------------ people of the age

    static readonly Dictionary<int, Material> clothMats = new Dictionary<int, Material>();
    static Material Cloth(Color c)
    {
        int key = Mathf.RoundToInt(c.r * 255) << 16 | Mathf.RoundToInt(c.g * 255) << 8 | Mathf.RoundToInt(c.b * 255);
        if (!clothMats.TryGetValue(key, out var m)) { m = Mats.Make(c); m.enableInstancing = true; clothMats[key] = m; }
        return m;
    }

    // clothing colours by era: undyed wool, madder, woad and weld before the Georgians; dark broadcloth later
    static readonly Color[][] Palette =
    {
        new[] { new Color(0.45f, 0.36f, 0.26f), new Color(0.55f, 0.47f, 0.36f), new Color(0.50f, 0.25f, 0.18f), new Color(0.32f, 0.38f, 0.46f), new Color(0.62f, 0.58f, 0.46f) },
        new[] { new Color(0.45f, 0.36f, 0.26f), new Color(0.58f, 0.24f, 0.18f), new Color(0.30f, 0.38f, 0.50f), new Color(0.55f, 0.52f, 0.30f), new Color(0.38f, 0.42f, 0.30f) },
        new[] { new Color(0.22f, 0.20f, 0.20f), new Color(0.50f, 0.20f, 0.18f), new Color(0.40f, 0.33f, 0.24f), new Color(0.28f, 0.34f, 0.26f), new Color(0.62f, 0.56f, 0.44f) },
        new[] { new Color(0.18f, 0.24f, 0.40f), new Color(0.30f, 0.36f, 0.25f), new Color(0.42f, 0.30f, 0.22f), new Color(0.55f, 0.20f, 0.18f), new Color(0.20f, 0.20f, 0.22f) },
        new[] { new Color(0.12f, 0.12f, 0.14f), new Color(0.22f, 0.20f, 0.24f), new Color(0.30f, 0.24f, 0.20f), new Color(0.20f, 0.24f, 0.30f), new Color(0.35f, 0.30f, 0.28f) },
    };

    /// <summary>A person in the dress of the age: a tunic and hood (Norman and medieval), a doublet and cap (Tudor),
    /// a coat and tricorn (Georgian), a frock coat with a top hat or cap (Victorian); women in long gowns with a coif,
    /// a bonnet or a shawl. Built from simple shapes; the legs swing as they walk.</summary>
    Transform builtArmL, builtArmR;

    GameObject PeriodFigure(int era, out Transform legL, out Transform legR)
    {
        builtArmL = builtArmR = null;
        var pal = Palette[Mathf.Clamp(era, 0, Palette.Length - 1)];
        Color Pick() { return pal[Random.Range(0, pal.Length)]; }
        var root = new GameObject("Citizen");
        var t = root.transform;
        bool woman = Random.value < 0.5f;
        Color body = Pick(), dark = Color.Lerp(Pick(), Color.black, 0.45f);
        legL = legR = null;
        if (woman)
        {
            // a long gown to the ground (feet hidden), with an apron for working women before 1837
            Part(PrimitiveType.Cylinder, t, new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.45f, 0.42f), Cloth(body));
            Part(PrimitiveType.Cube, t, new Vector3(0f, 1.12f, 0f), new Vector3(0.36f, 0.5f, 0.24f), Cloth(body));
            if (era <= 3 && Random.value < 0.5f) Part(PrimitiveType.Cube, t, new Vector3(0f, 0.6f, 0.2f), new Vector3(0.3f, 0.7f, 0.03f), Cloth(new Color(0.85f, 0.82f, 0.74f)));
        }
        else
        {
            var lp = new GameObject("LegL").transform; lp.SetParent(t, false); lp.localPosition = new Vector3(-0.08f, 0.85f, 0f);
            var rp = new GameObject("LegR").transform; rp.SetParent(t, false); rp.localPosition = new Vector3(0.08f, 0.85f, 0f);
            Part(PrimitiveType.Cube, lp, new Vector3(0f, -0.42f, 0f), new Vector3(0.13f, 0.84f, 0.15f), Cloth(dark));
            Part(PrimitiveType.Cube, rp, new Vector3(0f, -0.42f, 0f), new Vector3(0.13f, 0.84f, 0.15f), Cloth(dark));
            legL = lp; legR = rp;
            float coatLen = era <= 1 ? 0.62f : era == 2 ? 0.42f : era == 3 ? 0.66f : 0.58f;    // tunic to the knee; short doublet; long coats
            Part(PrimitiveType.Cube, t, new Vector3(0f, 1.42f - coatLen * 0.5f - 0.15f, 0f), new Vector3(0.42f, 0.3f + coatLen, 0.26f), Cloth(body));
            if (era <= 1) Part(PrimitiveType.Cube, t, new Vector3(0f, 0.98f, 0f), new Vector3(0.44f, 0.06f, 0.28f), Cloth(new Color(0.25f, 0.18f, 0.12f)));   // belt
        }
        Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.62f, 0f), new Vector3(0.25f, 0.28f, 0.25f), skin);
        Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.47f, 0f), new Vector3(0.11f, 0.05f, 0.11f), skin);               // neck
        // hair (under any hat or hood): brown, fair, black or grey
        Color[] hairs = { new Color(0.28f, 0.19f, 0.12f), new Color(0.45f, 0.33f, 0.2f), new Color(0.12f, 0.1f, 0.09f), new Color(0.55f, 0.52f, 0.48f), new Color(0.6f, 0.45f, 0.25f) };
        Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.67f, -0.025f), new Vector3(0.265f, 0.25f, 0.27f), Cloth(hairs[Random.Range(0, hairs.Length)]));
        if (woman && era >= 3) Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.62f, -0.13f), new Vector3(0.13f, 0.12f, 0.1f), Cloth(hairs[Random.Range(0, 3)]));   // hair put up in a bun
        // arms from the shoulders, sleeves in the body colour, bare hands
        for (int side = -1; side <= 1; side += 2)
        {
            var ap = new GameObject(side < 0 ? "ArmL" : "ArmR").transform; ap.SetParent(t, false);
            ap.localPosition = new Vector3(side * (woman ? 0.21f : 0.25f), woman ? 1.33f : 1.38f, 0f);
            Part(PrimitiveType.Cube, ap, new Vector3(0f, -0.29f, 0f), new Vector3(0.1f, 0.58f, 0.12f), Cloth(body));
            Part(PrimitiveType.Sphere, ap, new Vector3(0f, -0.62f, 0f), new Vector3(0.09f, 0.1f, 0.09f), skin);
            if (side < 0) builtArmL = ap; else builtArmR = ap;
        }
        // headwear
        Color hat = Color.Lerp(Pick(), Color.black, 0.3f);
        if (era <= 1) Part(PrimitiveType.Sphere, t, new Vector3(0f, 1.68f, -0.03f), new Vector3(0.29f, 0.26f, 0.3f), Cloth(woman ? new Color(0.88f, 0.86f, 0.8f) : hat));   // hood or coif
        else if (era == 2) Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.78f, 0f), new Vector3(0.3f, 0.04f, 0.3f), Cloth(woman ? new Color(0.88f, 0.86f, 0.8f) : hat));   // flat cap
        else if (era == 3)
        {
            if (woman) Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.76f, 0f), new Vector3(0.34f, 0.04f, 0.34f), Cloth(new Color(0.85f, 0.8f, 0.68f)));   // straw bonnet
            else Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.78f, 0f), new Vector3(0.36f, 0.05f, 0.36f), Cloth(new Color(0.1f, 0.1f, 0.1f)));       // tricorn (seen from afar)
        }
        else
        {
            if (woman) Part(PrimitiveType.Cube, t, new Vector3(0f, 1.36f, -0.02f), new Vector3(0.44f, 0.22f, 0.3f), Cloth(dark));                           // shawl
            else if (Random.value < 0.4f) Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.9f, 0f), new Vector3(0.2f, 0.14f, 0.2f), Cloth(new Color(0.08f, 0.08f, 0.08f)));   // top hat
            else Part(PrimitiveType.Cylinder, t, new Vector3(0f, 1.77f, 0.02f), new Vector3(0.27f, 0.035f, 0.29f), Cloth(dark));                        // flat cap
        }
        return root;
    }

    static Vector3 At(Person p, Vector3 onRoad)
    {
        Vector3 d = p.path[Mathf.Min(p.idx + 1, p.path.Length - 1)] - p.path[Mathf.Max(p.idx - 1, 0)];
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) d = Vector3.forward;
        d.Normalize();
        Vector3 right = new Vector3(d.z, 0f, -d.x);
        Vector3 q = onRoad + right * p.lateral;
        q.y = Terra.RoadHeight(q.x, q.z) + 0.5f;
        return q;
    }

    void Walk(Person p, float dt)
    {
        Vector3 target = At(p, p.path[p.idx]);
        if (Floods.RoadUnderWater(target)) { p.forward = !p.forward; p.idx = Mathf.Clamp(p.idx + (p.forward ? 1 : -1) * 2, 0, p.path.Length - 1); return; }
        Vector3 to = target - p.t.position; to.y = 0f;
        float step = p.speed * dt;
        if (to.magnitude <= step)
        {
            p.t.position = target;
            Advance(p);
            return;
        }
        Vector3 np = p.t.position + to.normalized * step;
        np.y = Terra.RoadHeight(np.x, np.z) + 0.5f + Mathf.Abs(Mathf.Sin(Time.time * 7f + p.phase)) * 0.05f;
        p.t.position = np;
        p.t.rotation = Quaternion.Slerp(p.t.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 1f - Mathf.Exp(-8f * dt));
        if (p.legL != null || p.armL != null)
        {
            float swing = Mathf.Sin(Time.time * 7f * p.speed / 1.3f + p.phase) * 28f;
            if (p.legL != null) { p.legL.localRotation = Quaternion.Euler(swing, 0f, 0f); p.legR.localRotation = Quaternion.Euler(-swing, 0f, 0f); }
            if (p.armL != null) { p.armL.localRotation = Quaternion.Euler(-swing * 0.6f, 0f, 0f); p.armR.localRotation = Quaternion.Euler(swing * 0.6f, 0f, 0f); }
        }
        if (p.animated && p.graph.IsValid())
        {
            p.animT += dt * (p.speed / 1.3f);
            p.clipP.SetTime(p.animT % p.clipLen);
            p.graph.Evaluate(0f);
        }
    }

    void Advance(Person p)
    {
        p.idx += p.forward ? 1 : -1;
        if (p.idx >= 0 && p.idx < p.path.Length) return;
        Vector3 end = p.path[p.forward ? p.path.Length - 1 : 0];
        var options = new List<(Vector3[] path, bool fwd)>();
        foreach (var o in GameState.roadPaths)
        {
            if (o == p.path) continue;
            if ((o[0] - end).sqrMagnitude < 9f) options.Add((o, true));
            else if ((o[o.Length - 1] - end).sqrMagnitude < 9f) options.Add((o, false));
        }
        if (options.Count > 0)
        {
            var pick = options[Random.Range(0, options.Count)];
            p.path = pick.path; p.forward = pick.fwd; p.idx = pick.fwd ? 1 : pick.path.Length - 2;
        }
        else
        {
            p.forward = !p.forward;
            p.idx = p.forward ? 1 : p.path.Length - 2;
        }
        p.idx = Mathf.Clamp(p.idx, 0, p.path.Length - 1);
    }
}
