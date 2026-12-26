# Slide Deco

A 3D third-person knight adventure built with **Unity 6.7 LTS (6000.7.1f1)**, for **Android only**.
The Android APK is built by GitHub Actions and published on the **Releases** page.

## What is playable now (first test build)

- **Home**: `Play Game` (choose a world) or `Create Game` (make your own world).
- **Worlds**: 3 presets (Oakmere Woods, Stonepeak Pass, Ashen Plains) plus any world you create. Worlds are saved on the device.
- **Heroes**: Sir Aldric the Knight (main character) or Kaede (ninja). Pick one and press Start.
- **Battle**: defeat the waves of **Skeletons** and **Goblins**. Skeletons telegraph a raised-arm strike before they hit.
- **Controls**: on a phone, drag the left side of the screen to move and tap **ATTACK** at the bottom right. On a PC, use WASD or the arrow keys, and Space to attack.

Characters and the world are built from Unity primitives for now. The craftpix pixel-art packs are not in the repository yet (see Notes).

## Project layout

| Path | What it is |
| --- | --- |
| `Assets/Scripts/Game/GameApp.cs` | Screens: home, world select, create world, hero select, battle HUD, result |
| `Assets/Scripts/Game/GameSession.cs` | One battle: spawns waves, decides victory or defeat |
| `Assets/Scripts/Characters/` | `Hero` (player), `Enemy` (skeleton and goblin AI), `Humanoid` (procedural body) |
| `Assets/Scripts/World/WorldBuilder.cs` | Builds the meadow, trees, rocks, mountains and sky for each theme |
| `Assets/Scripts/Core/` | World settings and saving, themes, hero definitions, touch and keyboard input, camera |
| `Assets/Editor/BuildScript.cs` | Android build pipeline (IL2CPP, ARM64, APK output, version code) |
| `ProjectSettings/ProjectVersion.txt` | Unity editor version used by CI |
| `.github/workflows/android-release.yml` | CI: build APK and publish a GitHub Release |

## Build an APK and publish a release (GitHub Actions)

1. In the repository go to **Settings > Secrets and variables > Actions** and add these two secrets:
   - `UNITY_EMAIL`: your Unity account e-mail
   - `UNITY_PASSWORD`: your Unity account password

   No `.ulf` license file is needed. Personal activation runs with these two values only.
2. Go to **Actions > Build Android APK and Release > Run workflow**, enter a version such as `0.1.1`, and run it.
3. When it finishes, the APK is attached to the release `v0.1.1` under **Releases**. The APK is also available as a workflow artifact.

## Working in the Unity Editor (optional)

1. Install Unity Hub and the **Unity 6000.7.1f1** editor (Unity 6.7 LTS).
2. Open this folder as a project.
3. Menu **Tools > Slide Deco > Create Main Scene** creates `Assets/Scenes/Main.unity` (the build also creates it automatically if missing).
4. Menu **Tools > Slide Deco > Build Android APK** builds locally to `build/Android/SlideDeco.apk`.

## Notes

- The APK is signed with the Unity debug key, which is fine for testing and sideloading. For Google Play, a release keystore must be added later.
- `build/`, `Library/` and `*.apk` are ignored by Git on purpose.
- Pixel-art asset packs (craftpix: knight, skeleton, goblin, backgrounds, trees, rocks, clouds, bushes) are not yet in the repository. They will be added under `Assets/Art/` once they are delivered in a form the build can read.
