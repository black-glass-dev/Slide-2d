using UnityEngine;

/// <summary>
/// Touch and keyboard input in one place.
/// Touch: drag anywhere on the left half to move (virtual joystick), tap the bottom-right ATTACK area.
/// Keyboard (editor/PC): WASD or arrows to move, Space/J/click to attack.
/// Coordinates use Unity's screen space (origin at bottom-left).
/// </summary>
public static class TouchControls
{
    public static Vector2 Move { get; private set; }
    public static bool JoystickActive { get; private set; }
    public static Vector2 JoystickOrigin { get; private set; }
    public static Vector2 JoystickPos { get; private set; }

    static bool attackRequested;
    static int joyFinger = -1;

    public static bool InAttackArea(Vector2 p)
    {
        return p.x >= Screen.width * 0.66f && p.y <= Screen.height * 0.3f;
    }

    public static bool ConsumeAttack()
    {
        bool requested = attackRequested;
        attackRequested = false;
        return requested;
    }

    public static void Update()
    {
        Vector2 move = Vector2.zero;
        bool joyActive = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);

            if (t.phase == TouchPhase.Began)
            {
                if (InAttackArea(t.position))
                {
                    attackRequested = true;
                    continue;
                }
                if (joyFinger < 0 && t.position.x < Screen.width * 0.5f)
                {
                    joyFinger = t.fingerId;
                    JoystickOrigin = t.position;
                }
            }

            if (t.fingerId == joyFinger)
            {
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    joyFinger = -1;
                }
                else
                {
                    Vector2 d = (t.position - JoystickOrigin) / (Screen.height * 0.12f);
                    if (d.magnitude > 1f)
                    {
                        d = d.normalized;
                    }
                    move = d;
                    joyActive = true;
                    JoystickPos = t.position;
                }
            }
        }

        // Keyboard fallback for the editor and PC.
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
        if (move.magnitude > 1f)
        {
            move = move.normalized;
        }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.J))
        {
            attackRequested = true;
        }
        if (!Input.touchSupported && Input.GetMouseButtonDown(0))
        {
            attackRequested = true;
        }

        Move = move;
        JoystickActive = joyActive;
    }
}
