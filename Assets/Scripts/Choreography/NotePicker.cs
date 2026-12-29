using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Chooses which moments to keep when a chart is denser than the difficulty allows.
/// Looks at the whole song at once and prefers notes on the beat, instead of keeping whichever comes first.
/// </summary>
public static class NotePicker
{
    public static ChoreographyNote[] Thin(ChoreographyNote[] notes, float minSpaceSeconds, float secondsPerBeat)
    {
        if (notes == null || notes.Length < 2 || minSpaceSeconds <= 0 || secondsPerBeat <= 0)
        {
            return notes;
        }

        // Notes at the same moment are kept or dropped together.
        var moments = new List<List<ChoreographyNote>>();
        foreach (var note in notes.OrderBy(n => n.Time))
        {
            if (moments.Count > 0 && Mathf.Abs(note.Time - moments[moments.Count - 1][0].Time) < 0.01f)
            {
                moments[moments.Count - 1].Add(note);
            }
            else
            {
                moments.Add(new List<ChoreographyNote> { note });
            }
        }

        // best[i]: highest score using the first i moments, respecting the spacing.
        var best = new double[moments.Count + 1];
        var previous = new int[moments.Count];
        var taken = new bool[moments.Count];
        var last = 0;
        for (var i = 0; i < moments.Count; i++)
        {
            var beat = moments[i][0].Time;
            while (last < i && (beat - moments[last][0].Time) * secondsPerBeat >= minSpaceSeconds - 0.005f)
            {
                last++;
            }

            previous[i] = last;
            var score = Weight(beat) + best[last];
            taken[i] = score > best[i];
            best[i + 1] = Math.Max(score, best[i]);
        }

        var kept = new List<ChoreographyNote>();
        for (var i = moments.Count - 1; i >= 0;)
        {
            if (taken[i])
            {
                kept.AddRange(moments[i]);
                i = previous[i] - 1;
            }
            else
            {
                i--;
            }
        }

        kept.Reverse();
        return kept.ToArray();
    }

    // Every note counts, so about as many survive as before. The bonus decides which ones.
    private static double Weight(float beat)
    {
        bool On(float grid) => Mathf.Abs(beat / grid - Mathf.Round(beat / grid)) * grid < 0.02f;
        if (On(1f)) return 1.6;
        if (On(0.5f)) return 1.3;
        if (On(0.25f)) return 1.1;
        return 1.0;
    }
}
