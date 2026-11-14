using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Makes the picture look like a modern city builder: physically based sky,
/// long-distance soft shadows, film-style colour grading, bloom, anti-aliasing.
/// </summary>
public static class Visuals
{
    public static DepthOfField Dof;
    public static ColorAdjustments Grade;

    public static void Setup(Camera cam, Light sun)
    {
        // ---- sky + ambient light from the sky ----
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var sky = new Material(skyShader);
            sky.SetFloat("_SunSize", 0.03f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 1.0f);
            sky.SetColor("_SkyTint", new Color(0.50f, 0.52f, 0.56f));
            sky.SetColor("_GroundColor", new Color(0.40f, 0.42f, 0.40f));
            sky.SetFloat("_Exposure", 1.2f);
            RenderSettings.skybox = sky;
        }
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        DynamicGI.UpdateEnvironment();
        cam.clearFlags = CameraClearFlags.Skybox;

        // ---- render pipeline quality ----
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null)
        {
            urp.shadowDistance = 450f;          // long soft shadows near the camera; far hills fade into haze anyway
            urp.shadowCascadeCount = 2;         // two cascades: half the shadow draw calls, little visible difference from the RTS height
            urp.msaaSampleCount = 4;
        }

        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camData.antialiasingQuality = AntialiasingQuality.High;

        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

        // ---- post-processing ----
        var go = new GameObject("PostProcessing");
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 50f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);

        var colour = profile.Add<ColorAdjustments>(true);
        Grade = colour;
        // natural, photographic grading: neutral white balance, gentle contrast, no boosted colour
        colour.postExposure.Override(0.15f);
        colour.contrast.Override(11f);
        colour.saturation.Override(-14f);       // English light: soft, rather grey-green, never candy-coloured

        var wb = profile.Add<WhiteBalance>(true);
        wb.temperature.Override(1f);

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.22f);
        bloom.threshold.Override(1.1f);
        bloom.scatter.Override(0.6f);

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.16f);
        vignette.smoothness.Override(0.5f);

        var smh = profile.Add<ShadowsMidtonesHighlights>(true);
        smh.shadows.Override(new Vector4(0.95f, 0.98f, 1.06f, 0f)); // slightly cool shadows
        smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.95f, 0f)); // warm highlights

        // miniature look: sharp where you look, soft near and far (tilt-shift style)
        Dof = profile.Add<DepthOfField>(true);
        Dof.mode.Override(DepthOfFieldMode.Bokeh);
        Dof.focusDistance.Override(150f);
        Dof.focalLength.Override(300f);
        Dof.aperture.Override(1.4f);
        Dof.bladeCount.Override(5);

        vol.sharedProfile = profile;
    }
}
