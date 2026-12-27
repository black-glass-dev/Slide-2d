using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import rules for the pixel art in Assets/Resources/Art:
/// point filtering (crisp pixels), no mipmaps, 128 pixels per unit.
/// Character strips are sliced into square frames (cell = strip height), pivot at the feet.
/// Effect strips (Art/Effects) are sliced the same way with the pivot at the centre.
/// </summary>
public class SpriteImportPostprocessor : AssetPostprocessor
{
    const string ArtRoot = "Assets/Resources/Art/";
    const string CharactersRoot = ArtRoot + "Characters/";
    const string EffectsRoot = ArtRoot + "Effects/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtRoot))
        {
            return;
        }

        TextureImporter imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = 128f;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.maxTextureSize = 2048;
        imp.textureCompression = TextureImporterCompression.Compressed;

        bool effect = assetPath.StartsWith(EffectsRoot);
        if (assetPath.StartsWith(CharactersRoot) || effect)
        {
            Vector2Int size = ReadPngSize(assetPath);
            int cell = Mathf.Max(1, size.y);
            int count = Mathf.Max(1, size.x / cell);
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            SpriteMetaData[] metas = new SpriteMetaData[count];
            for (int i = 0; i < count; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = baseName + "_" + i,
                    rect = new Rect(i * cell, 0, cell, cell),
                    // Characters stand on their feet; effects are centred.
                    pivot = effect ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f),
                    alignment = (int)SpriteAlignment.Custom
                };
            }
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritesheet = metas;
        }
        else
        {
            imp.spriteImportMode = SpriteImportMode.Single;
        }
    }

    static Vector2Int ReadPngSize(string path)
    {
        string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path);
        using (FileStream fs = File.OpenRead(full))
        {
            byte[] b = new byte[24];
            fs.Read(b, 0, 24);
            // IHDR chunk: width at bytes 16..19, height at 20..23, big-endian.
            int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
            int h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
            return new Vector2Int(w, h);
        }
    }
}
