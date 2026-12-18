using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using ViceCity;

[InitializeOnLoad]
public static class ViceCityProjectBuilder
{
    private const string OutputExePath = @"c:\Users\prann\Downloads\JVL_City_Windows_Release\ViceCity_Windows_Build\ViceCityGame.exe";

    static ViceCityProjectBuilder()
    {
        EditorApplication.update += TryAutoBuildOnOpen;
    }

    private static void TryAutoBuildOnOpen()
    {
        if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= TryAutoBuildOnOpen;

        if (!File.Exists(Path.Combine(Application.dataPath, "Scenes/ViceCity.unity")))
        {
            try
            {
                RebuildSceneOnly();
            }
            catch (Exception ex)
            {
                Debug.LogError("AUTO_SCENE_BUILD_FAILED: " + ex);
            }
        }
    }

    private static readonly string[] RequiredModels =
    {
        "MainCharacter_Tommy",
        "NPC_Character",
        "ViceCheetah_Car",
        "ViceCruiser_Car",
        "ArtDecoHotel",
        "MiamiSkyscraper",
        "PalmTree",
        "PineTree",
        "StreetLampNeon",
        "Weapon_Pistol",
        "Weapon_SMG",
        "Weapon_Shotgun",
        "Weapon_AssaultRifle",
        "BriefcasePickup",
        "ViceGunShop_Building",
        "ViceSupermarket_Building",
        "TommyHome_Mansion",
        "ViceBank_Building"
    };

    private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

