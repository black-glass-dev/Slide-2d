using UnityEngine;

/// <summary>Visual mood and story text for each world theme.</summary>
public static class Themes
{
    public static readonly string[] Names = { "Forest", "Mountains", "Twilight" };

    public static string Name(int theme)
    {
        return Names[Clamp(theme)];
    }

    public static Color Ground(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return new Color(0.5f, 0.46f, 0.4f);
            case 2: return new Color(0.34f, 0.3f, 0.44f);
            default: return new Color(0.36f, 0.62f, 0.3f);
        }
    }

    public static Color Sky(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return new Color(0.66f, 0.78f, 0.9f);
            case 2: return new Color(0.27f, 0.2f, 0.42f);
            default: return new Color(0.56f, 0.78f, 0.93f);
        }
    }

    public static Color Foliage(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return new Color(0.2f, 0.4f, 0.3f);
            case 2: return new Color(0.45f, 0.3f, 0.6f);
            default: return new Color(0.2f, 0.52f, 0.24f);
        }
    }

    public static Color Ambient(int theme)
    {
        return Clamp(theme) == 2 ? new Color(0.42f, 0.36f, 0.55f) : new Color(0.55f, 0.58f, 0.62f);
    }

    public static Color SunColor(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return new Color(1f, 0.95f, 0.85f);
            case 2: return new Color(0.95f, 0.62f, 0.8f);
            default: return new Color(1f, 0.96f, 0.85f);
        }
    }

    public static string Intro(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return "Stonepeak was our fortress. Now bones march down its passes. Hold the pass, friend.";
            case 2: return "At dusk the veil thins and the dead walk the Ashen Plains. Hold until the sun returns.";
            default: return "The woods of Oakmere have fallen silent. Goblin raiders and restless skeletons roam the trees.";
        }
    }

    public static string Outro(int theme)
    {
        switch (Clamp(theme))
        {
            case 1: return "The peaks are quiet at last. Rest now, knight. The dawn is yours.";
            case 2: return "Dawn breaks over the plains and the dead find their rest. You did it.";
            default: return "The woods breathe again. Oakmere thanks you, brave knight.";
        }
    }

    static int Clamp(int theme)
    {
        return Mathf.Clamp(theme, 0, Names.Length - 1);
    }
}
