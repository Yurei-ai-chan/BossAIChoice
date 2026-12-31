using System;
using System.Globalization;
using System.Linq;

namespace BossAIChoice.Core;

/// <summary>The numbers on the slider for the life of a boss. Small steps where a small change matters.</summary>
internal static class LifeSteps
{
    public const float Least = 0.1f, Most = 50;

    /// <summary>The first one, 0, means that the boss follows another setting.</summary>
    public static readonly float[] All =
    [
        0,
        .. Enumerable.Range(1, 30).Select(i => i / 10f), // to 3
        .. Enumerable.Range(7, 14).Select(i => i / 2f), // to 10
        .. Enumerable.Range(11, 10).Select(i => (float)i), // to 20
        .. Enumerable.Range(5, 6).Select(i => i * 5f), // to 50
    ];

    /// <summary>Null for a boss that follows. The file can have any number in it.</summary>
    public static float? Read(float saved) => saved == 0 || float.IsNaN(saved) ? null : Math.Clamp(saved, Least, Most);

    /// <summary>The place of the step that is closest to this number.</summary>
    public static int Nearest(float value)
    {
        if (Read(value) is not { } number)
            return 0;
        int nearest = 1;
        for (int i = 2; i < All.Length; i++)
        {
            if (Math.Abs(All[i] - number) < Math.Abs(All[nearest] - number))
                nearest = i;
        }
        return nearest;
    }

    public static string Text(float factor) => factor.ToString("0.###", CultureInfo.InvariantCulture);
}