    public static void BuildAllCLI()
    {
        try
        {
            BuildAll();
            Debug.Log("BUILD_SUCCEEDED");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            Debug.LogError("BUILD_FAILED: " + ex);
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("ViceCity/1. Rebuild & Open Vice City Scene")]
    public static void RebuildSceneOnly()
    {
        EnsureFolders();
        ConfigureFBXImporters();
        CreateMaterials();
        BuildWorldScene();
    }

    [MenuItem("ViceCity/2. Build Complete Game & Windows EXE")]
    public static void BuildAll()
    {
        try
        {
            EnsureFolders();
            ConfigureFBXImporters();
            CreateMaterials();
            BuildWorldScene();
            BuildWindowsPlayer();
            Debug.Log("BUILD_SUCCEEDED");
        }
        catch (Exception ex)
        {
            Debug.LogError("BUILD_FAILED: " + ex);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw;
        }
    }

    private static void EnsureFolders()
    {
        string[] dirs = { "Assets/Materials", "Assets/Scenes", "Assets/Models" };
        foreach (string d in dirs)
        {
            if (!AssetDatabase.IsValidFolder(d))
            {
                Directory.CreateDirectory(Path.Combine(Application.dataPath, d.Replace("Assets/", "")));
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(OutputExePath));
        AssetDatabase.Refresh();
    }

    private static void ConfigureFBXImporters()
    {
        foreach (string modelName in RequiredModels)
        {
            string path = $"Assets/Models/{modelName}.fbx";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }
    }

    private static void CreateMaterials()
    {
        Mats.Clear();
        Mats["Mat_Asphalt"] = MakeMat("Mat_Asphalt", new Color(0.14f, 0.14f, 0.17f), 0f, 0.15f);
        Mats["Mat_Sidewalk"] = MakeMat("Mat_Sidewalk", new Color(0.55f, 0.54f, 0.58f), 0f, 0.2f);
        Mats["Mat_RoadLineYellow"] = MakeMat("Mat_RoadLineYellow", new Color(0.98f, 0.80f, 0.18f), 0f, 0.3f, new Color(0.4f, 0.3f, 0.05f));
        Mats["Mat_OceanWater"] = MakeMat("Mat_OceanWater", new Color(0.04f, 0.58f, 0.72f), 0.25f, 0.88f, new Color(0.01f, 0.15f, 0.22f));
        Mats["Mat_BeachSand"] = MakeMat("Mat_BeachSand", new Color(0.92f, 0.84f, 0.62f), 0f, 0.15f);
        Mats["Mat_ForestGrass"] = MakeMat("Mat_ForestGrass", new Color(0.10f, 0.30f, 0.14f), 0f, 0.15f);
        Mats["Mat_MountainRock"] = MakeMat("Mat_MountainRock", new Color(0.30f, 0.28f, 0.33f), 0f, 0.2f);

        Mats["Mat_TommyShirt"] = MakeMat("Mat_TommyShirt", new Color(0.06f, 0.78f, 0.86f), 0.05f, 0.45f);
        Mats["Mat_Denim"] = MakeMat("Mat_Denim", new Color(0.14f, 0.25f, 0.48f), 0f, 0.25f);
        Mats["Mat_Skin"] = MakeMat("Mat_Skin", new Color(0.86f, 0.63f, 0.47f), 0f, 0.35f);
        Mats["Mat_HairDark"] = MakeMat("Mat_HairDark", new Color(0.08f, 0.06f, 0.05f), 0f, 0.3f);
        Mats["Mat_Sunglasses"] = MakeMat("Mat_Sunglasses", new Color(0.04f, 0.04f, 0.06f), 0.7f, 0.9f);
        Mats["Mat_Gold"] = MakeMat("Mat_Gold", new Color(0.98f, 0.78f, 0.22f), 0.9f, 0.8f, new Color(0.3f, 0.22f, 0.04f));
        Mats["Mat_White"] = MakeMat("Mat_White", new Color(0.94f, 0.95f, 0.97f), 0f, 0.45f);
        Mats["Mat_ShirtInner"] = MakeMat("Mat_ShirtInner", new Color(0.94f, 0.94f, 0.96f), 0f, 0.4f);
        Mats["Mat_SuitMain"] = MakeMat("Mat_SuitMain", new Color(0.82f, 0.22f, 0.44f), 0f, 0.4f);

        Mats["Mat_StuccoPink"] = MakeMat("Mat_StuccoPink", new Color(0.96f, 0.76f, 0.84f), 0f, 0.25f);
        Mats["Mat_StuccoMint"] = MakeMat("Mat_StuccoMint", new Color(0.70f, 0.92f, 0.86f), 0f, 0.25f);
        Mats["Mat_StuccoCream"] = MakeMat("Mat_StuccoCream", new Color(0.94f, 0.88f, 0.76f), 0f, 0.25f);
        Mats["Mat_StuccoLavender"] = MakeMat("Mat_StuccoLavender", new Color(0.82f, 0.76f, 0.95f), 0f, 0.25f);
        Mats["Mat_TrimWhite"] = MakeMat("Mat_TrimWhite", new Color(0.92f, 0.93f, 0.96f), 0.05f, 0.45f);
        Mats["Mat_BankMarble"] = MakeMat("Mat_BankMarble", new Color(0.93f, 0.91f, 0.87f), 0.1f, 0.65f);

        Mats["Mat_NeonPink"] = MakeMat("Mat_NeonPink", new Color(1f, 0.18f, 0.62f), 0f, 0.9f, new Color(1f, 0.18f, 0.62f) * 2.4f);
        Mats["Mat_NeonCyan"] = MakeMat("Mat_NeonCyan", new Color(0.0f, 0.94f, 1.0f), 0f, 0.9f, new Color(0.0f, 0.94f, 1.0f) * 2.4f);
        Mats["Mat_NeonGold"] = MakeMat("Mat_NeonGold", new Color(1.0f, 0.80f, 0.16f), 0f, 0.9f, new Color(1.0f, 0.80f, 0.16f) * 2.2f);
        Mats["Mat_WindowWarm"] = MakeMat("Mat_WindowWarm", new Color(1.0f, 0.82f, 0.45f), 0.2f, 0.7f, new Color(0.9f, 0.68f, 0.25f) * 1.1f);
        Mats["Mat_WindowCyan"] = MakeMat("Mat_WindowCyan", new Color(0.15f, 0.68f, 0.88f), 0.55f, 0.85f, new Color(0.10f, 0.48f, 0.75f) * 0.9f);
        Mats["Mat_Headlight"] = MakeMat("Mat_Headlight", Color.white, 0f, 0.9f, new Color(1f, 0.95f, 0.78f) * 2.4f);
        Mats["Mat_Taillight"] = MakeMat("Mat_Taillight", Color.red, 0f, 0.9f, new Color(1f, 0.08f, 0.15f) * 2.6f);
        Mats["Mat_SirenRed"] = MakeMat("Mat_SirenRed", Color.red, 0f, 0.9f, Color.red * 2.5f);
        Mats["Mat_SirenBlue"] = MakeMat("Mat_SirenBlue", new Color(0.15f, 0.5f, 1f), 0f, 0.9f, new Color(0.15f, 0.5f, 1f) * 2.5f);

        Mats["Mat_CarWhite"] = MakeMat("Mat_CarWhite", new Color(0.96f, 0.96f, 0.98f), 0.55f, 0.82f);
        Mats["Mat_CarMiamiPink"] = MakeMat("Mat_CarMiamiPink", new Color(1.0f, 0.22f, 0.62f), 0.55f, 0.82f);
        Mats["Mat_CarSunsetRed"] = MakeMat("Mat_CarSunsetRed", new Color(0.95f, 0.22f, 0.20f), 0.55f, 0.82f);
        Mats["Mat_CarGold"] = MakeMat("Mat_CarGold", new Color(0.98f, 0.78f, 0.18f), 0.65f, 0.85f);
        Mats["Mat_CarCyan"] = MakeMat("Mat_CarCyan", new Color(0.06f, 0.86f, 0.95f), 0.55f, 0.82f);
        Mats["Mat_CarPoliceNavy"] = MakeMat("Mat_CarPoliceNavy", new Color(0.10f, 0.18f, 0.40f), 0.45f, 0.75f);
        Mats["Mat_CarGlass"] = MakeMat("Mat_CarGlass", new Color(0.06f, 0.10f, 0.16f), 0.85f, 0.95f);
        Mats["Mat_Chrome"] = MakeMat("Mat_Chrome", new Color(0.84f, 0.88f, 0.92f), 0.92f, 0.88f);
        Mats["Mat_Tire"] = MakeMat("Mat_Tire", new Color(0.07f, 0.07f, 0.08f), 0f, 0.2f);

        Mats["Mat_Bark"] = MakeMat("Mat_Bark", new Color(0.42f, 0.29f, 0.19f), 0f, 0.15f);
        Mats["Mat_PalmLeaf"] = MakeMat("Mat_PalmLeaf", new Color(0.14f, 0.58f, 0.22f), 0f, 0.35f);
        Mats["Mat_PineLeaf"] = MakeMat("Mat_PineLeaf", new Color(0.08f, 0.34f, 0.16f), 0f, 0.28f);
        Mats["Mat_GunMetal"] = MakeMat("Mat_GunMetal", new Color(0.15f, 0.16f, 0.20f), 0.85f, 0.65f);
        Mats["Mat_GripDark"] = MakeMat("Mat_GripDark", new Color(0.08f, 0.08f, 0.09f), 0f, 0.3f);
        Mats["Mat_BriefcaseGold"] = MakeMat("Mat_BriefcaseGold", new Color(0.30f, 0.20f, 0.11f), 0.2f, 0.5f);

        Color[] crowdPalette =
        {
            new Color(0.98f, 0.28f, 0.62f),
            new Color(0.08f, 0.85f, 0.94f),
            new Color(0.98f, 0.80f, 0.25f),
            new Color(0.35f, 0.92f, 0.65f),
            new Color(0.95f, 0.94f, 0.96f),
            new Color(0.55f, 0.42f, 0.96f)
        };
        for (int i = 0; i < 6; i++)
        {
            Mats[$"Mat_Crowd{i}"] = MakeMat($"Mat_Crowd{i}", crowdPalette[i], 0f, 0.4f);
        }

        AssetDatabase.SaveAssets();
    }

    private static Material MakeMat(string name, Color col, float metallic, float smoothness, Color? emission = null)
    {
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = col;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        mat.enableInstancing = true;
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject LoadModel(string modelName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{modelName}.fbx");
        if (prefab == null) throw new Exception($"Missing FBX model: Assets/Models/{modelName}.fbx");
        return prefab;
    }

    private static void ApplyViceMaterials(GameObject root, Material bodyPaintOverride = null, Material stuccoOverride = null)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] shared = r.sharedMaterials;
            Material[] mapped = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                string mName = shared[i] != null ? shared[i].name : "";
                Material resolved = shared[i];

                if (bodyPaintOverride != null && mName.Contains("CarBody")) resolved = bodyPaintOverride;
                else if (stuccoOverride != null && mName.Contains("StuccoPastel")) resolved = stuccoOverride;
                else
                {
                    foreach (var kv in Mats)
                    {
                        if (mName.Contains(kv.Key))
                        {
                            resolved = kv.Value;
                            break;
                        }
                    }
                }
                mapped[i] = resolved;
            }
            r.sharedMaterials = mapped;
        }
    }

    private static void BuildWorldScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. 80s Vice Sunset Sky & Lighting
        Material skyMat = new Material(Shader.Find("Skybox/Procedural"));
        skyMat.SetColor("_SkyTint", new Color(0.55f, 0.24f, 0.62f));
        skyMat.SetColor("_GroundColor", new Color(0.12f, 0.08f, 0.22f));
        skyMat.SetFloat("_AtmosphereThickness", 1.35f);
        skyMat.SetFloat("_Exposure", 1.15f);
        AssetDatabase.DeleteAsset("Assets/Materials/ViceSunsetSky.mat");
        AssetDatabase.CreateAsset(skyMat, "Assets/Materials/ViceSunsetSky.mat");
        RenderSettings.skybox = skyMat;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.95f, 0.46f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.30f, 0.78f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.10f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.24f, 0.14f, 0.36f);
        RenderSettings.fogDensity = 0.00085f;

        GameObject sunGo = new GameObject("ViceSunset_DirectionalLight");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.72f, 0.56f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(26f, -125f, 0f);

        // 2. Ground Planes: Big City, Beach, Ocean, Emerald Pine Forest, & Mountain Mesh
        CreateFlatSlab("CityGround_Asphalt", new Vector3(50f, -0.25f, 0f), new Vector3(840f, 0.5f, 1300f), Mats["Mat_Asphalt"], true);
        CreateFlatSlab("ViceBeach_Sand", new Vector3(440f, -0.22f, 0f), new Vector3(130f, 0.5f, 1300f), Mats["Mat_BeachSand"], true);
        CreateFlatSlab("AtlanticOcean_Water", new Vector3(680f, -0.35f, 0f), new Vector3(360f, 0.5f, 1400f), Mats["Mat_OceanWater"], false);
        CreateFlatSlab("EmeraldForest_Ground", new Vector3(-430f, -0.26f, 0f), new Vector3(240f, 0.5f, 1350f), Mats["Mat_ForestGrass"], true);

        // Forest-to-Mountain Asphalt Highway
        CreateFlatSlab("ForestHighway", new Vector3(-415f, -0.18f, 160f), new Vector3(160f, 0.4f, 18f), Mats["Mat_Asphalt"], true);

        // World Boundaries (invisible physics barriers so skybox/ocean/mountains stay unobstructed)
        CreateFlatSlab("Boundary_EastBeach", new Vector3(510f, 4f, 0f), new Vector3(4f, 12f, 1350f), Mats["Mat_NeonCyan"], true).GetComponent<Renderer>().enabled = false;
        CreateFlatSlab("Boundary_WestMtn", new Vector3(-780f, 60f, 0f), new Vector3(6f, 150f, 1350f), Mats["Mat_MountainRock"], true).GetComponent<Renderer>().enabled = false;
        CreateFlatSlab("Boundary_North", new Vector3(-140f, 40f, 640f), new Vector3(1350f, 120f, 6f), Mats["Mat_MountainRock"], true).GetComponent<Renderer>().enabled = false;
        CreateFlatSlab("Boundary_South", new Vector3(-140f, 40f, -640f), new Vector3(1350f, 120f, 6f), Mats["Mat_MountainRock"], true).GetComponent<Renderer>().enabled = false;

        // Procedural Mountain Range Mesh + Collider (with driveable ramp to (-640, 52, 260))
        BuildMountainTerrain();

        // 3. City Road Lines & Sidewalk Districts
        BuildCityRoadMarkings();

        // 4. Load All 18 FBX Prefabs
        GameObject tommyPrefab = LoadModel("MainCharacter_Tommy");
        GameObject npcPrefab = LoadModel("NPC_Character");
        GameObject cheetahPrefab = LoadModel("ViceCheetah_Car");
        GameObject cruiserPrefab = LoadModel("ViceCruiser_Car");
        GameObject hotelPrefab = LoadModel("ArtDecoHotel");
        GameObject towerPrefab = LoadModel("MiamiSkyscraper");
        GameObject palmPrefab = LoadModel("PalmTree");
        GameObject pinePrefab = LoadModel("PineTree");
        GameObject lampPrefab = LoadModel("StreetLampNeon");
        GameObject pistolPrefab = LoadModel("Weapon_Pistol");
        GameObject smgPrefab = LoadModel("Weapon_SMG");
        GameObject shotgunPrefab = LoadModel("Weapon_Shotgun");
        GameObject riflePrefab = LoadModel("Weapon_AssaultRifle");
        GameObject briefcasePrefab = LoadModel("BriefcasePickup");
        GameObject gunShopPrefab = LoadModel("ViceGunShop_Building");
        GameObject marketPrefab = LoadModel("ViceSupermarket_Building");
        GameObject homePrefab = LoadModel("TommyHome_Mansion");
        GameObject bankPrefab = LoadModel("ViceBank_Building");

        // 5. Big City Buildings (Ocean Drive + Downtown + Uptown)
        BuildCitySkyline(hotelPrefab, towerPrefab, palmPrefab, lampPrefab);

        // 6. Emerald Pine Forest Trees (460 trees!)
        BuildForestAndMountainsFlora(pinePrefab, palmPrefab);

        // 7. 4 Walk-In Enterable Landmark Buildings
        BuildEnterableLandmarks(homePrefab, gunShopPrefab, marketPrefab, bankPrefab, cheetahPrefab, briefcasePrefab);

        // 8. Pay 'n' Spray Neon Garage
        BuildPayNSprayGarage(new Vector3(-95f, 0f, -110f));

        // 9. Vice Port Docks & Starfish Cartel Plaza Landmarks
        BuildDistrictProps(briefcasePrefab);

        // 10. Vehicles (Parked + Cruising AI Traffic + Police)
        BuildVehicles(cheetahPrefab, cruiserPrefab);

        // 11. Main Character Tommy
        GameObject tommyGo = UnityEngine.Object.Instantiate(tommyPrefab, new Vector3(97f, 0.25f, -45f), Quaternion.Euler(0f, -90f, 0f));
        tommyGo.name = "TommyPlayer";
        ApplyViceMaterials(tommyGo);
        TommyPlayerController player = tommyGo.AddComponent<TommyPlayerController>();
        player.PistolModelPrefab = pistolPrefab;
        player.SMGModelPrefab = smgPrefab;
        player.ShotgunModelPrefab = shotgunPrefab;
        player.AssaultRifleModelPrefab = riflePrefab;
        AttachMinimapBlip(tommyGo, new Color(0.05f, 0.96f, 1f), 6.5f);

        // 12. Cameras & EventSystem
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera mainCamComp = camGo.AddComponent<Camera>();
        camGo.transform.position = new Vector3(103f, 2.7f, -41f);
        camGo.transform.LookAt(new Vector3(93f, 1.3f, -41f));
        camGo.AddComponent<AudioListener>();
        ViceCameraController vCam = camGo.AddComponent<ViceCameraController>();
        vCam.PlayerTarget = tommyGo.transform;
        vCam.SetInitialYaw(-90f);

        RenderTexture rt = new RenderTexture(256, 256, 16);
        rt.name = "MinimapRT";
        AssetDatabase.DeleteAsset("Assets/Materials/MinimapRT.renderTexture");
        AssetDatabase.CreateAsset(rt, "Assets/Materials/MinimapRT.renderTexture");

        GameObject miniCamGo = new GameObject("MinimapCamera");
        Camera miniCam = miniCamGo.AddComponent<Camera>();
        miniCam.orthographic = true;
        miniCam.orthographicSize = 85f;
        miniCam.transform.position = new Vector3(97f, 110f, -45f);
        miniCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        miniCam.targetTexture = rt;
        miniCam.clearFlags = CameraClearFlags.SolidColor;
        miniCam.backgroundColor = new Color(0.06f, 0.04f, 0.14f, 1f);
        miniCam.cullingMask = ~0;
        MinimapCameraFollow miniFollow = miniCamGo.AddComponent<MinimapCameraFollow>();
        miniFollow.Target = tommyGo.transform;

        GameObject evtGo = new GameObject("EventSystem");
        evtGo.AddComponent<EventSystem>();
        evtGo.AddComponent<StandaloneInputModule>();

        // 13. GameSystems (Audio, Wanted, 10,000 NPC MegaCrowd, 7 Missions, HUD)
        GameObject sysGo = new GameObject("GameSystems");
        sysGo.AddComponent<ViceAudioSynthesizer>();

        WantedSystem wanted = sysGo.AddComponent<WantedSystem>();
        wanted.NPCPrefab = npcPrefab;
        wanted.PoliceCruiserPrefab = cruiserPrefab;
        wanted.PoliceSpawnPoints = new[]
        {
            new Vector3(90f, 0f, 20f),
            new Vector3(25f, 0f, -35f),
            new Vector3(-45f, 0f, 15f),
            new Vector3(-125f, 0f, -55f),
            new Vector3(-125f, 0f, 95f),
            new Vector3(-205f, 0f, 15f)
        };

        MegaCrowdManager crowd = sysGo.AddComponent<MegaCrowdManager>();
        crowd.ArticulatedNPCPrefab = npcPrefab;
        crowd.CrowdSkinMaterial = Mats["Mat_Skin"];
        crowd.CrowdOutfitMaterials = new[]
        {
            Mats["Mat_Crowd0"], Mats["Mat_Crowd1"], Mats["Mat_Crowd2"],
            Mats["Mat_Crowd3"], Mats["Mat_Crowd4"], Mats["Mat_Crowd5"]
        };

        MissionManager missions = sysGo.AddComponent<MissionManager>();
        missions.NPCPrefab = npcPrefab;
        missions.BriefcasePrefab = briefcasePrefab;
        missions.CheetahPrefab = cheetahPrefab;

        ViceHUDManager hud = sysGo.AddComponent<ViceHUDManager>();
        hud.MinimapTexture = rt;

        // 14. Capture Previews, Save Scene & Register in BuildSettings
        CaptureScenePreviews(mainCamComp);
        string scenePath = "Assets/Scenes/ViceCity.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        AssetDatabase.SaveAssets();

        VerifySceneAssertions();
    }

    private static void CaptureScenePreviews(Camera cam)
    {
        if (cam == null) return;
        const string outDir = @"C:\Users\prann\.gemini\antigravity\brain\a33d82a8-7f4a-4d75-8861-9f866768d98f";
        Directory.CreateDirectory(outDir);

        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        RenderTexture previewRt = new RenderTexture(1280, 720, 24);
        Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        try
        {
            cam.targetTexture = previewRt;

            // 1. Ocean Drive, Tommy upright, White Vice Cheetah & Villa
            cam.transform.position = new Vector3(91f, 2.2f, -49f);
            cam.transform.LookAt(new Vector3(101f, 1.4f, -42f));
            cam.Render();
            RenderTexture.active = previewRt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "preview_ocean_drive.png"), tex.EncodeToPNG());

            // 2. Vice National Bank, Pink Getaway Cheetah & Downtown Skyscrapers
            cam.transform.position = new Vector3(-103f, 3.2f, 6f);
            cam.transform.LookAt(new Vector3(-85f, 4.5f, 36f));
            cam.Render();
            RenderTexture.active = previewRt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "preview_bank_downtown.png"), tex.EncodeToPNG());

            // 3. Emerald Pine Forest, Highway & Vice Ridge Mountains
            cam.transform.position = new Vector3(-345f, 18f, 120f);
            cam.transform.LookAt(new Vector3(-580f, 36f, 220f));
            cam.Render();
            RenderTexture.active = previewRt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "preview_forest_mountains.png"), tex.EncodeToPNG());
        }
        finally
        {
            cam.transform.position = new Vector3(103f, 2.7f, -41f);
            cam.transform.LookAt(new Vector3(93f, 1.3f, -41f));
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(previewRt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    private static GameObject CreateFlatSlab(string name, Vector3 pos, Vector3 scale, Material mat, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider)
        {
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        return go;
    }

    private static void BuildMountainTerrain()
    {
        int res = 120;
        float minX = -780f, maxX = -465f;
        float minZ = -580f, maxZ = 640f;

        Mesh mesh = new Mesh();
        mesh.name = "GeneratedMountainMesh";
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        Vector3[] verts = new Vector3[(res + 1) * (res + 1)];
        Vector2[] uvs = new Vector2[verts.Length];
        int[] tris = new int[res * res * 6];

        for (int z = 0; z <= res; z++)
        {
            float tz = z / (float)res;
            float wz = Mathf.Lerp(minZ, maxZ, tz);
            for (int x = 0; x <= res; x++)
            {
                float tx = x / (float)res;
                float wx = Mathf.Lerp(minX, maxX, tx);
                float wy = MegaCrowdManager.SampleTerrainHeight(wx, wz);
                int idx = z * (res + 1) + x;
                verts[idx] = new Vector3(wx, wy, wz);
                uvs[idx] = new Vector2(tx * 12f, tz * 12f);
            }
        }

        int ti = 0;
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                int v00 = z * (res + 1) + x;
                int v10 = v00 + 1;
                int v01 = v00 + (res + 1);
                int v11 = v01 + 1;

                tris[ti++] = v00; tris[ti++] = v01; tris[ti++] = v10;
                tris[ti++] = v10; tris[ti++] = v01; tris[ti++] = v11;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        AssetDatabase.DeleteAsset("Assets/Models/GeneratedMountainMesh.asset");
        AssetDatabase.CreateAsset(mesh, "Assets/Models/GeneratedMountainMesh.asset");

        GameObject mtnGo = new GameObject("ViceRidge_Mountains");
        mtnGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        mtnGo.AddComponent<MeshRenderer>().sharedMaterial = Mats["Mat_MountainRock"];
        mtnGo.AddComponent<MeshCollider>().sharedMesh = mesh;

        // Summit Hideout Beacon & Pad at (-640, 52, 260)
        CreateFlatSlab("MountainSummit_Pad", new Vector3(-640f, 51.85f, 260f), new Vector3(42f, 0.5f, 42f), Mats["Mat_Asphalt"], true);
        CreateFlatSlab("MountainSummit_Beacon", new Vector3(-640f, 58f, 260f), new Vector3(1.5f, 12f, 1.5f), Mats["Mat_NeonCyan"], false);
    }

    private static void BuildCityRoadMarkings()
    {
        GameObject roadsRoot = new GameObject("CityRoads");
        float[] nsAvenues = { 90f, 25f, -45f, -125f, -205f, -295f };
        foreach (float ax in nsAvenues)
        {
            for (float z = -520f; z <= 520f; z += 18f)
            {
                CreateFlatSlab($"LineNS_{ax}_{z}", new Vector3(ax, 0.02f, z), new Vector3(0.45f, 0.04f, 8f), Mats["Mat_RoadLineYellow"], false)
                    .transform.SetParent(roadsRoot.transform);
            }
        }

        float[] ewStreets = { -240f, -140f, -75f, 15f, 110f, 210f, 330f };
        foreach (float sz in ewStreets)
        {
            for (float x = -330f; x <= 320f; x += 18f)
            {
                CreateFlatSlab($"LineEW_{sz}_{x}", new Vector3(x, 0.02f, sz), new Vector3(8f, 0.04f, 0.45f), Mats["Mat_RoadLineYellow"], false)
                    .transform.SetParent(roadsRoot.transform);
            }
        }
    }

    private static void BuildCitySkyline(GameObject hotelPrefab, GameObject towerPrefab, GameObject palmPrefab, GameObject lampPrefab)
    {
        GameObject cityRoot = new GameObject("CityBuildings");
        Material[] stuccoChoices = { Mats["Mat_StuccoPink"], Mats["Mat_StuccoMint"], Mats["Mat_StuccoCream"], Mats["Mat_StuccoLavender"] };

        // Ocean Drive Hotels (east side of x=90 avenue, x=130, skipping Tommy's Home at z=-45)
        int hIdx = 0;
        for (float z = -340f; z <= 340f; z += 42f)
        {
            if (Mathf.Abs(z - (-45f)) < 26f) continue; // Keep clear for Tommy's Home
            SpawnSolidBuilding(hotelPrefab, $"OceanDrive_Hotel_{hIdx}", new Vector3(132f, 0f, z), Quaternion.Euler(0, -90, 0), new Vector3(16, 14, 14), stuccoChoices[hIdx % 4], cityRoot.transform);
            hIdx++;
        }

        // Downtown & Uptown Skyscrapers & Hotels on block interiors (avoiding avenues & landmark plots)
        float[] blockXs = { 58f, -10f, -85f, -165f, -250f, -330f };
        float[] blockZs = { -320f, -190f, -110f, -30f, 65f, 160f, 270f, 380f, 470f };
        int bIdx = 0;
        foreach (float bx in blockXs)
        {
            foreach (float bz in blockZs)
            {
                // Reserve clear plots for Gun Shop, Supermarket, Bank, Pay n Spray, Docks, Cartel Plaza, and Mountain Highway
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(25f, -95f)) < 36f) continue;
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(25f, 55f)) < 36f) continue;
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(-85f, 40f)) < 40f) continue;
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(-95f, -110f)) < 34f) continue;
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(-210f, -240f)) < 44f) continue;
                if (Vector2.Distance(new Vector2(bx, bz), new Vector2(-180f, 240f)) < 46f) continue;
                if (bx < -270f && Mathf.Abs(bz - 160f) < 35f) continue;

                bool isTower = (bIdx % 2 == 0);
                GameObject pf = isTower ? towerPrefab : hotelPrefab;
                Vector3 colSize = isTower ? new Vector3(17f, 35f, 17f) : new Vector3(15f, 14f, 13f);
                Quaternion rot = Quaternion.Euler(0f, (bIdx % 4) * 90f, 0f);
                SpawnSolidBuilding(pf, $"CityBlock_{bIdx}", new Vector3(bx, 0f, bz), rot, colSize, isTower ? null : stuccoChoices[bIdx % 4], cityRoot.transform);
                bIdx++;
            }
        }

        // Beachfront Palms & Neon Streetlamps
        for (float z = -360f; z <= 360f; z += 30f)
        {
            GameObject palm = UnityEngine.Object.Instantiate(palmPrefab, new Vector3(368f, 0f, z), Quaternion.Euler(0, z * 1.7f, 0), cityRoot.transform);
            ApplyViceMaterials(palm);

            GameObject lamp = UnityEngine.Object.Instantiate(lampPrefab, new Vector3(104f, 0f, z), Quaternion.Euler(0, -90, 0), cityRoot.transform);
            ApplyViceMaterials(lamp);
        }
    }

    private static void SpawnSolidBuilding(GameObject prefab, string name, Vector3 pos, Quaternion rot, Vector3 colliderSize, Material stuccoMat, Transform parent)
    {
        GameObject go = UnityEngine.Object.Instantiate(prefab, pos, rot, parent);
        go.name = name;
        ApplyViceMaterials(go, null, stuccoMat);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
        bc.size = colliderSize;
    }

    private static void BuildForestAndMountainsFlora(GameObject pinePrefab, GameObject palmPrefab)
    {
        GameObject natureRoot = new GameObject("ForestAndMountains_Trees");
        System.Random rng = new System.Random(8086);

        for (int i = 0; i < 460; i++)
        {
            float x = Mathf.Lerp(-720f, -355f, (float)rng.NextDouble());
            float z = Mathf.Lerp(-560f, 560f, (float)rng.NextDouble());

            // Keep Forest Highway (z~160) & Mountain Summit Pad (-640, 260) clear
            if (Mathf.Abs(z - 160f) < 20f && x > -490f) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(-640f, 260f)) < 48f) continue;

            // Keep ramp corridor clear
            Vector2 p = new Vector2(x, z);
            Vector2 a = new Vector2(-470f, 160f);
            Vector2 b = new Vector2(-640f, 260f);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            if (Vector2.Distance(p, a + ab * t) < 18f) continue;

            float y = MegaCrowdManager.SampleTerrainHeight(x, z);
            GameObject pf = (i % 7 == 0 && y < 12f) ? palmPrefab : pinePrefab;
            GameObject tree = UnityEngine.Object.Instantiate(pf, new Vector3(x, y, z), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), natureRoot.transform);
            float scale = 0.85f + (float)rng.NextDouble() * 0.55f;
            tree.transform.localScale = Vector3.one * scale;
            ApplyViceMaterials(tree);
        }
    }

    private static void BuildEnterableLandmarks(GameObject homePrefab, GameObject gunShopPrefab, GameObject marketPrefab, GameObject bankPrefab, GameObject cheetahPrefab, GameObject briefcasePrefab)
    {
        // 1. Tommy's Home Villa (facing -X onto Ocean Drive)
        GameObject home = SpawnWalkInBuilding(homePrefab, "TommyHome_Villa", new Vector3(115f, 0f, -45f), Quaternion.Euler(0, -90, 0), BuildingKind.TommyHome, "Tommy's Starfish Villa", new Vector3(9.5f, 5f, 7.5f), new Color(0.05f, 0.94f, 1f));
        home.GetComponent<EnterableBuildingZone>().CheetahPrefab = cheetahPrefab;

        // 2. Vice Gun Shop (facing +Z onto z=-75 street)
        SpawnWalkInBuilding(gunShopPrefab, "ViceGunShop", new Vector3(25f, 0f, -95f), Quaternion.identity, BuildingKind.GunShop, "Vice Gun Shop", new Vector3(8.5f, 5f, 6.5f), new Color(1f, 0.78f, 0.16f));

        // 3. Vice Supermarket 24/7 (facing -Z onto z=15 street)
        SpawnWalkInBuilding(marketPrefab, "ViceSupermarket", new Vector3(25f, 0f, 55f), Quaternion.Euler(0, 180, 0), BuildingKind.Supermarket, "Vice Mart 24/7", new Vector3(9.5f, 5f, 7.5f), new Color(0.32f, 0.95f, 0.65f));

        // 4. Vice National Bank (facing -Z onto z=15 street, with separate VaultDoor!)
        GameObject bank = SpawnWalkInBuilding(bankPrefab, "ViceNationalBank", new Vector3(-85f, 0f, 40f), Quaternion.Euler(0, 180, 0), BuildingKind.Bank, "Vice National Bank", new Vector3(11.5f, 6f, 10.5f), new Color(1f, 0.86f, 0.2f));
        EnterableBuildingZone bankZone = bank.GetComponent<EnterableBuildingZone>();
        bankZone.LootBriefcasePrefab = briefcasePrefab;
        Transform vaultDoor = bank.transform.Find("VaultDoor");
        if (vaultDoor == null)
        {
            foreach (Transform t in bank.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("VaultDoor")) { vaultDoor = t; break; }
            }
        }
        if (vaultDoor != null)
        {
            bankZone.VaultDoorTransform = vaultDoor;
        }
    }

    private static GameObject SpawnWalkInBuilding(GameObject prefab, string name, Vector3 pos, Quaternion rot, BuildingKind kind, string displayName, Vector3 halfExtents, Color blipColor)
    {
        GameObject go = UnityEngine.Object.Instantiate(prefab, pos, rot);
        go.name = name;
        ApplyViceMaterials(go);

        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.gameObject.name.Contains("VaultDoor"))
            {
                BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>();
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = mf.sharedMesh.bounds.size;
            }
            else
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }

        EnterableBuildingZone zone = go.AddComponent<EnterableBuildingZone>();
        zone.Kind = kind;
        zone.DisplayName = displayName;
        zone.HalfExtents = halfExtents;

        AttachMinimapBlip(go, blipColor, 11f);
        return go;
    }

    private static void BuildPayNSprayGarage(Vector3 pos)
    {
        GameObject root = new GameObject("PayNSpray_Garage");
        root.transform.position = pos;

        CreateFlatSlab("ArchL", pos + new Vector3(-4.2f, 2.5f, 0f), new Vector3(0.8f, 5f, 6f), Mats["Mat_NeonCyan"], true).transform.SetParent(root.transform);
        CreateFlatSlab("ArchR", pos + new Vector3(4.2f, 2.5f, 0f), new Vector3(0.8f, 5f, 6f), Mats["Mat_NeonCyan"], true).transform.SetParent(root.transform);
        CreateFlatSlab("ArchTop", pos + new Vector3(0f, 5.2f, 0f), new Vector3(9.4f, 0.8f, 6f), Mats["Mat_NeonPink"], true).transform.SetParent(root.transform);

        root.AddComponent<PayNSprayZone>();
        AttachMinimapBlip(root, new Color(0.15f, 1f, 0.45f), 10f);
    }

    private static void BuildDistrictProps(GameObject briefcasePrefab)
    {
        // Docks crates at (-210, 0, -240)
        CreateFlatSlab("DocksContainer1", new Vector3(-220f, 1.6f, -246f), new Vector3(8f, 3.2f, 3f), Mats["Mat_CarSunsetRed"], true);
        CreateFlatSlab("DocksContainer2", new Vector3(-200f, 1.6f, -246f), new Vector3(8f, 3.2f, 3f), Mats["Mat_NeonCyan"], true);
        // Starfish Cartel Plaza pillars at (-180, 0, 240)
        CreateFlatSlab("PlazaStage", new Vector3(-180f, 0.25f, 240f), new Vector3(26f, 0.5f, 26f), Mats["Mat_BankMarble"], true);
    }

    private static void BuildVehicles(GameObject cheetahPrefab, GameObject cruiserPrefab)
    {
        // Tommy's Hero White Vice Cheetah outside Tommy's Villa
        SpawnCar(cheetahPrefab, "Tommy_ViceCheetah", new Vector3(93f, 0.25f, -38f), Quaternion.Euler(0, 0, 0), "Tommy's Vice Cheetah", Mats["Mat_CarWhite"], false, VehicleControlMode.Parked, null);

        // Parked Vice Cheetahs near landmarks (including Bank Getaway & Mountain Summit!)
        SpawnCar(cheetahPrefab, "BankGetaway_Cheetah", new Vector3(-97f, 0.25f, 14f), Quaternion.Euler(0, -90, 0), "Miami Pink Cheetah", Mats["Mat_CarMiamiPink"], false, VehicleControlMode.Parked, null);
        SpawnCar(cheetahPrefab, "GunShop_Cheetah", new Vector3(36f, 0.25f, -75f), Quaternion.Euler(0, 90, 0), "Sunset Red Cheetah", Mats["Mat_CarSunsetRed"], false, VehicleControlMode.Parked, null);
        SpawnCar(cheetahPrefab, "Market_Cheetah", new Vector3(14f, 0.25f, 16f), Quaternion.Euler(0, -90, 0), "Vice Cyan Cheetah", Mats["Mat_CarCyan"], false, VehicleControlMode.Parked, null);
        SpawnCar(cheetahPrefab, "Summit_Cheetah", new Vector3(-650f, 52.35f, 255f), Quaternion.Euler(0, 120, 0), "Summit Gold Cheetah", Mats["Mat_CarGold"], false, VehicleControlMode.Parked, null);

        // Parked Police Cruisers
        SpawnCar(cruiserPrefab, "VCPD_Cruiser_1", new Vector3(-45f, 0.25f, -72f), Quaternion.Euler(0, 0, 0), "VCPD Cruiser", Mats["Mat_CarPoliceNavy"], true, VehicleControlMode.Parked, null);
        SpawnCar(cruiserPrefab, "VCPD_Cruiser_2", new Vector3(-125f, 0.25f, 18f), Quaternion.Euler(0, 180, 0), "VCPD Cruiser", Mats["Mat_CarPoliceNavy"], true, VehicleControlMode.Parked, null);

        // Cruising AI Traffic Loops
        Vector3[] outerLoop =
        {
            new Vector3(90f, 0.25f, -140f),
            new Vector3(90f, 0.25f, 210f),
            new Vector3(-125f, 0.25f, 210f),
            new Vector3(-125f, 0.25f, -140f)
        };
        Material[] trafficPaints = { Mats["Mat_CarCyan"], Mats["Mat_CarMiamiPink"], Mats["Mat_CarGold"], Mats["Mat_CarSunsetRed"], Mats["Mat_CarWhite"] };
        for (int i = 0; i < 6; i++)
        {
            Vector3 start = Vector3.Lerp(outerLoop[i % 4], outerLoop[(i + 1) % 4], 0.35f);
            bool useCheetah = i % 3 == 0;
            SpawnCar(useCheetah ? cheetahPrefab : cruiserPrefab, $"TrafficCar_{i}", start, Quaternion.identity, useCheetah ? "Vice Cheetah" : "Vice Sedan", trafficPaints[i % trafficPaints.Length], false, VehicleControlMode.AITraffic, outerLoop);
        }
    }

    private static void SpawnCar(GameObject prefab, string name, Vector3 pos, Quaternion rot, string displayName, Material paint, bool isPolice, VehicleControlMode mode, Vector3[] waypoints)
    {
        GameObject go = UnityEngine.Object.Instantiate(prefab, pos, rot);
        go.name = name;
        ApplyViceMaterials(go, paint);
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.72f, 0f);
        bc.size = new Vector3(2.0f, 1.15f, 4.4f);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 1350f;

        ViceVehicleController vc = go.AddComponent<ViceVehicleController>();
        vc.VehicleName = displayName;
        vc.SetPoliceMode(isPolice);
        vc.Mode = mode;
        vc.Waypoints = waypoints;
        AttachMinimapBlip(go, isPolice ? new Color(0.25f, 0.6f, 1f) : Color.white, 4.2f);
    }

    private static void AttachMinimapBlip(GameObject target, Color col, float size)
    {
        GameObject blip = GameObject.CreatePrimitive(PrimitiveType.Quad);
        blip.name = "MinimapBlip";
        UnityEngine.Object.DestroyImmediate(blip.GetComponent<Collider>());
        blip.transform.SetParent(target.transform, false);
        blip.transform.localPosition = new Vector3(0f, 44f, 0f);
        blip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        blip.transform.localScale = new Vector3(size, size, 1f);
        Material m = new Material(Shader.Find("Unlit/Color"));
        m.color = col;
        blip.GetComponent<Renderer>().sharedMaterial = m;
    }

    private static void VerifySceneAssertions()
    {
        if (UnityEngine.Object.FindAnyObjectByType<TommyPlayerController>() == null) throw new Exception("Missing TommyPlayerController in scene!");
        if (UnityEngine.Object.FindAnyObjectByType<MegaCrowdManager>() == null) throw new Exception("Missing MegaCrowdManager in scene!");
        if (UnityEngine.Object.FindAnyObjectByType<MissionManager>() == null) throw new Exception("Missing MissionManager in scene!");
        if (UnityEngine.Object.FindAnyObjectByType<ViceHUDManager>() == null) throw new Exception("Missing ViceHUDManager in scene!");

        EnterableBuildingZone[] zones = UnityEngine.Object.FindObjectsByType<EnterableBuildingZone>();
        if (zones.Length < 4) throw new Exception($"Expected 4 EnterableBuildingZones, found {zones.Length}");
        if (EnterableBuildingZone.BankInstance == null && GameObject.Find("ViceNationalBank") == null)
            throw new Exception("Missing ViceNationalBank!");

        ViceVehicleController[] cars = UnityEngine.Object.FindObjectsByType<ViceVehicleController>();
        if (cars.Length < 10) throw new Exception($"Expected >= 10 vehicles, found {cars.Length}");

        TommyPlayerController player = UnityEngine.Object.FindAnyObjectByType<TommyPlayerController>();
        Bounds tommyBounds = new Bounds(player.transform.position, Vector3.zero);
        foreach (Renderer r in player.GetComponentsInChildren<Renderer>(true))
        {
            if (r.gameObject.name.Contains("MinimapBlip")) continue;
            if (tommyBounds.size == Vector3.zero) tommyBounds = r.bounds;
            else tommyBounds.Encapsulate(r.bounds);
        }
        if (tommyBounds.size.y < 1.4f) throw new Exception($"TommyPlayer is not upright! bounds.size={tommyBounds.size}");

        GameObject tower = GameObject.Find("CityBlock_0");
        if (tower == null) throw new Exception("Missing CityBlock_0 skyscraper!");
        Renderer towerRend = tower.GetComponentInChildren<Renderer>(true);
        if (towerRend == null || towerRend.bounds.size.y < 28f)
            throw new Exception($"CityBlock_0 skyscraper is not upright! bounds.size={towerRend?.bounds.size}");

        Transform headT = player.transform.Find("Head");
        Transform torsoT = player.transform.Find("Torso");
        Transform hipsT = player.transform.Find("Hips");
        Transform legT = player.transform.Find("Leg_L");
        Renderer headR = headT != null ? headT.GetComponent<Renderer>() : null;
        Renderer torsoR = torsoT != null ? torsoT.GetComponent<Renderer>() : null;
        Renderer hipsR = hipsT != null ? hipsT.GetComponent<Renderer>() : null;
        Renderer legR = legT != null ? legT.GetComponent<Renderer>() : null;
        if (headR == null || torsoR == null || hipsR == null || legR == null ||
            !(headR.bounds.center.y > torsoR.bounds.center.y &&
              torsoR.bounds.center.y > hipsR.bounds.center.y &&
              hipsR.bounds.center.y > legR.bounds.center.y))
        {
            throw new Exception($"Tommy anatomy bounds misaligned: Head={headR?.bounds.center.y}, Torso={torsoR?.bounds.center.y}, Hips={hipsR?.bounds.center.y}, Leg={legR?.bounds.center.y}");
        }

        GameObject heroCar = GameObject.Find("Tommy_ViceCheetah");
        Renderer wFL = heroCar?.transform.Find("Wheel_FL")?.GetComponent<Renderer>();
        Renderer wRL = heroCar?.transform.Find("Wheel_RL")?.GetComponent<Renderer>();
        if (wFL == null || wRL == null || Vector3.Distance(wFL.bounds.center, wRL.bounds.center) < 2.4f)
        {
            throw new Exception($"Car wheels misaligned: FL={wFL?.bounds.center}, RL={wRL?.bounds.center}");
        }

        GameObject bankGo = GameObject.Find("ViceNationalBank");
        Transform vaultT = bankGo != null ? bankGo.transform.Find("VaultDoor") : null;
        if (vaultT == null || vaultT.position.z <= bankGo.transform.position.z)
        {
            throw new Exception($"ViceNationalBank facing wrong way: BankZ={bankGo?.transform.position.z}, VaultZ={vaultT?.position.z}");
        }

        Debug.Log($"SCENE_VERIFIED: {zones.Length} enterable buildings, {cars.Length} vehicles, Tommy height={tommyBounds.size.y:F2}m, Skyscraper height={towerRend.bounds.size.y:F2}m, 10,000 NPC crowd ready.");
    }

    private static void BuildWindowsPlayer()
    {
        PlayerSettings.companyName = "ViceStudio";
        PlayerSettings.productName = "Vice City 86";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/ViceCity.unity" },
            locationPathName = OutputExePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new Exception($"BuildPlayer failed: {report.summary.result}, errors: {report.summary.totalErrors}");
        }
        Debug.Log($"PLAYER_BUILD_SUCCEEDED: {OutputExePath} ({report.summary.totalSize} bytes)");
    }
}
