using System;
using System.Collections.Generic;
using BasketWar.Bootstrap;
using BasketWar.Core;
using BasketWar.Runtime.Basketball;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BasketWar.Editor
{
    internal sealed class BasketWarEnvironmentAssets
    {
        public GameObject CourtPrefab { get; set; }

        public GameObject RedHoopPrefab { get; set; }

        public GameObject BlueHoopPrefab { get; set; }

        public GameObject RedSpawnMarkerPrefab { get; set; }

        public GameObject BlueSpawnMarkerPrefab { get; set; }

        public GameObject BasketballPrefab { get; set; }

        public GameObject BlueDefenderPrefab { get; set; }
    }

    internal static class BasketWarEnvironmentFactory
    {
        internal const string PrefabFolder = "Assets/BasketWar/Prefabs/Environment/Generated";

        private const float CourtHalfLength = 14f;
        private const float CourtHalfWidth = 7.5f;
        private const float MarkingHeight = 0.035f;
        private const float HoopRimHeight = 3.05f;

        public static BasketWarEnvironmentAssets CreateOrUpdatePrefabs(BasketWarMaterialSet materials)
        {
            if (materials == null)
            {
                throw new ArgumentNullException(nameof(materials));
            }

            return new BasketWarEnvironmentAssets
            {
                CourtPrefab = CreateCourtPrefab(materials),
                RedHoopPrefab = CreateHoopPrefab(materials, TeamId.Red),
                BlueHoopPrefab = CreateHoopPrefab(materials, TeamId.Blue),
                RedSpawnMarkerPrefab = CreateSpawnMarkerPrefab(materials, TeamId.Red),
                BlueSpawnMarkerPrefab = CreateSpawnMarkerPrefab(materials, TeamId.Blue),
                BasketballPrefab = CreateBasketballPrefab(materials),
                BlueDefenderPrefab = CreateDefenderPrefab(materials, TeamId.Blue)
            };
        }

        private static GameObject CreateCourtPrefab(BasketWarMaterialSet materials)
        {
            const string path = PrefabFolder + "/CourtEnvironment.prefab";
            GameObject root = new GameObject("CourtEnvironment");

            try
            {
                BuildCourtSurface(root.transform, materials);
                BuildCourtMarkings(root.transform, materials);
                BuildSoftLaneGuides(root.transform, materials);
                BuildArenaArchitecture(root.transform, materials);
                BuildDecorativeBraziers(root.transform, materials);

                return SavePrefab(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildCourtSurface(Transform parent, BasketWarMaterialSet materials)
        {
            Transform surface = new GameObject("CourtSurface").transform;
            surface.SetParent(parent, false);

            CreateCube(
                "StoneApron",
                surface,
                new Vector3(0f, -0.35f, 0f),
                new Vector3(34f, 0.45f, 21f),
                materials.ArenaStone,
                true);
            CreateCube(
                "Hardwood",
                surface,
                new Vector3(0f, -0.11f, 0f),
                new Vector3(28.5f, 0.22f, 15.5f),
                materials.CourtWood,
                true);

            for (int plank = -13; plank <= 13; plank++)
            {
                Material plankMaterial = (plank & 1) == 0 ? materials.CourtWood : materials.CourtDarkWood;
                CreateCube(
                    $"Plank_{plank + 13:00}",
                    surface,
                    new Vector3(plank, 0.012f, 0f),
                    new Vector3(0.96f, 0.018f, 15f),
                    plankMaterial,
                    false);
            }

            CreateCube(
                "RedBaselineApron",
                surface,
                new Vector3(-15.5f, -0.07f, 0f),
                new Vector3(2.4f, 0.12f, 16.8f),
                materials.RedTeam,
                false);
            CreateCube(
                "BlueBaselineApron",
                surface,
                new Vector3(15.5f, -0.07f, 0f),
                new Vector3(2.4f, 0.12f, 16.8f),
                materials.BlueTeam,
                false);
        }

        private static void BuildCourtMarkings(Transform parent, BasketWarMaterialSet materials)
        {
            Transform markings = new GameObject("CourtMarkings").transform;
            markings.SetParent(parent, false);

            CreateMarking(
                "NorthSideline",
                markings,
                new Vector3(0f, MarkingHeight, CourtHalfWidth),
                new Vector3(CourtHalfLength * 2f, 0.025f, 0.08f),
                materials.CourtLine);
            CreateMarking(
                "SouthSideline",
                markings,
                new Vector3(0f, MarkingHeight, -CourtHalfWidth),
                new Vector3(CourtHalfLength * 2f, 0.025f, 0.08f),
                materials.CourtLine);
            CreateMarking(
                "RedBaseline",
                markings,
                new Vector3(-CourtHalfLength, MarkingHeight, 0f),
                new Vector3(0.08f, 0.025f, CourtHalfWidth * 2f),
                materials.CourtLine);
            CreateMarking(
                "BlueBaseline",
                markings,
                new Vector3(CourtHalfLength, MarkingHeight, 0f),
                new Vector3(0.08f, 0.025f, CourtHalfWidth * 2f),
                materials.CourtLine);
            CreateMarking(
                "HalfCourt",
                markings,
                new Vector3(0f, MarkingHeight, 0f),
                new Vector3(0.065f, 0.025f, CourtHalfWidth * 2f),
                materials.CourtLine);

            CreateGroundCircle(
                "CenterCircle",
                markings,
                Vector3.zero,
                1.8f,
                72,
                0.075f,
                materials.CourtLine);
            CreateGroundCircle(
                "CenterSigilOuter",
                markings,
                Vector3.zero,
                0.82f,
                48,
                0.055f,
                materials.GoldGlow);
            CreateGroundCircle(
                "CenterSigilInner",
                markings,
                Vector3.zero,
                0.38f,
                36,
                0.045f,
                materials.GoldGlow);

            BuildHalfCourtMarkings(markings, materials, -1f);
            BuildHalfCourtMarkings(markings, materials, 1f);
        }

        private static void BuildHalfCourtMarkings(
            Transform parent,
            BasketWarMaterialSet materials,
            float side)
        {
            float paintCenterX = side * 11.1f;
            float paintInnerX = side * 8.2f;
            float freeThrowX = side * 8.2f;
            string prefix = side < 0f ? "Red" : "Blue";

            CreateMarking(
                prefix + "PaintOuter",
                parent,
                new Vector3(paintCenterX, MarkingHeight, 2.45f),
                new Vector3(5.8f, 0.025f, 0.065f),
                materials.CourtLine);
            CreateMarking(
                prefix + "PaintInner",
                parent,
                new Vector3(paintCenterX, MarkingHeight, -2.45f),
                new Vector3(5.8f, 0.025f, 0.065f),
                materials.CourtLine);
            CreateMarking(
                prefix + "FreeThrowLine",
                parent,
                new Vector3(paintInnerX, MarkingHeight, 0f),
                new Vector3(0.065f, 0.025f, 4.9f),
                materials.CourtLine);
            CreateGroundCircle(
                prefix + "FreeThrowCircle",
                parent,
                new Vector3(freeThrowX, 0f, 0f),
                1.8f,
                48,
                0.06f,
                materials.CourtLine);

            float hoopX = side * 12.7f;
            CreateThreePointArc(
                prefix + "ThreePointArc",
                parent,
                hoopX,
                side,
                6.65f,
                materials.CourtLine);

            CreateGroundCircle(
                prefix + "RestrictedArea",
                parent,
                new Vector3(hoopX, 0f, 0f),
                1.25f,
                28,
                0.055f,
                materials.CourtLine,
                side < 0f ? -70f : 110f,
                side < 0f ? 70f : 250f);
        }

        private static void CreateThreePointArc(
            string name,
            Transform parent,
            float hoopX,
            float side,
            float radius,
            Material material)
        {
            const float cornerZ = 6.35f;
            float courtDirection = -side;
            float arcLimitDegrees = Mathf.Asin(cornerZ / radius) * Mathf.Rad2Deg;
            var points = new List<Vector3>(42);

            for (int index = 0; index <= 40; index++)
            {
                float angle = Mathf.Lerp(-arcLimitDegrees, arcLimitDegrees, index / 40f) * Mathf.Deg2Rad;
                float x = hoopX + courtDirection * Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;
                points.Add(new Vector3(x, MarkingHeight + 0.012f, z));
            }

            CreateGroundPolyline(name, parent, points, 0.07f, material, false);

            Vector3 first = points[0];
            Vector3 last = points[points.Count - 1];
            float baselineX = side * CourtHalfLength;
            CreateGroundSegment(
                name + "CornerA",
                parent,
                first,
                new Vector3(baselineX, first.y, first.z),
                0.07f,
                material);
            CreateGroundSegment(
                name + "CornerB",
                parent,
                last,
                new Vector3(baselineX, last.y, last.z),
                0.07f,
                material);
        }

        private static void BuildSoftLaneGuides(Transform parent, BasketWarMaterialSet materials)
        {
            Transform lanes = new GameObject("SoftLaneGuides_NonBlocking").transform;
            lanes.SetParent(parent, false);

            float[] laneZ = { -4.65f, 0f, 4.65f };
            for (int laneIndex = 0; laneIndex < laneZ.Length; laneIndex++)
            {
                for (int segment = -7; segment <= 7; segment++)
                {
                    float x = segment * 1.75f;
                    Material material = segment < 0 ? materials.RedGlow : materials.BlueGlow;
                    CreateMarking(
                        $"Lane_{laneIndex + 1}_Dash_{segment + 7:00}",
                        lanes,
                        new Vector3(x, MarkingHeight + 0.018f, laneZ[laneIndex]),
                        new Vector3(0.72f, 0.015f, 0.035f),
                        material);
                }
            }
        }

        private static void BuildArenaArchitecture(Transform parent, BasketWarMaterialSet materials)
        {
            Transform architecture = new GameObject("ArenaArchitecture").transform;
            architecture.SetParent(parent, false);

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float zSign = sideIndex == 0 ? -1f : 1f;
                for (int step = 0; step < 4; step++)
                {
                    float z = zSign * (9.2f + step * 0.8f);
                    float y = 0.2f + step * 0.45f;
                    CreateCube(
                        $"SidelineStand_{sideIndex}_{step}",
                        architecture,
                        new Vector3(0f, y, z),
                        new Vector3(35f, 0.5f + step * 0.2f, 0.95f),
                        step == 3 ? materials.CrowdShadow : materials.ArenaStone,
                        true);
                }
            }

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float xSign = sideIndex == 0 ? -1f : 1f;
                for (int step = 0; step < 3; step++)
                {
                    float x = xSign * (17f + step * 0.8f);
                    float y = 0.25f + step * 0.5f;
                    CreateCube(
                        $"BaselineStand_{sideIndex}_{step}",
                        architecture,
                        new Vector3(x, y, 0f),
                        new Vector3(0.95f, 0.55f + step * 0.25f, 20f),
                        step == 2 ? materials.CrowdShadow : materials.ArenaStone,
                        true);
                }
            }

            for (int xIndex = -2; xIndex <= 2; xIndex++)
            {
                float x = xIndex * 7f;
                CreateCylinder(
                    $"NorthPillar_{xIndex + 2}",
                    architecture,
                    new Vector3(x, 2.4f, 11.85f),
                    0.35f,
                    4.8f,
                    materials.DarkMetal,
                    true);
                CreateCylinder(
                    $"SouthPillar_{xIndex + 2}",
                    architecture,
                    new Vector3(x, 2.4f, -11.85f),
                    0.35f,
                    4.8f,
                    materials.DarkMetal,
                    true);
            }

            CreateCube(
                "RedArenaBanner",
                architecture,
                new Vector3(-18.1f, 4.8f, 0f),
                new Vector3(0.15f, 5.2f, 4.2f),
                materials.RedGlow,
                false);
            CreateCube(
                "BlueArenaBanner",
                architecture,
                new Vector3(18.1f, 4.8f, 0f),
                new Vector3(0.15f, 5.2f, 4.2f),
                materials.BlueGlow,
                false);

            CreateCylinder(
                "CenterDais",
                architecture,
                new Vector3(0f, -0.23f, 0f),
                2.7f,
                0.25f,
                materials.DarkMetal,
                false);
        }

        private static void BuildDecorativeBraziers(Transform parent, BasketWarMaterialSet materials)
        {
            Transform braziers = new GameObject("MagicBraziers").transform;
            braziers.SetParent(parent, false);

            Vector3[] positions =
            {
                new Vector3(-15.7f, 0f, -8.9f),
                new Vector3(-15.7f, 0f, 8.9f),
                new Vector3(15.7f, 0f, -8.9f),
                new Vector3(15.7f, 0f, 8.9f)
            };

            for (int index = 0; index < positions.Length; index++)
            {
                bool red = positions[index].x < 0f;
                Material glow = red ? materials.RedGlow : materials.BlueGlow;
                Transform brazier = new GameObject($"Brazier_{index + 1}").transform;
                brazier.SetParent(braziers, false);
                brazier.localPosition = positions[index];

                CreateCylinder(
                    "Pedestal",
                    brazier,
                    new Vector3(0f, 0.55f, 0f),
                    0.42f,
                    1.1f,
                    materials.DarkMetal,
                    true);
                CreatePrimitive(
                    "FlameCore",
                    PrimitiveType.Sphere,
                    brazier,
                    new Vector3(0f, 1.4f, 0f),
                    new Vector3(0.62f, 1.1f, 0.62f),
                    glow,
                    false);
            }
        }

        private static GameObject CreateHoopPrefab(BasketWarMaterialSet materials, TeamId team)
        {
            string teamName = team.ToString();
            string path = $"{PrefabFolder}/Hoop_{teamName}.prefab";
            GameObject root = new GameObject($"Hoop_{teamName}");

            try
            {
                Material accent = team == TeamId.Red ? materials.RedGlow : materials.BlueGlow;
                Transform structure = new GameObject("Structure").transform;
                structure.SetParent(root.transform, false);

                CreateCube(
                    "WeightedBase",
                    structure,
                    new Vector3(-1.35f, 0.2f, 0f),
                    new Vector3(1.5f, 0.4f, 1.35f),
                    materials.DarkMetal,
                    true);
                CreateCylinderBetween(
                    "SupportPost",
                    structure,
                    new Vector3(-1.25f, 0.4f, 0f),
                    new Vector3(-0.35f, 3.45f, 0f),
                    0.12f,
                    materials.DarkMetal,
                    true);
                CreateCylinderBetween(
                    "SupportBrace",
                    structure,
                    new Vector3(-0.38f, 3.45f, 0f),
                    new Vector3(0f, 3.45f, 0f),
                    0.1f,
                    materials.DarkMetal,
                    true);

                Transform backboard = new GameObject("Backboard").transform;
                backboard.SetParent(root.transform, false);
                CreateCube(
                    "BackboardPanel",
                    backboard,
                    new Vector3(0f, 3.55f, 0f),
                    new Vector3(0.11f, 1.05f, 1.82f),
                    materials.Backboard,
                    true);
                CreateBackboardBorder(backboard, materials.DarkMetal);
                CreateBackboardTarget(backboard, accent);

                Transform rimCenter = new GameObject("RimCenter").transform;
                rimCenter.SetParent(root.transform, false);
                rimCenter.localPosition = new Vector3(0.83f, HoopRimHeight, 0f);

                CreateHorizontalRing(
                    "Rim",
                    root.transform,
                    rimCenter.localPosition,
                    0.46f,
                    24,
                    0.035f,
                    materials.RimMetal,
                    true);
                BuildNet(root.transform, rimCenter.localPosition, materials.CourtLine);

                Transform scoringCenter = new GameObject("ScoringCenter").transform;
                scoringCenter.SetParent(root.transform, false);
                scoringCenter.localPosition = rimCenter.localPosition + Vector3.down * 0.16f;

                GameObject trigger = new GameObject("ScoringTrigger");
                trigger.transform.SetParent(root.transform, false);
                trigger.transform.localPosition = scoringCenter.localPosition;
                var triggerCollider = trigger.AddComponent<BoxCollider>();
                triggerCollider.isTrigger = true;
                triggerCollider.size = new Vector3(0.85f, 0.28f, 0.85f);
                HoopTrigger hoopTrigger = trigger.AddComponent<HoopTrigger>();
                hoopTrigger.Configure(teamName + "Hoop", triggerCollider);

                HoopAnchor anchor = root.AddComponent<HoopAnchor>();
                anchor.Configure(team, rimCenter, scoringCenter);

                return SavePrefab(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CreateBackboardBorder(Transform parent, Material material)
        {
            const float x = 0.066f;
            CreateCube(
                "TopBorder",
                parent,
                new Vector3(x, 4.07f, 0f),
                new Vector3(0.045f, 0.055f, 1.85f),
                material,
                false);
            CreateCube(
                "BottomBorder",
                parent,
                new Vector3(x, 3.03f, 0f),
                new Vector3(0.045f, 0.055f, 1.85f),
                material,
                false);
            CreateCube(
                "LeftBorder",
                parent,
                new Vector3(x, 3.55f, -0.91f),
                new Vector3(0.045f, 1.05f, 0.055f),
                material,
                false);
            CreateCube(
                "RightBorder",
                parent,
                new Vector3(x, 3.55f, 0.91f),
                new Vector3(0.045f, 1.05f, 0.055f),
                material,
                false);
        }

        private static void CreateBackboardTarget(Transform parent, Material material)
        {
            const float x = 0.071f;
            const float centerY = 3.45f;
            CreateCube(
                "TargetTop",
                parent,
                new Vector3(x, centerY + 0.28f, 0f),
                new Vector3(0.04f, 0.035f, 0.64f),
                material,
                false);
            CreateCube(
                "TargetBottom",
                parent,
                new Vector3(x, centerY - 0.28f, 0f),
                new Vector3(0.04f, 0.035f, 0.64f),
                material,
                false);
            CreateCube(
                "TargetLeft",
                parent,
                new Vector3(x, centerY, -0.32f),
                new Vector3(0.04f, 0.56f, 0.035f),
                material,
                false);
            CreateCube(
                "TargetRight",
                parent,
                new Vector3(x, centerY, 0.32f),
                new Vector3(0.04f, 0.56f, 0.035f),
                material,
                false);
        }

        private static void BuildNet(Transform parent, Vector3 rimCenter, Material material)
        {
            const int strands = 10;
            const float upperRadius = 0.42f;
            const float lowerRadius = 0.24f;
            const float netDrop = 0.58f;

            for (int index = 0; index < strands; index++)
            {
                float angle = index / (float)strands * Mathf.PI * 2f;
                Vector3 upper = rimCenter + new Vector3(
                    Mathf.Cos(angle) * upperRadius,
                    -0.025f,
                    Mathf.Sin(angle) * upperRadius);
                Vector3 lower = rimCenter + new Vector3(
                    Mathf.Cos(angle + 0.12f) * lowerRadius,
                    -netDrop,
                    Mathf.Sin(angle + 0.12f) * lowerRadius);
                CreateCylinderBetween(
                    $"NetStrand_{index + 1:00}",
                    parent,
                    upper,
                    lower,
                    0.009f,
                    material,
                    false);
            }

            CreateHorizontalRing(
                "NetBottom",
                parent,
                rimCenter + Vector3.down * netDrop,
                lowerRadius,
                strands,
                0.01f,
                material,
                false);
        }

        private static GameObject CreateSpawnMarkerPrefab(BasketWarMaterialSet materials, TeamId team)
        {
            string teamName = team.ToString();
            string path = $"{PrefabFolder}/SpawnMarker_{teamName}.prefab";
            Material glow = team == TeamId.Red ? materials.RedGlow : materials.BlueGlow;
            Material body = team == TeamId.Red ? materials.RedTeam : materials.BlueTeam;
            GameObject root = new GameObject($"SpawnMarker_{teamName}");

            try
            {
                TeamSpawnMarker marker = root.AddComponent<TeamSpawnMarker>();
                marker.Configure(team, 0);

                CreateCylinder(
                    "RuneDisk",
                    root.transform,
                    new Vector3(0f, 0.035f, 0f),
                    0.62f,
                    0.035f,
                    body,
                    false);
                CreateHorizontalRing(
                    "RuneRing",
                    root.transform,
                    new Vector3(0f, 0.075f, 0f),
                    0.78f,
                    24,
                    0.025f,
                    glow,
                    false);
                CreateCube(
                    "DirectionStem",
                    root.transform,
                    new Vector3(0.62f, 0.075f, 0f),
                    new Vector3(0.74f, 0.025f, 0.08f),
                    glow,
                    false);
                CreateCube(
                    "DirectionWingA",
                    root.transform,
                    new Vector3(0.94f, 0.075f, 0.18f),
                    new Vector3(0.46f, 0.025f, 0.08f),
                    glow,
                    false,
                    Quaternion.Euler(0f, 45f, 0f));
                CreateCube(
                    "DirectionWingB",
                    root.transform,
                    new Vector3(0.94f, 0.075f, -0.18f),
                    new Vector3(0.46f, 0.025f, 0.08f),
                    glow,
                    false,
                    Quaternion.Euler(0f, -45f, 0f));

                return SavePrefab(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateBasketballPrefab(BasketWarMaterialSet materials)
        {
            const string path = PrefabFolder + "/PrototypeBasketball.prefab";
            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "PrototypeBasketball";

            try
            {
                root.transform.localScale = Vector3.one * 0.34f;
                Renderer renderer = root.GetComponent<Renderer>();
                renderer.sharedMaterial = materials.Basketball;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                root.AddComponent<BasketballProjectile>();
                return SavePrefab(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject CreateDefenderPrefab(BasketWarMaterialSet materials, TeamId team)
        {
            string teamName = team.ToString();
            string path = $"{PrefabFolder}/HoopDefender_{teamName}.prefab";
            Material bodyMaterial = team == TeamId.Red ? materials.RedTeam : materials.BlueTeam;
            Material glowMaterial = team == TeamId.Red ? materials.RedGlow : materials.BlueGlow;
            GameObject root = new GameObject($"HoopDefender_{teamName}");

            try
            {
                Transform visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);

                CreatePrimitive(
                    "Body",
                    PrimitiveType.Capsule,
                    visual,
                    new Vector3(0f, 0.98f, 0f),
                    new Vector3(0.66f, 0.96f, 0.66f),
                    bodyMaterial,
                    false);
                CreateCube(
                    "GuardMantle",
                    visual,
                    new Vector3(0f, 1.48f, 0f),
                    new Vector3(1.08f, 0.18f, 0.44f),
                    glowMaterial,
                    false);
                CreatePrimitive(
                    "Head",
                    PrimitiveType.Sphere,
                    visual,
                    new Vector3(0f, 1.96f, 0f),
                    Vector3.one * 0.48f,
                    bodyMaterial,
                    false);
                CreateHorizontalRing(
                    "GuardHalo",
                    visual,
                    new Vector3(0f, 2.34f, 0f),
                    0.35f,
                    16,
                    0.025f,
                    glowMaterial,
                    false);

                root.AddComponent<HoopDefenderController>();
                return SavePrefab(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Failed to save generated prefab at '{path}'.");
            }

            return prefab;
        }

        private static GameObject CreateMarking(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Material material)
        {
            return CreateCube(name, parent, position, scale, material, false);
        }

        private static GameObject CreateCube(
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider,
            Quaternion? localRotation = null)
        {
            return CreatePrimitive(
                name,
                PrimitiveType.Cube,
                parent,
                localPosition,
                localScale,
                material,
                keepCollider,
                localRotation);
        }

        private static GameObject CreateCylinder(
            string name,
            Transform parent,
            Vector3 localPosition,
            float radius,
            float height,
            Material material,
            bool keepCollider)
        {
            return CreatePrimitive(
                name,
                PrimitiveType.Cylinder,
                parent,
                localPosition,
                new Vector3(radius, height * 0.5f, radius),
                material,
                keepCollider);
        }

        private static GameObject CreatePrimitive(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider,
            Quaternion? localRotation = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = localRotation ?? Quaternion.identity;
            gameObject.transform.localScale = localScale;

            Renderer renderer = gameObject.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            if (!keepCollider)
            {
                Collider collider = gameObject.GetComponent<Collider>();
                if (collider != null)
                {
                    UnityEngine.Object.DestroyImmediate(collider);
                }
            }

            return gameObject;
        }

        private static void CreateGroundCircle(
            string name,
            Transform parent,
            Vector3 center,
            float radius,
            int segments,
            float width,
            Material material,
            float startDegrees = 0f,
            float endDegrees = 360f)
        {
            var points = new List<Vector3>(segments + 1);
            for (int index = 0; index <= segments; index++)
            {
                float angle = Mathf.Lerp(startDegrees, endDegrees, index / (float)segments) * Mathf.Deg2Rad;
                points.Add(new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    MarkingHeight + 0.012f,
                    center.z + Mathf.Sin(angle) * radius));
            }

            bool loop = Mathf.Abs(endDegrees - startDegrees) >= 359.9f;
            if (loop)
            {
                points.RemoveAt(points.Count - 1);
            }

            CreateGroundPolyline(name, parent, points, width, material, loop);
        }

        private static void CreateGroundPolyline(
            string name,
            Transform parent,
            IReadOnlyList<Vector3> points,
            float width,
            Material material,
            bool loop)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = points.Count;
            line.startWidth = width;
            line.endWidth = width;
            line.numCornerVertices = 3;
            line.numCapVertices = 3;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;

            for (int index = 0; index < points.Count; index++)
            {
                line.SetPosition(index, points[index]);
            }
        }

        private static void CreateGroundSegment(
            string name,
            Transform parent,
            Vector3 start,
            Vector3 end,
            float width,
            Material material)
        {
            CreateGroundPolyline(name, parent, new[] { start, end }, width, material, false);
        }

        private static void CreateHorizontalRing(
            string name,
            Transform parent,
            Vector3 center,
            float radius,
            int segments,
            float tubeRadius,
            Material material,
            bool keepColliders)
        {
            Transform ring = new GameObject(name).transform;
            ring.SetParent(parent, false);

            for (int index = 0; index < segments; index++)
            {
                float firstAngle = index / (float)segments * Mathf.PI * 2f;
                float secondAngle = (index + 1) / (float)segments * Mathf.PI * 2f;
                Vector3 first = center + new Vector3(
                    Mathf.Cos(firstAngle) * radius,
                    0f,
                    Mathf.Sin(firstAngle) * radius);
                Vector3 second = center + new Vector3(
                    Mathf.Cos(secondAngle) * radius,
                    0f,
                    Mathf.Sin(secondAngle) * radius);
                CreateCylinderBetween(
                    $"Segment_{index + 1:00}",
                    ring,
                    first,
                    second,
                    tubeRadius,
                    material,
                    keepColliders);
            }
        }

        private static GameObject CreateCylinderBetween(
            string name,
            Transform parent,
            Vector3 localStart,
            Vector3 localEnd,
            float radius,
            Material material,
            bool keepCollider)
        {
            Vector3 delta = localEnd - localStart;
            if (delta.sqrMagnitude <= Mathf.Epsilon)
            {
                throw new ArgumentException("Cylinder endpoints must be different.");
            }

            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            return CreatePrimitive(
                name,
                PrimitiveType.Cylinder,
                parent,
                (localStart + localEnd) * 0.5f,
                new Vector3(radius, delta.magnitude * 0.5f, radius),
                material,
                keepCollider,
                rotation);
        }
    }
}
