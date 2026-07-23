using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BasketWar.Runtime.Cards;
using BasketWar.Runtime.Combat;
using UnityEditor;
using UnityEngine;

namespace BasketWar.Presentation.Arena.Editor
{
    /// <summary>
    /// Imports original generated card paintings with HUD-safe settings and creates the
    /// Resources index consumed by ArenaHudView in standalone builds.
    /// </summary>
    [InitializeOnLoad]
    public static class GeneratedCardArtLibraryBuilder
    {
        public const string SourceRoot = "Assets/BasketWar/Art/Cards/Generated";
        public const string LibraryAssetPath =
            "Assets/BasketWar/Resources/Generated/BasketWarCardArtLibrary.asset";

        private static bool _scheduled;
        private static bool _building;

        static GeneratedCardArtLibraryBuilder()
        {
            ScheduleBuild();
        }

        [MenuItem("BasketWar/Generate/Rebuild Card Art Library")]
        public static void Build()
        {
            if (_building)
            {
                return;
            }

            _building = true;
            try
            {
                EnsureFolder("Assets", "BasketWar");
                EnsureFolder("Assets/BasketWar", "Resources");
                EnsureFolder("Assets/BasketWar/Resources", "Generated");

                Dictionary<string, string> contentIdsByArtworkName = BuildContentIdIndex();
                string[] textureGuids = AssetDatabase.FindAssets(
                    "t:Texture2D",
                    new[] { SourceRoot });
                var entries = new List<CardArtLibrary.Entry>(textureGuids.Length);
                for (int index = 0; index < textureGuids.Length; index++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(textureGuids[index]);
                    if (!IsIndividualCardArtwork(path))
                    {
                        continue;
                    }

                    ConfigureTexture(path);
                    string normalizedName = Normalize(Path.GetFileNameWithoutExtension(path));
                    if (!contentIdsByArtworkName.TryGetValue(
                            normalizedName,
                            out string contentId))
                    {
                        Debug.LogWarning(
                            "Generated BasketWar card artwork has no matching runtime content id: " +
                            path);
                        continue;
                    }

                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null)
                    {
                        entries.Add(new CardArtLibrary.Entry(contentId, sprite));
                    }
                }

                CardArtLibrary library =
                    AssetDatabase.LoadAssetAtPath<CardArtLibrary>(LibraryAssetPath);
                if (library == null)
                {
                    library = ScriptableObject.CreateInstance<CardArtLibrary>();
                    library.name = "BasketWarCardArtLibrary";
                    AssetDatabase.CreateAsset(library, LibraryAssetPath);
                }

                library.ReplaceEntries(entries);
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssets();
                Debug.Log(
                    "BasketWar generated card library ready: " +
                    entries.Count +
                    " individual card paintings indexed.");
            }
            finally
            {
                _building = false;
            }
        }

        internal static void ScheduleBuild()
        {
            if (_scheduled)
            {
                return;
            }

            _scheduled = true;
            EditorApplication.delayCall += BuildIfNeeded;
        }

        private static void BuildIfNeeded()
        {
            _scheduled = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode || _building)
            {
                return;
            }

            CardArtLibrary library =
                AssetDatabase.LoadAssetAtPath<CardArtLibrary>(LibraryAssetPath);
            int individualArtworkCount = CountIndividualArtwork();
            if (library == null || library.Entries.Count != individualArtworkCount)
            {
                Build();
            }
        }

        private static int CountIndividualArtwork()
        {
            string[] textureGuids = AssetDatabase.FindAssets(
                "t:Texture2D",
                new[] { SourceRoot });
            int count = 0;
            for (int index = 0; index < textureGuids.Length; index++)
            {
                if (IsIndividualCardArtwork(AssetDatabase.GUIDToAssetPath(textureGuids[index])))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool IsIndividualCardArtwork(string path)
        {
            return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
                   path.IndexOf("_Atlas_", StringComparison.OrdinalIgnoreCase) < 0 &&
                   (path.IndexOf("/Fighters/", StringComparison.Ordinal) >= 0 ||
                    path.IndexOf("/Wildcards/", StringComparison.Ordinal) >= 0 ||
                    path.IndexOf("/Recruits/", StringComparison.Ordinal) >= 0 ||
                    path.IndexOf("/Development/", StringComparison.Ordinal) >= 0);
        }

        private static void ConfigureTexture(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool changed =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled ||
                !importer.sRGBTexture ||
                importer.alphaIsTransparency ||
                importer.maxTextureSize != 1024 ||
                importer.textureCompression != TextureImporterCompression.CompressedHQ;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.spritePixelsPerUnit = 100f;
            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static Dictionary<string, string> BuildContentIdIndex()
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            IReadOnlyList<FighterArchetypeDefinition> fighters = FighterCatalogDefaults.All;
            for (int index = 0; index < fighters.Count; index++)
            {
                FighterArchetypeDefinition fighter = fighters[index];
                result[Normalize(fighter.DisplayName)] = fighter.ContentId;
            }

            FieldInfo[] fields = typeof(CardIds).GetFields(
                BindingFlags.Public | BindingFlags.Static);
            for (int index = 0; index < fields.Length; index++)
            {
                FieldInfo field = fields[index];
                if (!field.IsLiteral ||
                    field.FieldType != typeof(string) ||
                    !(field.GetRawConstantValue() is string contentId) ||
                    !(contentId.StartsWith("wildcard.", StringComparison.Ordinal) ||
                      contentId.StartsWith("recruit.", StringComparison.Ordinal) ||
                      contentId.StartsWith("development.", StringComparison.Ordinal)))
                {
                    continue;
                }

                int separator = contentId.IndexOf('.');
                string slug = separator >= 0 && separator < contentId.Length - 1
                    ? contentId.Substring(separator + 1)
                    : contentId;
                string normalized = Normalize(slug);
                result[normalized] = contentId;
                result[Normalize(field.Name)] = contentId;
                if (contentId == CardIds.LeagueLegend)
                {
                    result[Normalize("The League Legend")] = contentId;
                }
            }

            return result;
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            char[] buffer = new char[value.Length];
            int count = 0;
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (char.IsLetterOrDigit(character))
                {
                    buffer[count++] = char.ToLowerInvariant(character);
                }
            }

            return new string(buffer, 0, count);
        }

        private static void EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }

    internal sealed class GeneratedCardArtPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (TouchesGeneratedCards(importedAssets) ||
                TouchesGeneratedCards(deletedAssets) ||
                TouchesGeneratedCards(movedAssets) ||
                TouchesGeneratedCards(movedFromAssetPaths))
            {
                GeneratedCardArtLibraryBuilder.ScheduleBuild();
            }
        }

        private static bool TouchesGeneratedCards(string[] paths)
        {
            if (paths == null)
            {
                return false;
            }

            for (int index = 0; index < paths.Length; index++)
            {
                if (paths[index].StartsWith(
                        GeneratedCardArtLibraryBuilder.SourceRoot + "/",
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
