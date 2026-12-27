# Slide Deco

A 2D pixel-art knight game for Android. 16:9 landscape, built with Unity 6.7 LTS (IL2CPP, C++ through the Android NDK).

## Game
- **Home:** Play Game, Create Game, Quit.
- **Worlds:** Oakmere Woods (Forest), Stonepeak Pass (Mountain), Ashen Plains (Ashen). Create your own world: name, theme, enemy count, goblin %, decoration %. Custom worlds are saved on the device.
- **Knights:** Sir Aldric (balanced), Sir Bran (tough), Sir Corin (fast). Knight art from the craftpix knight pack.
- **Enemies:** Skeletons (3 HP). Goblins are a placeholder: green-tinted skeletons, until the goblin pack is added.
- **Fight:** clear all enemies to win; lose when your HP reaches 0.
- **Feel:** every enemy attack has a windup you can read (red pulse). Hits freeze the frame briefly and shake the screen.

## Controls
| Touch | Keyboard (testing) | Action |
|---|---|---|
| Floating stick, bottom-left | WASD / arrows | Move |
| ATTACK | J | 3-hit combo |
| HEAVY (hold, release) | K | Charged strike |
| BLOCK (hold) | Space | Shield up, blocks hits that face you |
| DODGE | L | Roll with invincibility frames |
| Menu (top-right) | Esc | Back |

## Layout
- `Assets/Scripts/Core/`: layout (16:9 letterbox), art loading, animations, world settings, input.
- `Assets/Scripts/Battle/`: Actor base, Hero, Enemy, Stage (background and decorations), GameSession (combat rules).
- `Assets/Scripts/UI/GameApp.cs`: all screens (IMGUI, 1920x1080 reference).
- `Assets/Editor/SpriteImportPostprocessor.cs`: pixel-art import rules and frame slicing.
- `Assets/Editor/BuildScript.cs`: Android build (landscape, IL2CPP, ARM64, APK).
- `Assets/Resources/Art/`: game-ready sprites, tiles and effects (committed).
- `Tools/prepare_art.py`: turns the raw craftpix packs into `Assets/Resources/Art`. Put the unzipped packs in `google_drive/x/` (not committed) and run `python3 Tools/prepare_art.py`.

## v0.3.0: Sunken Crypt and dynamic light
- **Sunken Crypt** is the new default world and the title backdrop: stone walls, a maroon floor, three torches.
- **Dynamic 2D light** (URP 2D Renderer): a dim violet global light, flickering torches, and a lantern that follows the knight. Five lights and no shadow casters, to keep the frame rate up on phones.
- **Title:** Cinzel serif, gold on dark stone, crimson hover, a warm glow behind the knight, and dark vignette edges on every screen.
- **Research:** see `docs/RESEARCH.md` (Blasphemous art direction, Unity 2D lighting, mobile cost).

## Art, scale and credits
- **One scale rule:** the knight is about 1.8 units tall on a 9-unit screen. Trees are about twice the knight's height (2.2x their art size), bushes and rocks sit at the knight's waist and chest (1.6x and 1.2x). Backgrounds fill the 16:9 screen exactly.
- **Road:** two rows of Kenney Tiny Town dirt tiles (CC0) run across the fighting floor.
- **Effects:** the craftpix cartoon smoke explosion plays when a fallen enemy is removed.
- **Lighting setup:** `Tools > Slide Deco > Setup 2D Lighting` creates the URP asset, 2D Renderer and lit sprite material. The build runs it automatically.
- Licenses and sources are listed in `Assets/Resources/Art/CREDITS.txt`.

## Build the APK
- **Automatic:** push a tag such as `v0.2.0`, or run the "Build Android APK and Release" workflow. The APK is attached to the GitHub Release.
- **Secrets:** `UNITY_EMAIL` and `UNITY_PASSWORD` (Unity Personal account). No `.ulf` file is needed.
- **Local:** open the project in Unity 6000.7.1f1 and run Tools > Slide Deco > Build Android APK.
