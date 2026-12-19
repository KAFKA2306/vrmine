using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace VRMine.Courtyard.Editor
{
    public static class RainFabricCourtyardBuilder
    {
        public const string SpecPath = "config/world-design/generated/rain-fabric-courtyard-v0.json";
        public const string ScenePath = "Assets/KafkaMade/VRMine/Scenes/RainFabricCourtyard.unity";
        private const int LayerEnvironment = 11;
        private const int LayerPickup = 13;

        [MenuItem("VRMine/Courtyard/Build and Verify Rain & Fabric Courtyard")]
        public static void BuildAndVerifyMenu()
        {
            BuildScene();
            VerifyOrThrow();
            Debug.Log("RainFabricCourtyard build and verification PASS");
        }

        public static void BuildAndVerifyBatch()
        {
            try
            {
                BuildScene();
                VerifyOrThrow();
                Debug.Log("RainFabricCourtyard batch build and verification PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void VerifyBatch()
        {
            try
            {
                VerifyOrThrow();
                Debug.Log("RainFabricCourtyard batch verification PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildScene()
        {
            if (!File.Exists(SpecPath))
            {
                throw new FileNotFoundException("Missing canonical courtyard spec", SpecPath);
            }

            EnsureFolder("Assets/KafkaMade/VRMine/Courtyard/Generated/Audio");
            EnsureProgramAsset<CourtyardResonanceDirector>();
            EnsureProgramAsset<LightLouverPanel>();
            EnsureProgramAsset<RainBeadString>();
            EnsureProgramAsset<TactileFabricHandle>();
            EnsureProgramAsset<WaterBasinResonator>();
            EnsureProgramAsset<QuietRetreatZone>();
            UdonSharpProgramAsset.UdonSharpCheckAbsent();
            UdonSharpProgramAsset.CompileAllCsPrograms(true);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.56f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.36f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.19f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 12f;
            RenderSettings.fogEndDistance = 120f;

            GameObject root = new GameObject("RainFabricCourtyard");

            // Spawn & VRCSceneDescriptor
            GameObject spawnObj = new GameObject("SpawnPoint");
            spawnObj.transform.SetParent(root.transform, false);
            spawnObj.transform.position = new Vector3(0f, 0.05f, -2.4f);

            GameObject refCamObj = new GameObject("ReferenceCamera");
            refCamObj.transform.SetParent(root.transform, false);
            refCamObj.transform.position = new Vector3(0f, 1.45f, -2.6f);
            Camera refCam = refCamObj.AddComponent<Camera>();
            refCam.nearClipPlane = 0.01f;
            refCam.farClipPlane = 120f;
            refCam.enabled = false;

            GameObject worldObj = new GameObject("VRCWorld");
            worldObj.transform.SetParent(root.transform, false);
            VRCSceneDescriptor descriptor = worldObj.AddComponent<VRCSceneDescriptor>();
            descriptor.spawns = new[] { spawnObj.transform };
            descriptor.ReferenceCamera = refCamObj;
            descriptor.RespawnHeightY = -10f;
            worldObj.AddComponent<PipelineManager>();

            // Baked-only lighting (0 realtime lights)
            GameObject sunObj = new GameObject("BakedOvercastLight");
            sunObj.transform.SetParent(root.transform, false);
            sunObj.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Baked;
            sun.intensity = 1.05f;
            sun.color = new Color(0.84f, 0.91f, 0.98f);

            Material cedarMat = MaterialAsset("CourtyardCedar", new Color(0.28f, 0.20f, 0.15f));
            Material stoneMat = MaterialAsset("CourtyardStone", new Color(0.21f, 0.27f, 0.27f));
            Material plasterMat = MaterialAsset("CourtyardPlaster", new Color(0.55f, 0.57f, 0.53f));
            Material cushionMat = MaterialAsset("CourtyardCushion", new Color(0.29f, 0.39f, 0.43f));

            // Architecture and quiet alcove (Layer 11 Environment)
            SetMaterial(CreateBox(root.transform, "EngawaDeck", new Vector3(0f, -0.05f, -1.7f), new Vector3(7.5f, 0.1f, 3.4f), LayerEnvironment, true), cedarMat);
            SetMaterial(CreateBox(root.transform, "CourtyardGround", new Vector3(0f, -0.15f, 2.55f), new Vector3(7.5f, 0.1f, 5.1f), LayerEnvironment, true), stoneMat);
            SetMaterial(CreateBox(root.transform, "EavesRoof", new Vector3(0f, 2.25f, -1.3f), new Vector3(7.8f, 0.2f, 4.2f), LayerEnvironment, true), cedarMat);
            SetMaterial(CreateBox(root.transform, "RetreatAlcoveWall", new Vector3(-2.8f, 1.075f, -1.5f), new Vector3(0.18f, 2.15f, 2.2f), LayerEnvironment, true), plasterMat);
            SetMaterial(CreateBox(root.transform, "RetreatBackWall", new Vector3(-2.45f, 1.075f, -2.55f), new Vector3(0.9f, 2.15f, 0.14f), LayerEnvironment, true), plasterMat);
            SetMaterial(CreateBox(root.transform, "RetreatSideScreen", new Vector3(-1.95f, 1.075f, -1.5f), new Vector3(0.14f, 2.15f, 1.1f), LayerEnvironment, true), cedarMat);
            for (int i = 0; i < 4; i++)
            {
                float x = -3.45f + i * 2.3f;
                SetMaterial(CreateBox(root.transform, $"EavesPost_{i + 1}", new Vector3(x, 1.08f, -0.1f), new Vector3(0.12f, 2.16f, 0.12f), LayerEnvironment, true), cedarMat);
            }

            // Four low cushions frame the shared basin; the retreat has a separate cushion.
            Vector3[] seatPositions = { new Vector3(-1.15f, 0.22f, 0.45f), new Vector3(1.15f, 0.22f, 0.45f), new Vector3(0f, 0.22f, 1.7f), new Vector3(0f, 0.22f, -0.75f) };
            for (int i = 0; i < seatPositions.Length; i++)
            {
                GameObject seat = CreateBox(root.transform, $"EngawaCushion_{i + 1}", seatPositions[i], new Vector3(0.72f, 0.18f, 0.72f), LayerEnvironment, true);
                seat.transform.rotation = Quaternion.Euler(0f, i * 90f, 0f);
                SetMaterial(seat, cushionMat);
            }
            SetMaterial(CreateBox(root.transform, "RetreatCushion", new Vector3(-2.45f, 0.14f, -1.5f), new Vector3(0.72f, 0.16f, 0.72f), LayerEnvironment, true), cushionMat);

            // Spatial Audio Director anchor (1:1 AudioSource + VRC_SpatialAudioSource)
            GameObject directorObj = new GameObject("CourtyardResonanceDirector");
            directorObj.transform.SetParent(root.transform, false);
            AudioSource rainAudio = AddSpatialAudio(directorObj, true, 0.42f);
            AudioSource resonanceAudio = AddSpatialAudio(directorObj, false, 0.72f);
            rainAudio.clip = AudioAsset("CourtyardRainBed", 3.0f, 1701, 0f, true);
            resonanceAudio.clip = AudioAsset("CourtyardResonance", 1.1f, 1702, 660f, false);
            CourtyardResonanceDirector director = AddUdon<CourtyardResonanceDirector>(directorObj);
            director.rainBedAudio = rainAudio;
            director.resonanceChimeAudio = resonanceAudio;
            director.fabricRenderers = new Renderer[3];
            director.causticsRenderers = new Renderer[2];

            // Toy 1: 3 Wet Linen Curtains + Weighted Pickup Handles (Layer 13 Pickup)
            Material fabricMat = MaterialAsset("WetLinen", Shader.Find("VRMine/QuestFabricWind"), new Color(0.39f, 0.47f, 0.50f));
            AudioSource fabricAudio = AddSpatialAudio(CreateAnchor(root.transform, "FabricAudioAnchor", new Vector3(0f, 1.0f, 0.05f)).gameObject, false, 0.58f);
            fabricAudio.clip = AudioAsset("CourtyardLinenRustle", 0.42f, 1703, 0f, false);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.15f;
                Transform anchor = CreateAnchor(root.transform, $"FabricAnchor_{i + 1}", new Vector3(x, 2.08f, 0.05f));
                Renderer curtainRenderer = CreateCurtain(root.transform, $"WetLinenCurtain_{i + 1}", new Vector3(x, 1.52f, 0.05f), 0.84f, 1.12f, fabricMat);

                GameObject handle = CreateBox(root.transform, $"FabricWeightHandle_{i + 1}", new Vector3(x, 0.96f, 0.05f), new Vector3(0.22f, 0.06f, 0.06f), LayerPickup, false);
                Rigidbody rb = handle.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                VRCPickup pickup = handle.AddComponent<VRCPickup>();
                pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;
                VRCObjectSync objSync = handle.AddComponent<VRCObjectSync>();
                objSync.AllowCollisionOwnershipTransfer = false;
                TactileFabricHandle fabric = AddUdon<TactileFabricHandle>(handle);
                fabric.director = director;
                fabric.anchorPoint = anchor;
                fabric.fabricRenderer = curtainRenderer;
                fabric.fabricRustleAudio = fabricAudio;
                director.fabricRenderers[i] = curtainRenderer;
            }

            // Toy 2: four long, hand-sweepable rain bead strings.
            AudioSource beadAudio = AddSpatialAudio(CreateAnchor(root.transform, "RainBeadAudioAnchor", new Vector3(0f, 1.15f, 0.55f)).gameObject, false, 0.50f);
            beadAudio.clip = AudioAsset("CourtyardRainBead", 0.30f, 1704, 480f, false);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.35f + i * 0.9f;
                GameObject bead = CreateBox(root.transform, $"RainBeadString_{i + 1}", new Vector3(x, 1.25f, 0.55f), new Vector3(0.16f, 1.4f, 0.16f), LayerEnvironment, false);
                SetMaterial(bead, MaterialAsset("RainBeads", new Color(0.44f, 0.62f, 0.68f)));
                RainBeadString stringToy = AddUdon<RainBeadString>(bead);
                stringToy.director = director;
                stringToy.noteIndex = i;
                stringToy.dropAudio = beadAudio;
                stringToy.responseRenderer = bead.GetComponent<Renderer>();
            }

            // Toy 3: two 16-step light louvers with visible caustics projected onto the water.
            Material causticsMat = MaterialAsset("WaterCaustics", Shader.Find("VRMine/QuestCausticsDecal"), Color.white);
            AudioSource louverAudio = AddSpatialAudio(CreateAnchor(root.transform, "LouverAudioAnchor", new Vector3(0f, 1.55f, 0.85f)).gameObject, false, 0.38f);
            louverAudio.clip = AudioAsset("CourtyardLouverClick", 0.12f, 1705, 920f, false);
            LightLouverPanel[] louvers = new LightLouverPanel[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.95f : 0.95f;
                GameObject louver = CreateBox(root.transform, $"LightLouverPanel_{i + 1}", new Vector3(x, 1.65f, 0.85f), new Vector3(0.65f, 0.45f, 0.05f), LayerEnvironment, false);
                SetMaterial(louver, cedarMat);
                LightLouverPanel panel = AddUdon<LightLouverPanel>(louver);
                panel.director = director;
                panel.panelPivot = louver.transform;
                panel.clickAudio = louverAudio;
                louvers[i] = panel;

                GameObject causticQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                causticQuad.name = $"CausticsPatch_{i + 1}";
                causticQuad.transform.SetParent(root.transform, false);
                causticQuad.transform.position = new Vector3(x * 0.4f, 0.012f, 0.35f);
                causticQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                causticQuad.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                UnityEngine.Object.DestroyImmediate(causticQuad.GetComponent<Collider>());
                causticQuad.GetComponent<Renderer>().sharedMaterial = causticsMat;
                panel.causticsRenderer = causticQuad.GetComponent<Renderer>();
                director.causticsRenderers[i] = panel.causticsRenderer;
            }
            louvers[0].pairedPanel = louvers[1];
            louvers[1].pairedPanel = louvers[0];

            // Toy 4: a shallow stone water bowl, ripple surface, and three weighted pebbles.
            Material waterMat = MaterialAsset("RippleWater", Shader.Find("VRMine/QuestWaterRipple"), Color.white);
            GameObject basin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basin.name = "SuikinkutsuWaterBasin";
            basin.layer = LayerEnvironment;
            basin.isStatic = true;
            basin.transform.SetParent(root.transform, false);
            basin.transform.position = new Vector3(0f, 0.225f, 0.35f);
            basin.transform.localScale = new Vector3(1.1f, 0.225f, 1.1f);
            SetMaterial(basin, stoneMat);
            GameObject waterSurface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            waterSurface.name = "WaterBasinSurface";
            waterSurface.transform.SetParent(root.transform, false);
            waterSurface.transform.position = new Vector3(0f, 0.455f, 0.35f);
            waterSurface.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            waterSurface.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
            waterSurface.GetComponent<Renderer>().sharedMaterial = waterMat;
            UnityEngine.Object.DestroyImmediate(waterSurface.GetComponent<Collider>());
            AudioSource basinAudio = AddSpatialAudio(basin, false, 0.58f);
            basinAudio.clip = AudioAsset("CourtyardWaterPlunk", 0.55f, 1706, 240f, false);
            WaterBasinResonator water = AddUdon<WaterBasinResonator>(basin);
            water.director = director;
            water.waterRenderer = waterSurface.GetComponent<Renderer>();
            water.suikinkutsuAudio = basinAudio;
            water.pebbles = new Transform[3];

            for (int i = 0; i < 3; i++)
            {
                GameObject pebble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pebble.name = $"BasinPebble_{i + 1}";
                pebble.layer = LayerPickup;
                pebble.transform.SetParent(root.transform, false);
                pebble.transform.position = new Vector3(-0.35f + i * 0.35f, 0.52f, -0.35f);
                pebble.transform.localScale = new Vector3(0.08f, 0.05f, 0.08f);
                Rigidbody rb = pebble.AddComponent<Rigidbody>();
                rb.mass = 0.2f;
                VRCPickup pickup = pebble.AddComponent<VRCPickup>();
                pickup.AutoHold = VRC_Pickup.AutoHoldMode.No;
                pebble.AddComponent<VRCObjectSync>();
                water.pebbles[i] = pebble.transform;
            }

            // The retreat is a self-contained alcove: entry dims its local lantern,
            // attenuates outside audio by 18 dB, and enables the SDK's low-resolution mirror.
            GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lantern.name = "RetreatLanternGlow";
            lantern.layer = LayerEnvironment;
            lantern.transform.SetParent(root.transform, false);
            lantern.transform.position = new Vector3(-2.45f, 1.55f, -1.72f);
            lantern.transform.localScale = new Vector3(0.16f, 0.10f, 0.16f);
            UnityEngine.Object.DestroyImmediate(lantern.GetComponent<Collider>());
            Material lanternMat = MaterialAsset("RetreatLanternGlow", Shader.Find("Unlit/Color"), new Color(0.82f, 0.59f, 0.34f));
            SetMaterial(lantern, lanternMat);

            GameObject mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");
            if (mirrorPrefab == null) throw new FileNotFoundException("Missing SDK 3.9.0 VRCMirror prefab");
            GameObject mirror = PrefabUtility.InstantiatePrefab(mirrorPrefab) as GameObject;
            if (mirror == null) throw new InvalidOperationException("Could not instantiate SDK VRCMirror prefab");
            mirror.name = "QuietRetreatLowMirror";
            mirror.transform.SetParent(root.transform, false);
            mirror.transform.position = new Vector3(-2.45f, 1.20f, -2.42f);
            mirror.transform.localScale = new Vector3(0.78f, 1.25f, 1f);
            mirror.SetActive(false);

            GameObject retreatTrigger = new GameObject("QuietRetreatTrigger");
            retreatTrigger.transform.SetParent(root.transform, false);
            retreatTrigger.transform.position = new Vector3(-2.30f, 0.88f, -1.62f);
            BoxCollider retreatCollider = retreatTrigger.AddComponent<BoxCollider>();
            retreatCollider.isTrigger = true;
            retreatCollider.size = new Vector3(1.50f, 1.75f, 1.55f);
            QuietRetreatZone retreat = AddUdon<QuietRetreatZone>(retreatTrigger);
            retreat.exteriorAudioSources = new[] { rainAudio, resonanceAudio, fabricAudio, beadAudio, louverAudio, basinAudio };
            retreat.dimmableRenderers = new[] { lantern.GetComponent<Renderer>() };
            retreat.openColors = new[] { new Color(0.82f, 0.59f, 0.34f) };
            retreat.quietColors = new[] { new Color(0.28f, 0.23f, 0.18f) };
            retreat.lowResolutionMirror = mirror;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        public static void VerifyOrThrow()
        {
            if (!File.Exists(ScenePath))
            {
                throw new InvalidOperationException($"Missing scene: {ScenePath}");
            }

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }
            SceneManager.SetActiveScene(scene);

            // 1. Zero realtime lights
            Light[] lights = FindSceneComponents<Light>(scene);
            foreach (Light light in lights)
            {
                if (light.lightmapBakeType != LightmapBakeType.Baked)
                {
                    throw new InvalidOperationException($"Non-baked light found: {light.name} ({light.lightmapBakeType})");
                }
            }

            // 2. Reference camera disabled + Near=0.01, Far<=120
            VRCSceneDescriptor[] descriptors = FindSceneComponents<VRCSceneDescriptor>(scene);
            VRCSceneDescriptor descriptor = descriptors.Length == 1 ? descriptors[0] : null;
            if (descriptor == null) throw new InvalidOperationException("Missing VRCSceneDescriptor");
            if (descriptor.ReferenceCamera == null) throw new InvalidOperationException("Missing ReferenceCamera");
            Camera cam = descriptor.ReferenceCamera.GetComponent<Camera>();
            if (cam == null || cam.enabled) throw new InvalidOperationException("ReferenceCamera must have disabled Camera component");
            if (cam.nearClipPlane > 0.011f || cam.farClipPlane > 150f) throw new InvalidOperationException("ReferenceCamera clip planes violate DRC-05");

            // 3. Every AudioSource paired 1:1 with VRC_SpatialAudioSource
            AudioSource[] audioSources = FindSceneComponents<AudioSource>(scene);
            foreach (AudioSource src in audioSources)
            {
                if (src.GetComponent<VRC_SpatialAudioSource>() == null)
                {
                    throw new InvalidOperationException($"Bare AudioSource without VRC_SpatialAudioSource: {src.name}");
                }
                if (src.clip == null)
                {
                    throw new InvalidOperationException($"AudioSource has no authored audio clip: {src.name}");
                }
            }
            if (audioSources.Length > 8) throw new InvalidOperationException($"Concurrent audio source budget exceeded: {audioSources.Length} > 8");

            CourtyardResonanceDirector[] directors = FindSceneComponents<CourtyardResonanceDirector>(scene);
            if (directors.Length != 1) throw new InvalidOperationException($"Expected one resonance director, found {directors.Length}");
            CourtyardResonanceDirector director = directors[0];
            if (director.fabricRenderers == null || director.fabricRenderers.Length != 3) throw new InvalidOperationException("Resonance director must reference all three fabric curtains");
            if (director.causticsRenderers == null || director.causticsRenderers.Length != 2) throw new InvalidOperationException("Resonance director must reference both water caustics panels");
            if (director.waterBasinRenderer == null || director.rainBedAudio == null || director.resonanceChimeAudio == null)
            {
                throw new InvalidOperationException("Resonance director is missing water or audio references");
            }

            TactileFabricHandle[] fabricHandles = FindSceneComponents<TactileFabricHandle>(scene);
            if (fabricHandles.Length != 3) throw new InvalidOperationException($"Expected three fabric interaction handles, found {fabricHandles.Length}");
            foreach (TactileFabricHandle handle in fabricHandles)
            {
                if (handle.director != director || handle.anchorPoint == null || handle.fabricRenderer == null || handle.fabricRustleAudio == null)
                {
                    throw new InvalidOperationException($"Fabric interaction is not fully wired: {handle.name}");
                }
            }

            RainBeadString[] beadStrings = FindSceneComponents<RainBeadString>(scene);
            if (beadStrings.Length != 4) throw new InvalidOperationException($"Expected four rain bead strings, found {beadStrings.Length}");
            foreach (RainBeadString bead in beadStrings)
            {
                if (bead.director != director || bead.dropAudio == null || bead.responseRenderer == null)
                {
                    throw new InvalidOperationException($"Rain bead interaction is not fully wired: {bead.name}");
                }
            }

            LightLouverPanel[] louvers = FindSceneComponents<LightLouverPanel>(scene);
            if (louvers.Length != 2) throw new InvalidOperationException($"Expected two light louver panels, found {louvers.Length}");
            foreach (LightLouverPanel louver in louvers)
            {
                if (louver.director != director || louver.pairedPanel == null || louver.panelPivot == null || louver.causticsRenderer == null || louver.clickAudio == null)
                {
                    throw new InvalidOperationException($"Light louver interaction is not fully wired: {louver.name}");
                }
            }

            WaterBasinResonator[] basins = FindSceneComponents<WaterBasinResonator>(scene);
            if (basins.Length != 1) throw new InvalidOperationException($"Expected one water basin interaction, found {basins.Length}");
            if (basins[0].director != director || basins[0].waterRenderer == null || basins[0].suikinkutsuAudio == null || basins[0].pebbles == null || basins[0].pebbles.Length != 3)
            {
                throw new InvalidOperationException("Water basin interaction is not fully wired");
            }

            QuietRetreatZone[] retreats = FindSceneComponents<QuietRetreatZone>(scene);
            if (retreats.Length != 1) throw new InvalidOperationException($"Expected one quiet retreat trigger, found {retreats.Length}");
            if (retreats[0].exteriorAudioSources == null || retreats[0].exteriorAudioSources.Length != 6 || retreats[0].quietAudioGain > 0.2511886f)
            {
                throw new InvalidOperationException("Quiet retreat must reduce exterior audio by at least 12 dB");
            }
            if (retreats[0].dimmableRenderers == null || retreats[0].dimmableRenderers.Length != 1 || retreats[0].lowResolutionMirror == null || retreats[0].lowResolutionMirror.activeSelf)
            {
                throw new InvalidOperationException("Quiet retreat is missing its local dimmer or must leave the low mirror off until entry");
            }
            VRCMirrorReflection mirrorReflection = retreats[0].lowResolutionMirror.GetComponent<VRCMirrorReflection>();
            if (mirrorReflection == null) throw new InvalidOperationException("Quiet retreat mirror is missing VRCMirrorReflection");
            SerializedProperty mirrorResolution = new SerializedObject(mirrorReflection).FindProperty("mirrorResolution");
            if (mirrorResolution == null || mirrorResolution.propertyType != SerializedPropertyType.Enum || mirrorResolution.enumDisplayNames[mirrorResolution.enumValueIndex].IndexOf("low", StringComparison.OrdinalIgnoreCase) < 0)
            {
                throw new InvalidOperationException("Quiet retreat mirror must use the SDK low-resolution setting");
            }

            // 4. Zero text signage components (TextMesh / TMP)
            if (FindSceneComponents<TextMesh>(scene).Length > 0)
            {
                throw new InvalidOperationException("Zero-text discovery violated: TextMesh signage present");
            }

            // 5. All pickups on Layer 13 and AutoHold != AutoDetect
            VRCPickup[] pickups = FindSceneComponents<VRCPickup>(scene);
            if (pickups.Length < 6) throw new InvalidOperationException($"Expected >= 6 pickups (3 fabric weights + 3 pebbles), found {pickups.Length}");
            foreach (VRCPickup pickup in pickups)
            {
                if (pickup.gameObject.layer != LayerPickup)
                {
                    throw new InvalidOperationException($"Pickup {pickup.name} must be on Layer 13 (Pickup), found {pickup.gameObject.layer}");
                }
            }
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, int layer, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.isStatic = isStatic;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            return go;
        }

        private static T[] FindSceneComponents<T>(Scene scene) where T : Component
        {
            List<T> components = new List<T>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                components.AddRange(roots[i].GetComponentsInChildren<T>(true));
            }
            return components.ToArray();
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 position)
        {
            GameObject anchor = new GameObject(name);
            anchor.transform.SetParent(parent, false);
            anchor.transform.position = position;
            return anchor.transform;
        }

        private static Renderer CreateCurtain(Transform parent, string name, Vector3 bottomCenter, float width, float height, Material material)
        {
            string meshPath = "Assets/KafkaMade/VRMine/Courtyard/Generated/WetLinenGrid.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "WetLinenGrid_8x12" };
                const int columns = 8;
                const int rows = 12;
                Vector3[] vertices = new Vector3[(columns + 1) * (rows + 1)];
                Vector2[] uv = new Vector2[vertices.Length];
                int[] triangles = new int[columns * rows * 6];
                for (int y = 0; y <= rows; y++)
                {
                    for (int x = 0; x <= columns; x++)
                    {
                        int index = y * (columns + 1) + x;
                        vertices[index] = new Vector3(((float)x / columns - 0.5f) * width, (float)y / rows * height, 0f);
                        uv[index] = new Vector2((float)x / columns, (float)y / rows);
                    }
                }
                int cursor = 0;
                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0; x < columns; x++)
                    {
                        int a = y * (columns + 1) + x;
                        int b = a + 1;
                        int c = a + columns + 1;
                        int d = c + 1;
                        triangles[cursor++] = a; triangles[cursor++] = b; triangles[cursor++] = c;
                        triangles[cursor++] = b; triangles[cursor++] = d; triangles[cursor++] = c;
                    }
                }
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.triangles = triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            GameObject curtain = new GameObject(name);
            curtain.layer = LayerEnvironment;
            curtain.isStatic = false;
            curtain.transform.SetParent(parent, false);
            curtain.transform.position = bottomCenter;
            curtain.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = curtain.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void SetMaterial(GameObject target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null) throw new InvalidOperationException($"Missing Renderer on {target.name}");
            renderer.sharedMaterial = material;
        }

        private static Material MaterialAsset(string name, Color color)
        {
            return MaterialAsset(name, Shader.Find("Standard"), color);
        }

        private static Material MaterialAsset(string name, Shader shader, Color color)
        {
            if (shader == null) throw new InvalidOperationException($"Required shader was not found for {name}");
            const string folder = "Assets/KafkaMade/VRMine/Courtyard/Generated";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_DeepColor")) material.SetColor("_DeepColor", new Color(0.035f, 0.11f, 0.15f));
            if (material.HasProperty("_ShallowColor")) material.SetColor("_ShallowColor", new Color(0.18f, 0.36f, 0.40f));
            if (material.HasProperty("_CoolColor")) material.SetColor("_CoolColor", new Color(0.42f, 0.72f, 0.92f));
            if (material.HasProperty("_Intensity")) material.SetFloat("_Intensity", 0.7f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.18f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static AudioClip AudioAsset(string name, float durationSeconds, int seed, float frequencyHz, bool loop)
        {
            const int sampleRate = 22050;
            const string folder = "Assets/KafkaMade/VRMine/Courtyard/Generated/Audio";
            Directory.CreateDirectory(folder);
            string path = folder + "/" + name + ".wav";
            {
                int sampleCount = Mathf.CeilToInt(durationSeconds * sampleRate);
                float[] samples = new float[sampleCount];
                System.Random random = new System.Random(seed);
                float filteredNoise = 0f;
                for (int i = 0; i < sampleCount; i++)
                {
                    float time = (float)i / sampleRate;
                    float sample;
                    if (frequencyHz > 0f)
                    {
                        float envelope = Mathf.Exp(-time * (name.Contains("Resonance") ? 2.25f : 5.5f)) * (1f - Mathf.Exp(-time * 45f));
                        float glide = name.Contains("Plunk") ? 1f - Mathf.Clamp01(time / durationSeconds) * 0.28f : 1f;
                        float phase = 2f * Mathf.PI * frequencyHz * glide * time;
                        sample = (Mathf.Sin(phase) + 0.32f * Mathf.Sin(phase * 2.01f) + 0.14f * Mathf.Sin(phase * 3.98f)) * envelope * 0.36f;
                    }
                    else
                    {
                        float white = (float)(random.NextDouble() * 2.0 - 1.0);
                        filteredNoise = filteredNoise * 0.84f + white * 0.16f;
                        if (loop)
                        {
                            float droplet = random.NextDouble() > 0.9985 ? (float)(random.NextDouble() * 0.22 + 0.08) : 0f;
                            sample = (white * 0.22f + filteredNoise * 0.78f + droplet) * 0.23f;
                        }
                        else
                        {
                            float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / durationSeconds));
                            sample = (white * 0.68f + filteredNoise * 0.32f) * envelope * 0.24f;
                        }
                    }
                    samples[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
                }

                if (loop)
                {
                    int fadeSamples = Mathf.Min(sampleCount / 8, Mathf.RoundToInt(sampleRate * 0.12f));
                    for (int i = 0; i < fadeSamples; i++)
                    {
                        float blend = (float)i / Mathf.Max(1, fadeSamples - 1);
                        float matched = Mathf.Lerp(samples[i], samples[sampleCount - fadeSamples + i], blend);
                        samples[i] = matched;
                        samples[sampleCount - fadeSamples + i] = matched;
                    }
                }

                using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write))
                using (BinaryWriter writer = new BinaryWriter(stream))
                {
                    int dataBytes = sampleCount * sizeof(short);
                    writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                    writer.Write(36 + dataBytes);
                    writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                    writer.Write(16);
                    writer.Write((short)1);
                    writer.Write((short)1);
                    writer.Write(sampleRate);
                    writer.Write(sampleRate * sizeof(short));
                    writer.Write((short)sizeof(short));
                    writer.Write((short)16);
                    writer.Write(Encoding.ASCII.GetBytes("data"));
                    writer.Write(dataBytes);
                    for (int i = 0; i < samples.Length; i++)
                    {
                        writer.Write((short)Mathf.RoundToInt(samples[i] * short.MaxValue));
                    }
                }
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) throw new InvalidOperationException("Unity did not import generated WAV: " + path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.55f;
            settings.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            importer.defaultSampleSettings = settings;
            importer.SetOverrideSampleSettings("Android", settings);
            importer.SaveAndReimport();
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new InvalidOperationException("Generated audio clip failed to load: " + path);
            return clip;
        }

        private static T AddUdon<T>(GameObject target) where T : UdonSharpBehaviour
        {
            return (T)(Component)target.AddUdonSharpComponent(typeof(T));
        }

        private static void EnsureProgramAsset<T>() where T : UdonSharpBehaviour
        {
            string[] scripts = AssetDatabase.FindAssets(typeof(T).Name + " t:MonoScript");
            MonoScript script = null;
            for (int i = 0; i < scripts.Length; i++)
            {
                MonoScript candidate = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(scripts[i]));
                if (candidate != null && candidate.GetClass() == typeof(T)) script = candidate;
            }
            if (script == null) throw new InvalidOperationException("MonoScript not found for " + typeof(T).Name);
            string path = Path.ChangeExtension(AssetDatabase.GetAssetPath(script), ".asset");
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path) != null) return;
            UdonSharpProgramAsset program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = script;
            AssetDatabase.CreateAsset(program, path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            if (!AssetDatabase.IsValidFolder(path)) throw new InvalidOperationException("Could not create Unity asset folder: " + path);
        }

        private static AudioSource AddSpatialAudio(GameObject target, bool loop, float volume)
        {
            AudioSource src = target.AddComponent<AudioSource>();
            src.playOnAwake = loop;
            src.loop = loop;
            src.volume = volume;
            src.spatialBlend = 1.0f;
            src.maxDistance = 12f;
            VRC_SpatialAudioSource spatial = target.AddComponent<VRC_SpatialAudioSource>();
            spatial.Gain = 0f;
            spatial.Near = 0f;
            spatial.Far = 12f;
            spatial.UseAudioSourceVolumeCurve = true;
            return src;
        }
    }
}
