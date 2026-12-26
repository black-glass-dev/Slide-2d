using UnityEngine;

/// <summary>Builds a world from primitives: ground, trees/rocks, mountains, clouds and the sky mood.</summary>
public static class WorldBuilder
{
    /// <summary>Set by GameApp. Its colour and intensity follow the theme.</summary>
    public static Light Sun;

    public static Transform Build(WorldSettings world, Transform parent)
    {
        ApplyEnvironment(world.theme);

        GameObject rootGo = new GameObject("World");
        rootGo.transform.SetParent(parent, false);
        Transform root = rootGo.transform;

        Color ground = Themes.Ground(world.theme);
        // Cylinder primitives are 2 units across at scale 1, so scale 120 gives a 120-unit meadow.
        Prim(PrimitiveType.Cylinder, root, new Vector3(0f, -0.1f, 0f), new Vector3(120f, 0.1f, 120f), ground);

        // Stones mark the edge of the fighting arena (Hero clamps to ArenaRadius).
        for (int i = 0; i < 26; i++)
        {
            float a = i / 26f * Mathf.PI * 2f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 20.5f, 0f, Mathf.Sin(a) * 20.5f);
            Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.9f), new Color(0.56f, 0.56f, 0.6f));
        }

        System.Random rng = new System.Random(world.seed);

        if (world.theme == 1)
        {
            BuildMountains(root, rng);
        }
        BuildClouds(root, rng, world.theme);
        if (world.theme == 2)
        {
            Prim(PrimitiveType.Sphere, root, new Vector3(-30f, 30f, 55f), Vector3.one * 7f, new Color(0.95f, 0.85f, 1f));
        }

        int count = Mathf.RoundToInt(world.decorationPercent * 0.9f);
        for (int i = 0; i < count; i++)
        {
            Vector3 p = RingPosition(rng, 23f, 42f);
            float roll = (float)rng.NextDouble();
            switch (world.theme)
            {
                case 1:
                    if (roll < 0.5f) Pine(root, p, rng); else Rock(root, p, rng);
                    break;
                case 2:
                    if (roll < 0.5f) DeadTree(root, p, rng); else Crystal(root, p, rng);
                    break;
                default:
                    if (roll < 0.7f) Tree(root, p, rng, Themes.Foliage(world.theme)); else Rock(root, p, rng);
                    break;
            }
        }

        return root;
    }

    /// <summary>Sets fog, sky colour and light for a theme.</summary>
    public static void ApplyEnvironment(int theme)
    {
        Color sky = Themes.Sky(theme);

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = sky;
        RenderSettings.fogStartDistance = 28f;
        RenderSettings.fogEndDistance = 95f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Themes.Ambient(theme);

        if (Sun != null)
        {
            Sun.color = Themes.SunColor(theme);
            Sun.intensity = theme == 2 ? 0.85f : 1.1f;
        }
    }

    static float Rnd(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    static Vector3 RingPosition(System.Random rng, float minR, float maxR)
    {
        float angle = Rnd(rng, 0f, Mathf.PI * 2f);
        float r = Rnd(rng, minR, maxR);
        return new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
    }

    static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }

    static void Tree(Transform root, Vector3 p, System.Random rng, Color foliage)
    {
        float s = Rnd(rng, 0.9f, 1.4f);
        Prim(PrimitiveType.Cylinder, root, p + new Vector3(0f, 0.9f, 0f), new Vector3(0.25f, 0.9f, 0.25f), new Color(0.42f, 0.28f, 0.16f));
        Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 2.1f, 0f), Vector3.one * 1.8f * s, foliage);
    }

    static void Pine(Transform root, Vector3 p, System.Random rng)
    {
        float s = Rnd(rng, 0.9f, 1.3f);
        Color green = new Color(0.12f, 0.36f, 0.22f);
        Prim(PrimitiveType.Cylinder, root, p + new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.6f, 0.2f), new Color(0.35f, 0.22f, 0.12f));
        Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 1.7f, 0f), new Vector3(1.2f, 1.4f, 1.2f) * s, green);
        Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 2.6f, 0f), new Vector3(0.9f, 1.1f, 0.9f) * s, green);
        Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 3.3f, 0f), new Vector3(0.55f, 0.8f, 0.55f) * s, green);
    }

    static void DeadTree(Transform root, Vector3 p, System.Random rng)
    {
        Color dark = new Color(0.25f, 0.2f, 0.18f);
        float lean = Rnd(rng, -20f, 20f);
        GameObject trunk = Prim(PrimitiveType.Cylinder, root, p + new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 1.6f, 0.14f), dark);
        trunk.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
        GameObject branch = Prim(PrimitiveType.Cylinder, root, p + new Vector3(0f, 2.3f, 0f), new Vector3(0.07f, 0.6f, 0.07f), dark);
        branch.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
    }

    static void Rock(Transform root, Vector3 p, System.Random rng)
    {
        float s = Rnd(rng, 0.5f, 1.4f);
        float g = Rnd(rng, 0.45f, 0.6f);
        Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, 0.3f * s, 0f), new Vector3(s * 1.1f, s * 0.6f, s), new Color(g, g, g * 1.02f));
    }

    static void Crystal(Transform root, Vector3 p, System.Random rng)
    {
        float s = Rnd(rng, 0.8f, 1.5f);
        GameObject go = Prim(PrimitiveType.Cube, root, p + new Vector3(0f, 0.6f * s, 0f), new Vector3(0.35f, 1.3f * s, 0.35f), new Color(0.7f, 0.5f, 0.95f));
        go.transform.localRotation = Quaternion.Euler(Rnd(rng, -15f, 15f), Rnd(rng, 0f, 360f), Rnd(rng, -15f, 15f));
    }

    static void BuildMountains(Transform root, System.Random rng)
    {
        Color rock = new Color(0.5f, 0.5f, 0.58f);
        Color snow = new Color(0.95f, 0.96f, 1f);
        for (int i = 0; i < 16; i++)
        {
            float angle = i / 16f * Mathf.PI * 2f + Rnd(rng, -0.1f, 0.1f);
            float dist = Rnd(rng, 46f, 58f);
            Vector3 p = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            float h = Rnd(rng, 16f, 28f);
            float w = Rnd(rng, 16f, 24f);
            Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, h * 0.35f, 0f), new Vector3(w, h * 0.7f, w), rock);
            Prim(PrimitiveType.Sphere, root, p + new Vector3(0f, h * 0.62f, 0f), new Vector3(w * 0.45f, h * 0.3f, w * 0.45f), snow);
        }
    }

    static void BuildClouds(Transform root, System.Random rng, int theme)
    {
        Color cloud = theme == 2 ? new Color(0.7f, 0.6f, 0.85f) : new Color(0.97f, 0.97f, 1f);
        for (int i = 0; i < 9; i++)
        {
            float angle = Rnd(rng, 0f, Mathf.PI * 2f);
            float dist = Rnd(rng, 40f, 62f);
            float y = Rnd(rng, 18f, 26f);
            Vector3 p = new Vector3(Mathf.Cos(angle) * dist, y, Mathf.Sin(angle) * dist);
            float s = Rnd(rng, 4f, 7f);
            Prim(PrimitiveType.Sphere, root, p, Vector3.one * s, cloud);
            Prim(PrimitiveType.Sphere, root, p + new Vector3(s * 0.9f, -s * 0.2f, 0f), Vector3.one * s * 0.7f, cloud);
            Prim(PrimitiveType.Sphere, root, p + new Vector3(-s * 0.9f, -s * 0.25f, s * 0.3f), Vector3.one * s * 0.6f, cloud);
        }
    }
}
