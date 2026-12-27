using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole game shell: Home, world list, create world, knight select, intro, fight HUD, outro.
/// Built with IMGUI in the 1920x1080 reference space (see Layout).
/// </summary>
public class GameApp : MonoBehaviour
{
    enum Page { Home, Worlds, CreateWorld, Heroes, Intro, Play, Outro }

    const float TypeSpeed = 40f;   // characters per second for intro text

    Page page = Page.Home;
    float pageTime;
    List<WorldDef> presets;
    List<WorldDef> customs;
    WorldDef chosen;
    WorldDef draft;
    int heroIndex;
    GameSession session;
    Camera cam;
    int lastW;
    int lastH;
    Vector2 worldScroll;
    string outroTitle = "";
    string outroBody = "";

    bool stylesReady;
    Texture2D white;
    Texture2D circle;
    Texture2D frameTex;       // stone-and-gold button, idle
    Texture2D frameHover;     // same, lit crimson
    Texture2D glow;           // soft warm halo behind the knight
    Texture2D vignette;       // dark edges over every screen
    Font titleFont;           // Cinzel (OFL) for headings and buttons
    GUIStyle titleStyle, headStyle, bodyStyle, smallStyle, leftStyle;
    GUIStyle buttonStyle, smallButtonStyle, rowStyle, fieldStyle;
    GUIStyle hudLeft, hudCenter, controlLabel;

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Input.multiTouchEnabled = true;

        cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        Layout.Recalculate();
        lastW = Screen.width;
        lastH = Screen.height;
        Stage.ConfigureCamera(cam);

