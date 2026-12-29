using System.Collections.Generic;

/// <summary>
/// Removes double directionals: two uppercuts, or two hooks, in a row from the same hand
/// with no jab in between. The second one becomes a jab.
/// </summary>
public static class PunchFlow
{
    private const float WithinSeconds = 2f;

    public static void Apply(List<ChoreographyFormation> formations, float secondsPerBeat, HitSideType stance)
    {
        var lastPunch = new Dictionary<HitSideType, (bool hook, float time)>();
        for (var i = 0; i < formations.Count; i++)
        {
            var formation = formations[i];
            if (formation.HasEvent && formation.Event.Type == ChoreographyEvent.EventType.ChangeFooting)
            {
                stance = stance == HitSideType.Left ? HitSideType.Right : HitSideType.Left;
                lastPunch.Clear();
            }

            if (!formation.HasNote)
            {
                continue;
            }

            var note = formation.Note;
            var side = note.HitSideType;
            if (side != HitSideType.Left && side != HitSideType.Right)
            {
                lastPunch.Clear(); // blocks reset the flow
                continue;
            }

            var cut = note.CutDir;
            var uppercut = cut == ChoreographyNote.CutDirection.Uppercut;
            var hook = cut == ChoreographyNote.CutDirection.HookLeft || cut == ChoreographyNote.CutDirection.HookRight;
            if (!uppercut && !hook)
            {
                lastPunch.Remove(side);
                continue;
            }

            var time = note.Time * secondsPerBeat;
            if (lastPunch.TryGetValue(side, out var last) && last.hook == hook && time - last.time < WithinSeconds)
            {
                formations[i] = formation.SetNote(note.SetToBasicJab());
                lastPunch.Remove(side);
                continue;
            }

            lastPunch[side] = (hook, time);
        }
    }
}
