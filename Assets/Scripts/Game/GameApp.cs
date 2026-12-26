using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Entry point. Owns the screens: Home -> (Play: world list | Create: new world) -> hero select -> battle -> result.
/// All UI is drawn with IMGUI on a virtual 1280-high portrait canvas so it scales to phones and desktop.
/// </summary>
public class GameApp : MonoBehaviour
{
    enum Page { Home, WorldSelect, CreateWorld, CharacterSelect, Playing, Result }

    const float VirtualHeight = 1280f;

    Page page = Page.Home;
    List<WorldSettings> presets;
    List<WorldSettings> customs;
    WorldSettings chosen;
    int heroIndex;
    GameSession session;
    bool lastWon;

    Camera cam;
    FollowCamera follow;
    Light sun;
    Transform stage;
    Humanoid preview;
    int previewHeroIndex = -1;

    // Create-world form state.
    string formName = "My World";
    int formTheme;
    int formEnemies = 10;
    int formGoblin = 40;
    int formDecor = 50;

    float scale = 1f;
    float vw;
    float vh;
    GUIStyle titleStyle;
    GUIStyle bodyStyle;
    GUIStyle smallStyle;
    GUIStyle buttonStyle;
    GUIStyle bigButtonStyle;
    bool stylesReady;

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        EnsureCamera();
        EnsureSun();

        presets = WorldStore.Presets();
        customs = WorldStore.LoadCustom();

