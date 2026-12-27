using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base for the hero and enemies: one SpriteRenderer, a set of named animations,
/// a feet position in world units, facing, and HP. Subclasses decide what happens.
/// </summary>
public abstract class Actor
{
    public readonly GameObject Root;
    protected readonly SpriteRenderer Sr;
    protected readonly Dictionary<string, SpriteAnim> Anims = new Dictionary<string, SpriteAnim>();
    protected SpriteAnim current;
    protected float flashTime;
    protected Color baseTint = Color.white;
    protected readonly int baseOrder;

    public string AnimKey { get; private set; }
    public Vector2 Pos;            // feet position in world units
    public int Facing = 1;         // +1 right, -1 left
    public int Hp;
    public int MaxHp;
    public bool Dead;

    protected Actor(string name, Transform parent, int order, float scale)
    {
        Root = new GameObject(name);
        Root.transform.SetParent(parent, false);
        Root.transform.localScale = Vector3.one * scale;
        Sr = Root.AddComponent<SpriteRenderer>();
        Lighting.Apply(Sr);
        baseOrder = order;
    }

    protected void AddAnim(string key, string artPath, float fps, bool loop)
    {
        Anims[key] = new SpriteAnim(Art.Strip(artPath), fps, loop);
    }

    /// <summary>Switches animation. Calling it again with the same key keeps playing unless restart is true.</summary>
    public void Play(string key, float speed = 1f, bool restart = false)
    {
        SpriteAnim next;
        if (!Anims.TryGetValue(key, out next))
        {
            key = "idle";
            if (!Anims.TryGetValue(key, out next))
            {
                return;
            }
        }
        if (current == next && !restart)
        {
            next.Speed = speed;
            return;
        }
        AnimKey = key;
        current = next;
        current.Speed = speed;
        current.Reset();
    }

    public bool AnimFinished
    {
        get { return current == null || current.Finished; }
    }

    public void Flash(float seconds)
    {
        flashTime = seconds;
    }

    protected virtual Color TintNow()
    {
        return baseTint;
    }

    /// <summary>Advances the animation and pushes position, flip, sprite and sorting to the renderer.</summary>
    public virtual void Tick(float dt)
    {
        if (current != null)
        {
            current.Step(dt);
        }
        if (flashTime > 0f)
        {
            flashTime -= dt;
        }
        Sr.sprite = current != null ? current.Current : null;
        Sr.flipX = Facing < 0;
        Sr.color = flashTime > 0f ? new Color(1f, 0.35f, 0.35f) : TintNow();
        Root.transform.position = new Vector3(Pos.x, Pos.y, 0f);
        // Lower on screen = closer to the camera = drawn in front.
        Sr.sortingOrder = baseOrder - Mathf.RoundToInt(Pos.y * 100f);
    }

    public void Remove()
    {
        Object.Destroy(Root);
    }
}
