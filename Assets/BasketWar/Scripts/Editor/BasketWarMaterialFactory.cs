using UnityEditor;
using UnityEngine;

namespace BasketWar.Editor
{
    internal sealed class BasketWarMaterialSet
    {
        public Material CourtWood { get; set; }

        public Material CourtDarkWood { get; set; }

        public Material CourtLine { get; set; }

        public Material ArenaStone { get; set; }

        public Material DarkMetal { get; set; }

        public Material Backboard { get; set; }

        public Material RimMetal { get; set; }

        public Material RedTeam { get; set; }

        public Material BlueTeam { get; set; }

        public Material RedGlow { get; set; }

        public Material BlueGlow { get; set; }

        public Material GoldGlow { get; set; }

        public Material Basketball { get; set; }

        public Material CrowdShadow { get; set; }
    }

    internal static class BasketWarMaterialFactory
    {
        internal const string MaterialFolder = "Assets/BasketWar/Materials/Generated";

        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string UnlitShaderName = "Universal Render Pipeline/Unlit";

        public static BasketWarMaterialSet CreateOrUpdateAll()
        {
            Shader lit = RequireShader(LitShaderName);
            Shader unlit = RequireShader(UnlitShaderName);

            return new BasketWarMaterialSet
            {
                CourtWood = CreateOrUpdate(
                    "CourtWood",
                    lit,
                    new Color(0.31f, 0.12f, 0.055f),
                    0.02f,
                    0.33f),
                CourtDarkWood = CreateOrUpdate(
                    "CourtDarkWood",
                    lit,
                    new Color(0.105f, 0.035f, 0.03f),
                    0.05f,
                    0.28f),
                CourtLine = CreateOrUpdate(
                    "CourtLine",
                    unlit,
                    new Color(0.94f, 0.76f, 0.41f),
                    0f,
                    0f),
                ArenaStone = CreateOrUpdate(
                    "ArenaStone",
                    lit,
                    new Color(0.045f, 0.052f, 0.075f),
                    0.08f,
                    0.17f),
                DarkMetal = CreateOrUpdate(
                    "DarkMetal",
                    lit,
                    new Color(0.025f, 0.03f, 0.045f),
                    0.86f,
                    0.58f),
                Backboard = CreateOrUpdate(
                    "Backboard",
                    lit,
                    new Color(0.55f, 0.52f, 0.44f),
                    0.45f,
                    0.45f),
                RimMetal = CreateOrUpdate(
                    "RimMetal",
                    lit,
                    new Color(0.78f, 0.16f, 0.035f),
                    0.72f,
                    0.43f),
                RedTeam = CreateOrUpdate(
                    "RedTeam",
                    lit,
                    new Color(0.52f, 0.018f, 0.025f),
                    0.28f,
                    0.37f),
                BlueTeam = CreateOrUpdate(
                    "BlueTeam",
                    lit,
                    new Color(0.012f, 0.18f, 0.58f),
                    0.28f,
                    0.37f),
                RedGlow = CreateOrUpdateEmissive(
                    "RedGlow",
                    lit,
                    new Color(0.72f, 0.01f, 0.025f),
                    new Color(1f, 0.015f, 0.025f) * 5f),
                BlueGlow = CreateOrUpdateEmissive(
                    "BlueGlow",
                    lit,
                    new Color(0.01f, 0.23f, 0.8f),
                    new Color(0.01f, 0.36f, 1f) * 5f),
                GoldGlow = CreateOrUpdateEmissive(
                    "GoldGlow",
                    lit,
                    new Color(0.72f, 0.36f, 0.035f),
                    new Color(1f, 0.45f, 0.035f) * 3.5f),
                Basketball = CreateOrUpdate(
                    "Basketball",
                    lit,
                    new Color(0.82f, 0.19f, 0.025f),
                    0.02f,
                    0.26f),
                CrowdShadow = CreateOrUpdate(
                    "CrowdShadow",
                    lit,
                    new Color(0.014f, 0.012f, 0.025f),
                    0.01f,
                    0.08f)
            };
        }

        private static Shader RequireShader(string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException(
                    $"Required URP shader '{shaderName}' was not found. " +
                    "Confirm com.unity.render-pipelines.universal is installed and compiled.");
            }

            return shader;
        }

        private static Material CreateOrUpdate(
            string assetName,
            Shader shader,
            Color baseColor,
            float metallic,
            float smoothness)
        {
            string path = $"{MaterialFolder}/{assetName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader)
                {
                    name = assetName
                };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            SetBaseColor(material, baseColor);
            SetFloatIfPresent(material, "_Metallic", metallic);
            SetFloatIfPresent(material, "_Smoothness", smoothness);
            SetFloatIfPresent(material, "_Surface", 0f);
            material.DisableKeyword("_EMISSION");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateOrUpdateEmissive(
            string assetName,
            Shader shader,
            Color baseColor,
            Color emissionColor)
        {
            Material material = CreateOrUpdate(assetName, shader, baseColor, 0.35f, 0.48f);
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", emissionColor);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetBaseColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
        }

        private static void SetFloatIfPresent(Material material, string propertyName, float value)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
        }
    }
}
