using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One-click Windows build: City Builder / Build Windows Game.
/// Also runs from the command line (-executeMethod BuildTools.BuildWindows).
/// </summary>
[InitializeOnLoad]
public static class BuildSettingsFix
{
    static BuildSettingsFix()
    {
        const string scene = "Assets/Scenes/SampleScene.unity";
        var list = EditorBuildSettings.scenes;
        foreach (var s in list) if (s.path == scene) return;
        var n = new EditorBuildSettingsScene[list.Length + 1];
        list.CopyTo(n, 0);
        n[list.Length] = new EditorBuildSettingsScene(scene, true);
        EditorBuildSettings.scenes = n;
    }
}

public static class BuildTools
{
    const string OutDir = "Builds/CityBuilder";
    const string DevOutDir = "Builds/CityBuilderDev";

    [MenuItem("City Builder/Build Windows Game")]
    public static void BuildWindows() { Build(false); }

    /// <summary>Development build: the test shortcut files (demo.flag, hour.txt ...) work in this one only.</summary>
    [MenuItem("City Builder/Build Windows Game (Development, test shortcuts on)")]
    public static void BuildWindowsDev() { Build(true); }

    static void Build(bool dev)
    {
        string outDir = dev ? DevOutDir : OutDir;
        bool ok = false;
        try
        {
            MakeCatalog();
            KeepShaderVariants();
            IncludeShaders();

            PlayerSettings.productName = "City Builder";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.runInBackground = true;

            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = outDir + "/CityBuilder.exe",
                target = BuildTarget.StandaloneWindows64,
                options = dev ? BuildOptions.Development : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("BUILD RESULT: " + report.summary.result + "  size=" + (report.summary.totalSize / (1024 * 1024)) + " MB  errors=" + report.summary.totalErrors);
            ok = report.summary.result == BuildResult.Succeeded;
        }
        catch (System.Exception e)
        {
            Debug.LogError("BUILD FAILED: " + e);
        }
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
    }

    /// <summary>Collects every model the game loads by name so a built game can find them.</summary>
    static void MakeCatalog()
    {
        var names = new List<string>();
        var objs = new List<GameObject>();

        foreach (string kit in new[] { "Industrial", "Commercial", "Suburban", "Roads", "Car" })
        {
            string dir = "Assets/Kenney/" + kit + "/FBX";
            if (!Directory.Exists(dir)) continue;
            foreach (string f in Directory.GetFiles(dir, "*.fbx"))
            {
                string path = f.Replace('\\', '/');
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                names.Add(kit + "/" + Path.GetFileNameWithoutExtension(path));
                objs.Add(go);
            }
        }

        var clipModels = new List<string>();
        var clips = new List<AnimationClip>();
        if (Directory.Exists("Assets/Quaternius"))
            foreach (string kitDir in Directory.GetDirectories("Assets/Quaternius"))
            {
                string kit = Path.GetFileName(kitDir);
                string dir = kitDir.Replace('\\', '/') + "/FBX";
                if (!Directory.Exists(dir)) continue;
                foreach (string f in Directory.GetFiles(dir, "*.fbx"))
                {
                    string path = f.Replace('\\', '/');
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go == null) continue;
                    string key = kit + "/" + Path.GetFileNameWithoutExtension(path);
                    names.Add(key); objs.Add(go);
                    var walk = AssetLib.WalkClip(key);
                    if (walk != null) { clipModels.Add(key); clips.Add(walk); }
                }
            }

        // Kenney Blocky Characters (the walking citizens)
        if (Directory.Exists("Assets/Kenney/People/FBX"))
            foreach (string f in Directory.GetFiles("Assets/Kenney/People/FBX", "*.fbx"))
            {
                string path = f.Replace('\\', '/');
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                string key = "People/" + Path.GetFileNameWithoutExtension(path);
                names.Add(key); objs.Add(go);
                var walk = AssetLib.WalkClip(key);
                if (walk != null) { clipModels.Add(key); clips.Add(walk); }
            }

