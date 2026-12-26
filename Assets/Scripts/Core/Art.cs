using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Loads and caches the sliced pixel-art sprites from Assets/Resources/Art.</summary>
public static class Art
{
    static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

    /// <summary>All frames of a strip, in order. Path is relative to Art/, e.g. "Characters/knight1/idle".</summary>
    public static Sprite[] Strip(string path)
    {
        Sprite[] result;
        if (Cache.TryGetValue(path, out result))
        {
            return result;
        }

        Sprite[] loaded = Resources.LoadAll<Sprite>("Art/" + path);
        System.Array.Sort(loaded, (a, b) => IndexOf(a.name).CompareTo(IndexOf(b.name)));
        if (loaded.Length == 0)
        {
            Debug.LogWarning("Missing art: " + path);
        }
        Cache[path] = loaded;
        return loaded;
    }

    /// <summary>A single sprite (backgrounds, props). Returns null if missing.</summary>
    public static Sprite Single(string path)
    {
        Sprite[] frames = Strip(path);
        return frames.Length > 0 ? frames[0] : null;
    }

    static int IndexOf(string spriteName)
    {
        Match m = Regex.Match(spriteName, @"(\d+)$");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }
}
