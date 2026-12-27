using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Dynamic 2D light for the fight. A dim global light sets the mood, torches flicker on the
/// crypt wall, and a lantern follows the knight. Five lights at most, no shadow casters:
/// cheap enough for a phone. Without the URP 2D pipeline everything simply renders unlit.
/// </summary>
public static class Lighting
{
    sealed class Torch
    {
        public Light2D Light;
        public float Phase;
    }

    const float TorchBase = 1.15f;
    const float TorchFlicker = 0.14f;   // +/- 14% intensity
    const float LanternHeight = 1.1f;

    static readonly List<Torch> torches = new List<Torch>();
    static Light2D lantern;
    static Material litMaterial;
    static bool litLoaded;

    public static bool Available
    {
        get { return GraphicsSettings.currentRenderPipeline != null; }
    }

    /// <summary>Switches a sprite to the 2D lit material. Does nothing without the 2D pipeline.</summary>
    public static void Apply(SpriteRenderer sr)
    {
        if (sr == null || !Available)
        {
            return;
        }
        if (!litLoaded)
        {
            litLoaded = true;
            litMaterial = Resources.Load<Material>("Materials/SpriteLit");
        }
        if (litMaterial != null)
        {
            sr.sharedMaterial = litMaterial;
        }
    }

    /// <summary>Starts a fresh rig under parent: one global light tinted for the theme.</summary>
    public static void Setup(Transform parent, Theme theme)
    {
        Clear();
        if (!Available)
        {
            return;
        }

        Color tint;
        float intensity;
        if (theme == Theme.Crypt)
        {
            tint = new Color(0.46f, 0.42f, 0.56f);   // cold violet stone
            intensity = 0.42f;
        }
        else
        {
            tint = new Color(0.62f, 0.62f, 0.72f);
            intensity = 0.8f;
        }

        GameObject go = new GameObject("Global Light");
        go.transform.SetParent(parent, false);
        Light2D global = go.AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.color = tint;
        global.intensity = intensity;
    }

    /// <summary>A warm torch light at pos. It flickers in Tick.</summary>
    public static void AddTorch(Transform parent, Vector2 pos)
    {
        if (!Available)
        {
            return;
        }
        Light2D l = NewPoint(parent, pos, new Color(1f, 0.6f, 0.3f), 3.4f, TorchBase);
        torches.Add(new Torch { Light = l, Phase = Random.value * 100f });
    }

    /// <summary>The knight's lantern. FollowLantern moves it every frame.</summary>
    public static void AddLantern(Transform parent)
    {
        if (!Available)
        {
            return;
        }
        lantern = NewPoint(parent, Vector2.zero, new Color(1f, 0.85f, 0.6f), 2.6f, 0.85f);
    }

    public static void FollowLantern(Vector2 feet)
    {
        if (lantern != null)
        {
            lantern.transform.position = new Vector3(feet.x, feet.y + LanternHeight, 0f);
        }
    }

    /// <summary>Per-frame flicker: one Perlin sample per torch.</summary>
    public static void Tick()
    {
        float t = Time.time * 6f;
        for (int i = 0; i < torches.Count; i++)
        {
            Torch torch = torches[i];
            if (torch.Light == null)
            {
                continue;
            }
            float n = Mathf.PerlinNoise(torch.Phase, t);
            torch.Light.intensity = TorchBase * (1f - TorchFlicker + 2f * TorchFlicker * n);
        }
    }

    /// <summary>Forgets the lights of the last fight. The objects go away with the stage.</summary>
    public static void Clear()
    {
        torches.Clear();
        lantern = null;
    }

    static Light2D NewPoint(Transform parent, Vector2 pos, Color color, float radius, float intensity)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.pointLightInnerRadius = radius * 0.1f;
        l.pointLightOuterRadius = radius;
        l.falloffIntensity = 0.6f;
        l.intensity = intensity;
        return l;
    }
}
