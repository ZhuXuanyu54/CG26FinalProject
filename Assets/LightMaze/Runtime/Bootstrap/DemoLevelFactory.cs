using System;
using System.Collections.Generic;
using LightMaze.Gameplay;
using LightMaze.Optics;
using LightMaze.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Bootstrap
{
    internal sealed class DemoLevelRuntime
    {
        private readonly List<UnityEngine.Object> _ownedAssets = new List<UnityEngine.Object>();

        public Transform Root { get; set; }
        public DemoLevelDefinition Definition { get; set; }
        public RayPropagationSystem PropagationSystem { get; set; }
        public TwoReceiverGoal Goal { get; set; }
        public MirrorInteractionController Interaction { get; set; }
        public LightReceiver[] Receivers { get; set; }
        public DemoHud Hud { get; set; }
        public CameraBloomPostProcess Bloom { get; set; }
        public OrbitCameraController OrbitCamera { get; set; }
        public OpticalAudioSynthesizer Audio { get; set; }

        public T Own<T>(T asset) where T : UnityEngine.Object
        {
            if (asset != null)
            {
                _ownedAssets.Add(asset);
            }

            return asset;
        }

        public void RegisterOwned(UnityEngine.Object asset)
        {
            if (asset != null)
            {
                _ownedAssets.Add(asset);
            }
        }

        public void DisposeMaterials()
        {
            for (int index = 0; index < _ownedAssets.Count; index++)
            {
                UnityEngine.Object asset = _ownedAssets[index];
                if (asset != null)
                {
                    RuntimeMaterialUtility.DestroyRuntimeObject(asset);
                }
            }

            _ownedAssets.Clear();
        }
    }

    internal static class DemoLevelFactory
    {
        private static readonly Color DefaultBeamColor = new Color(1f, 0.78f, 0.22f, 1f);
        private static readonly Vector3 ExitGatePosition = new Vector3(7.55f, 0f, 0f);

        public static DemoLevelRuntime Build(
            Transform root,
            DemoLevelDefinition definition,
            int levelIndex,
            int levelCount,
            Action resetRequested,
            Action previousRequested,
            Action nextRequested,
            Action<int> levelSelectRequested,
            Action<string> sandboxActionRequested = null)
        {
            ValidateDefinition(root, definition);
            DemoLevelRuntime runtime = new DemoLevelRuntime
            {
                Root = root,
                Definition = definition
            };

            Camera camera = CreateCamera(root);
            OrbitCameraController orbitCam = camera.GetComponent<OrbitCameraController>() ??
                                               camera.gameObject.AddComponent<OrbitCameraController>();
            orbitCam.Configure(new Vector3(0f, 0.2f, 0.1f), 0f, 47f, 19.6f);

            CameraBloomPostProcess bloom = camera.GetComponent<CameraBloomPostProcess>() ??
                                           camera.gameObject.AddComponent<CameraBloomPostProcess>();

            OpticalAudioSynthesizer audio = CreateNamedObject("Optical Audio", root).AddComponent<OpticalAudioSynthesizer>();
            audio.Initialize();

            CreateDirectionalLight(root);
            CreateFillLightAndProbe(root);

            Material groundMaterial = runtime.Own(RuntimeMaterialUtility.CreateLabFloor());
            Material wallMaterial = runtime.Own(RuntimeMaterialUtility.CreateLit(
                new Color(0.08f, 0.12f, 0.18f, 1f), 0.35f, 0.45f));
            Material emitterMaterial = runtime.Own(RuntimeMaterialUtility.CreateLit(
                new Color(0.18f, 0.20f, 0.24f, 1f), 0.65f, 0.62f));
            Material gatePostMaterial = runtime.Own(RuntimeMaterialUtility.CreateLit(
                new Color(0.15f, 0.21f, 0.29f, 1f), 0.68f, 0.64f));
            Material gateDoorMaterial = runtime.Own(RuntimeMaterialUtility.CreateLit(
                new Color(0.10f, 0.38f, 0.34f, 1f), 0.45f, 0.68f));

            CreateRoom(root, definition, groundMaterial, wallMaterial);

            for (int index = 0; index < definition.Blockers.Length; index++)
            {
                BlockerDefinition blocker = definition.Blockers[index];
                CreateWall(
                    root,
                    $"Direct Beam Blocker {index + 1}",
                    blocker.Position,
                    blocker.Length,
                    blocker.TangentAngleDegrees,
                    wallMaterial);
            }

            // Atmospheric drifting micro-motes lit by passing beams
            GameObject atmoGo = CreateNamedObject("Lab Atmosphere Motes", root);
            atmoGo.AddComponent<MeshFilter>();
            atmoGo.AddComponent<MeshRenderer>();
            atmoGo.AddComponent<LabAtmosphereView>().Configure(definition.RoomHalfExtents);

            RayPropagationSystem propagation = CreateNamedObject("Optical Propagation", root)
                .AddComponent<RayPropagationSystem>();
            propagation.Configure(
                definition.MaxReflections,
                definition.MaxPathLength,
                definition.DistanceAttenuation,
                definition.MinimumIntensity);

            for (int index = 0; index < definition.EmitterPositions.Length; index++)
            {
                OpticalColorMask mask = definition.EmitterColors != null && index < definition.EmitterColors.Length
                    ? definition.EmitterColors[index]
                    : OpticalColorMask.White;
                Color beamCol = OpticalColorUtility.ToDisplayColor(mask, DefaultBeamColor);
                Material apertureMaterial = runtime.Own(RuntimeMaterialUtility.CreateLit(beamCol, 0.1f, 0.6f));
                RuntimeMaterialUtility.SetColor(apertureMaterial, beamCol, true, 2.6f);

                CreateEmitter(
                    root,
                    $"Emitter {index + 1}",
                    definition.EmitterPositions[index],
                    definition.EmitterDirections[index],
                    definition.EmitterInitialIntensities[index],
                    mask,
                    definition.IsSandbox,
                    definition.BeamHeight,
                    definition.BeamWidth,
                    beamCol,
                    emitterMaterial,
                    apertureMaterial);
            }

            for (int index = 0; index < definition.MirrorPositions.Length; index++)
            {
                MirrorPlacementSpec spec = definition.MirrorSpecs != null && index < definition.MirrorSpecs.Length
                    ? definition.MirrorSpecs[index]
                    : new MirrorPlacementSpec(
                        MirrorVariant.Standard,
                        OpticalMovementMode.Free,
                        definition.MirrorLength,
                        solutionPosition: definition.MirrorPositions[index]);

                float len = spec.Length > 0f ? spec.Length : definition.MirrorLength;
                Vector2 solPos = spec.SolutionPosition != Vector2.zero || spec.MovementMode == OpticalMovementMode.Rail
                    ? spec.SolutionPosition
                    : definition.MirrorPositions[index];

                OpticalPropBuilder.BuildMirrorAssembly(
                    root,
                    $"Optical Mirror {index + 1}",
                    definition.MirrorPositions[index],
                    definition.InitialMirrorAngles[index],
                    len,
                    definition.MirrorReflectivities[index],
                    spec.Variant,
                    spec.MovementMode,
                    spec.Transmissivity,
                    spec.FresnelR0,
                    spec.RailStart,
                    spec.RailEnd,
                    solPos,
                    definition.SolutionMirrorAngles[index],
                    !definition.IsSandbox,
                    runtime.RegisterOwned);
            }

            if (definition.Prisms != null)
            {
                for (int index = 0; index < definition.Prisms.Length; index++)
                {
                    PrismDefinition p = definition.Prisms[index];
                    OpticalPropBuilder.BuildPrismAssembly(
                        root,
                        $"Dispersive Prism {index + 1}",
                        p.Position,
                        p.InitialAngleDegrees,
                        p.Radius,
                        p.IorRed,
                        p.IorGreen,
                        p.IorBlue,
                        p.Transmittance,
                        p.MovementMode,
                        p.RailStart,
                        p.RailEnd,
                        p.Position,
                        p.SolutionAngleDegrees,
                        !definition.IsSandbox,
                        runtime.RegisterOwned);
                }
            }

            if (definition.Portals != null)
            {
                for (int index = 0; index < definition.Portals.Length; index++)
                {
                    PortalPairDefinition pt = definition.Portals[index];
                    OpticalPropBuilder.BuildPortalPair(
                        root,
                        $"Portal Pair {index + 1}",
                        pt.PosA,
                        pt.AngleA,
                        pt.PosB,
                        pt.AngleB,
                        pt.Width,
                        pt.Efficiency,
                        pt.MovableEndpoints,
                        runtime.RegisterOwned);
                }
            }

            if (definition.ColorFilters != null)
            {
                for (int index = 0; index < definition.ColorFilters.Length; index++)
                {
                    ColorFilterDefinition f = definition.ColorFilters[index];
                    OpticalPropBuilder.BuildColorFilter(
                        root,
                        $"Color Filter {index + 1}",
                        f.Position,
                        f.TangentAngleDegrees,
                        f.Length,
                        f.PassMask,
                        f.Transmissivity,
                        runtime.RegisterOwned);
                }
            }

            if (definition.Hazards != null)
            {
                for (int index = 0; index < definition.Hazards.Length; index++)
                {
                    HazardDefinition h = definition.Hazards[index];
                    HazardCore hc = OpticalPropBuilder.BuildHazardCore(
                        root,
                        $"Hazard Core {index + 1}",
                        h.Position,
                        h.Radius,
                        runtime.RegisterOwned);
                    hc.TriggeredChanged += (_, triggered) =>
                    {
                        bloom.SetHazardAlarm(propagation.AnyHazardTriggered);
                        if (triggered)
                        {
                            audio.PlayHazardAlarm();
                            orbitCam.AddShake(0.45f);
                        }
                    };
                }
            }

            LightReceiver[] receivers = new LightReceiver[definition.ReceiverPositions.Length];
            for (int index = 0; index < definition.ReceiverPositions.Length; index++)
            {
                OpticalColorMask reqColor = definition.ReceiverRequiredColors != null && index < definition.ReceiverRequiredColors.Length
                    ? definition.ReceiverRequiredColors[index]
                    : OpticalColorMask.None;

                LightReceiver rec = CreateReceiver(
                    root,
                    $"Receiver {index + 1}",
                    definition.ReceiverPositions[index],
                    definition.ReceiverRadius,
                    definition.ReceiverThresholds[index],
                    reqColor,
                    !definition.IsSandbox);
                rec.StateChanged += (_, lit) =>
                {
                    if (lit)
                    {
                        audio.PlayReceiverLit();
                    }
                };
                receivers[index] = rec;
            }

            Transform door = definition.IsSandbox ? null : CreateGate(root, gatePostMaterial, gateDoorMaterial);
            TwoReceiverGoal goal = CreateNamedObject("Receiver Goal", root)
                .AddComponent<TwoReceiverGoal>();
            goal.Configure(
                propagation,
                receivers,
                door,
                3.4f,
                definition.TwoStarTotalIntensity,
                definition.ThreeStarTotalIntensity);
            goal.SolvedChanged += solved =>
            {
                if (solved && !definition.IsSandbox)
                {
                    audio.PlaySolvedChord();
                    orbitCam.AddShake(0.32f);
                }
            };

            MirrorInteractionController interaction = CreateNamedObject("Mirror Interaction", root)
                .AddComponent<MirrorInteractionController>();
            Vector2 interactionInset = new Vector2(0.85f, 0.85f);
            interaction.Configure(
                camera,
                -definition.RoomHalfExtents + interactionInset,
                definition.RoomHalfExtents - interactionInset,
                definition.BeamHeight,
                audio);

            GameObject gizmoGo = CreateNamedObject("Optical Gizmo Overlay", root);
            gizmoGo.AddComponent<MeshFilter>();
            gizmoGo.AddComponent<MeshRenderer>();
            OpticalGizmoView gizmo = gizmoGo.AddComponent<OpticalGizmoView>();
            gizmo.Configure(interaction, definition.BeamHeight);

            DemoHud hud = CreateNamedObject("Demo HUD", root).AddComponent<DemoHud>();
            hud.ConfigureExtended(
                goal,
                interaction,
                propagation,
                bloom,
                orbitCam,
                gizmo,
                audio,
                receivers,
                definition.LevelName,
                definition.Objective,
                definition.Hint,
                levelIndex,
                levelCount,
                definition.IsSandbox,
                resetRequested,
                previousRequested,
                nextRequested,
                levelSelectRequested,
                sandboxActionRequested);

            propagation.TraceNow();

            runtime.PropagationSystem = propagation;
            runtime.Goal = goal;
            runtime.Interaction = interaction;
            runtime.Receivers = receivers;
            runtime.Hud = hud;
            runtime.Bloom = bloom;
            runtime.OrbitCamera = orbitCam;
            runtime.Audio = audio;
            return runtime;
        }

        public static void SpawnSandboxMirror(DemoLevelRuntime runtime, MirrorVariant variant)
        {
            if (runtime == null || runtime.Root == null) return;
            float offset = (UnityEngine.Random.value - 0.5f) * 2.5f;
            MirrorSurface mirror = OpticalPropBuilder.BuildMirrorAssembly(
                runtime.Root,
                $"Sandbox {variant}",
                new Vector2(offset, (UnityEngine.Random.value - 0.5f) * 2f),
                30f,
                2.4f,
                variant == MirrorVariant.BeamSplitter ? 0.50f : 0.92f,
                variant,
                OpticalMovementMode.Free,
                0.48f,
                0.12f,
                default,
                default,
                default,
                0f,
                false,
                runtime.RegisterOwned);
            runtime.Interaction?.SelectOptical(mirror);
        }

        public static void SpawnSandboxPrism(DemoLevelRuntime runtime)
        {
            if (runtime == null || runtime.Root == null) return;
            PrismSurface prism = OpticalPropBuilder.BuildPrismAssembly(
                runtime.Root,
                "Sandbox Prism",
                new Vector2((UnityEngine.Random.value - 0.5f) * 2f, (UnityEngine.Random.value - 0.5f) * 2f),
                75f,
                1.6f,
                1.28f,
                1.44f,
                1.58f,
                0.95f,
                OpticalMovementMode.Free,
                default,
                default,
                default,
                75f,
                false,
                runtime.RegisterOwned);
            runtime.Interaction?.SelectOptical(prism);
        }

        private static void ValidateDefinition(Transform root, DemoLevelDefinition definition)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            int emitterCount = definition.EmitterPositions != null ? definition.EmitterPositions.Length : 0;
            if (emitterCount == 0)
            {
                throw new ArgumentException("A level must contain at least one emitter.", nameof(definition));
            }

            EnsureLength(definition.EmitterDirections, emitterCount, nameof(definition.EmitterDirections));
            EnsureLength(definition.EmitterInitialIntensities, emitterCount, nameof(definition.EmitterInitialIntensities));

            int mirrorCount = definition.MirrorPositions != null ? definition.MirrorPositions.Length : 0;
            EnsureLength(definition.InitialMirrorAngles, mirrorCount, nameof(definition.InitialMirrorAngles));
            EnsureLength(definition.SolutionMirrorAngles, mirrorCount, nameof(definition.SolutionMirrorAngles));
            EnsureLength(definition.MirrorReflectivities, mirrorCount, nameof(definition.MirrorReflectivities));

            int receiverCount = definition.ReceiverPositions != null ? definition.ReceiverPositions.Length : 0;
            if (receiverCount == 0)
            {
                throw new ArgumentException("A level must contain at least one receiver.", nameof(definition));
            }

            EnsureLength(definition.ReceiverThresholds, receiverCount, nameof(definition.ReceiverThresholds));

            if (definition.Blockers == null)
            {
                throw new ArgumentException("Blockers must be an array, even when empty.", nameof(definition));
            }
        }

        private static void EnsureLength(Array values, int expected, string fieldName)
        {
            if (values == null || values.Length != expected)
            {
                throw new ArgumentException($"{fieldName} must contain exactly {expected} entries.", fieldName);
            }
        }

        private static Camera CreateCamera(Transform root)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = CreateNamedObject("Main Camera", root);
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.position = new Vector3(0f, 14.5f, -13.5f);
            camera.transform.LookAt(new Vector3(0f, 0.2f, 0.1f));
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.renderingPath = RenderingPath.Forward;
            camera.clearFlags = CameraClearFlags.SolidColor;
            ApplyCrispQualitySettings();
            camera.backgroundColor = new Color(0.01f, 0.016f, 0.028f, 1f);
            return camera;
        }

        /// <summary>
        /// 锐利画质：8x MSAA 抗锯齿、强制各向异性过滤、紧凑阴影距离 + 高分辨率阴影贴图，
        /// 避免细长光学元件边缘发虚、阴影糊成一片。
        /// </summary>
        private static void ApplyCrispQualitySettings()
        {
            QualitySettings.antiAliasing = 8;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 40f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.lodBias = 2f;
        }

        private static void CreateDirectionalLight(Transform root)
        {
            GameObject lightObject = CreateNamedObject("Directional Light", root);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.76f, 0.87f, 1f, 1f);
            light.intensity = 1.05f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -32f, 0f);
        }

        private static void CreateFillLightAndProbe(Transform root)
        {
            GameObject fillObj = CreateNamedObject("Lab Rim Fill Light", root);
            Light fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.18f, 0.42f, 0.65f, 1f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fillObj.transform.rotation = Quaternion.Euler(28f, 145f, 0f);

            GameObject probeGo = CreateNamedObject("Lab Reflection Probe", root);
            probeGo.transform.position = new Vector3(0f, 2.5f, 0f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(24f, 10f, 20f);
            probe.intensity = 0.9f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.03f, 0.06f, 0.11f, 1f);
            if (Application.isPlaying)
            {
                probe.RenderProbe();
            }
        }

        private static void CreateRoom(
            Transform root,
            DemoLevelDefinition definition,
            Material groundMaterial,
            Material wallMaterial)
        {
            Vector2 half = definition.RoomHalfExtents;
            GameObject ground = CreatePrimitive(
                PrimitiveType.Cube,
                "Room Floor",
                root,
                new Vector3(0f, -0.18f, 0f),
                Quaternion.identity,
                new Vector3(half.x * 2f, 0.36f, half.y * 2f),
                groundMaterial);
            ground.GetComponent<Renderer>().receiveShadows = true;

            CreateWall(root, "North Wall", new Vector2(0f, half.y), half.x * 2f, 0f, wallMaterial);
            CreateWall(root, "South Wall", new Vector2(0f, -half.y), half.x * 2f, 0f, wallMaterial);
            CreateWall(root, "East Wall", new Vector2(half.x, 0f), half.y * 2f, 90f, wallMaterial);
            CreateWall(root, "West Wall", new Vector2(-half.x, 0f), half.y * 2f, 90f, wallMaterial);
        }

        private static void CreateWall(
            Transform root,
            string name,
            Vector2 center,
            float length,
            float tangentAngle,
            Material material)
        {
            GameObject wall = CreatePrimitive(
                PrimitiveType.Cube,
                name,
                root,
                new Vector3(center.x, 0.65f, center.y),
                Quaternion.Euler(0f, -tangentAngle, 0f),
                new Vector3(length, 1.35f, 0.28f),
                material);
            AbsorberSurface absorber = wall.AddComponent<AbsorberSurface>();
            absorber.Configure(length);
        }

        private static BeamEmitter CreateEmitter(
            Transform root,
            string name,
            Vector2 position,
            Vector2 direction,
            float initialIntensity,
            OpticalColorMask colorMask,
            bool sandboxEditable,
            float beamHeight,
            float beamWidth,
            Color beamColor,
            Material bodyMaterial,
            Material apertureMaterial)
        {
            GameObject emitterObject = CreateNamedObject(name, root);
            emitterObject.transform.position = OpticsPlaneXZ.ToWorld(position, beamHeight);

            BeamEmitter emitter = emitterObject.AddComponent<BeamEmitter>();
            emitter.Configure(name, beamColor, direction, initialIntensity, colorMask, sandboxEditable);

            CreatePrimitive(
                PrimitiveType.Cube,
                "Emitter Body",
                emitterObject.transform,
                new Vector3(0f, 0f, -0.42f),
                Quaternion.identity,
                new Vector3(0.64f, 0.50f, 0.86f),
                bodyMaterial,
                true);

            CreatePrimitive(
                PrimitiveType.Sphere,
                "Emitter Aperture",
                emitterObject.transform,
                new Vector3(0f, 0f, 0.18f),
                Quaternion.identity,
                new Vector3(0.36f, 0.36f, 0.20f),
                apertureMaterial,
                true);

            GameObject beamObject = CreateNamedObject("Procedural Beam Mesh", emitterObject.transform);
            BeamMeshView beamView = beamObject.AddComponent<BeamMeshView>();
            MeshRenderer beamRenderer = beamObject.GetComponent<MeshRenderer>();
            beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;
            beamView.Bind(emitter, beamHeight, beamWidth);
            return emitter;
        }

        private static LightReceiver CreateReceiver(
            Transform root,
            string name,
            Vector2 position,
            float radius,
            float threshold,
            OpticalColorMask requiredColor,
            bool showConduit)
        {
            GameObject receiverObject = CreatePrimitive(
                PrimitiveType.Cylinder,
                name,
                root,
                new Vector3(position.x, 0.22f, position.y),
                Quaternion.identity,
                new Vector3(radius * 2f, 0.22f, radius * 2f),
                null);
            LightReceiver receiver = receiverObject.AddComponent<LightReceiver>();
            receiver.Configure(name, radius, threshold, requiredColor);

            Color onCol = requiredColor != OpticalColorMask.None
                ? OpticalColorUtility.ToDisplayColor(requiredColor, new Color(0.28f, 1f, 0.52f, 1f))
                : new Color(0.28f, 1f, 0.52f, 1f);

            ReceiverView view = receiverObject.AddComponent<ReceiverView>();
            view.Bind(
                receiver,
                receiverObject.GetComponent<Renderer>(),
                new Color(0.16f, 0.23f, 0.31f, 1f),
                onCol,
                ExitGatePosition,
                showConduit);
            return receiver;
        }

        private static Transform CreateGate(
            Transform root,
            Material postMaterial,
            Material doorMaterial)
        {
            GameObject gateRoot = CreateNamedObject("Exit Gate", root);
            gateRoot.transform.position = ExitGatePosition;

            CreatePrimitive(
                PrimitiveType.Cube,
                "Gate Post North",
                gateRoot.transform,
                new Vector3(0f, 1.25f, 2.25f),
                Quaternion.identity,
                new Vector3(0.45f, 2.5f, 0.45f),
                postMaterial,
                true);
            CreatePrimitive(
                PrimitiveType.Cube,
                "Gate Post South",
                gateRoot.transform,
                new Vector3(0f, 1.25f, -2.25f),
                Quaternion.identity,
                new Vector3(0.45f, 2.5f, 0.45f),
                postMaterial,
                true);
            GameObject door = CreatePrimitive(
                PrimitiveType.Cube,
                "Receiver Gate Door",
                gateRoot.transform,
                new Vector3(0f, 1.25f, 0f),
                Quaternion.identity,
                new Vector3(0.32f, 2.5f, 4.1f),
                doorMaterial,
                true);
            return door.transform;
        }

        private static GameObject CreateNamedObject(string name, Transform parent)
        {
            GameObject created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created;
        }

        private static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            Material material,
            bool useLocalTransform = false)
        {
            GameObject created = GameObject.CreatePrimitive(type);
            created.name = name;
            created.transform.SetParent(parent, false);

            if (useLocalTransform)
            {
                created.transform.localPosition = position;
                created.transform.localRotation = rotation;
            }
            else
            {
                created.transform.position = position;
                created.transform.rotation = rotation;
            }

            created.transform.localScale = scale;

            Renderer renderer = created.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            Collider collider = created.GetComponent<Collider>();
            if (collider != null)
            {
                RuntimeMaterialUtility.DestroyRuntimeObject(collider);
            }

            return created;
        }
    }
}
