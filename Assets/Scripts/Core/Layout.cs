using UnityEngine;

/// <summary>
/// Fixed 16:9 landscape layout. The camera, the IMGUI screens and the touch controls
/// all use the same 1920x1080 reference space, letterboxed onto the phone screen.
/// </summary>
public static class Layout
{
    public const float RefW = 1920f;
    public const float RefH = 1080f;

    public static float Scale = 1f;
    public static Vector2 Offset;   // letterbox offset in screen pixels

    public static void Recalculate()
    {
        float sw = Screen.width;
        float sh = Screen.height;
        Scale = Mathf.Min(sw / RefW, sh / RefH);
        Offset = new Vector2((sw - RefW * Scale) * 0.5f, (sh - RefH * Scale) * 0.5f);
    }

    /// <summary>Screen pixel (origin bottom-left, as Input reports it) to reference point (origin top-left).</summary>
    public static Vector2 ScreenToRef(Vector2 p)
    {
        return new Vector2((p.x - Offset.x) / Scale, (Screen.height - p.y - Offset.y) / Scale);
    }

    /// <summary>Normalised camera viewport that covers exactly the 16:9 area.</summary>
    public static Rect ViewportRect()
    {
        return new Rect(
            Offset.x / Screen.width,
            Offset.y / Screen.height,
            RefW * Scale / Screen.width,
            RefH * Scale / Screen.height);
    }

    public static Matrix4x4 GuiMatrix()
    {
        return Matrix4x4.TRS(new Vector3(Offset.x, Offset.y, 0f), Quaternion.identity, new Vector3(Scale, Scale, 1f));
    }
}
