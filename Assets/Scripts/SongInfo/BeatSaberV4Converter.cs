using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// Rewrites a Beat Saber v4 map as a v2 Info.dat with v3 charts, which the song loader can read.
/// The original info file is kept as Info.v4.dat and the original charts are left alone.
/// </summary>
public static class BeatSaberV4Converter
{
    private const string InfoName = "Info.dat";
    private const string BackupName = "Info.v4.dat";

    public static void TryConvert(string folder)
    {
        try
        {
            Convert(folder);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not convert v4 map in {folder}: {ex.Message}");
        }
    }

    private static void Convert(string folder)
    {
        var infoPath = Directory.GetFiles(folder)
            .FirstOrDefault(f => Path.GetFileName(f).Equals(InfoName, StringComparison.OrdinalIgnoreCase));
        if (infoPath == null)
        {
            return;
        }

        var text = File.ReadAllText(infoPath);
        if (text.Contains("\"_version\"")) // v2 and older
        {
            return;
        }

        var root = JObject.Parse(text);
        var version = (string)root["version"];
        if (version == null || !version.StartsWith("4"))
        {
            return;
        }

        var sets = new Dictionary<string, List<JObject>>();
        var mappers = new List<string>();
        foreach (var map in Items(root, "difficultyBeatmaps"))
        {
            var fileName = (string)map["beatmapDataFilename"];
            if (string.IsNullOrEmpty(fileName) || !File.Exists(Path.Combine(folder, fileName)))
            {
                continue;
            }

            var characteristic = (string)map["characteristic"] ?? "Standard";
            var difficulty = (string)map["difficulty"] ?? "Expert";
            var outName = $"V3-{difficulty}{characteristic}.dat";
            Write(Path.Combine(folder, outName), ChartToV3(File.ReadAllText(Path.Combine(folder, fileName))));

            foreach (var mapper in Items(map["beatmapAuthors"], "mappers"))
            {
                if (!mappers.Contains((string)mapper))
                {
                    mappers.Add((string)mapper);
                }
            }

            if (!sets.TryGetValue(characteristic, out var list))
            {
                sets[characteristic] = list = new List<JObject>();
            }

            list.Add(new JObject
            {
                ["_difficulty"] = difficulty,
                ["_difficultyRank"] = Rank(difficulty),
                ["_beatmapFilename"] = outName,
                ["_noteJumpMovementSpeed"] = Number(map, "noteJumpMovementSpeed", 16),
                ["_noteJumpStartBeatOffset"] = Number(map, "noteJumpStartBeatOffset")
            });
        }

        if (sets.Count == 0)
        {
            return;
        }

        var song = root["song"] as JObject;
        var audio = root["audio"] as JObject;
        var info = new JObject
        {
            ["_version"] = "2.1.0",
            ["_songName"] = (string)song?["title"] ?? "",
            ["_songSubName"] = (string)song?["subTitle"] ?? "",
            ["_songAuthorName"] = (string)song?["author"] ?? "",
            ["_levelAuthorName"] = string.Join(", ", mappers),
            ["_beatsPerMinute"] = Number(audio, "bpm", 120),
            ["_songTimeOffset"] = 0,
            ["_previewStartTime"] = Number(audio, "previewStartTime", 12),
            ["_previewDuration"] = Number(audio, "previewDuration", 10),
            ["_songFilename"] = (string)audio?["songFilename"] ?? "song.egg",
            ["_coverImageFilename"] = (string)root["coverImageFilename"] ?? "cover.jpg",
            ["_difficultyBeatmapSets"] = new JArray(sets.Select(set => new JObject
            {
                ["_beatmapCharacteristicName"] = set.Key,
                ["_difficultyBeatmaps"] = new JArray(set.Value.OrderBy(m => (int)m["_difficultyRank"]))
            }))
        };

        var backup = Path.Combine(folder, BackupName);
        if (!File.Exists(backup))
        {
            File.Copy(infoPath, backup);
        }

        Write(infoPath, info.ToString(Formatting.Indented));
    }

    // v4 keeps timing on each object and the object's details in a shared array, indexed by "i".
    private static string ChartToV3(string json)
    {
        var root = JObject.Parse(json);

        JArray Merge(string objects, string data, Func<JToken, JToken, JObject> create)
        {
            var details = root[data] as JArray;
            return new JArray(Items(root, objects)
                .OrderBy(o => Number(o, "b"))
                .Select(o =>
                {
                    var index = (int)Number(o, "i");
                    var detail = details != null && index >= 0 && index < details.Count ? details[index] : null;
                    return create(o, detail);
                }));
        }

        var chart = new JObject
        {
            ["version"] = "3.3.0",
            ["bpmEvents"] = new JArray(),
            ["rotationEvents"] = Merge("spawnRotations", "spawnRotationsData", (o, d) => new JObject
            {
                ["b"] = Number(o, "b"),
                ["e"] = (int)Number(d, "t"),
                ["r"] = Number(d, "r")
            }),
            ["colorNotes"] = Merge("colorNotes", "colorNotesData", (o, d) => new JObject
            {
                ["b"] = Number(o, "b"),
                ["x"] = (int)Number(d, "x"),
                ["y"] = (int)Number(d, "y"),
                ["a"] = (int)Number(d, "a"),
                ["c"] = (int)Number(d, "c"),
                ["d"] = (int)Number(d, "d")
            }),
            ["bombNotes"] = Merge("bombNotes", "bombNotesData", (o, d) => new JObject
            {
                ["b"] = Number(o, "b"),
                ["x"] = (int)Number(d, "x"),
                ["y"] = (int)Number(d, "y")
            }),
            ["obstacles"] = Merge("obstacles", "obstaclesData", (o, d) => new JObject
            {
                ["b"] = Number(o, "b"),
                ["x"] = (int)Number(d, "x"),
                ["y"] = (int)Number(d, "y"),
                ["d"] = Number(d, "d"),
                ["w"] = (int)Number(d, "w", 1),
                ["h"] = (int)Number(d, "h", 5)
            })
        };

        foreach (var name in new[]
                 {
                     "sliders", "burstSliders", "waypoints", "basicBeatmapEvents", "colorBoostBeatmapEvents",
                     "lightColorEventBoxGroups", "lightRotationEventBoxGroups", "lightTranslationEventBoxGroups"
                 })
        {
            chart[name] = new JArray();
        }

        chart["basicEventTypesWithKeywords"] = new JObject();
        chart["useNormalEventsAsCompatibleEvents"] = false;

        // Must stay unindented: the chart reader looks for "version":"3. to pick the format.
        return chart.ToString(Formatting.None);
    }

    private static IEnumerable<JToken> Items(JToken parent, string name)
    {
        return (parent as JObject)?[name] as JArray ?? Enumerable.Empty<JToken>();
    }

    private static double Number(JToken parent, string name, double fallback = 0)
    {
        return (double?)(parent as JObject)?[name] ?? fallback;
    }

    private static int Rank(string difficulty)
    {
        return difficulty switch
        {
            "Easy" => DifficultyInfo.EASY,
            "Normal" => DifficultyInfo.NORMAL,
            "Hard" => DifficultyInfo.HARD,
            "ExpertPlus" => DifficultyInfo.EXPERTPLUS,
            _ => DifficultyInfo.EXPERT
        };
    }

    private static void Write(string path, string contents)
    {
        File.WriteAllText(path, contents, new UTF8Encoding(false));
    }
}