        GoHome();
    }

    void Update()
    {
        TouchControls.Update();
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        if (page == Page.Playing && session != null)
        {
            session.Tick(dt);
            follow.Target = session.Player.transform;

            if (!session.Running && session.SinceEnd > 2.5f)
            {
                lastWon = session.Current == GameSession.State.Won;
                page = Page.Result;
            }
            return;
        }

        // Menus: consume stray attack taps and keep the preview hero breathing.
        TouchControls.ConsumeAttack();
        if (preview != null)
        {
            preview.Pose(dt);
            stage.Rotate(0f, dt * 18f, 0f);
        }
    }

    void OnDestroy()
    {
        EndSession();
    }

    // ---------- Navigation ----------

    void GoHome()
    {
        EndSession();
        page = Page.Home;
        EnterMenu();
    }

    void EnterMenu()
    {
        follow.Target = null;
        cam.fieldOfView = 45f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Themes.Sky(0);
        RenderSettings.fog = false;
        cam.transform.position = new Vector3(0f, 1.45f, 4.6f);
        cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));
        EnsureStage();
    }

    void EnsureStage()
    {
        if (stage == null)
        {
            GameObject go = new GameObject("MenuStage");
            stage = go.transform;
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Pedestal";
            disc.transform.SetParent(stage, false);
            disc.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            disc.transform.localScale = new Vector3(2.2f, 0.1f, 2.2f);
            Object.Destroy(disc.GetComponent<Collider>());
            disc.GetComponent<Renderer>().material.color = new Color(0.55f, 0.52f, 0.46f);
        }

        int heroIdx = page == Page.CharacterSelect ? heroIndex : 0;
        if (preview == null || previewHeroIndex != heroIdx)
        {
            if (preview != null)
            {
                Destroy(preview.Root.gameObject);
            }
            HeroDef def = HeroDef.All[heroIdx];
            preview = Humanoid.Create(stage, def.knight ? Humanoid.Kind.Knight : Humanoid.Kind.Ninja,
                def.primary, def.secondary, def.skin);
            preview.Root.localPosition = new Vector3(0f, 0.1f, 0f);
            preview.Root.localScale = Vector3.one * 1.3f;
            previewHeroIndex = heroIdx;
        }
    }

    void Play()
    {
        page = Page.WorldSelect;
    }

    void OpenCreate()
    {
        formName = "My World";
        formTheme = 0;
        formEnemies = 10;
        formGoblin = 40;
        formDecor = 50;
        page = Page.CreateWorld;
    }

    void PickWorld(WorldSettings world)
    {
        chosen = world;
        heroIndex = 0;
        page = Page.CharacterSelect;
    }

    void CreateAndContinue()
    {
        WorldSettings world = new WorldSettings
        {
            name = string.IsNullOrEmpty(formName.Trim()) ? "Untitled World" : formName.Trim(),
            theme = formTheme,
            enemyCount = formEnemies,
            goblinPercent = formGoblin,
            decorationPercent = formDecor,
            seed = Random.Range(1, 999999),
            custom = true
        };
        customs.Add(world);
        WorldStore.SaveCustom(customs);
        PickWorld(world);
    }

    void StartSession()
    {
        EndSession();
        if (chosen == null)
        {
            chosen = presets[0];
        }

        // Remove the menu stage so the world is the only thing on screen.
        if (stage != null)
        {
            Destroy(stage.gameObject);
            stage = null;
            preview = null;
            previewHeroIndex = -1;
        }

        cam.fieldOfView = 60f;
        session = new GameSession(chosen.Copy(), HeroDef.All[heroIndex]);
        follow.Target = session.Player.transform;
        cam.transform.position = session.Player.transform.position + follow.Offset;
        page = Page.Playing;
    }

    void EndSession()
    {
        if (session != null)
        {
            session.Dispose();
            session = null;
        }
    }

    void EnsureCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 160f;
        }
        follow = cam.GetComponent<FollowCamera>();
        if (follow == null)
        {
            follow = cam.gameObject.AddComponent<FollowCamera>();
        }
    }

    void EnsureSun()
    {
        GameObject go = new GameObject("Sun");
        go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
        sun = go.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.6f;
        WorldBuilder.Sun = sun;
    }

    // ---------- Drawing ----------

    void OnGUI()
    {
        if (!stylesReady)
        {
            BuildStyles();
        }

        scale = Screen.height / VirtualHeight;
        vw = Screen.width / scale;
        vh = VirtualHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        switch (page)
        {
            case Page.Home: DrawHome(); break;
            case Page.WorldSelect: DrawWorldSelect(); break;
            case Page.CreateWorld: DrawCreateWorld(); break;
            case Page.CharacterSelect: DrawCharacterSelect(); break;
            case Page.Playing: DrawHud(); break;
            case Page.Result: DrawResult(); break;
        }

        GUI.matrix = Matrix4x4.identity;
    }

    void BuildStyles()
    {
        stylesReady = true;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        titleStyle.normal.textColor = Color.white;
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        bodyStyle.normal.textColor = Color.white;
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        smallStyle.normal.textColor = new Color(0.95f, 0.95f, 0.95f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 40, fontStyle = FontStyle.Bold };
        bigButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 52, fontStyle = FontStyle.Bold };
    }

    GUILayoutOption[] Btn(float h = 110f)
    {
        return new[] { GUILayout.Height(h), GUILayout.ExpandWidth(true) };
    }

    void Panel(string header, string subtitle = null)
    {
        GUILayout.Space(30f);
        GUILayout.Label(header, titleStyle, GUILayout.Height(90f));
        if (!string.IsNullOrEmpty(subtitle))
        {
            GUILayout.Label(subtitle, smallStyle, GUILayout.Height(60f));
        }
        GUILayout.Space(20f);
    }

    void DrawHome()
    {
        GUILayout.BeginArea(new Rect(40f, 60f, vw - 80f, vh - 120f));
        GUILayout.Label("SLIDE DECO", titleStyle, GUILayout.Height(100f));
        GUILayout.Label("Knight of Oakmere", smallStyle, GUILayout.Height(50f));
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Play Game", bigButtonStyle, Btn(130f)))
        {
            Play();
        }
        GUILayout.Space(24f);
        if (GUILayout.Button("Create Game", bigButtonStyle, Btn(130f)))
        {
            OpenCreate();
        }
        GUILayout.Space(40f);
        GUILayout.Label("Drag the left side to move. Tap ATTACK at the bottom right.\nKeyboard: WASD / arrows and Space.", smallStyle, GUILayout.Height(120f));
        GUILayout.EndArea();
    }

    void DrawWorldSelect()
    {
        GUILayout.BeginArea(new Rect(40f, 40f, vw - 80f, vh - 80f));
        Panel("Choose a World");

        GUILayout.Label("Preset worlds", smallStyle, GUILayout.Height(44f));
        foreach (WorldSettings w in presets)
        {
            if (GUILayout.Button(WorldLine(w), buttonStyle, Btn(120f)))
            {
                PickWorld(w);
            }
            GUILayout.Space(12f);
        }

        if (customs.Count > 0)
        {
            GUILayout.Space(16f);
            GUILayout.Label("Your worlds", smallStyle, GUILayout.Height(44f));
            foreach (WorldSettings w in customs)
            {
                if (GUILayout.Button(WorldLine(w), buttonStyle, Btn(120f)))
                {
                    PickWorld(w);
                }
                GUILayout.Space(12f);
            }
        }

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Back", buttonStyle, Btn(100f)))
        {
            GoHome();
        }
        GUILayout.EndArea();
    }

    static string WorldLine(WorldSettings w)
    {
        return w.name + "\n" + w.ThemeName + " - " + w.enemyCount + " enemies - " + w.goblinPercent + "% goblins";
    }

    void DrawCreateWorld()
    {
        GUILayout.BeginArea(new Rect(40f, 40f, vw - 80f, vh - 80f));
        Panel("Create a World", "Pick the look and the threat level.");

        GUILayout.Label("World name", smallStyle, GUILayout.Height(40f));
        formName = GUILayout.TextField(formName, 24, bodyStyle, Btn(100f));
        GUILayout.Space(16f);

        Stepper("Theme", Themes.Name(formTheme), () => formTheme = Wrap(formTheme - 1, 3), () => formTheme = Wrap(formTheme + 1, 3));
        Stepper("Enemies", formEnemies.ToString(), () => formEnemies = Mathf.Max(2, formEnemies - 2), () => formEnemies = Mathf.Min(30, formEnemies + 2));
        Stepper("Goblins %", formGoblin + "%", () => formGoblin = Mathf.Max(0, formGoblin - 10), () => formGoblin = Mathf.Min(100, formGoblin + 10));
        Stepper("Decoration %", formDecor + "%", () => formDecor = Mathf.Max(0, formDecor - 10), () => formDecor = Mathf.Min(100, formDecor + 10));

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Create and Continue", bigButtonStyle, Btn(130f)))
        {
            CreateAndContinue();
        }
        GUILayout.Space(16f);
        if (GUILayout.Button("Back", buttonStyle, Btn(100f)))
        {
            GoHome();
        }
        GUILayout.EndArea();
    }

    void Stepper(string label, string value, System.Action down, System.Action up)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, bodyStyle, GUILayout.Width(vw * 0.36f), GUILayout.Height(96f));
        if (GUILayout.Button("<", bigButtonStyle, GUILayout.Width(110f), GUILayout.Height(96f)))
        {
            down();
        }
        GUILayout.Label(value, bodyStyle, GUILayout.Width(170f), GUILayout.Height(96f));
        if (GUILayout.Button(">", bigButtonStyle, GUILayout.Width(110f), GUILayout.Height(96f)))
        {
            up();
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(10f);
    }

    static int Wrap(int v, int count)
    {
        return ((v % count) + count) % count;
    }

    void DrawCharacterSelect()
    {
        EnsureStage();
        HeroDef def = HeroDef.All[heroIndex];
        GUILayout.BeginArea(new Rect(40f, 40f, vw - 80f, vh - 80f));
        Panel("Choose Your Hero", "World: " + chosen.name + " (" + chosen.ThemeName + ")");

        // Hero card sits below the 3D preview (the preview is drawn behind the GUI).
        GUILayout.FlexibleSpace();
        GUILayout.Label(def.name, titleStyle, GUILayout.Height(80f));
        GUILayout.Label(def.title, bodyStyle, GUILayout.Height(56f));
        GUILayout.Label(def.description, smallStyle, GUILayout.Height(120f));
        GUILayout.Label("Health: " + def.maxHp + " hearts    Speed: " + def.moveSpeed.ToString("0.0"), smallStyle, GUILayout.Height(50f));
        if (def.knight)
        {
            GUILayout.Label("Recommended for first-time players", smallStyle, GUILayout.Height(44f));
        }
        GUILayout.Space(20f);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("< Previous", buttonStyle, GUILayout.Height(100f), GUILayout.Width(vw * 0.4f)))
        {
            heroIndex = Wrap(heroIndex - 1, HeroDef.All.Count);
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Next >", buttonStyle, GUILayout.Height(100f), GUILayout.Width(vw * 0.4f)))
        {
            heroIndex = Wrap(heroIndex + 1, HeroDef.All.Count);
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(24f);

        if (GUILayout.Button("Start Adventure", bigButtonStyle, Btn(130f)))
        {
            StartSession();
        }
        GUILayout.Space(14f);
        if (GUILayout.Button("Back", buttonStyle, Btn(100f)))
        {
            page = Page.WorldSelect;
        }
        GUILayout.EndArea();
    }

    void DrawHud()
    {
        if (session == null)
        {
            return;
        }

        // Top bar.
        GUI.Box(new Rect(0f, 0f, vw, 150f), GUIContent.none);
        GUI.Label(new Rect(20f, 14f, vw - 220f, 50f), chosen.name + " - " + chosen.ThemeName, smallStyle);
        DrawHearts(new Rect(20f, 70f, 420f, 50f), session.Player.Hp, session.Player.Def.maxHp);
        GUI.Label(new Rect(20f, 110f, vw - 40f, 40f), "Enemies left: " + session.Remaining + "   Kills: " + session.Kills, smallStyle);

        if (GUI.Button(new Rect(vw - 180f, 14f, 160f, 48f), "Leave", buttonStyle))
        {
            GoHome();
            return;
        }

        if (session.MessageTime > 0f && !string.IsNullOrEmpty(session.Message))
        {
            GUI.Box(new Rect(40f, 170f, vw - 80f, 140f), GUIContent.none);
            GUI.Label(new Rect(60f, 180f, vw - 120f, 120f), session.Message, bodyStyle);
        }

        // Virtual joystick while dragging.
        if (TouchControls.JoystickActive)
        {
            Vector2 origin = ToGui(TouchControls.JoystickOrigin);
            Vector2 knob = ToGui(TouchControls.JoystickPos);
            DrawSquare(origin.x - 90f, origin.y - 90f, 180f, new Color(1f, 1f, 1f, 0.18f));
            DrawSquare(knob.x - 40f, knob.y - 40f, 80f, new Color(1f, 1f, 1f, 0.45f));
        }

        // Attack button (bottom right).
        Rect attack = new Rect(vw - 240f, vh - 300f, 200f, 200f);
        GUI.color = new Color(0.9f, 0.3f, 0.2f, 0.7f);
        GUI.Box(attack, GUIContent.none);
        GUI.color = Color.white;
        GUI.Label(attack, "ATTACK", bodyStyle);

        if (!Input.touchSupported)
        {
            GUI.Label(new Rect(20f, vh - 60f, 600f, 44f), "WASD / arrows to move, Space to attack", smallStyle);
        }
    }

    void DrawHearts(Rect area, int hp, int maxHp)
    {
        float size = 36f;
        for (int i = 0; i < maxHp; i++)
        {
            Color c = i < hp ? new Color(0.9f, 0.2f, 0.25f) : new Color(0.3f, 0.3f, 0.3f, 0.7f);
            DrawSquare(area.x + i * (size + 8f), area.y, size, c);
        }
    }

    void DrawResult()
    {
        if (session == null)
        {
            return;
        }

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(50f, 300f, vw - 100f, vh - 400f));
        GUILayout.Label(lastWon ? "Victory!" : "Defeated", titleStyle, GUILayout.Height(120f));
        GUILayout.Label(lastWon ? Themes.Outro(chosen.theme) : "Darkness takes the field, but dawn always returns. Rise again.", bodyStyle, GUILayout.Height(200f));
        GUILayout.Label("Kills: " + session.Kills + "    Time: " + Mathf.FloorToInt(session.Elapsed) + "s", smallStyle, GUILayout.Height(60f));
        GUILayout.Space(30f);
        if (GUILayout.Button("Play Again", bigButtonStyle, Btn(130f)))
        {
            StartSession();
        }
        GUILayout.Space(16f);
        if (GUILayout.Button("Home", buttonStyle, Btn(110f)))
        {
            GoHome();
        }
        GUILayout.EndArea();
    }

    // ---------- Helpers ----------

    Vector2 ToGui(Vector2 screenPos)
    {
        return new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
    }

    static void DrawSquare(float x, float y, float size, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, size, size), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
