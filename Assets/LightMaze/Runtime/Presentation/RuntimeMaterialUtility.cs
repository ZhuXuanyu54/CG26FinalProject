using LightMaze.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightMaze.Presentation
{
    public static class RuntimeMaterialUtility
    {
        public static Material CreateLit(Color color, float metallic = 0f, float smoothness = 0.35f)
        {
            Shader shader = FindFirstShader(
                null,
                "Universal Render Pipeline/Lit",
                "Standard",
                "Legacy Shaders/Diffuse",
                "Unlit/Color");

            Material material = new Material(shader)
            {
                name = "LightMaze Runtime Lit Material"
            };
            SetColor(material, color, false);

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }

            return material;
        }

        public static Material CreateLabFloor()
        {
            Shader shader = FindFirstShader(
                "Shaders/LightMazeLabGrid",
                "LightMaze/LabGrid",
                "Standard");

            Material material = new Material(shader)
            {
                name = "LightMaze Lab Grid Floor Material"
            };
            if (shader != null && shader.name == "Standard")
            {
                SetColor(material, new Color(0.035f, 0.055f, 0.085f, 1f), false);
                material.SetFloat("_Metallic", 0.28f);
                material.SetFloat("_Glossiness", 0.65f);
            }

            return material;
        }

        public static Material CreateBeam(Color color)
        {
            Shader shader = FindFirstShader(
                "Shaders/LightMazeBeam",
                "LightMaze/Beam",
                "Sprites/Default",
                "Legacy Shaders/Particles/Additive",
                "Unlit/Color",
                "Standard");

            Material material = new Material(shader)
            {
                name = "LightMaze Procedural Beam Material",
                renderQueue = (int)RenderQueue.Transparent + 10
            };

            SetColor(material, color, true);
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            return material;
        }

        public static Material CreateFlare(float boost = 1.45f)
        {
            Shader shader = FindFirstShader(
                "Shaders/LightMazeFlare",
                "LightMaze/Flare",
                "Sprites/Default",
                "Legacy Shaders/Particles/Additive");

            Material material = new Material(shader)
            {
                name = "LightMaze Procedural Flare Material",
                renderQueue = (int)RenderQueue.Transparent + 12
            };

            if (material.HasProperty("_Boost"))
            {
                material.SetFloat("_Boost", boost);
            }

            return material;
        }

        public static Material CreateOpticGlass(Color tint, Color rimColor, float rimPower = 2.6f, float rimBoost = 1.45f)
        {
            Shader shader = FindFirstShader(
                "Shaders/LightMazeOpticGlass",
                "LightMaze/OpticGlass",
                "Sprites/Default",
                "Standard");

            Material material = new Material(shader)
            {
                name = "LightMaze Optic Glass Material",
                renderQueue = (int)RenderQueue.Transparent
            };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", tint);
            }

            if (material.HasProperty("_RimColor"))
            {
                material.SetColor("_RimColor", rimColor);
            }

            if (material.HasProperty("_RimPower"))
            {
                material.SetFloat("_RimPower", rimPower);
            }

            if (material.HasProperty("_RimBoost"))
            {
                material.SetFloat("_RimBoost", rimBoost);
            }

            return material;
        }

        public static Material CreateMirrorCoating(MirrorVariant variant, float reflectivity)
        {
            if (variant == MirrorVariant.BeamSplitter)
            {
                return CreateOpticGlass(
                    new Color(0.28f, 0.85f, 1.0f, 0.28f),
                    new Color(0.65f, 0.98f, 1.0f, 1.0f),
                    2.1f,
                    1.55f);
            }

            if (variant == MirrorVariant.Fresnel)
            {
                return CreateLit(new Color(0.55f, 0.42f, 0.96f, 1f), 0.90f, 0.96f);
            }

            Color tint = Color.Lerp(
                new Color(0.66f, 0.56f, 0.46f, 1f),
                new Color(0.84f, 0.94f, 1.0f, 1f),
                Mathf.InverseLerp(0.70f, 0.95f, reflectivity));
            return CreateLit(tint, Mathf.Lerp(0.75f, 0.96f, reflectivity), Mathf.Lerp(0.84f, 0.98f, reflectivity));
        }

        public static Material CreateAdditiveUnlit(Color color)
        {
            Shader shader = FindFirstShader(
                null,
                "Sprites/Default",
                "Legacy Shaders/Particles/Additive",
                "Unlit/Color");

            Material material = new Material(shader)
            {
                name = "LightMaze Additive Unlit Material",
                renderQueue = (int)RenderQueue.Transparent + 5
            };
            SetColor(material, color, true);
            return material;
        }

        public static Shader LoadBloomShader()
        {
            return FindFirstShader("Shaders/LightMazeBloom", "Hidden/LightMaze/Bloom");
        }

        public static Shader LoadGlassPanelShader()
        {
            return FindFirstShader("Shaders/LightMazeGlassPanel", "Hidden/LightMaze/GlassPanel");
        }

        public static void SetColor(Material material, Color color, bool emissive)
        {
            SetColor(material, color, emissive, 2.5f);
        }

        public static void SetColor(Material material, Color color, bool emissive, float emissionMultiplier)
        {
            if (material == null)
            {
                return;
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", emissive ? color * emissionMultiplier : Color.black);
                if (emissive)
                {
                    material.EnableKeyword("_EMISSION");
                }
                else
                {
                    material.DisableKeyword("_EMISSION");
                }
            }
        }

        public static void DestroyRuntimeObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        private static Shader FindFirstShader(string resourcePath, params string[] names)
        {
            if (!string.IsNullOrEmpty(resourcePath))
            {
                Shader loaded = Resources.Load<Shader>(resourcePath);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            for (int index = 0; index < names.Length; index++)
            {
                Shader shader = Shader.Find(names[index]);
                if (shader != null)
                {
                    return shader;
                }
            }

            return Shader.Find("Hidden/InternalErrorShader");
        }
    }
}
