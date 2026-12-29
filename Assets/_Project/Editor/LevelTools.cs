using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echoes.Levels;
using Echoes.Narrator;
using UnityEditor;
using UnityEngine;

namespace Echoes.EditorTools
{
    // Room files on disk: validation (Tools/Echoes/Validate All Levels) and the RoomCatalog asset the game
    // reads at runtime, generated from Data/RoomOrder.txt. Validation also checks the narrator data against the
    // rooms (NarratorDataCheck: every `on exit-<symbol>` / `on zone-<symbol>` names a real exit / zone).
    //
    // Batchmode: -executeMethod Echoes.EditorTools.LevelTools.ValidateAllLevels exits with code 1 if any
    // room file has an error (or RoomOrder.txt names a missing room), 0 otherwise.
    public static class LevelTools
    {
        public const string LevelsFolder = "Assets/_Project/Data/Levels";
        public const string RoomOrderPath = "Assets/_Project/Data/RoomOrder.txt";
        public const string CatalogPath = "Assets/_Project/Data/RoomCatalog.asset";
        public const string NarratorPath = "Assets/_Project/Data/Narrator/Resources/EchoesNarrator.txt";

        [MenuItem("Tools/Echoes/Validate All Levels")]
        public static void ValidateAllLevels()
        {
            int errors = ValidateAll(out string report);
            RebuildCatalog();
            if (errors > 0) Debug.LogError(report);
            else Debug.Log(report);

            if (Application.isBatchMode) EditorApplication.Exit(errors > 0 ? 1 : 0);
        }

        // Parses every room file and checks the room order. Returns the number of errors.
        public static int ValidateAll(out string report)
        {
            var lines = new List<string>();
            int errors = 0, warnings = 0, files = 0;
            var parsed = new List<LevelDefinition>();

            foreach (var path in RoomFiles())
            {
                files++;
                var result = LevelParser.Parse(File.ReadAllText(path), "Levels/" + Path.GetFileName(path));
                errors += result.Errors.Count;
                warnings += result.Warnings.Count;
                foreach (var m in result.Messages) lines.Add(m.ToString());
                if (result.Success) parsed.Add(result.Definition);
            }

            if (File.Exists(NarratorPath))
            {
                var narrator = NarratorScriptParser.Parse(File.ReadAllText(NarratorPath), NarratorPath);
                foreach (var e in narrator.Errors) lines.Add($"{NarratorPath}: error: {e}");
                errors += narrator.Errors.Count;
                foreach (var problem in NarratorDataCheck.Check(narrator.Scripts, parsed))
                {
                    errors++;
                    lines.Add($"{NarratorPath}: error: {problem}");
                }
            }

            var ids = RoomOrderIds();
            if (ids.Count == 0)
            {
                errors++;
                lines.Add($"{RoomOrderPath}: error: no room ids (the game would have nothing to play)");
            }
            var seen = new HashSet<string>();
            foreach (var id in ids)
            {
                if (!seen.Add(id))
                {
                    errors++;
                    lines.Add($"{RoomOrderPath}: error: room '{id}' is listed twice");
                }
                if (!File.Exists(RoomPath(id)))
                {
                    errors++;
                    lines.Add($"{RoomOrderPath}: error: room '{id}' has no file {RoomPath(id)}");
                }
            }

            lines.Insert(0, $"[Echoes] Validate All Levels: {files} room files, {ids.Count} in the play order, {errors} errors, {warnings} warnings.");
            report = string.Join("\n", lines);
            return errors;
        }

        public static IEnumerable<string> RoomFiles() =>
            Directory.GetFiles(LevelsFolder, "*.txt").Select(p => p.Replace('\\', '/')).OrderBy(p => p, System.StringComparer.Ordinal);

        public static string RoomPath(string id) => $"{LevelsFolder}/{id}.txt";

        public static List<string> RoomOrderIds() =>
            File.Exists(RoomOrderPath) ? RoomOrder.ParseIds(File.ReadAllText(RoomOrderPath)) : new List<string>();

        // Creates or refreshes RoomCatalog.asset from RoomOrder.txt (missing rooms are skipped with an error).
        public static RoomCatalog RebuildCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RoomCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RoomCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var assets = new List<TextAsset>();
            foreach (var id in RoomOrderIds())
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(RoomPath(id));
                if (asset != null) assets.Add(asset);
                else Debug.LogError($"[Echoes] RoomOrder.txt lists '{id}', but {RoomPath(id)} does not exist.");
            }

            if (!catalog.Rooms.SequenceEqual(assets))
            {
                catalog.SetRooms(assets);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return catalog;
        }
    }
}
