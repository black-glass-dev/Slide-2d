using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One-shot sprite-sheet effects (craftpix cartoon smoke pack). Plain C#: the battle
/// ticks it each frame, it spawns a SpriteRenderer, plays the strip once and removes it.
/// </summary>
public static class Fx
{
    const float Fps = 16f;

    sealed class Playing
    {
        public GameObject Go;
        public SpriteRenderer Sr;
        public SpriteAnim Anim;
    }

    static readonly List<Playing> Live = new List<Playing>();

    /// <summary>Plays the smoke explosion once, centred at pos, size in world units.</summary>
    public static void SmokeBurst(Transform parent, Vector2 pos, float size, int order)
    {
        Sprite[] frames = Art.Strip("Effects/smoke_explosion");
        if (frames.Length == 0)
        {
            return;
        }

        GameObject go = new GameObject("SmokeBurst");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y + size * 0.5f, 0f);
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        sr.sprite = frames[0];
        Lighting.Apply(sr);

        Live.Add(new Playing { Go = go, Sr = sr, Anim = new SpriteAnim(frames, Fps, false) });
    }

    public static void Tick(float dt)
    {
        for (int i = Live.Count - 1; i >= 0; i--)
        {
            Playing p = Live[i];
            p.Anim.Step(dt);
            if (p.Anim.Finished)
            {
                Object.Destroy(p.Go);
                Live.RemoveAt(i);
            }
            else
            {
                p.Sr.sprite = p.Anim.Current;
            }
        }
    }

    public static void Clear()
    {
        foreach (Playing p in Live)
        {
            if (p.Go != null)
            {
                Object.Destroy(p.Go);
            }
        }
        Live.Clear();
    }
}
