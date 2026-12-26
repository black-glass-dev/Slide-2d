using UnityEngine;

/// <summary>A frame-based animation over a sprite strip. Plain C#, no allocations while playing.</summary>
public class SpriteAnim
{
    readonly Sprite[] frames;
    readonly float fps;
    readonly bool loop;
    float time;

    public float Speed = 1f;

    public SpriteAnim(Sprite[] frames, float fps, bool loop)
    {
        this.frames = frames;
        this.fps = fps;
        this.loop = loop;
    }

    /// <summary>Length in seconds at Speed 1.</summary>
    public float Duration
    {
        get { return frames.Length / fps; }
    }

    public bool Finished
    {
        get { return !loop && time >= Duration / Speed; }
    }

    public void Reset()
    {
        time = 0f;
    }

    public void Step(float dt)
    {
        time += dt * Speed;
    }

    public Sprite Current
    {
        get
        {
            if (frames.Length == 0)
            {
                return null;
            }
            int i = (int)(time * fps);
            if (loop)
            {
                i %= frames.Length;
            }
            else if (i >= frames.Length)
            {
                i = frames.Length - 1;
            }
            return frames[i];
        }
    }
}
