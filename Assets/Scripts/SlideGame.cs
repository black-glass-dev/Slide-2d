using System.Collections;
using UnityEngine;

/// <summary>
/// Starter 2D slide puzzle ("Slide Deco" placeholder).
/// Swipe a tile into the empty slot, or tap a tile that is next to the empty slot.
/// Board is always solvable because it is built by random legal moves from the solved state.
/// Replace the procedural sprites with real art once the game assets are added.
/// </summary>
public class SlideGame : MonoBehaviour
{
    const int N = 3;                       // board is N x N
    const float Step = 1.08f;              // distance between tile centres (tile size = 1 unit)
    const float SlideTime = 0.12f;         // seconds for one tile slide animation
    const int ShuffleMoves = 300;          // random legal moves used to shuffle

    static readonly Vector3 BoardOrigin = new Vector3(0f, 0.3f, 0f);
    static readonly int[] DRow = { -1, 1, 0, 0 };
    static readonly int[] DCol = { 0, 0, -1, 1 };

    int[,] grid = new int[N, N];           // 0 = empty slot, 1..N*N-1 = tile values
    GameObject[] tiles = new GameObject[N * N];  // indexed by tile value
    int emptyRow;
    int emptyCol;
    int moves;
    bool busy;
    bool solved;
    bool pressed;
    Vector2 pressPos;

    Camera cam;
    Sprite tileSprite;
    GUIStyle labelStyle;
    GUIStyle buttonStyle;
    GUIStyle titleStyle;

    void Start()
    {
        cam = Camera.main;
        tileSprite = CreateRoundedSprite(128, 0.22f);

        for (int v = 1; v < N * N; v++)
        {
            CreateTile(v);
        }

        NewGame();
    }

    void Update()
    {
        UpdateCamera();

        if (Input.GetMouseButtonDown(0))
        {
            pressed = true;
            pressPos = Input.mousePosition;
        }
        else if (pressed && Input.GetMouseButtonUp(0))
        {
            pressed = false;
            HandlePointerRelease(Input.mousePosition);
        }
    }

    void OnGUI()
    {
        EnsureStyles();

        float pad = Screen.height * 0.02f;
        GUI.Label(new Rect(pad, pad, Screen.width * 0.6f, labelStyle.fontSize * 2f), "Moves: " + moves, labelStyle);

        float bw = Screen.width * 0.32f;
        float bh = labelStyle.fontSize * 2.4f;
        if (GUI.Button(new Rect(Screen.width - bw - pad, pad, bw, bh), "Shuffle", buttonStyle))
        {
            NewGame();
        }

        if (solved)
        {
            GUI.Label(new Rect(0f, Screen.height * 0.8f, Screen.width, titleStyle.fontSize * 2.5f),
                "Solved! Tap Shuffle to play again", titleStyle);
        }
    }

    // ---------- Game flow ----------

