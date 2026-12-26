using System;
using System.Collections.Generic;
using UnityEngine;

public enum Theme
{
    Forest = 0,
    Mountain = 1,
    Ashen = 2
}

/// <summary>One playable world. Presets are fixed; custom worlds are saved in PlayerPrefs.</summary>
[Serializable]
public class WorldDef
{
    public string name = "My World";
    public int theme;               // Theme as int, so JsonUtility can save it
    public int enemyCount = 8;
    public int goblinPercent = 30;
    public int decorPercent = 60;
    public bool custom;

    public Theme ThemeValue
    {
        get { return (Theme)theme; }
    }

    public string ThemeLabel
    {
        get { return LabelOf(ThemeValue); }
    }

    public static string LabelOf(Theme t)
    {
        switch (t)
        {
            case Theme.Mountain: return "Mountain";
            case Theme.Ashen: return "Ashen Plains";
            default: return "Forest";
        }
    }

    public static string ArtKey(Theme t)
    {
        switch (t)
        {
            case Theme.Mountain: return "mountain";
            case Theme.Ashen: return "ashen";
            default: return "forest";
        }
    }

    public static string Intro(Theme t)
    {
        switch (t)
        {
            case Theme.Mountain: return "Stonepeak Pass. Cold wind, narrow paths, and bones that never stopped marching.";
            case Theme.Ashen: return "Ashen Plains. Nothing grows here anymore, and the dead do not rest.";
            default: return "Oakmere Woods. The old road is quiet, but something under the roots has started to walk.";
        }
    }

    public static string Victory(Theme t)
    {
        switch (t)
        {
            case Theme.Mountain: return "The pass is clear. The wind carries the rattle of the last bones away.";
            case Theme.Ashen: return "The plains are still. For now the ash settles and the dead lie quiet.";
            default: return "The woods fall silent. Sir Aldric lowers his shield and walks on.";
        }
    }

    public static string Defeat(Theme t)
    {
        switch (t)
        {
            case Theme.Mountain: return "The mountain is cold and patient. The pass claims another traveller.";
            case Theme.Ashen: return "The ash covers the fallen knight. The plains remember his name.";
            default: return "The woods keep what they take. Somewhere, another knight hears the call.";
        }
    }

    public WorldDef Copy()
    {
        return (WorldDef)MemberwiseClone();
    }

    public void Clamp()
    {
        if (string.IsNullOrEmpty(name) || name.Trim().Length == 0)
        {
            name = "My World";
        }
        theme = Mathf.Clamp(theme, 0, 2);
        enemyCount = Mathf.Clamp(enemyCount, 1, 30);
        goblinPercent = Mathf.Clamp(goblinPercent, 0, 100);
        decorPercent = Mathf.Clamp(decorPercent, 0, 100);
    }

    public static List<WorldDef> Presets()
    {
        return new List<WorldDef>
        {
            new WorldDef { name = "Oakmere Woods", theme = (int)Theme.Forest, enemyCount = 8, goblinPercent = 30, decorPercent = 60 },
            new WorldDef { name = "Stonepeak Pass", theme = (int)Theme.Mountain, enemyCount = 12, goblinPercent = 50, decorPercent = 45 },
            new WorldDef { name = "Ashen Plains", theme = (int)Theme.Ashen, enemyCount = 16, goblinPercent = 40, decorPercent = 30 },
        };
    }
}

/// <summary>Saves custom worlds as one JSON blob in PlayerPrefs.</summary>
public static class WorldStore
{
    const string Key = "slidedeco.custom_worlds.v1";

    [Serializable]
    public class SaveBox
    {
        public List<WorldDef> worlds = new List<WorldDef>();
    }

    public static List<WorldDef> LoadCustom()
    {
        if (!PlayerPrefs.HasKey(Key))
        {
            return new List<WorldDef>();
        }
        try
        {
            SaveBox box = JsonUtility.FromJson<SaveBox>(PlayerPrefs.GetString(Key));
            return box != null && box.worlds != null ? box.worlds : new List<WorldDef>();
        }
        catch (Exception)
        {
            return new List<WorldDef>();
        }
    }

    public static void SaveCustom(List<WorldDef> worlds)
    {
        SaveBox box = new SaveBox { worlds = worlds };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(box));
        PlayerPrefs.Save();
    }
}
