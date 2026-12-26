using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural low-poly humanoid built from Unity primitives (no imported art needed).
/// Forward is +Z. The owner (Hero/Enemy) drives the pose through the public fields and calls Pose().
/// </summary>
public class Humanoid
{
    public enum Kind { Knight, Ninja, Skeleton, Goblin }

    public Transform Root { get; private set; }
    public float Moving;        // 0..1 walking amount
    public float Swing = -1f;   // 0..1 while swinging a weapon, -1 when idle
    public float Windup = -1f;  // 0..1 while raising a weapon to attack, -1 otherwise
    public float Hit;           // jumps to 1 when hit, decays back to 0

    readonly Kind kind;
    readonly List<Renderer> renderers = new List<Renderer>();
    Transform upper;
    Transform armL;
    Transform armR;
    Transform legL;
    Transform legR;
    bool shield;
    float s = 1f;
    float phase;
    float time;

    Humanoid(Kind kind)
    {
        this.kind = kind;
    }

    public static Humanoid Create(Transform parent, Kind kind, Color primary, Color secondary, Color skin)
    {
        GameObject go = new GameObject(kind.ToString());
        go.transform.SetParent(parent, false);
        Humanoid h = new Humanoid(kind);
        h.Root = go.transform;
        h.Build(primary, secondary, skin);
        return h;
    }

