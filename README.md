# Slide Deco (2D)

2D slide puzzle game built with **Unity 6.7 LTS (6000.7.1f1)**.
Android APK is built automatically with GitHub Actions and published on the **Releases** page.

## Project layout

| Path | What it is |
| --- | --- |
| `Assets/Scripts/SlideGame.cs` | Game logic (starter 3x3 slide puzzle, swipe/tap controls) |
| `Assets/Editor/BuildScript.cs` | Android build pipeline (IL2CPP, ARM64, APK output, version code) |
| `ProjectSettings/ProjectVersion.txt` | Unity editor version used by CI |
| `.github/workflows/android-release.yml` | CI: build APK + publish GitHub Release |

## Build an APK and publish a release (GitHub Actions)

1. In the repository go to **Settings > Secrets and variables > Actions** and make sure these secrets exist:
   - `UNITY_LICENSE` - full contents of your Unity `.ulf` license file (required for a Personal license)
   - `UNITY_EMAIL` - your Unity account email
   - `UNITY_PASSWORD` - your Unity account password (letters and numbers only is safest)
2. Go to **Actions > Build Android APK and Release > Run workflow**, enter a version such as `0.1.0`, and run it.
3. When it finishes, the APK is attached to the release `v0.1.0` under **Releases**. The APK is also available as a workflow artifact.

You can also release by pushing a tag, for example `git tag v0.2.0 && git push origin v0.2.0`.

## Working in the Unity Editor (optional)

1. Install Unity Hub and the **Unity 6000.7.1f1** editor (Unity 6.7 LTS).
2. Open this folder as a project.
3. Menu **Tools > Slide Deco > Create Main Scene** creates `Assets/Scenes/Main.unity` (the build also creates it automatically if missing).
4. Menu **Tools > Slide Deco > Build Android APK** builds locally to `build/Android/SlideDeco.apk`.

## Notes

- The APK is signed with the Unity debug key, which is fine for testing and sideloading. For Google Play, a release keystore must be added later.
- `build/`, `Library/` and `*.apk` are ignored by Git on purpose.
- Game art and audio will be added under `Assets/` when they are ready.
