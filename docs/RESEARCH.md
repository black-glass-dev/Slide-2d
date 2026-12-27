# Slide Deco: research notes

## 1. Blasphemous (The Game Kitchen, 2019) - the look we aim at
- **Frame:** 640x360 native (16:9, a third of 1080p), shown with pixel-perfect scaling. Handmade pixel art for scenery and characters, no 3D.
  Source: https://retrostyle-games1.artstation.com/blog/G9pjq/blasphemous-pixel-art-gothic-detail-at-2d-scale
- **Palette:** desaturated golds, deep crimson, near-black cool browns. Almost no pure white. Dithering is used as texture (stone grain, cloth weave).
- **Depth:** the foreground has the highest contrast; the distant scenery is subdued. Silhouettes read against busy backgrounds.
- **Mood:** gothic Holy Week and Spanish Baroque references (Zurbaran, Ribera, Goya). Dark, sacred, slow and heavy.
  Source: https://www.hollywoodreporter.com/movies/movie-news/blasphemous-designer-purist-approach-games-pixel-art-style-1238370/
- **Platform:** built in Unity; Android and iOS ports were released in Dec 2024 / Feb 2025. Source: https://en.wikipedia.org/wiki/Blasphemous_(video_game)

**What we took:** a dark crypt backdrop, a palette pushed toward violet stone and warm torch light, a gold-and-crimson UI, and a title in a Roman-capital serif (Cinzel, OFL).
**What we did not copy:** Blasphemous' assets, its exact palette, or its cultural imagery. Ours is an original knight in a dungeon.

## 2. Dynamic 2D lighting in Unity (URP 2D Renderer)
- A **Global Light 2D** with low intensity sets the base darkness. **Point Light 2D**s add warm pools for torches and the knight's lantern.
  Source: https://uhiyama-lab.com/en/notes/unity/unity-2d-lighting-urp/
- **Mobile cost:** point lights with shadows are expensive on tile-based GPUs (a point light renders six shadow maps). Use cookies, or no shadows, on mobile.
  Source: https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting/shadows-in-urp/shadows-optimization
- **2D light cost:** each Blend Style makes a light texture. Keep to one or two blend styles, and only target the sorting layers that need the light.
  Source: https://docs.unity3d.com/6000.7/Documentation/Manual/urp/2d-light-batching-debugger.html
- **Practical rules from a shipped game:** disable Light 2D components whose intensity is 0 or that are off screen; enable shadows only where needed; a shadow caster per object is costly.
  Source: https://medium.com/@bner_eduardo/how-to-optimize-2d-lights-in-unity-39a0f7b0240a
- **Version:** Unity 6000.7 pairs with URP 17.7.0. Source: https://github.com/VisualPinball/VisualPinball.Unity.Urp/pull/38

**What we built (v0.3.0):** one Global Light (violet, intensity 0.42 in the crypt), three flickering torch lights, one lantern that follows the knight. Five lights, no shadow casters, one blend style, render scale 1, no MSAA, no HDR.

## 3. 3A (Blast Famous) lighting
We could not find documented information about 3A YAPIM's lighting approach. The App Store listing confirms only the genre (shoot-and-match) and the developer. We are not guessing their style; the prototype uses the standard 2D lighting approach above.
Source: https://apps.apple.com/us/developer/3a-yapim-ve-yazilim-danismanlik-limited-sirketi/id1493049868

## 4. Assets
| Asset | Use | License | Source |
|---|---|---|---|
| Kenney Tiny Dungeon | crypt walls, floor, torch | CC0 | https://kenney.nl/assets/tiny-dungeon (copy: github.com/omirek/math-game) |
| Kenney Tiny Town | road tile | CC0 | https://kenney.nl/assets/tiny-town |
| Cinzel (Natanael Gama) | title, headings, buttons | SIL OFL 1.1 | https://github.com/google/fonts/tree/main/ofl/cinzel (npm: @expo-google-fonts/cinzel) |
| craftpix packs (knight, skeleton, backgrounds, props, smoke) | characters, scenery, effects | craftpix free license | https://craftpix.net/file-licenses/ |
