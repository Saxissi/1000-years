using UnityEngine;

/// <summary>Little visual effects: factory smoke.</summary>
public static class Fx
{
    static Material smokeMat;
    static Texture2D puff;

    static Texture2D Puff()
    {
        if (puff != null) return puff;
        const int n = 64;
        puff = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                puff.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        puff.Apply();
        return puff;
    }

    /// <summary>Soft white transparent material for rain, snow and flames (colour comes from the particle).</summary>
    public static Material SoftMaterial() { return SmokeMat(); }

    /// <summary>A burning fire at a world position. Returns the object so it can be destroyed later.</summary>
    public static GameObject AddFire(Vector3 worldPos)
    {
        var root = new GameObject("Fire");
        root.transform.position = worldPos;

        var go = new GameObject("Flames");
        go.transform.SetParent(root.transform, false);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = 1.0f; main.startSpeed = 3.2f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        main.startColor = new Color(1f, 0.55f, 0.12f, 0.95f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 80;
        var em = ps.emission; em.rateOverTime = 28f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 14f; shape.radius = 1.6f;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.9f), new Keyframe(1f, 0.1f)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.5f), new GradientColorKey(new Color(0.25f, 0.2f, 0.2f), 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SmokeMat();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();

        AddSmoke(root.transform, new Vector3(0f, 2.5f, 0f));
        var light = new GameObject("Glow").AddComponent<Light>();
        light.transform.SetParent(root.transform, false);
        light.transform.localPosition = new Vector3(0f, 2f, 0f);
        light.type = LightType.Point; light.color = new Color(1f, 0.55f, 0.2f); light.range = 22f; light.intensity = 40f;
        light.shadows = LightShadows.None;
        return root;
    }

    /// <summary>A cloud of dust at the foot of a building site.</summary>
    public static void AddDust(Vector3 pos, float radius, float seconds)
    {
        var go = new GameObject("Dust");
        go.transform.position = pos + Vector3.up * 0.4f;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false; main.duration = seconds;
        main.startLifetime = 2.4f; main.startSpeed = 0.7f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startColor = new Color(0.74f, 0.68f, 0.60f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 80;
        var em = ps.emission; em.rateOverTime = Mathf.Clamp(60f / Mathf.Max(1f, seconds), 8f, 30f);
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius; shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.8f)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.78f, 0.74f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SmokeMat();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        Object.Destroy(go, seconds + 4f);
    }

    static Material SmokeMat()
    {
        if (smokeMat != null) return smokeMat;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        smokeMat = new Material(sh);
        smokeMat.mainTexture = Puff();
        if (smokeMat.HasProperty("_BaseMap")) smokeMat.SetTexture("_BaseMap", Puff());
        if (smokeMat.HasProperty("_Surface"))
        {
            smokeMat.SetFloat("_Surface", 1f);
            smokeMat.SetFloat("_Blend", 0f);
            smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMat.SetFloat("_ZWrite", 0f);
            smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMat.SetOverrideTag("RenderType", "Transparent");
            smokeMat.renderQueue = 3000;
        }
        return smokeMat;
    }

    /// <summary>A slow plume of smoke rising from a point on a building (local position).</summary>
    public static void AddSmoke(Transform parent, Vector3 localPos)
    {
        var go = new GameObject("Smoke");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 6f;
        main.startSpeed = 1.1f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        main.startColor = new Color(0.80f, 0.80f, 0.82f, 0.38f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 30;
        var em = ps.emission; em.rateOverTime = 3f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.25f;
        var size = ps.sizeOverLifetime; size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 2.2f)));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.7f, 0.7f, 0.72f), 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SmokeMat();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }
}
