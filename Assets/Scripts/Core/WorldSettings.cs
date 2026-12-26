using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Describes one playable world (preset or player-created).</summary>
[Serializable]
public class WorldSettings
{
    public string name;
    public int theme;             // index into Themes: 0 Forest, 1 Mountains, 2 Twilight
    public int enemyCount;        // total enemies to defeat
    public int goblinPercent;     // 0-100, the rest are skeletons
    public int decorationPercent; // 0-100, how dense trees/rocks are
    public int seed;              // makes the layout repeatable
    public bool custom;

    public string ThemeName { get { return Themes.Name(theme); } }

    public WorldSettings Copy()
    {
        return new WorldSettings
        {
            name = name,
            theme = theme,
            enemyCount = enemyCount,
            goblinPercent = goblinPercent,
            decorationPercent = decorationPercent,
            seed = seed,
            custom = custom
        };
    }

    public static WorldSettings Preset(string name, int theme, int enemies, int goblin, int decor, int seed)
    {
        return new WorldSettings
        {
            name = name,
            theme = theme,
            enemyCount = enemies,
            goblinPercent = goblin,
            decorationPercent = decor,
            seed = seed,
            custom = false
        };
    }
}

[Serializable]
public class WorldList
{
    public List<WorldSettings> worlds = new List<WorldSettings>();
}

/// <summary>Built-in worlds and saved custom worlds (stored in PlayerPrefs as JSON).</summary>
public static class WorldStore
{
    const string Key = "knightsvow.custom_worlds.v1";

    public static List<WorldSettings> Presets()
    {
        return new List<WorldSettings>
        {
            WorldSettings.Preset("Oakmere Woods", 0, 8, 30, 60, 11),
            WorldSettings.Preset("Stonepeak Pass", 1, 12, 50, 40, 22),
            WorldSettings.Preset("Ashen Plains", 2, 16, 40, 50, 33)
        };
    }

    public static List<WorldSettings> LoadCustom()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (string.IsNullOrEmpty(json))
        {
            return new List<WorldSettings>();
        }
        WorldList list = JsonUtility.FromJson<WorldList>(json);
        return (list != null && list.worlds != null) ? list.worlds : new List<WorldSettings>();
    }

    public static void SaveCustom(List<WorldSettings> worlds)
    {
        WorldList list = new WorldList { worlds = worlds };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(list));
        PlayerPrefs.Save();
    }
}
