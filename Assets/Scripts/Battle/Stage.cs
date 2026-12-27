using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The arena: a 16:9 background, the lights, and what stands in them.
/// Forest, Mountain and Ashen get a tiled dirt road and trees, bushes and rocks.
/// The Sunken Crypt gets stone walls, three torches and no props.
///
/// Scale rule: the knight is about 1.8 units tall on a 9-unit screen. Trees are about
/// twice the knight's height, bushes and rocks about the knight's waist and chest.
/// </summary>
public class Stage
{
    public const float MinX = -7.2f;
    public const float MaxX = 7.2f;
    public const float MinY = -3.7f;
    public const float MaxY = -1.3f;

    // Decoration scale on top of the art's own pixel size (128 px = 1 unit).
    const float TreeScale = 2.2f;
    const float BushScale = 1.6f;
    const float RockScale = 1.2f;

    // Road: two rows of 0.8-unit dirt tiles across the floor.
    const float RoadTile = 0.8f;
    const float RoadTop = -2.4f;

    // The crypt backdrop is 576 px of 16 px tiles across 16 units, so one tile is 0.444 units.
    const float DungeonTile = 16f * 16f / 576f;
    static readonly Vector2[] TorchFeet =
    {
        new Vector2(-5.5f, 0.25f),
        new Vector2(0f, 0.25f),
        new Vector2(5.5f, 0.25f),
    };

    public readonly Transform Root;

    public Stage(WorldDef world)
    {
        Root = new GameObject("Stage").transform;
        Theme theme = world.ThemeValue;

        Sprite bg = Art.Single("Backgrounds/" + WorldDef.ArtKey(theme));
        if (bg != null)
        {
            GameObject go = new GameObject("Background");
            go.transform.SetParent(Root, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bg;
            sr.sortingOrder = -1000;
            Lighting.Apply(sr);
            // Stretch the 16:9 art to exactly the 16x9 world units the camera shows.
            Vector2 size = bg.bounds.size;
            go.transform.localScale = new Vector3(16f / size.x, 9f / size.y, 1f);
        }

        Lighting.Setup(Root, theme);
        if (theme == Theme.Crypt)
        {
            PlaceTorches();
        }
        else
        {
            PlaceRoad();
            PlaceDecor(world);
        }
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

    /// <summary>Two rows of dirt road across the screen, under the fighters.</summary>
    void PlaceRoad()
    {
        Sprite tile = Art.Single("Tiles/tiny_dirt_1");
        if (tile == null)
        {
            return;
        }
        float tileScale = RoadTile / tile.bounds.size.x;
        int columns = Mathf.CeilToInt(16f / RoadTile);
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                float x = -8f + RoadTile * 0.5f + col * RoadTile;
                float y = RoadTop - row * RoadTile;
                GameObject go = new GameObject("Road");
                go.transform.SetParent(Root, false);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = Vector3.one * tileScale;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = tile;
                sr.sortingOrder = -900;
                Lighting.Apply(sr);
            }
        }
    }

    void PlaceTorches()
    {
        Sprite torch = Art.Single("Tiles/tiny_torch");
        if (torch == null)
        {
            return;
        }
        // Two tiles tall, mounted on the wall above the floor line.
        float scale = 2f * DungeonTile / torch.bounds.size.x;
        foreach (Vector2 feet in TorchFeet)
        {
            Place(torch, feet.x, feet.y, -100, scale);
            // The flame sits near the top of the sprite.
            Lighting.AddTorch(Root, new Vector2(feet.x, feet.y + DungeonTile * 1.4f));
        }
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
                // Trees stand on the far ground, behind the road and the fight.
                Place(trees[Random.Range(0, trees.Count)], Random.Range(-8f, 8f), Random.Range(-0.4f, 0.8f), -500, TreeScale);
            }
            else if (roll < 80 && bushes.Count > 0)
            {
                // Bushes frame the edges, on the road line, behind the fighters.
                float side = Random.value < 0.5f ? -1f : 1f;
                Place(bushes[Random.Range(0, bushes.Count)], side * Random.Range(7.4f, 8.2f), Random.Range(-3.9f, -3.1f), -200, BushScale);
            }
            else if (rocks.Count > 0)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                Place(rocks[Random.Range(0, rocks.Count)], side * Random.Range(7.2f, 8.2f), Random.Range(-3.9f, -3.3f), -200, RockScale);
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

    /// <summary>Places a prop with its feet at (x, feetY).</summary>
    void Place(Sprite sprite, float x, float feetY, int order, float scale)
    {
        GameObject go = new GameObject(sprite.name);
        go.transform.SetParent(Root, false);
        // Sprites pivot at their centre: lift by half the scaled height so the feet land on feetY.
        float halfHeight = sprite.bounds.extents.y * scale;
        go.transform.position = new Vector3(x, feetY + halfHeight, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order - Mathf.RoundToInt(feetY * 10f);
        Lighting.Apply(sr);
    }

    public void Dispose()
    {
        if (Root != null)
        {
            Object.Destroy(Root.gameObject);
        }
    }
}
