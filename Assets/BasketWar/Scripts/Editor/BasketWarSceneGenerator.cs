using System;
using System.IO;
using BasketWar.Bootstrap;
using BasketWar.Core;
using BasketWar.Presentation;
using BasketWar.Presentation.Arena;
using BasketWar.Presentation.Arena.Editor;
using BasketWar.Runtime.Basketball;
using BasketWar.Runtime.Camera;
using BasketWar.Runtime.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BasketWar.Editor
{
    /// <summary>
    /// Deterministically generates the first playable BasketWar scene set from primitives.
    /// The named Generated assets are owned by this tool and are intentionally overwritten.
    /// </summary>
    public static class BasketWarSceneGenerator
    {
        public const string BootScenePath = "Assets/BasketWar/Scenes/Boot.unity";
        public const string MainMenuScenePath = "Assets/BasketWar/Scenes/MainMenu.unity";
        public const string ArenaScenePath = "Assets/BasketWar/Scenes/Arena.unity";

        private const string PipelineAssetPath =
            "Assets/BasketWar/Settings/Rendering/BasketWar_URP.asset";
        private const string KeyArtPath =
            "Assets/BasketWar/Art/UI/Generated/BasketWar_KeyArt.png";
        private const string LogoArtPath =
            "Assets/BasketWar/Art/UI/Generated/BasketWar_LogoBanner.png";

        [MenuItem("BasketWar/Generate/Regenerate Playable Prototype")]
        public static void GenerateAllFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            GenerateAll();
            EditorUtility.DisplayDialog(
                "BasketWar",
                "Boot, MainMenu, Arena, environment prefabs, materials, URP settings, and Build Settings were regenerated.",
                "Enter the arena");
        }

        [MenuItem("BasketWar/Generate/Regenerate Playable Prototype", true)]
        private static bool ValidateGenerateAllFromMenu()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        /// <summary>
        /// Headless entry point:
        /// -executeMethod BasketWar.Editor.BasketWarSceneGenerator.GenerateAll
        /// </summary>
        public static void GenerateAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("BasketWar scenes cannot be generated during Play Mode.");
            }

            try
            {
                ShowProgress("Preparing project folders", 0.05f);
                EnsureProjectFolders();

                ShowProgress("Configuring URP and player settings", 0.15f);
                ConfigureRenderPipeline();
                ConfigurePlayerSettings();

                ShowProgress("Creating materials", 0.25f);
                BasketWarMaterialSet materials = BasketWarMaterialFactory.CreateOrUpdateAll();

                ShowProgress("Creating environment prefabs", 0.42f);
                BasketWarEnvironmentAssets environment =
                    BasketWarEnvironmentFactory.CreateOrUpdatePrefabs(materials);

                ShowProgress("Importing frontend art", 0.52f);
                Sprite keyArt = PrepareSprite(KeyArtPath, "key art");
                Sprite logoArt = PrepareSprite(LogoArtPath, "logo banner");
                GeneratedCardArtLibraryBuilder.Build();

                ShowProgress("Creating Boot scene", 0.62f);
                CreateBootScene(keyArt);

                ShowProgress("Creating MainMenu scene", 0.72f);
                CreateMainMenuScene(keyArt, logoArt);

                ShowProgress("Creating Arena scene", 0.87f);
                CreateArenaScene(environment, materials);

                ShowProgress("Updating Build Settings", 0.96f);
                ConfigureBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log(
                    "BasketWar scene generation complete. " +
                    $"Build scenes: {BootScenePath}, {MainMenuScenePath}, {ArenaScenePath}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        public static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(ArenaScenePath, true)
            };
        }

        private static void EnsureProjectFolders()
        {
            EnsureFolder("Assets", "BasketWar");
            EnsureFolder("Assets/BasketWar", "Scenes");
            EnsureFolder("Assets/BasketWar", "Materials");
            EnsureFolder("Assets/BasketWar/Materials", "Generated");
            EnsureFolder("Assets/BasketWar", "Prefabs");
            EnsureFolder("Assets/BasketWar/Prefabs", "Environment");
            EnsureFolder("Assets/BasketWar/Prefabs/Environment", "Generated");
            EnsureFolder("Assets/BasketWar", "Settings");
            EnsureFolder("Assets/BasketWar/Settings", "Rendering");
        }

        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConfigureRenderPipeline()
        {
            UniversalRenderPipelineAsset pipeline =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "BasketWar_UniversalRenderer";
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "BasketWar_URP";
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
                AssetDatabase.AddObjectToAsset(rendererData, pipeline);
                AssetDatabase.ImportAsset(PipelineAssetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            pipeline.supportsHDR = true;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.shadowDistance = 45f;
            pipeline.msaaSampleCount = 4;
            pipeline.renderScale = 1f;

            var serializedPipeline = new SerializedObject(pipeline);
            SetSerializedBoolean(
                serializedPipeline,
                "m_MainLightShadowsSupported",
                true);
            SetSerializedBoolean(
                serializedPipeline,
                "m_AdditionalLightShadowsSupported",
                false);
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        private static void SetSerializedBoolean(
            SerializedObject serializedObject,
            string propertyName,
            bool value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"URP asset does not expose expected serialized setting '{propertyName}'.");
            }

            property.boolValue = value;
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "AmirTheDude69";
            PlayerSettings.productName = "BasketWar";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.SetApplicationIdentifier(
                UnityEditor.Build.NamedBuildTarget.Standalone,
                "com.amirthedude69.basketwar");
            PlayerSettings.SetArchitecture(
                UnityEditor.Build.NamedBuildTarget.Standalone,
                (int)UnityEditor.Build.OSArchitecture.x64ARM64);
        }

        private static Sprite PrepareSprite(string assetPath, string assetDescription)
        {
            string absolutePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                assetPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(absolutePath))
            {
                Debug.LogWarning(
                    $"BasketWar {assetDescription} was not found at '{assetPath}'. " +
                    "The generated frontend will use its built-in fallback.");
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                bool requiresImport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.mipmapEnabled ||
                    !importer.sRGBTexture ||
                    importer.alphaIsTransparency ||
                    importer.maxTextureSize != 2048 ||
                    importer.textureCompression != TextureImporterCompression.CompressedHQ;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = false;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;

                if (requiresImport)
                {
                    importer.SaveAndReimport();
                }
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                Debug.LogWarning(
                    $"BasketWar {assetDescription} at '{assetPath}' could not be imported as a Sprite. " +
                    "The generated frontend will use its built-in fallback.");
            }

            return sprite;
        }

        private static void CreateBootScene(Sprite keyArt)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject bootstrapObject = new GameObject("[BasketWar Bootstrap]");
            SceneBootstrap bootstrap = bootstrapObject.AddComponent<SceneBootstrap>();
            bootstrap.Configure("MainMenu", 0.35f);

            CreateUiCamera("Boot Camera", new Color(0.006f, 0.009f, 0.018f, 1f));
            Canvas canvas = CreateCanvas("Boot Canvas", 10);
            CreateFullScreenArt(canvas.transform, keyArt, new Color(0.25f, 0.3f, 0.42f, 1f));
            CreateFullScreenColor(
                canvas.transform,
                "Boot Wash",
                new Color(0.005f, 0.008f, 0.017f, 0.58f));

            Text title = CreateText(
                canvas.transform,
                "BASKETWAR",
                88,
                FontStyle.Bold,
                new Color(0.97f, 0.82f, 0.52f),
                TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, -560f, -65f, 560f, 65f);
            AddTextOutline(title, new Color(0.08f, 0.01f, 0.01f, 0.96f), new Vector2(4f, -4f));

            Text status = CreateText(
                canvas.transform,
                "FORGING THE ARENA",
                23,
                FontStyle.Bold,
                new Color(0.72f, 0.78f, 0.9f),
                TextAnchor.MiddleCenter);
            SetRect(status.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, -320f, -126f, 320f, -72f);

            SaveScene(scene, BootScenePath);
        }

        private static void CreateMainMenuScene(Sprite keyArt, Sprite logoArt)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateUiCamera("Frontend Camera", new Color(0.006f, 0.009f, 0.018f, 1f));

            GameObject frontendRoot = new GameObject("[BasketWar Frontend]");
            FrontendMenuController frontend = frontendRoot.AddComponent<FrontendMenuController>();
            frontend.BackgroundArtwork = keyArt;
            frontend.LogoArtwork = logoArt;

            SaveScene(scene, MainMenuScenePath);
        }

        private static void CreateArenaScene(
            BasketWarEnvironmentAssets environment,
            BasketWarMaterialSet materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ConfigureArenaRenderSettings();

            GameObject environmentRoot = new GameObject("[Environment]");
            GameObject court = InstantiatePrefab(environment.CourtPrefab, environmentRoot.transform);
            court.name = "CourtEnvironment";

            GameObject redHoopObject = InstantiatePrefab(environment.RedHoopPrefab, environmentRoot.transform);
            redHoopObject.name = "RedHoop";
            redHoopObject.transform.SetPositionAndRotation(
                new Vector3(-13.5f, 0f, 0f),
                Quaternion.identity);

            GameObject blueHoopObject = InstantiatePrefab(environment.BlueHoopPrefab, environmentRoot.transform);
            blueHoopObject.name = "BlueHoop";
            blueHoopObject.transform.SetPositionAndRotation(
                new Vector3(13.5f, 0f, 0f),
                Quaternion.Euler(0f, 180f, 0f));

            HoopAnchor redHoop = redHoopObject.GetComponent<HoopAnchor>();
            HoopAnchor blueHoop = blueHoopObject.GetComponent<HoopAnchor>();
            HoopTrigger attackedHoop = blueHoopObject.GetComponentInChildren<HoopTrigger>(true);
            if (redHoop == null || blueHoop == null || attackedHoop == null)
            {
                throw new InvalidOperationException("Generated hoop prefabs are missing required anchor components.");
            }

            Transform markerRoot = new GameObject("HeroSpawnMarkers").transform;
            markerRoot.SetParent(environmentRoot.transform, false);
            TeamSpawnMarker[] spawnMarkers = CreateSpawnMarkers(environment, markerRoot);

            Transform laneRoot = new GameObject("SoftLaneCenters").transform;
            laneRoot.SetParent(environmentRoot.transform, false);
            Transform[] laneCenters = CreateLaneCenters(laneRoot);

            Transform courtCenter = new GameObject("CourtCenter").transform;
            courtCenter.SetParent(environmentRoot.transform, false);

            PrototypeHero hero = CreateLocalPrototypeHero(materials);
            Camera gameplayCamera = CreateGameplayCamera(hero.Root.transform, hero.Input, hero.Motor);

            ShotZoneResolver zoneResolver = hero.Root.AddComponent<ShotZoneResolver>();
            zoneResolver.Configure(attackedHoop.transform);
            ShotMeterController shotMeter = hero.Root.AddComponent<ShotMeterController>();
            shotMeter.Configure(hero.Input);
            BasketballShotController shotController =
                hero.Root.AddComponent<BasketballShotController>();
            BasketballProjectile ballPrefab =
                environment.BasketballPrefab.GetComponent<BasketballProjectile>();
            shotController.Configure(
                TeamId.Red,
                0,
                shotMeter,
                hero.Mode,
                hero.Motor,
                zoneResolver,
                attackedHoop,
                hero.ReleasePoint,
                ballPrefab,
                null);

            HoopDefenderRoster defenderRoster =
                blueHoopObject.GetComponent<HoopDefenderRoster>() ??
                blueHoopObject.AddComponent<HoopDefenderRoster>();
            Transform defenderContainer = new GameObject("BlueHoopDefenders").transform;
            defenderContainer.SetParent(environmentRoot.transform, false);
            defenderRoster.Configure(
                blueHoopObject.transform,
                environment.BlueDefenderPrefab.GetComponent<HoopDefenderController>(),
                defenderContainer);

            CreateOpponentStandIn(materials.BlueTeam, environmentRoot.transform);
            CreateArenaLighting();
            CreateArenaHud();

            GameObject sceneContext = new GameObject("[Arena Scene References]");
            ArenaSceneReferences references = sceneContext.AddComponent<ArenaSceneReferences>();
            references.Configure(
                gameplayCamera,
                courtCenter,
                spawnMarkers,
                new[] { redHoop, blueHoop },
                laneCenters);
            ArenaPrototypeComposition composition =
                sceneContext.AddComponent<ArenaPrototypeComposition>();
            composition.Configure(defenderRoster, hero.Root.transform, shotController);
            ArenaMatchCompositionRoot matchComposition =
                sceneContext.AddComponent<ArenaMatchCompositionRoot>();
            matchComposition.Configure(
                references,
                hero.Input,
                shotMeter,
                shotController,
                hero.Mode,
                hero.Motor);

            SaveScene(scene, ArenaScenePath);
        }

        private static TeamSpawnMarker[] CreateSpawnMarkers(
            BasketWarEnvironmentAssets environment,
            Transform parent)
        {
            var result = new TeamSpawnMarker[4];
            Vector3[] positions =
            {
                new Vector3(-8.5f, 0.03f, -2.4f),
                new Vector3(-8.5f, 0.03f, 2.4f),
                new Vector3(8.5f, 0.03f, 2.4f),
                new Vector3(8.5f, 0.03f, -2.4f)
            };

            for (int index = 0; index < result.Length; index++)
            {
                bool red = index < 2;
                GameObject prefab = red
                    ? environment.RedSpawnMarkerPrefab
                    : environment.BlueSpawnMarkerPrefab;
                GameObject markerObject = InstantiatePrefab(prefab, parent);
                markerObject.name = red
                    ? $"RedHeroSpawn_{index + 1}"
                    : $"BlueHeroSpawn_{index - 1}";
                markerObject.transform.localPosition = positions[index];
                markerObject.transform.localRotation =
                    red ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);

                TeamSpawnMarker marker = markerObject.GetComponent<TeamSpawnMarker>();
                marker.Configure(red ? TeamId.Red : TeamId.Blue, red ? index : index - 2);
                result[index] = marker;
            }

            return result;
        }

        private static Transform[] CreateLaneCenters(Transform parent)
        {
            float[] laneZ = { -4.65f, 0f, 4.65f };
            var result = new Transform[laneZ.Length];
            for (int index = 0; index < laneZ.Length; index++)
            {
                Transform lane = new GameObject($"Lane_{index + 1}_Center").transform;
                lane.SetParent(parent, false);
                lane.localPosition = new Vector3(0f, 0.05f, laneZ[index]);
                lane.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
                result[index] = lane;
            }

            return result;
        }

        private static PrototypeHero CreateLocalPrototypeHero(BasketWarMaterialSet materials)
        {
            GameObject root = new GameObject("LocalHero_Red");
            root.transform.position = new Vector3(-8.5f, 0.08f, -2.4f);
            root.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

            var capsuleCollider = root.AddComponent<CapsuleCollider>();
            capsuleCollider.center = new Vector3(0f, 0.95f, 0f);
            capsuleCollider.radius = 0.36f;
            capsuleCollider.height = 1.9f;

            var body = root.AddComponent<Rigidbody>();
            body.mass = 75f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            Transform visualRoot = new GameObject("Visual").transform;
            visualRoot.SetParent(root.transform, false);
            CreateHeroVisual(visualRoot, materials.RedTeam, materials.RedGlow);

            Transform releasePoint = new GameObject("BallReleasePoint").transform;
            releasePoint.SetParent(root.transform, false);
            releasePoint.localPosition = new Vector3(0.42f, 1.28f, 0.18f);

            BasketWarInputReader input = root.AddComponent<BasketWarInputReader>();
            HeroModeController mode = root.AddComponent<HeroModeController>();
            mode.Configure(input);
            IsometricPlayerMotor motor = root.AddComponent<IsometricPlayerMotor>();
            motor.Configure(input, body, null, visualRoot);
            motor.ConfigureArenaBounds(
                Vector3.zero,
                new Vector2(13.1f, 6.6f),
                root.transform.position);

            return new PrototypeHero(root, visualRoot, releasePoint, input, mode, motor);
        }

        private static void CreateHeroVisual(
            Transform parent,
            Material bodyMaterial,
            Material glowMaterial)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, 0.98f, 0f);
            body.transform.localScale = new Vector3(0.68f, 0.92f, 0.68f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject shoulder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shoulder.name = "ShoulderMantle";
            shoulder.transform.SetParent(parent, false);
            shoulder.transform.localPosition = new Vector3(0f, 1.42f, 0f);
            shoulder.transform.localScale = new Vector3(1.02f, 0.18f, 0.38f);
            shoulder.GetComponent<Renderer>().sharedMaterial = glowMaterial;
            UnityEngine.Object.DestroyImmediate(shoulder.GetComponent<Collider>());

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(parent, false);
            head.transform.localPosition = new Vector3(0f, 1.92f, 0f);
            head.transform.localScale = Vector3.one * 0.47f;
            head.GetComponent<Renderer>().sharedMaterial = bodyMaterial;
            UnityEngine.Object.DestroyImmediate(head.GetComponent<Collider>());

            GameObject crest = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crest.name = "Crest";
            crest.transform.SetParent(parent, false);
            crest.transform.localPosition = new Vector3(0f, 2.22f, -0.04f);
            crest.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            crest.transform.localScale = new Vector3(0.13f, 0.48f, 0.28f);
            crest.GetComponent<Renderer>().sharedMaterial = glowMaterial;
            UnityEngine.Object.DestroyImmediate(crest.GetComponent<Collider>());
        }

        private static Camera CreateGameplayCamera(
            Transform hero,
            BasketWarInputReader input,
            IsometricPlayerMotor motor)
        {
            GameObject cameraObject = new GameObject("GameplayCamera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 43f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 140f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.007f, 0.008f, 0.015f);
            cameraObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

            IsometricCameraFollow follow = cameraObject.AddComponent<IsometricCameraFollow>();
            follow.Configure(hero, input, false);
            follow.SetAngles(52f, 55f);
            follow.SetDistance(14f);
            follow.SnapToTarget();
            motor.SetMovementReference(cameraObject.transform);
            return camera;
        }

        private static void CreateOpponentStandIn(Material material, Transform parent)
        {
            GameObject opponent = new GameObject("BlueCaptain_StandIn");
            opponent.transform.SetParent(parent, false);
            opponent.transform.localPosition = new Vector3(7.4f, 0.08f, 3f);
            opponent.transform.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(opponent.transform, false);
            CreateHeroVisual(visual, material, material);
        }

        private static void CreateArenaLighting()
        {
            GameObject lightingRoot = new GameObject("[Arena Lighting]");

            GameObject keyObject = new GameObject("Moonlit Key");
            keyObject.transform.SetParent(lightingRoot.transform, false);
            keyObject.transform.rotation = Quaternion.Euler(48f, -42f, 0f);
            Light key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.74f, 0.82f, 1f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.82f;

            CreateTeamPointLight(
                lightingRoot.transform,
                "Red Arcane Light",
                new Vector3(-10f, 6f, -6f),
                new Color(1f, 0.035f, 0.02f),
                0.12f);
            CreateTeamPointLight(
                lightingRoot.transform,
                "Blue Arcane Light",
                new Vector3(10f, 6f, 6f),
                new Color(0.015f, 0.32f, 1f),
                0.61f);

            for (int index = 0; index < 4; index++)
            {
                GameObject spotObject = new GameObject($"Arena Floodlight_{index + 1}");
                spotObject.transform.SetParent(lightingRoot.transform, false);
                float x = index < 2 ? -10f : 10f;
                float z = (index & 1) == 0 ? -8.5f : 8.5f;
                spotObject.transform.position = new Vector3(x, 10f, z);
                spotObject.transform.LookAt(Vector3.zero);
                Light spot = spotObject.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.83f, 0.64f);
                spot.intensity = 8f;
                spot.range = 28f;
                spot.spotAngle = 52f;
                spot.innerSpotAngle = 34f;
                spot.shadows = LightShadows.None;
            }
        }

        private static void CreateTeamPointLight(
            Transform parent,
            string name,
            Vector3 position,
            Color color,
            float phase)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 18f;
            light.intensity = 5.5f;
            light.shadows = LightShadows.None;
            ArenaLightPulse pulse = lightObject.AddComponent<ArenaLightPulse>();
            pulse.Configure(light, 4.3f, 7.1f, 0.28f, phase);
        }

        private static void ConfigureArenaRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.085f, 0.12f, 0.21f);
            RenderSettings.ambientEquatorColor = new Color(0.075f, 0.035f, 0.065f);
            RenderSettings.ambientGroundColor = new Color(0.018f, 0.012f, 0.024f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.018f, 0.02f, 0.035f);
            RenderSettings.fogDensity = 0.012f;
        }

        private static void CreateArenaHud()
        {
            Canvas canvas = CreateCanvas("Arena Prototype HUD", 20);
            Text title = CreateText(
                canvas.transform,
                "BASKETWAR  //  THE LEAGUE ARENA",
                22,
                FontStyle.Bold,
                new Color(0.96f, 0.79f, 0.45f),
                TextAnchor.UpperLeft);
            SetRect(title.rectTransform, 0f, 1f, 0f, 1f, 28f, -74f, 560f, -24f);
            AddTextOutline(title, Color.black, new Vector2(2f, -2f));

            Text controls = CreateText(
                canvas.transform,
                "MOVE  WASD / LEFT STICK    •    SHOOT  HOLD + RELEASE SPACE / R2    •    MODE  Q / △    •    ZOOM  WHEEL",
                17,
                FontStyle.Bold,
                new Color(0.9f, 0.92f, 0.98f),
                TextAnchor.MiddleCenter);
            SetRect(controls.rectTransform, 0.5f, 0f, 0.5f, 0f, -760f, 20f, 760f, 66f);
            AddTextOutline(controls, new Color(0f, 0f, 0f, 0.92f), new Vector2(2f, -2f));
        }

        private static Camera CreateUiCamera(string name, Color backgroundColor)
        {
            GameObject cameraObject = new GameObject(name);
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = backgroundColor;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.AddComponent<AudioListener>();
            return camera;
        }

        private static Canvas CreateCanvas(string name, int sortingOrder)
        {
            GameObject canvasObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void CreateFullScreenArt(Transform parent, Sprite sprite, Color fallback)
        {
            GameObject artObject = new GameObject("Key Art", typeof(RectTransform), typeof(Image));
            artObject.transform.SetParent(parent, false);
            RectTransform rect = artObject.GetComponent<RectTransform>();
            Stretch(rect);
            Image image = artObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = false;
            image.color = sprite != null ? Color.white : fallback;
            image.raycastTarget = false;
        }

        private static void CreateFullScreenColor(Transform parent, string name, Color color)
        {
            GameObject washObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            washObject.transform.SetParent(parent, false);
            Stretch(washObject.GetComponent<RectTransform>());
            Image image = washObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Text CreateText(
            Transform parent,
            string text,
            int fontSize,
            FontStyle fontStyle,
            Color color,
            TextAnchor alignment)
        {
            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text label = textObject.GetComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.fontStyle = fontStyle;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static void AddTextOutline(Text text, Color color, Vector2 distance)
        {
            AddTextOutline(text.gameObject, color, distance);
        }

        private static void AddTextOutline(GameObject target, Color color, Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetRect(
            RectTransform rect,
            float anchorMinX,
            float anchorMinY,
            float anchorMaxX,
            float anchorMaxY,
            float offsetMinX,
            float offsetMinY,
            float offsetMaxX,
            float offsetMaxY)
        {
            rect.anchorMin = new Vector2(anchorMinX, anchorMinY);
            rect.anchorMax = new Vector2(anchorMaxX, anchorMaxY);
            rect.offsetMin = new Vector2(offsetMinX, offsetMinY);
            rect.offsetMax = new Vector2(offsetMaxX, offsetMaxY);
        }

        private static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException($"Failed to instantiate prefab '{prefab.name}'.");
            }

            instance.transform.SetParent(parent, false);
            return instance;
        }

        private static void SaveScene(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException($"Failed to save generated scene at '{path}'.");
            }
        }

        private static void ShowProgress(string step, float progress)
        {
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayProgressBar("BasketWar scene generation", step, progress);
            }
        }

        private readonly struct PrototypeHero
        {
            public PrototypeHero(
                GameObject root,
                Transform visualRoot,
                Transform releasePoint,
                BasketWarInputReader input,
                HeroModeController mode,
                IsometricPlayerMotor motor)
            {
                Root = root;
                VisualRoot = visualRoot;
                ReleasePoint = releasePoint;
                Input = input;
                Mode = mode;
                Motor = motor;
            }

            public GameObject Root { get; }

            public Transform VisualRoot { get; }

            public Transform ReleasePoint { get; }

            public BasketWarInputReader Input { get; }

            public HeroModeController Mode { get; }

            public IsometricPlayerMotor Motor { get; }
        }
    }
}
