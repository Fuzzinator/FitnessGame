using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// Follows a map's BPM changes by re-expressing every beat at the song's base BPM,
/// so that "beat * 60 / bpm" gives the right time everywhere else in the game.
/// Only used when loading a chart to play it, never when saving one.
/// </summary>
public static class ChartTiming
{
    public static void Apply(Choreography choreography, string songFolder, string fileName, float baseBpm)
    {
        if (choreography == null || baseBpm <= 0)
        {
            return;
        }

        try
        {
            var map = BuildMap(songFolder, fileName, baseBpm);
            if (map == null)
            {
                return;
            }

            if (choreography.Notes != null)
            {
                choreography.SetNotes(choreography.Notes.Select(n => n.SetTime(map(n.Time))).ToArray());
            }

            if (choreography.Obstacles != null)
            {
                choreography.SetObstacles(choreography.Obstacles.Select(o =>
                    new ChoreographyObstacle(map(o.Time), map(o.Time + o.Duration) - map(o.Time), o.Type, o.LineIndex, o.Width)).ToArray());
            }

            if (choreography.Events != null)
            {
                choreography.SetEvents(choreography.Events.Select(e => e.SetTime(map(e.Time))).ToArray());
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not apply BPM changes for {fileName}: {ex.Message}");
        }
    }

    private static Func<float, float> BuildMap(string folder, string fileName, float baseBpm)
    {
        // Generated charts keep their source's beats but not its BPM changes.
        var source = fileName.Replace("AutoRotation-", "").Replace("LegDay-", "");
        var path = Path.Combine(folder, source);
        if (!File.Exists(path))
        {
            path = Path.Combine(folder, fileName);
        }

        var changes = File.Exists(path) ? FromChart(JObject.Parse(File.ReadAllText(path))) : null;
        if (changes == null || changes.Count == 0)
        {
            changes = FromAudioData(folder);
        }

        changes = changes.Where(c => c.bpm > 0 && c.beat >= 0).OrderBy(c => c.beat).ToList();
        if (changes.Count == 0 || changes.All(c => Mathf.Abs(c.bpm - baseBpm) < 0.01f))
        {
            return null;
        }

        if (changes[0].beat > 0.001f)
        {
            changes.Insert(0, (0f, baseBpm));
        }

        // Where each change lands, in beats at the base BPM.
        var mapped = new float[changes.Count];
        mapped[0] = changes[0].beat;
        for (var i = 1; i < changes.Count; i++)
        {
            mapped[i] = mapped[i - 1] + (changes[i].beat - changes[i - 1].beat) * baseBpm / changes[i - 1].bpm;
        }

        return beat =>
        {
            var i = 0;
            while (i + 1 < changes.Count && changes[i + 1].beat <= beat)
            {
                i++;
            }

            return mapped[i] + (beat - changes[i].beat) * baseBpm / changes[i].bpm;
        };
    }

    private static List<(float beat, float bpm)> FromChart(JObject chart)
    {
        var changes = new List<(float beat, float bpm)>();
        if (chart["bpmEvents"] is JArray v3)
        {
            changes.AddRange(v3.Select(e => ((float?)e["b"] ?? 0f, (float?)e["m"] ?? 0f)));
        }

        if (chart["_events"] is JArray v2)
        {
            changes.AddRange(v2.Where(e => (int?)e["_type"] == 100)
                .Select(e => ((float?)e["_time"] ?? 0f, (float?)e["_floatValue"] ?? 0f)));
        }

        return changes;
    }

    // Beat Saber v4 keeps tempo in the audio data file, as regions of samples and beats.
    private static List<(float beat, float bpm)> FromAudioData(string folder)
    {
        var changes = new List<(float beat, float bpm)>();
        var name = "BPMInfo.dat";
        var v4Info = Path.Combine(folder, "Info.v4.dat");
        if (File.Exists(v4Info))
        {
            name = (string)JObject.Parse(File.ReadAllText(v4Info))["audio"]?["audioDataFilename"] ?? name;
        }

        var path = Path.Combine(folder, name);
        if (!File.Exists(path))
        {
            return changes;
        }

        var data = JObject.Parse(File.ReadAllText(path));
        var regions = data["bpmData"] as JArray ?? data["_regions"] as JArray;
        var frequency = (double?)data["songFrequency"] ?? (double?)data["_songFrequency"] ?? 44100;
        if (regions == null)
        {
            return changes;
        }

        foreach (var r in regions)
        {
            var samples = ((double?)(r["ei"] ?? r["_endSampleIndex"]) ?? 0) - ((double?)(r["si"] ?? r["_startSampleIndex"]) ?? 0);
            var start = (double?)(r["sb"] ?? r["_startBeat"]) ?? 0;
            var beats = ((double?)(r["eb"] ?? r["_endBeat"]) ?? 0) - start;
            if (samples > 0 && beats > 0)
            {
                changes.Add(((float)start, (float)(beats * 60 * frequency / samples)));
            }
        }

        return changes;
    }
}