    public void SetVisible(bool visible)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = visible;
            }
        }
    }

    public void Pose(float dt)
    {
        time += dt;
        phase += dt * 9f * Moving;
        float walk = Mathf.Sin(phase) * 38f * Moving;

        legL.localRotation = Quaternion.Euler(walk, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-walk, 0f, 0f);

        // Flinch: lean back when hit, then recover.
        Hit = Mathf.MoveTowards(Hit, 0f, dt * 3.5f);
        upper.localRotation = Quaternion.Euler(Hit * 22f, 0f, 0f);

        float rightArm;
        if (Swing >= 0f)
        {
            rightArm = Mathf.Lerp(125f, -95f, Ease(Swing));
        }
        else if (Windup >= 0f)
        {
            rightArm = Mathf.Lerp(12f, 150f, Ease(Windup));
        }
        else
        {
            rightArm = 12f + walk * 0.5f + Mathf.Sin(time * 2f) * 2f;
        }
        armR.localRotation = Quaternion.Euler(rightArm, 0f, 6f);

        float leftArm = shield ? -35f - walk * 0.3f : -walk * 0.6f + 8f;
        armL.localRotation = Quaternion.Euler(leftArm, 0f, -6f);
    }

    Transform Pivot(Transform parent, Vector3 localPos, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 size, Color color)
    {
        GameObject p = GameObject.CreatePrimitive(type);
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = size;
        Object.Destroy(p.GetComponent<Collider>());
        Renderer r = p.GetComponent<Renderer>();
        r.material.color = color;
        renderers.Add(r);
        return p;
    }

    void Build(Color primary, Color secondary, Color skin)
    {
        bool goblin = kind == Kind.Goblin;
        bool skeleton = kind == Kind.Skeleton;
        bool knight = kind == Kind.Knight;
        bool ninja = kind == Kind.Ninja;
        shield = knight;
        s = goblin ? 0.8f : (knight ? 1.05f : 1f);

        Color bone = new Color(0.9f, 0.88f, 0.8f);
        Color dark = new Color(0.1f, 0.1f, 0.12f);
        Color steel = new Color(0.8f, 0.82f, 0.88f);
        Color gold = new Color(0.85f, 0.7f, 0.25f);
        Color leather = new Color(0.4f, 0.27f, 0.16f);
        Color yellow = new Color(1f, 0.9f, 0.2f);

        Color limb = skeleton ? bone : (goblin ? skin : primary);
        Color legColor = skeleton ? bone : (goblin ? leather : (knight ? secondary : dark));
        Color bodyColor = skeleton ? bone : (goblin ? leather : primary);
        Color headColor = skeleton ? bone : skin;

        // Legs and hips.
        Transform hips = Pivot(Root, new Vector3(0f, 0.9f * s, 0f), "Hips");
        legL = Pivot(hips, new Vector3(-0.14f * s, 0f, 0f), "LegL");
        legR = Pivot(hips, new Vector3(0.14f * s, 0f, 0f), "LegR");
        Part(PrimitiveType.Capsule, legL, new Vector3(0f, -0.45f * s, 0f), new Vector3(0.26f * s, 0.45f * s, 0.26f * s), legColor);
        Part(PrimitiveType.Capsule, legR, new Vector3(0f, -0.45f * s, 0f), new Vector3(0.26f * s, 0.45f * s, 0.26f * s), legColor);
        Part(PrimitiveType.Cube, hips, new Vector3(0f, 0.04f * s, 0f), new Vector3(0.38f * s, 0.16f * s, 0.26f * s), legColor);

        // Upper body (pivot at hip height so it can flinch).
        upper = Pivot(Root, new Vector3(0f, 0.9f * s, 0f), "Upper");
        Part(PrimitiveType.Capsule, upper, new Vector3(0f, 0.35f * s, 0f), new Vector3(0.5f * s, 0.4f * s, 0.36f * s), bodyColor);
        Part(PrimitiveType.Sphere, upper, new Vector3(0f, 0.95f * s, 0f), Vector3.one * 0.44f * s, headColor);

        // Arms: pivots at the shoulders.
        armL = Pivot(upper, new Vector3(-0.34f * s, 0.65f * s, 0f), "ArmL");
        armR = Pivot(upper, new Vector3(0.34f * s, 0.65f * s, 0f), "ArmR");
        Part(PrimitiveType.Capsule, armL, new Vector3(0f, -0.36f * s, 0f), new Vector3(0.2f * s, 0.36f * s, 0.2f * s), limb);
        Part(PrimitiveType.Capsule, armR, new Vector3(0f, -0.36f * s, 0f), new Vector3(0.2f * s, 0.36f * s, 0.2f * s), limb);

        // Weapon hand pivot (right hand).
        Transform weapon = Pivot(armR, new Vector3(0f, -0.72f * s, 0f), "Weapon");

        if (knight)
        {
            // Helmet, visor and plume.
            Part(PrimitiveType.Sphere, upper, new Vector3(0f, 0.97f * s, 0f), new Vector3(0.5f * s, 0.46f * s, 0.5f * s), primary);
            Part(PrimitiveType.Cube, upper, new Vector3(0f, 0.95f * s, 0.2f * s), new Vector3(0.26f * s, 0.06f * s, 0.05f * s), dark);
            Part(PrimitiveType.Cube, upper, new Vector3(0f, 1.25f * s, -0.04f * s), new Vector3(0.06f * s, 0.25f * s, 0.22f * s), gold);
            // Shield on the left arm.
            Part(PrimitiveType.Cube, armL, new Vector3(0f, -0.42f * s, 0.12f * s), new Vector3(0.08f * s, 0.6f * s, 0.46f * s), secondary);
            // Sword.
            Part(PrimitiveType.Cube, weapon, new Vector3(0f, -0.5f * s, 0f), new Vector3(0.06f * s, 0.9f * s, 0.03f * s), steel);
            Part(PrimitiveType.Cube, weapon, new Vector3(0f, -0.04f * s, 0f), new Vector3(0.22f * s, 0.06f * s, 0.06f * s), gold);
        }
        else if (ninja)
        {
            // Hood, scarf and dagger.
            Part(PrimitiveType.Sphere, upper, new Vector3(0f, 0.99f * s, -0.02f * s), new Vector3(0.5f * s, 0.5f * s, 0.5f * s), primary);
            Part(PrimitiveType.Cube, upper, new Vector3(0f, 0.66f * s, 0.02f * s), new Vector3(0.36f * s, 0.09f * s, 0.3f * s), secondary);
            Part(PrimitiveType.Cube, upper, new Vector3(0.1f * s, 0.6f * s, -0.18f * s), new Vector3(0.08f * s, 0.06f * s, 0.4f * s), secondary);
            Part(PrimitiveType.Cube, weapon, new Vector3(0f, -0.3f * s, 0f), new Vector3(0.05f * s, 0.5f * s, 0.02f * s), steel);
        }
        else if (goblin)
        {
            // Pointy ears, yellow eyes and a dagger.
            Part(PrimitiveType.Sphere, upper, new Vector3(-0.24f * s, 1.0f * s, 0f), new Vector3(0.22f * s, 0.08f * s, 0.12f * s), skin);
            Part(PrimitiveType.Sphere, upper, new Vector3(0.24f * s, 1.0f * s, 0f), new Vector3(0.22f * s, 0.08f * s, 0.12f * s), skin);
            Part(PrimitiveType.Sphere, upper, new Vector3(-0.09f * s, 0.98f * s, 0.19f * s), Vector3.one * 0.08f * s, yellow);
            Part(PrimitiveType.Sphere, upper, new Vector3(0.09f * s, 0.98f * s, 0.19f * s), Vector3.one * 0.08f * s, yellow);
            Part(PrimitiveType.Cube, weapon, new Vector3(0f, -0.25f * s, 0f), new Vector3(0.05f * s, 0.4f * s, 0.02f * s), steel);
        }
        else
        {
            // Skeleton: jaw, dark eye sockets and a rusty blade.
            Part(PrimitiveType.Cube, upper, new Vector3(0f, 0.78f * s, 0.12f * s), new Vector3(0.22f * s, 0.1f * s, 0.2f * s), bone);
            Part(PrimitiveType.Sphere, upper, new Vector3(-0.08f * s, 0.98f * s, 0.19f * s), Vector3.one * 0.08f * s, dark);
            Part(PrimitiveType.Sphere, upper, new Vector3(0.08f * s, 0.98f * s, 0.19f * s), Vector3.one * 0.08f * s, dark);
            Part(PrimitiveType.Cube, weapon, new Vector3(0f, -0.5f * s, 0f), new Vector3(0.05f * s, 0.85f * s, 0.025f * s), new Color(0.55f, 0.55f, 0.6f));
        }
    }

    static float Ease(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - Mathf.Pow(1f - t, 3f);
    }
}
