using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Creates the URP 2D pipeline (URP asset + 2D Renderer), a lit sprite material, and makes
/// them the project default. BuildScript calls Ensure before every build, so the assets are
/// never hand-edited and CI always builds the same setup.
/// Mobile settings: no MSAA, no HDR, render scale 1 (pixel-perfect), no shadows.
/// </summary>
public static class RenderSetup
{
    const string SettingsFolder = "Assets/Settings";
    const string RendererPath = SettingsFolder + "/Renderer2D.asset";
    const string PipelinePath = SettingsFolder + "/UniversalRP.asset";
    const string LitMaterialPath = "Assets/Resources/Materials/SpriteLit.mat";
    const string LitShaderName = "Universal Render Pipeline/2D/Sprite-Lit-Default";

    [MenuItem("Tools/Slide Deco/Setup 2D Lighting")]
    public static void EnsureMenu()
    {
        Ensure();
    }

    public static void Ensure()
    {
        EnsureFolder("Assets", "Settings");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Materials");

        Renderer2DData renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
        if (renderer == null)
        {
            renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
        }

        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        ConfigurePipeline(pipeline, renderer);

        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;

        EnsureLitMaterial();
        AssetDatabase.SaveAssets();
        Debug.Log("RenderSetup: 2D pipeline ready (" + PipelinePath + ")");
    }

    static void ConfigurePipeline(UniversalRenderPipelineAsset pipeline, Renderer2DData renderer)
    {
        SerializedObject so = new SerializedObject(pipeline);

        SerializedProperty list = so.FindProperty("m_RendererDataList");
        if (list != null)
        {
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        }
        else
        {
            Debug.LogWarning("RenderSetup: m_RendererDataList not found; URP renderer not assigned.");
        }

        SetInt(so, "m_DefaultRendererIndex", 0);
        SetInt(so, "m_MSAA", 1);                // 1 = no multisampling
        SetBool(so, "m_SupportsHDR", false);
        SetFloat(so, "m_RenderScale", 1f);

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureLitMaterial()
    {
        Shader shader = Shader.Find(LitShaderName);
        if (shader == null)
        {
            Debug.LogError("RenderSetup: shader not found: " + LitShaderName);
            return;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = "SpriteLit";
            AssetDatabase.CreateAsset(mat, LitMaterialPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
    }

    static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    static void SetInt(SerializedObject so, string name, int value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("RenderSetup: missing URP property " + name); return; }
        p.intValue = value;
    }

    static void SetFloat(SerializedObject so, string name, float value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("RenderSetup: missing URP property " + name); return; }
        p.floatValue = value;
    }

    static void SetBool(SerializedObject so, string name, bool value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("RenderSetup: missing URP property " + name); return; }
        p.boolValue = value;
    }
}
