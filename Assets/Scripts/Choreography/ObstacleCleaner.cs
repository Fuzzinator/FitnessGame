using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Turns Beat Saber walls, many of which are decoration, into a playable set of obstacles.
/// </summary>
public static class ObstacleCleaner
{
    private const float MinSeconds = 0.03f;
    private const float MergeGapSeconds = 0.35f;
    private const float SpaceSeconds = 0.6f;
    private const float ClearTargetSeconds = 0.15f;

    public static void Clean(Choreography choreography, float secondsPerBeat)
    {
        var walls = choreography?.Obstacles;
        if (walls == null || walls.Length == 0 || secondsPerBeat <= 0)
        {
            return;
        }

        float Beats(float seconds) => seconds / secondsPerBeat;

        // Drop slivers and walls that never reach the player.
        var candidates = walls.Where(w => w.Duration >= Beats(MinSeconds) && ReachesPlayer(w))
            .OrderBy(w => w.Time).ToList();

        // Join pieces of the same wall.
        var merged = new List<ChoreographyObstacle>();
        foreach (var wall in candidates)
        {
            var index = merged.FindLastIndex(m =>
                m.Type == wall.Type && m.HitSideType == wall.HitSideType && wall.Time <= End(m) + Beats(MergeGapSeconds));
            if (index < 0)
            {
                merged.Add(wall);
                continue;
            }

            var first = merged[index];
            merged[index] = With(first, Mathf.Max(End(first), End(wall)) - first.Time);
        }

        // One obstacle at a time, with time to move in between. Longer walls win ties.
        var result = new List<ChoreographyObstacle>();
        foreach (var wall in merged.OrderBy(w => w.Time).ThenByDescending(w => w.Duration))
        {
            if (result.Count == 0 || wall.Time >= End(result[result.Count - 1]) + Beats(SpaceSeconds))
            {
                result.Add(wall);
            }
        }

        choreography.SetObstacles(result.ToArray());

        if (choreography.Notes != null)
        {
            var margin = Beats(ClearTargetSeconds);
            choreography.SetNotes(choreography.Notes
                .Where(n => !result.Any(w => n.Time >= w.Time - margin && n.Time <= End(w) + margin))
                .ToArray());
        }
    }

    private static float End(ChoreographyObstacle wall) => wall.Time + wall.Duration;

    private static ChoreographyObstacle With(ChoreographyObstacle wall, float duration) =>
        new ChoreographyObstacle(wall.Time, duration, wall.Type, wall.LineIndex, wall.Width);

    private static bool ReachesPlayer(ChoreographyObstacle wall)
    {
        if (wall.Type == ChoreographyObstacle.ObstacleType.Crouch)
        {
            return true;
        }

        // Lanes 1 and 2 are where the player stands.
        var width = Mathf.Max(wall.Width, 1);
        return wall.LineIndex <= 2 && wall.LineIndex + width - 1 >= 1;
    }
}