        presets = WorldDef.Presets();
        customs = WorldStore.LoadCustom();
        GoTo(Page.Home);
    }

    void Update()
    {
        if (Screen.width != lastW || Screen.height != lastH)
        {
            lastW = Screen.width;
            lastH = Screen.height;
            Layout.Recalculate();
            cam.rect = Layout.ViewportRect();
        }

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        pageTime += dt;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Back();
        }

        if (session != null)
        {
            session.Frozen = page != Page.Play;
        }

        switch (page)
        {
            case Page.Play:
                {
                    FrameInput input = TouchPad.Read();
                    session.Update(dt, input);
                    if (session.Result != Outcome.None && session.ResultAge > 1.2f)
                    {
                        GoTo(Page.Outro);
                    }
                    break;
                }

            case Page.Intro:
                {
                    session.Update(dt, default(FrameInput));
                    string text = WorldDef.Intro(chosen.ThemeValue);
                    float typingDone = text.Length / TypeSpeed;
                    if (pageTime > 0.4f && TapPressed())
                    {
                        if (pageTime < typingDone)
                        {
                            pageTime = typingDone + 0.01f;   // first tap shows the full text
                        }
                        else
                        {
                            GoTo(Page.Play);
                        }
                    }
                    break;
                }

            case Page.Outro:
                session.Update(dt, default(FrameInput));
                break;
        }
    }

    void OnGUI()
    {
        if (!stylesReady)
        {
            BuildStyles();
        }

        GUI.matrix = Layout.GuiMatrix();
        GUI.color = Color.white;
        switch (page)
        {
            case Page.Home: DrawHome(); break;
            case Page.Worlds: DrawWorlds(); break;
            case Page.CreateWorld: DrawCreate(); break;
            case Page.Heroes: DrawHeroes(); break;
            case Page.Intro: DrawIntro(); break;
            case Page.Play: DrawPlay(); break;
            case Page.Outro: DrawOutro(); break;
        }
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0, 0, 1920, 1080), vignette);
        GUI.color = Color.white;
        GUI.matrix = Matrix4x4.identity;
    }

    // ---------- navigation ----------

    void GoTo(Page next)
    {
        if (next == Page.Home || next == Page.Worlds || next == Page.CreateWorld || next == Page.Heroes)
        {
            EndSession();
        }
        page = next;
        pageTime = 0f;

        switch (next)
        {
            case Page.CreateWorld:
                draft = new WorldDef();
                break;

            case Page.Heroes:
                heroIndex = 0;
                break;

            case Page.Intro:
                EndSession();
                session = new GameSession(chosen, HeroDef.All[heroIndex], cam);
                break;

            case Page.Play:
                TouchPad.Reset();
                break;

            case Page.Outro:
                {
                    bool won = session.Result == Outcome.Won;
                    outroTitle = won ? "VICTORY" : "DEFEAT";
                    string body = won ? WorldDef.Victory(chosen.ThemeValue) : WorldDef.Defeat(chosen.ThemeValue);
                    outroBody = body + "\n\nDefeated: " + session.Kills;
                    break;
                }
        }
    }

    void Back()
    {
        switch (page)
        {
            case Page.Worlds: GoTo(Page.Home); break;
            case Page.CreateWorld: GoTo(Page.Worlds); break;
            case Page.Heroes: GoTo(Page.Worlds); break;
            case Page.Intro:
            case Page.Play:
            case Page.Outro:
                GoTo(Page.Home);
                break;
        }
    }

    void EndSession()
    {
        if (session != null)
        {
            session.Dispose();
            session = null;
        }
    }

    static bool TapPressed()
    {
        if (Input.GetMouseButtonDown(0))
        {
            return true;
        }
        for (int i = 0; i < Input.touchCount; i++)
        {
            if (Input.GetTouch(i).phase == TouchPhase.Began)
            {
                return true;
            }
        }
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
    }

    // ---------- screens ----------

    void DrawHome()
    {
        DrawBackdrop(WorldDef.ArtKey(Theme.Crypt));
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.25f));
        GUI.Label(new Rect(0, 120, 1920, 190), "SLIDE DECO", titleStyle);
        GUI.Label(new Rect(0, 320, 1920, 60), "a pixel knight in the sunken crypt", smallStyle);

        // A warm halo behind the knight, the way a torch lights a figure in a dark hall.
        GUI.color = new Color(1f, 0.6f, 0.3f, 0.45f);
        GUI.DrawTexture(new Rect(1190, 360, 580, 580), glow);
        GUI.color = Color.white;
        DrawSprite(new Rect(1330, 470, 300, 300), CurrentFrame("Characters/knight1/idle"));

        if (Button(new Rect(660, 460, 600, 120), "Play Game")) GoTo(Page.Worlds);
        if (Button(new Rect(660, 610, 600, 120), "Create Game")) GoTo(Page.CreateWorld);
        if (Button(new Rect(660, 760, 600, 120), "Quit")) Application.Quit();
    }

    void DrawWorlds()
    {
        DrawBackdrop(WorldDef.ArtKey(Theme.Forest));
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.35f));
        GUI.Label(new Rect(0, 50, 1920, 100), "Choose a World", headStyle);

        List<WorldDef> all = new List<WorldDef>(presets);
        all.AddRange(customs);
        const float rowH = 120f;
        const float gap = 18f;

        WorldDef pick = null;
        WorldDef remove = null;
        worldScroll = GUI.BeginScrollView(
            new Rect(360, 190, 1200, 640),
            worldScroll,
            new Rect(0, 0, 1180, all.Count * (rowH + gap)));
        for (int i = 0; i < all.Count; i++)
        {
            WorldDef w = all[i];
            float y = i * (rowH + gap);
            string label = w.name + (w.custom ? "  [custom]" : "") + "\n"
                + w.ThemeLabel + "  -  " + w.enemyCount + " enemies  -  " + w.goblinPercent + "% goblins";
            if (GUI.Button(new Rect(0, y, w.custom ? 1000 : 1180, rowH), label, rowStyle))
            {
                pick = w;
            }
            if (w.custom && GUI.Button(new Rect(1010, y, 170, rowH), "Delete", smallButtonStyle))
            {
                remove = w;
            }
        }
        GUI.EndScrollView();

        if (remove != null)
        {
            customs.Remove(remove);
            WorldStore.SaveCustom(customs);
        }
        if (pick != null)
        {
            chosen = pick.Copy();
            GoTo(Page.Heroes);
            return;
        }

        if (Button(new Rect(660, 880, 600, 110), "Create New World")) GoTo(Page.CreateWorld);
        if (Button(new Rect(40, 40, 220, 100), "Back")) GoTo(Page.Home);
    }

    void DrawCreate()
    {
        DrawBackdrop(WorldDef.ArtKey(draft.ThemeValue));
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.35f));
        Box(new Rect(460, 110, 1000, 880), new Color(0.05f, 0.05f, 0.1f, 0.85f));
        GUI.Label(new Rect(460, 130, 1000, 90), "Create a World", headStyle);

        DrawRowLabel(260, "World name");
        draft.name = GUI.TextField(new Rect(980, 260, 620, 80), draft.name ?? "", 18, fieldStyle);

        DrawRowLabel(380, "Theme");
        if (Button(new Rect(980, 380, 620, 80), WorldDef.LabelOf(draft.ThemeValue)))
        {
            draft.theme = (draft.theme + 1) % WorldDef.ThemeCount;
        }

        DrawRowLabel(500, "Enemies");
        Stepper(500, draft.enemyCount.ToString(), () => draft.enemyCount -= 1, () => draft.enemyCount += 1);

        DrawRowLabel(620, "Goblins %");
        Stepper(620, draft.goblinPercent + "%", () => draft.goblinPercent -= 10, () => draft.goblinPercent += 10);

        DrawRowLabel(740, "Decorations %");
        Stepper(740, draft.decorPercent + "%", () => draft.decorPercent -= 10, () => draft.decorPercent += 10);

        if (Button(new Rect(520, 860, 560, 110), "Save & Choose Hero"))
        {
            draft.Clamp();
            draft.custom = true;
            WorldDef saved = draft.Copy();
            customs.Add(saved);
            WorldStore.SaveCustom(customs);
            chosen = saved.Copy();
            GoTo(Page.Heroes);
            return;
        }
        if (Button(new Rect(1100, 860, 300, 110), "Back")) GoTo(Page.Worlds);
    }

    void DrawHeroes()
    {
        DrawBackdrop(WorldDef.ArtKey(chosen.ThemeValue));
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.4f));
        GUI.Label(new Rect(0, 50, 1920, 100), "Choose Your Knight", headStyle);

        for (int i = 0; i < HeroDef.All.Length; i++)
        {
            HeroDef h = HeroDef.All[i];
            Rect card = new Rect(280 + i * 480, 200, 440, 620);
            Box(card, i == heroIndex ? new Color(1f, 0.85f, 0.35f, 0.95f) : new Color(0.3f, 0.3f, 0.35f, 0.8f));
            Box(new Rect(card.x + 6, card.y + 6, card.width - 12, card.height - 12), new Color(0.05f, 0.05f, 0.1f, 0.9f));

            DrawSprite(new Rect(card.x + 90, card.y + 30, 260, 260), CurrentFrame("Characters/" + h.Key + "/idle"));
            GUI.Label(new Rect(card.x, card.y + 320, card.width, 60), h.Name, headStyle);
            GUI.Label(new Rect(card.x + 24, card.y + 390, card.width - 48, 90), h.Blurb, smallStyle);
            GUI.Label(new Rect(card.x, card.y + 500, card.width, 50),
                "HP " + h.MaxHp + "     Speed " + h.Speed.ToString("0.0"), smallStyle);

            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                heroIndex = i;
            }
        }

        if (Button(new Rect(760, 870, 400, 110), "Start Adventure")) GoTo(Page.Intro);
        if (Button(new Rect(40, 40, 220, 100), "Back")) GoTo(Page.Worlds);
    }

    void DrawIntro()
    {
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.55f));
        GUI.Label(new Rect(0, 200, 1920, 120), chosen.name, headStyle);
        GUI.Label(new Rect(0, 310, 1920, 60), chosen.ThemeLabel + "  -  " + HeroDef.All[heroIndex].Name, smallStyle);

        string text = WorldDef.Intro(chosen.ThemeValue);
        int shown = Mathf.Min(text.Length, (int)(pageTime * TypeSpeed));
        GUI.Label(new Rect(360, 420, 1200, 300), text.Substring(0, shown), bodyStyle);

        if (shown >= text.Length && (int)(Time.time * 2f) % 2 == 0)
        {
            GUI.Label(new Rect(0, 820, 1920, 60), "Tap to begin", bodyStyle);
        }
    }

    void DrawPlay()
    {
        Hero hero = session.Player;

        for (int i = 0; i < hero.MaxHp; i++)
        {
            Color c = i < hero.Hp ? new Color(0.9f, 0.2f, 0.2f) : new Color(0.2f, 0.2f, 0.2f, 0.8f);
            Box(new Rect(40 + i * 34, 40, 28, 28), c);
        }
        GUI.Label(new Rect(40, 80, 700, 50), hero.Def.Name + "  -  " + session.World.name, hudLeft);
        GUI.Label(new Rect(660, 40, 600, 60), "Enemies left: " + session.Remaining + "    Defeated: " + session.Kills, hudCenter);
        if (Button(new Rect(1660, 30, 230, 90), "Menu", smallButtonStyle)) GoTo(Page.Home);

        DrawControls();
    }

    void DrawControls()
    {
        if (TouchPad.JoyActive)
        {
            Circle(TouchPad.JoyOrigin, TouchPad.JoyRadius, new Color(1f, 1f, 1f, 0.18f));
            Circle(TouchPad.JoyOrigin + TouchPad.JoyVec * TouchPad.JoyRadius, 60f, new Color(1f, 1f, 1f, 0.5f));
        }
        else
        {
            Circle(new Vector2(300f, 860f), TouchPad.JoyRadius, new Color(1f, 1f, 1f, 0.12f));
        }

        foreach (TouchPad.PadButton b in TouchPad.All)
        {
            Color c = b.Held ? new Color(1f, 0.85f, 0.35f, 0.8f) : new Color(1f, 1f, 1f, 0.35f);
            Circle(b.Center, b.Radius, c);
            GUI.Label(new Rect(b.Center.x - b.Radius, b.Center.y - 22f, b.Radius * 2f, 44f), b.Label, controlLabel);
        }
    }

    void DrawOutro()
    {
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.6f));
        GUI.Label(new Rect(0, 230, 1920, 140), outroTitle, titleStyle);
        GUI.Label(new Rect(360, 410, 1200, 300), outroBody, bodyStyle);
        if (Button(new Rect(560, 780, 420, 110), "Play Again")) GoTo(Page.Intro);
        if (Button(new Rect(1000, 780, 420, 110), "Home")) GoTo(Page.Home);
    }

    // ---------- helpers ----------

    void DrawRowLabel(int y, string text)
    {
        GUI.Label(new Rect(520, y, 420, 80), text, leftStyle);
    }

    void Stepper(int y, string value, System.Action minus, System.Action plus)
    {
        if (Button(new Rect(980, y, 110, 80), "-"))
        {
            minus();
            draft.Clamp();
        }
        GUI.Label(new Rect(1100, y, 180, 80), value, headStyle);
        if (Button(new Rect(1290, y, 110, 80), "+"))
        {
            plus();
            draft.Clamp();
        }
    }

    bool Button(Rect r, string label, GUIStyle style = null)
    {
        return GUI.Button(r, label, style ?? buttonStyle);
    }

    void Box(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = Color.white;
    }

    void Circle(Vector2 center, float radius, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), circle);
        GUI.color = Color.white;
    }

    void DrawBackdrop(string artKey)
    {
        DrawSprite(new Rect(0, 0, 1920, 1080), Art.Single("Backgrounds/" + artKey));
        Box(new Rect(0, 0, 1920, 1080), new Color(0f, 0f, 0f, 0.3f));
    }

    static Sprite CurrentFrame(string path)
    {
        Sprite[] frames = Art.Strip(path);
        if (frames.Length == 0)
        {
            return null;
        }
        return frames[(int)(Time.time * 6f) % frames.Length];
    }

    static void DrawSprite(Rect r, Sprite s)
    {
        if (s == null)
        {
            return;
        }
        Texture2D t = s.texture;
        Rect uv = new Rect(
            s.textureRect.x / t.width,
            s.textureRect.y / t.height,
            s.textureRect.width / t.width,
            s.textureRect.height / t.height);
        GUI.DrawTextureWithTexCoords(r, t, uv);
    }

    void BuildStyles()
    {
        stylesReady = true;
        white = Texture2D.whiteTexture;
        circle = MakeCircle(128);
        frameTex = MakeFrame(false);
        frameHover = MakeFrame(true);
        glow = MakeGlow(128);
        vignette = MakeVignette(128);

        // Cinzel (SIL OFL): a Roman-capital serif for the title, headings and buttons.
        // Resources.Load returns null if the font is missing, and Unity then uses its default.
        titleFont = Resources.Load<Font>("Fonts/Cinzel-Black");
        Font boldFont = Resources.Load<Font>("Fonts/Cinzel-Bold");

        Color gold = new Color(0.92f, 0.78f, 0.48f);
        Color bone = new Color(0.94f, 0.91f, 0.85f);

        titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 150, fontStyle = FontStyle.Bold, font = titleFont };
        titleStyle.normal.textColor = gold;
        headStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 70, fontStyle = FontStyle.Bold, font = titleFont };
        headStyle.normal.textColor = bone;
        bodyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 38, wordWrap = true };
        bodyStyle.normal.textColor = bone;
        smallStyle = new GUIStyle(bodyStyle) { fontSize = 30 };
        leftStyle = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 42 };
        buttonStyle = FrameStyle(50, gold, boldFont);
        smallButtonStyle = FrameStyle(34, gold, boldFont);
        rowStyle = FrameStyle(34, gold, boldFont);
        rowStyle.alignment = TextAnchor.MiddleLeft;
        rowStyle.padding = new RectOffset(36, 36, 12, 12);
        rowStyle.wordWrap = true;
        fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 46, alignment = TextAnchor.MiddleLeft };
        hudLeft = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = 36, fontStyle = FontStyle.Bold };
        hudLeft.normal.textColor = bone;
        hudCenter = new GUIStyle(hudLeft) { alignment = TextAnchor.MiddleCenter };
        controlLabel = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 34, fontStyle = FontStyle.Bold };
        controlLabel.normal.textColor = bone;
    }

    GUIStyle FrameStyle(int size, Color text, Font font)
    {
        GUIStyle s = new GUIStyle(GUI.skin.button)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            font = font,
            border = new RectOffset(4, 4, 4, 4),
            padding = new RectOffset(20, 20, 8, 8)
        };
        s.normal.background = frameTex;
        s.focused.background = frameTex;
        s.hover.background = frameHover;
        s.active.background = frameHover;
        s.normal.textColor = text;
        s.focused.textColor = text;
        s.hover.textColor = Color.white;
        s.active.textColor = Color.white;
        return s;
    }

    /// <summary>A 16px stone frame: gold edge, dark fill (crimson when hovered). Scaled with the GUI border.</summary>
    static Texture2D MakeFrame(bool hover)
    {
        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32 gold = new Color32(230, 196, 122, 255);
        Color32 edge = new Color32(64, 42, 28, 255);
        Color32 fill = hover ? new Color32(104, 24, 28, 250) : new Color32(26, 18, 22, 245);
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool outer = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                bool inner = x == 2 || y == 2 || x == size - 3 || y == size - 3;
                px[y * size + x] = outer ? gold : (inner ? edge : fill);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    /// <summary>A white radial falloff; tint it with GUI.color.</summary>
    static Texture2D MakeGlow(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r;
                float dy = (y + 0.5f - r) / r;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = (1f - d) * (1f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    /// <summary>Dark corners that fade to clear in the middle. Stretched over the full screen.</summary>
    static Texture2D MakeVignette(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r;
                float dy = (y + 0.5f - r) / r;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 1.414f);
                float a = Mathf.SmoothStep(0.45f, 1f, d) * 0.7f;
                px[y * size + x] = new Color32(6, 4, 8, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    static Texture2D MakeCircle(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                bool inside = dx * dx + dy * dy <= r * r;
                px[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }
}