    void NewGame()
    {
        StopAllCoroutines();
        busy = false;
        solved = false;
        moves = 0;

        // Solved layout: 1..8 then empty in the bottom-right corner.
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                int v = r * N + c + 1;
                grid[r, c] = v < N * N ? v : 0;
            }
        }
        emptyRow = N - 1;
        emptyCol = N - 1;

        // Random legal moves keep the puzzle solvable.
        do
        {
            for (int i = 0; i < ShuffleMoves; i++)
            {
                int d = Random.Range(0, 4);
                int r = emptyRow + DRow[d];
                int c = emptyCol + DCol[d];
                if (InBounds(r, c))
                {
                    MoveTileIntoEmpty(r, c);
                }
            }
        }
        while (IsSolved());

        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                int v = grid[r, c];
                if (v > 0)
                {
                    tiles[v].transform.localPosition = CellToLocal(r, c);
                }
            }
        }
    }

    void HandlePointerRelease(Vector2 releasePos)
    {
        if (busy || solved || cam == null)
        {
            return;
        }

        Vector2 delta = releasePos - pressPos;
        float threshold = Mathf.Max(40f, Screen.height * 0.03f);

        if (delta.magnitude < threshold)
        {
            // Tap: slide the tapped tile if it is next to the empty slot.
            int row;
            int col;
            if (ScreenToCell(pressPos, out row, out col))
            {
                TrySlide(row, col);
            }
        }
        else
        {
            // Swipe: the tile on the opposite side of the swipe slides into the empty slot.
            // e.g. swipe left -> the tile to the right of the empty slot moves left.
            int swipeRow;
            int swipeCol;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                swipeRow = 0;
                swipeCol = delta.x > 0 ? 1 : -1;
            }
            else
            {
                swipeRow = delta.y > 0 ? -1 : 1;
                swipeCol = 0;
            }

            TrySlide(emptyRow - swipeRow, emptyCol - swipeCol);
        }
    }

    void TrySlide(int row, int col)
    {
        if (busy || solved || !InBounds(row, col))
        {
            return;
        }
        if (Mathf.Abs(row - emptyRow) + Mathf.Abs(col - emptyCol) != 1)
        {
            return;
        }

        int targetRow = emptyRow;
        int targetCol = emptyCol;
        int v = MoveTileIntoEmpty(row, col);
        moves++;

        StartCoroutine(Animate(tiles[v], CellToLocal(targetRow, targetCol)));

        if (IsSolved())
        {
            solved = true;
        }
    }

    /// <summary>Moves the tile at (row,col) into the empty slot (must be adjacent). Returns its value.</summary>
    int MoveTileIntoEmpty(int row, int col)
    {
        int v = grid[row, col];
        grid[emptyRow, emptyCol] = v;
        grid[row, col] = 0;
        emptyRow = row;
        emptyCol = col;
        return v;
    }

    bool IsSolved()
    {
        for (int r = 0; r < N; r++)
        {
            for (int c = 0; c < N; c++)
            {
                int expected = r * N + c + 1;
                if (expected == N * N)
                {
                    expected = 0;
                }
                if (grid[r, c] != expected)
                {
                    return false;
                }
            }
        }
        return true;
    }

    IEnumerator Animate(GameObject tile, Vector3 target)
    {
        busy = true;
        Vector3 start = tile.transform.localPosition;
        float t = 0f;
        while (t < SlideTime)
        {
            t += Time.deltaTime;
            tile.transform.localPosition = Vector3.Lerp(start, target, Mathf.Clamp01(t / SlideTime));
            yield return null;
        }
        tile.transform.localPosition = target;
        busy = false;
    }

    // ---------- Layout helpers ----------

    bool InBounds(int row, int col)
    {
        return row >= 0 && row < N && col >= 0 && col < N;
    }

    Vector3 CellToLocal(int row, int col)
    {
        float half = (N - 1) * 0.5f;
        return BoardOrigin + new Vector3((col - half) * Step, (half - row) * Step, 0f);
    }

    bool ScreenToCell(Vector2 screenPos, out int row, out int col)
    {
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
        Vector3 local = world - BoardOrigin;
        float half = (N - 1) * 0.5f;
        col = Mathf.RoundToInt(local.x / Step + half);
        row = Mathf.RoundToInt(half - local.y / Step);
        return InBounds(row, col);
    }

    void UpdateCamera()
    {
        if (cam == null)
        {
            return;
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.transform.rotation = Quaternion.identity;

        // Keep the 3x3 board (about 4.4 units wide) visible in portrait and landscape.
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        cam.orthographicSize = Mathf.Max(2.2f, 2.2f / aspect);
    }

    // ---------- Visuals ----------

    void CreateTile(int v)
    {
        GameObject go = new GameObject("Tile " + v);
        go.transform.SetParent(transform, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = tileSprite;
        sr.color = Color.HSVToRGB((v - 1) / (float)(N * N - 1), 0.45f, 1f);
        sr.sortingOrder = 1;

        GameObject labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        labelGo.transform.localScale = Vector3.one * 3f;

        TextMesh text = labelGo.AddComponent<TextMesh>();
        text.text = v.ToString();
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.1f;
        text.fontSize = 64;
        text.color = new Color(0.15f, 0.15f, 0.2f);
        labelGo.GetComponent<MeshRenderer>().sortingOrder = 2;

        tiles[v] = go;
    }

    static Sprite CreateRoundedSprite(int size, float radiusFraction)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f - 1f;
        float radius = size * radiusFraction;
        float inner = half - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - size * 0.5f;
                float py = y + 0.5f - size * 0.5f;
                float qx = Mathf.Abs(px) - inner;
                float qy = Mathf.Abs(py) - inner;
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float dist = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float alpha = Mathf.Clamp01(0.5f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    void EnsureStyles()
    {
        if (labelStyle != null)
        {
            return;
        }

        int fontSize = Mathf.Max(28, Screen.height / 34);
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = fontSize, alignment = TextAnchor.MiddleLeft };
        labelStyle.normal.textColor = Color.white;

        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = fontSize };

        titleStyle = new GUIStyle(labelStyle)
        {
            fontSize = fontSize + 8,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
    }
}
