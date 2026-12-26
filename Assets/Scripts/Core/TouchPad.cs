using System.Collections.Generic;
using UnityEngine;

/// <summary>What the player asked for this frame. Built by TouchPad.Read().</summary>
public struct FrameInput
{
    public Vector2 move;        // -1..1 on each axis, y up
    public bool attackTap;
    public bool heavyHeld;
    public bool heavyReleased;
    public bool blockHeld;
    public bool dodgeTap;
}

/// <summary>
/// Touch and keyboard input in the 1920x1080 reference space.
/// Left side: floating joystick. Right side: ATTACK, HEAVY, BLOCK, DODGE buttons.
/// Keyboard for testing: WASD/arrows move, J attack, K heavy (hold/release), Space block, L dodge.
/// </summary>
public static class TouchPad
{
    public class PadButton
    {
        public Vector2 Center;
        public float Radius;
        public string Label;
        public bool Held;
        public bool Tapped;
    }

    public static readonly PadButton Attack = new PadButton { Center = new Vector2(1700f, 900f), Radius = 115f, Label = "ATTACK" };
    public static readonly PadButton Heavy = new PadButton { Center = new Vector2(1490f, 960f), Radius = 88f, Label = "HEAVY" };
    public static readonly PadButton Block = new PadButton { Center = new Vector2(1490f, 790f), Radius = 78f, Label = "BLOCK" };
    public static readonly PadButton Dodge = new PadButton { Center = new Vector2(1790f, 700f), Radius = 80f, Label = "DODGE" };
    public static readonly PadButton[] All = { Attack, Heavy, Block, Dodge };

    public const float JoyRadius = 150f;
    public static bool JoyActive;
    public static Vector2 JoyOrigin;
    public static Vector2 JoyVec;

    static int joyId = int.MinValue;
    static bool heavyWasHeld;

    struct Ptr
    {
        public int id;
        public Vector2 pos;
        public bool began;
        public bool ended;
    }

    static readonly List<Ptr> Ptrs = new List<Ptr>();

    public static void Reset()
    {
        joyId = int.MinValue;
        JoyActive = false;
        JoyVec = Vector2.zero;
        heavyWasHeld = false;
        foreach (PadButton b in All)
        {
            b.Held = false;
            b.Tapped = false;
        }
    }

    public static FrameInput Read()
    {
        Ptrs.Clear();
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            Ptrs.Add(new Ptr
            {
                id = t.fingerId,
                pos = Layout.ScreenToRef(t.position),
                began = t.phase == TouchPhase.Began,
                ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled
            });
        }
        if (Input.touchCount == 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
        {
            Ptrs.Add(new Ptr
            {
                id = -1,
                pos = Layout.ScreenToRef(Input.mousePosition),
                began = Input.GetMouseButtonDown(0),
                ended = Input.GetMouseButtonUp(0)
            });
        }

        // Buttons: held while a pointer is down inside the circle, tapped on the frame it goes down.
        foreach (PadButton b in All)
        {
            b.Held = false;
            b.Tapped = false;
            for (int i = 0; i < Ptrs.Count; i++)
            {
                Ptr p = Ptrs[i];
                if (Vector2.Distance(p.pos, b.Center) > b.Radius)
                {
                    continue;
                }
                if (p.began)
                {
                    b.Tapped = true;
                }
                if (!p.ended)
                {
                    b.Held = true;
                }
            }
        }

        // Floating joystick: starts on the left half, lower part of the screen.
        if (joyId == int.MinValue)
        {
            for (int i = 0; i < Ptrs.Count; i++)
            {
                Ptr p = Ptrs[i];
                if (p.began && !p.ended && p.pos.x < 960f && p.pos.y > 420f)
                {
                    joyId = p.id;
                    JoyOrigin = p.pos;
                    break;
                }
            }
        }
        JoyActive = false;
        JoyVec = Vector2.zero;
        if (joyId != int.MinValue)
        {
            bool found = false;
            for (int i = 0; i < Ptrs.Count; i++)
            {
                Ptr p = Ptrs[i];
                if (p.id != joyId)
                {
                    continue;
                }
                found = true;
                if (p.ended)
                {
                    joyId = int.MinValue;
                    break;
                }
                Vector2 d = (p.pos - JoyOrigin) / JoyRadius;
                if (d.magnitude > 1f)
                {
                    d = d.normalized;
                }
                JoyVec = d;
                JoyActive = true;
                break;
            }
            if (!found)
            {
                joyId = int.MinValue;
            }
        }

        // Keyboard (for testing on PC and the editor).
        Vector2 keys = Vector2.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keys.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keys.x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keys.y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keys.y += 1f;

        Vector2 joy = JoyVec.magnitude < 0.12f ? Vector2.zero : JoyVec;

        bool heavyNow = Heavy.Held || Input.GetKey(KeyCode.K);
        FrameInput f = new FrameInput
        {
            move = Vector2.ClampMagnitude(joy + keys, 1f),
            attackTap = Attack.Tapped || Input.GetKeyDown(KeyCode.J),
            heavyHeld = heavyNow,
            heavyReleased = heavyWasHeld && !heavyNow,
            blockHeld = Block.Held || Input.GetKey(KeyCode.Space),
            dodgeTap = Dodge.Tapped || Input.GetKeyDown(KeyCode.L)
        };
        heavyWasHeld = heavyNow;
        return f;
    }
}