        foreach (string root in new[] { "Assets/Pandazole_Ultimate_Pack", "Assets/LowPolyCityFree", "Assets/Awbmecreations" })
        {
            if (!Directory.Exists(root)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("Demo") || names.Contains(name)) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                names.Add(name);
                objs.Add(go);
            }
        }

        var cat = ScriptableObject.CreateInstance<AssetCatalog>();
        cat.names = names.ToArray();
        cat.prefabs = objs.ToArray();
        cat.clipModels = clipModels.ToArray();
        cat.walkClips = clips.ToArray();
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.DeleteAsset("Assets/Resources/AssetCatalog.asset");
        AssetDatabase.CreateAsset(cat, "Assets/Resources/AssetCatalog.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("Catalog: " + names.Count + " models");
        CheckCatalog(names, clipModels);
    }

    /// <summary>
    /// A built game finds models only through the catalog. This lists what the game asks for by name that the
    /// catalog lacks (Builds/catalog_report.txt). Missing models are not fatal: the game falls back to
    /// generated buildings and simple figures, but the report says what you would see differently.
    /// </summary>
    static void CheckCatalog(List<string> names, List<string> walkers)
    {
        var have = new HashSet<string>(names);
        var missing = new List<string>();
        void Need(string n) { if (!have.Contains(n)) missing.Add(n); }

        // street props used by parks, lamps and lots
        foreach (string n in new[] { "SM_LPC_Park_TreeBroadleafMature_01", "SM_LPC_Park_TreeBroadleafSpreading_01", "SM_LPC_Park_TreeBroadleafYoung_01",
                                     "SM_LPC_Park_FlowerBedRound_01", "SM_LPC_Street_BenchStreetSlat_01", "SM_LPC_Street_StreetBinRound_01",
                                     "SM_LPC_Park_BushRoundMedium_01", "Prop_Bush_01", "Prop_Bush_02", "Prop_OilBerrel_01", "SM_LPC_Dress_WheelieBinSingle_01" })
            Need(n);
        // the cars the traffic picks from
        int cars = 0;
        foreach (string n in new[] { "Car/sedan", "Car/taxi", "Car/suv", "Car/van", "Car/delivery", "Car/truck", "Car/hatchback-sports" }) if (have.Contains(n)) cars++; else missing.Add(n);
        int fallbackCars = 0;
        foreach (string n in new[] { "Hatchback Car_15", "Classic Car_9", "N Van_10", "Pick Up_11", "Sport Car_39" }) if (have.Contains(n)) fallbackCars++;
        string problems = "";
        if (cars == 0 && fallbackCars == 0) problems += "ERROR: no car models in the catalog, so there will be no traffic.\n";
        if (walkers.Count == 0) problems += "WARNING: no animated people in the catalog, pedestrians will be simple blocks.\n";
        if (names.Count < 200) problems += "WARNING: the catalog only has " + names.Count + " models; the asset packs may be missing from the project.\n";

        string report = "Catalog report " + System.DateTime.Now + "\nModels: " + names.Count + "   animated people: " + walkers.Count + "   cars: " + cars + " (+" + fallbackCars + " fallback)\n"
                        + (missing.Count == 0 ? "All named props and cars are present.\n" : "Not in the catalog (the game skips them): " + string.Join(", ", missing) + "\n") + problems;
        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/catalog_report.txt", report);
        if (problems.Contains("ERROR")) Debug.LogError(report); else if (missing.Count > 0 || problems.Length > 0) Debug.LogWarning(report); else Debug.Log("Catalog check passed");
    }

    /// <summary>
    /// Materials made at run time need shader variants (normal map, roughness map, occlusion map) that Unity
    /// would otherwise leave out of the build. A material in Resources that uses them keeps them in.
    /// </summary>
    static void KeepShaderVariants()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) { Debug.LogWarning("Lit shader not found"); return; }
        string[][] sets =
        {
            new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP" },
            new[] { "_NORMALMAP" },
            new[] { "_DETAIL_MULX2" },
            new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP" },
            new[] { "_EMISSION" },
            new[] { "_ALPHATEST_ON" },                 // photo-scanned tree foliage
            new[] { "_NORMALMAP" , "_ALPHATEST_ON" },
            new string[0],                              // plain colours (bark without textures, instanced)
            // building materials carry a weathering layer (the detail map) over their photo textures
            new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_DETAIL_MULX2" },
            new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_DETAIL_MULX2" },
            new[] { "_NORMALMAP", "_DETAIL_MULX2" },
            new[] { "_NORMALMAP", "_OCCLUSIONMAP", "_DETAIL_MULX2" },
            new[] { "_NORMALMAP", "_OCCLUSIONMAP" },
        };
        for (int i = 0; i < sets.Length; i++)
        {
            string path = "Assets/Resources/PBR/KeywordKeeper" + i + ".mat";
            AssetDatabase.DeleteAsset(path);
            var m = new Material(sh);
            foreach (var k in sets[i]) m.EnableKeyword(k);
            if (System.Array.IndexOf(sets[i], "_ALPHATEST_ON") >= 0) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cull", 0f); }
            m.enableInstancing = true;                  // trees are drawn with GPU instancing
            AssetDatabase.CreateAsset(m, path);
        }
        // the ground is a Unity Terrain painted with photo layers (normal + mask maps)
        var ter = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (ter != null)
        {
            string[][] tsets = { new[] { "_NORMALMAP", "_MASKMAP" }, new[] { "_NORMALMAP", "_MASKMAP", "_TERRAIN_INSTANCED_PERPIXEL_NORMAL" }, new[] { "_NORMALMAP" } };
            for (int i = 0; i < tsets.Length; i++)
            {
                string path = "Assets/Resources/PBR/TerrainKeeper" + i + ".mat";
                AssetDatabase.DeleteAsset(path);
                var m = new Material(ter);
                foreach (var k in tsets[i]) m.EnableKeyword(k);
                m.enableInstancing = true;
                AssetDatabase.CreateAsset(m, path);
            }
        }
        else Debug.LogWarning("Terrain/Lit shader not found: the realistic ground will fall back to the old mesh");
        AssetDatabase.SaveAssets();
    }

    /// <summary>Shaders the game looks up by name must be packed into the build.</summary>
    static void IncludeShaders()
    {
        Object gs = null;
        try { gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset"); } catch { }
        if (gs == null)
        {
            Debug.LogWarning("Could not open GraphicsSettings; shaders may be missing in the build");
            return;
        }
        var so = new SerializedObject(gs);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (string n in new[]
        {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit",
            "Skybox/Procedural", "Sprites/Default"
        })
        {
            Shader sh = Shader.Find(n);
            if (sh == null) { Debug.LogWarning("Shader not found: " + n); continue; }
            bool has = false;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
            if (has) continue;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
}
