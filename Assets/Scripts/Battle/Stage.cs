using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The arena: a 16:9 background, decorations (trees, bushes, rocks) and the camera setup.
/// The playable floor is a band at the bottom of the screen.
/// </summary>
public class Stage
{
    public const float MinX = -7.2f;
    public const float MaxX = 7.2f;
    public const float MinY = -3.7f;
    public const float MaxY = -1.3f;

    public readonly Transform Root;

    public Stage(WorldDef world)
    {
        Root = new GameObject("Stage").transform;

        Sprite bg = Art.Single("Backgrounds/" + WorldDef.ArtKey(world.ThemeValue));
        if (bg != null)
        {
            GameObject go = new GameObject("Background");
            go.transform.SetParent(Root, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bg;
            sr.sortingOrder = -1000;
            // Stretch the 16:9 art to exactly the 16x9 world units the camera shows.
            Vector2 size = bg.bounds.size;
            go.transform.localScale = new Vector3(16f / size.x, 9f / size.y, 1f);
        }

        PlaceDecor(world);
    }

    /// <summary>Camera for the 16:9 view: orthographic, 9 units tall, letterboxed to the reference area.</summary>
    public static void ConfigureCamera(Camera cam)
    {
        cam.orthographic = true;
        cam.orthographicSize = 4.5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 50f;
        cam.rect = Layout.ViewportRect();
    }

    void PlaceDecor(WorldDef world)
    {
        List<Sprite> trees = Props("tree", 6);
        List<Sprite> bushes = Props("bush", 6);
        List<Sprite> rocks = Props("rock", 6);

        int count = Mathf.RoundToInt(world.decorPercent / 100f * 18f);
        for (int i = 0; i < count; i++)
        {
            int roll = Random.Range(0, 100);
            if (roll < 50 && trees.Count > 0)
            {
                // Trees stand on the far ground, behind the fight.
                Place(trees[Random.Range(0, trees.Count)], Random.Range(-8f, 8f), Random.Range(0.6f, 1.6f), -500);
            }
            else if (roll < 80 && bushes.Count > 0)
            {
                // Bushes frame the edges, in front of the ground but behind the fighters.
                float side = Random.value < 0.5f ? -1f : 1f;
                Place(bushes[Random.Range(0, bushes.Count)], side * Random.Range(7.4f, 8.2f), Random.Range(-3.9f, -3.1f), -200);
            }
            else if (rocks.Count > 0)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                Place(rocks[Random.Range(0, rocks.Count)], side * Random.Range(7.2f, 8.2f), Random.Range(-3.9f, -3.3f), -200);
            }
        }
    }

    List<Sprite> Props(string kind, int max)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 1; i <= max; i++)
        {
            Sprite s = Art.Single("Props/" + kind + "_" + i);
            if (s != null)
            {
                list.Add(s);
            }
        }
        return list;
    }

    void Place(Sprite sprite, float x, float y, int order)
    {
        GameObject go = new GameObject(sprite.name);
        go.transform.SetParent(Root, false);
        go.transform.position = new Vector3(x, y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order - Mathf.RoundToInt(y * 10f);
    }

    public void Dispose()
    {
        if (Root != null)
        {
            Object.Destroy(Root.gameObject);
        }
    }
}
