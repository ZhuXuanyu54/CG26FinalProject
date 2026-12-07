using System;
using LightMaze.Gameplay;
using LightMaze.Optics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    public static class OpticalPropBuilder
    {
        public static MirrorSurface BuildMirrorAssembly(
            Transform parent,
            string name,
            Vector2 position,
            float tangentAngleDegrees,
            float length,
            float reflectivity,
            MirrorVariant variant,
            OpticalMovementMode movementMode,
            float transmissivity,
            float fresnelR0,
            Vector2 railStart,
            Vector2 railEnd,
            Vector2 solutionPos,
            float solutionAngle,
            bool hasSolutionHint,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = OpticsPlaneXZ.ToWorld(position, 0.56f);
            root.transform.rotation = Quaternion.Euler(0f, -tangentAngleDegrees, 0f);

            MirrorSurface mirror = root.AddComponent<MirrorSurface>();
            mirror.ConfigureAdvanced(
                variant,
                length,
                movementMode,
                reflectivity,
                transmissivity,
                fresnelR0,
                railStart,
                railEnd,
                solutionPos,
                solutionAngle,
                hasSolutionHint);

            Material coatingMat = RuntimeMaterialUtility.CreateMirrorCoating(variant, reflectivity);
            Material frameMat = RuntimeMaterialUtility.CreateLit(new Color(0.11f, 0.15f, 0.21f, 1f), 0.65f, 0.55f);
            registerOwnedAsset?.Invoke(coatingMat);
            registerOwnedAsset?.Invoke(frameMat);

            if (variant == MirrorVariant.BeamSplitter)
            {
                // Translucent beam-splitter glass slab inside top/bottom/side frame rails
                CreateChildPrimitive(PrimitiveType.Cube, "Splitter Glass", root.transform,
                    Vector3.zero, new Vector3(length, 0.96f, 0.06f), coatingMat, false, false);
                CreateChildPrimitive(PrimitiveType.Cube, "Splitter Top Rail", root.transform,
                    new Vector3(0f, 0.51f, 0f), new Vector3(length + 0.08f, 0.08f, 0.14f), frameMat);
                CreateChildPrimitive(PrimitiveType.Cube, "Splitter Bottom Rail", root.transform,
                    new Vector3(0f, -0.49f, 0f), new Vector3(length + 0.08f, 0.08f, 0.14f), frameMat);
            }
            else
            {
                // Sleek optical glass plate + metallic backing spine + end caps
                CreateChildPrimitive(PrimitiveType.Cube, "Reflective Face", root.transform,
                    Vector3.zero, new Vector3(length, 0.98f, 0.10f), coatingMat);
                CreateChildPrimitive(PrimitiveType.Cube, "Top Cap", root.transform,
                    new Vector3(0f, 0.52f, 0f), new Vector3(length + 0.06f, 0.07f, 0.16f), frameMat);
                CreateChildPrimitive(PrimitiveType.Cube, "Base Mount", root.transform,
                    new Vector3(0f, -0.49f, 0f), new Vector3(length * 0.45f, 0.12f, 0.34f), frameMat);
            }

            // Movement-mode floor hardware indicator
            if (movementMode == OpticalMovementMode.RotateOnly)
            {
                Material turretMat = RuntimeMaterialUtility.CreateLit(new Color(0.24f, 0.55f, 0.78f, 1f), 0.7f, 0.75f);
                registerOwnedAsset?.Invoke(turretMat);
                CreateChildPrimitive(PrimitiveType.Cylinder, "Turret Base", root.transform,
                    new Vector3(0f, -0.52f, 0f), new Vector3(0.68f, 0.04f, 0.68f), turretMat);
            }
            else if (movementMode == OpticalMovementMode.Rail)
            {
                BuildFloorRailTrack(parent, $"{name} Rail Track", railStart, railEnd, registerOwnedAsset);
            }
            else if (movementMode == OpticalMovementMode.Free)
            {
                Material hoverMat = RuntimeMaterialUtility.CreateLit(new Color(0.14f, 0.32f, 0.46f, 1f), 0.45f, 0.7f);
                registerOwnedAsset?.Invoke(hoverMat);
                CreateChildPrimitive(PrimitiveType.Cylinder, "Hover Disc", root.transform,
                    new Vector3(0f, -0.53f, 0f), new Vector3(0.75f, 0.03f, 0.75f), hoverMat);
            }

            return mirror;
        }

        public static PrismSurface BuildPrismAssembly(
            Transform parent,
            string name,
            Vector2 position,
            float angleDegrees,
            float radius,
            float iorR,
            float iorG,
            float iorB,
            float transmittance,
            OpticalMovementMode movementMode,
            Vector2 railStart,
            Vector2 railEnd,
            Vector2 solutionPos,
            float solutionAngle,
            bool hasSolutionHint,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = OpticsPlaneXZ.ToWorld(position, 0.56f);
            root.transform.rotation = Quaternion.Euler(0f, -angleDegrees, 0f);

            PrismSurface prism = root.AddComponent<PrismSurface>();
            prism.Configure(
                radius,
                iorR,
                iorG,
                iorB,
                transmittance,
                movementMode,
                railStart,
                railEnd,
                solutionPos,
                solutionAngle,
                hasSolutionHint);

            Mesh crystalMesh = BuildEquilateralPrismMesh(radius, 0.98f);
            Material glassMat = RuntimeMaterialUtility.CreateOpticGlass(
                new Color(0.24f, 0.78f, 0.96f, 0.28f),
                new Color(0.78f, 0.96f, 1.0f, 1.0f),
                2.2f,
                1.65f);
            registerOwnedAsset?.Invoke(crystalMesh);
            registerOwnedAsset?.Invoke(glassMat);

            GameObject crystalGo = new GameObject("Prism Crystal");
            crystalGo.transform.SetParent(root.transform, false);
            crystalGo.AddComponent<MeshFilter>().sharedMesh = crystalMesh;
            MeshRenderer mr = crystalGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glassMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Material pedestalMat = RuntimeMaterialUtility.CreateLit(new Color(0.12f, 0.18f, 0.26f, 1f), 0.72f, 0.65f);
            registerOwnedAsset?.Invoke(pedestalMat);
            CreateChildPrimitive(PrimitiveType.Cylinder, "Prism Turntable", root.transform,
                new Vector3(0f, -0.52f, 0f), new Vector3(radius * 1.15f, 0.04f, radius * 1.15f), pedestalMat);

            return prism;
        }

        public static PortalGatePair BuildPortalPair(
            Transform parent,
            string name,
            Vector2 posA,
            float angleA,
            Vector2 posB,
            float angleB,
            float width,
            float efficiency,
            bool movableEndpoints,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);

            Transform tA = BuildSinglePortalGate(
                root.transform,
                $"{name} A (In/Out)",
                posA,
                angleA,
                width,
                new Color(1.0f, 0.50f, 0.12f, 1f),
                registerOwnedAsset);

            Transform tB = BuildSinglePortalGate(
                root.transform,
                $"{name} B (In/Out)",
                posB,
                angleB,
                width,
                new Color(0.12f, 0.72f, 1.0f, 1f),
                registerOwnedAsset);

            PortalGatePair pair = root.AddComponent<PortalGatePair>();
            pair.Configure(tA, tB, width, efficiency);

            if (movableEndpoints)
            {
                PortalEndpointInteractable iA = tA.gameObject.AddComponent<PortalEndpointInteractable>();
                iA.Configure(pair, "橙色传送门 A", OpticalMovementMode.RotateOnly);

                PortalEndpointInteractable iB = tB.gameObject.AddComponent<PortalEndpointInteractable>();
                iB.Configure(pair, "蔚蓝传送门 B", OpticalMovementMode.RotateOnly);
            }

            return pair;
        }

        public static ColorFilterSurface BuildColorFilter(
            Transform parent,
            string name,
            Vector2 position,
            float tangentAngleDegrees,
            float length,
            OpticalColorMask passMask,
            float transmissivity,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = OpticsPlaneXZ.ToWorld(position, 0.54f);
            root.transform.rotation = Quaternion.Euler(0f, -tangentAngleDegrees, 0f);

            ColorFilterSurface filter = root.AddComponent<ColorFilterSurface>();
            filter.Configure(length, passMask, transmissivity);

            Color col = OpticalColorUtility.ToDisplayColor(passMask, Color.white);
            Material glassMat = RuntimeMaterialUtility.CreateOpticGlass(
                new Color(col.r, col.g, col.b, 0.34f),
                col,
                2.0f,
                1.5f);
            Material frameMat = RuntimeMaterialUtility.CreateLit(new Color(0.14f, 0.17f, 0.22f, 1f), 0.6f, 0.55f);
            registerOwnedAsset?.Invoke(glassMat);
            registerOwnedAsset?.Invoke(frameMat);

            CreateChildPrimitive(PrimitiveType.Cube, "Filter Glass", root.transform,
                Vector3.zero, new Vector3(length, 0.92f, 0.05f), glassMat, false, false);
            CreateChildPrimitive(PrimitiveType.Cube, "Filter Cap", root.transform,
                new Vector3(0f, 0.48f, 0f), new Vector3(length + 0.08f, 0.06f, 0.12f), frameMat);

            return filter;
        }

        public static HazardCore BuildHazardCore(
            Transform parent,
            string name,
            Vector2 position,
            float radius,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = OpticsPlaneXZ.ToWorld(position, 0.48f);

            HazardCore hazard = root.AddComponent<HazardCore>();
            hazard.Configure(name, radius, 0.04f);

            Material coreMat = RuntimeMaterialUtility.CreateLit(new Color(0.85f, 0.14f, 0.18f, 1f), 0.35f, 0.85f);
            RuntimeMaterialUtility.SetColor(coreMat, new Color(0.95f, 0.15f, 0.22f, 1f), true, 1.35f);
            Material ringMat = RuntimeMaterialUtility.CreateAdditiveUnlit(new Color(1f, 0.22f, 0.18f, 0.65f));
            registerOwnedAsset?.Invoke(coreMat);
            registerOwnedAsset?.Invoke(ringMat);

            GameObject crystal = CreateChildPrimitive(PrimitiveType.Sphere, "Hazard Core Crystal", root.transform,
                Vector3.zero, new Vector3(radius * 1.15f, radius * 1.15f, radius * 1.15f), coreMat);

            Mesh warningRing = BuildThinRingMesh(radius * 0.92f, radius * 1.06f, 32);
            registerOwnedAsset?.Invoke(warningRing);

            GameObject ringGo = new GameObject("Hazard Warning Ring");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = warningRing;
            MeshRenderer ringMr = ringGo.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = ringMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;

            HazardVisualPulse pulse = root.AddComponent<HazardVisualPulse>();
            pulse.Initialize(hazard, crystal.transform, coreMat);
            return hazard;
        }

        private static Transform BuildSinglePortalGate(
            Transform parent,
            string name,
            Vector2 position,
            float tangentAngleDegrees,
            float width,
            Color portalColor,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            GameObject gate = new GameObject(name);
            gate.transform.SetParent(parent, false);
            gate.transform.position = OpticsPlaneXZ.ToWorld(position, 0.56f);
            gate.transform.rotation = Quaternion.Euler(0f, -tangentAngleDegrees, 0f);

            Material postMat = RuntimeMaterialUtility.CreateLit(new Color(0.14f, 0.18f, 0.25f, 1f), 0.7f, 0.65f);
            Material accentMat = RuntimeMaterialUtility.CreateLit(portalColor, 0.2f, 0.8f);
            RuntimeMaterialUtility.SetColor(accentMat, portalColor, true, 1.9f);
            Material curtainMat = RuntimeMaterialUtility.CreateFlare(1.3f);
            registerOwnedAsset?.Invoke(postMat);
            registerOwnedAsset?.Invoke(accentMat);
            registerOwnedAsset?.Invoke(curtainMat);

            float half = width * 0.5f;
            CreateChildPrimitive(PrimitiveType.Cube, "Left Post", gate.transform,
                new Vector3(-half, 0f, 0f), new Vector3(0.12f, 1.12f, 0.16f), postMat);
            CreateChildPrimitive(PrimitiveType.Cube, "Right Post", gate.transform,
                new Vector3(half, 0f, 0f), new Vector3(0.12f, 1.12f, 0.16f), postMat);
            CreateChildPrimitive(PrimitiveType.Cube, "Top Lintle", gate.transform,
                new Vector3(0f, 0.54f, 0f), new Vector3(width + 0.14f, 0.10f, 0.18f), accentMat);

            Mesh curtainMesh = BuildPortalCurtainMesh(width, 0.96f, portalColor);
            registerOwnedAsset?.Invoke(curtainMesh);
            GameObject curtain = new GameObject("Portal Curtain");
            curtain.transform.SetParent(gate.transform, false);
            curtain.AddComponent<MeshFilter>().sharedMesh = curtainMesh;
            MeshRenderer mr = curtain.AddComponent<MeshRenderer>();
            mr.sharedMaterial = curtainMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return gate.transform;
        }

        private static void BuildFloorRailTrack(
            Transform parent,
            string name,
            Vector2 start,
            Vector2 end,
            Action<UnityEngine.Object> registerOwnedAsset)
        {
            Vector2 delta = end - start;
            float len = Mathf.Max(0.2f, delta.magnitude);
            Vector2 mid = (start + end) * 0.5f;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            Material trackMat = RuntimeMaterialUtility.CreateLit(new Color(0.12f, 0.42f, 0.58f, 1f), 0.5f, 0.7f);
            RuntimeMaterialUtility.SetColor(trackMat, new Color(0.14f, 0.65f, 0.88f, 1f), true, 1.1f);
            registerOwnedAsset?.Invoke(trackMat);

            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.SetParent(parent, false);
            rail.transform.position = new Vector3(mid.x, 0.015f, mid.y);
            rail.transform.rotation = Quaternion.Euler(0f, -angle, 0f);
            rail.transform.localScale = new Vector3(len + 0.25f, 0.03f, 0.14f);
            Renderer r = rail.GetComponent<Renderer>();
            r.sharedMaterial = trackMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Collider c = rail.GetComponent<Collider>();
            if (c != null) RuntimeMaterialUtility.DestroyRuntimeObject(c);
        }

        private static GameObject CreateChildPrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            bool castShadows = true,
            bool receiveShadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = receiveShadows;
            }

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                RuntimeMaterialUtility.DestroyRuntimeObject(collider);
            }

            return go;
        }

        private static Mesh BuildEquilateralPrismMesh(float radius, float height)
        {
            float halfH = height * 0.5f;
            Vector3[] top = new Vector3[3];
            Vector3[] bot = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                float rad = (k * 120f) * Mathf.Deg2Rad;
                float x = Mathf.Cos(rad) * radius;
                float z = Mathf.Sin(rad) * radius;
                top[k] = new Vector3(x, halfH, z);
                bot[k] = new Vector3(x, -halfH, z);
            }

            // 18 verts (top cap 3, bottom cap 3, 3 side quads = 12) for crisp faceted normals
            Vector3[] verts =
            {
                top[0], top[2], top[1],
                bot[0], bot[1], bot[2],
                bot[0], top[0], top[1], bot[1],
                bot[1], top[1], top[2], bot[2],
                bot[2], top[2], top[0], bot[0]
            };
            int[] tris =
            {
                0, 1, 2,
                3, 4, 5,
                6, 7, 8, 6, 8, 9,
                10, 11, 12, 10, 12, 13,
                14, 15, 16, 14, 16, 17
            };

            Mesh mesh = new Mesh { name = "LightMaze Equilateral Prism Mesh" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildThinRingMesh(float innerR, float outerR, int segments)
        {
            Vector3[] verts = new Vector3[(segments + 1) * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts[i * 2] = d * innerR;
                verts[i * 2 + 1] = d * outerR;
                if (i < segments)
                {
                    int t = i * 6;
                    int v = i * 2;
                    tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 3;
                    tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
                }
            }

            Mesh mesh = new Mesh { name = "Hazard Warning Ring Mesh" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildPortalCurtainMesh(float width, float height, Color color)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            Mesh mesh = new Mesh { name = "Portal Curtain Mesh" };
            mesh.vertices = new[]
            {
                new Vector3(-hw, -hh, 0f),
                new Vector3(hw, -hh, 0f),
                new Vector3(hw, hh, 0f),
                new Vector3(-hw, hh, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            };
            Vector2 mode = new Vector2(3f, 0f);
            mesh.uv2 = new[] { mode, mode, mode, mode };
            Color c = new Color(color.r, color.g, color.b, 0.95f);
            mesh.colors = new[] { c, c, c, c };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class HazardVisualPulse : MonoBehaviour
    {
        private HazardCore _hazard;
        private Transform _crystal;
        private Material _material;

        public void Initialize(HazardCore hazard, Transform crystal, Material material)
        {
            _hazard = hazard;
            _crystal = crystal;
            _material = material;
        }

        private void Update()
        {
            if (!Application.isPlaying || _crystal == null)
            {
                return;
            }

            bool triggered = _hazard != null && _hazard.IsTriggered;
            float spinSpeed = triggered ? 240f : 42f;
            _crystal.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            _crystal.localPosition = new Vector3(0f, Mathf.Sin(Time.time * (triggered ? 10f : 2.5f)) * 0.06f, 0f);

            if (_material != null)
            {
                Color c = triggered ? new Color(1f, 0.14f, 0.14f, 1f) : new Color(0.85f, 0.14f, 0.22f, 1f);
                RuntimeMaterialUtility.SetColor(_material, c, true, triggered ? 3.5f : 1.15f);
            }
        }
    }
}
