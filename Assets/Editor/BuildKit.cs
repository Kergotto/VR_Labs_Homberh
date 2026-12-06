using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Допоміжні функції для генерації сцен, матеріалів і префабів з коду (відтворювана збірка)
public static class BuildKit
{
    public const string MatDir = "Assets/Common/Materials";
    public const string FontPath = "Assets/Common/Fonts/LiberationSans_UA SDF.asset";

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static Material Mat(string name, Color color, float smoothness = 0.35f, float metallic = 0f, Color? emission = null)
    {
        EnsureFolder(MatDir);
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
        Material mat, bool collider = false, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        => Prim(PrimitiveType.Cube, name, parent, pos, size, mat, collider);

    // Циліндр з віссю вздовж Z (для вентиляторів, кнопок на панелях)
    public static GameObject DiscZ(string name, Transform parent, Vector3 pos, float diameter, float thickness, Material mat)
        => Prim(PrimitiveType.Cylinder, name, parent, pos, new Vector3(diameter, thickness * 0.5f, diameter), mat, false, new Vector3(90f, 0f, 0f));

    public static GameObject Empty(string name, Transform parent, Vector3 pos, Quaternion? rot = null)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot ?? Quaternion.identity;
        return g;
    }

    public static void EnsureTag(string tag)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        var so = new SerializedObject(asset);
        var tags = so.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static GameObject SavePrefab(GameObject go, string path)
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    public static void AddSceneToBuild(string path)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == path)) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // Шрифт TMP з кирилицею (статичний атлас із LiberationSans – вільна ліцензія)
    public static TMP_FontAsset Font()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (fa) return fa;

        var src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
        EnsureFolder("Assets/Common/Fonts");
        fa = TMP_FontAsset.CreateFontAsset(src, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = "LiberationSans_UA SDF";
        AssetDatabase.CreateAsset(fa, FontPath);
        fa.atlasTexture.name = "Atlas";
        fa.material.name = "Material";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        AssetDatabase.AddObjectToAsset(fa.material, fa);

        string chars = "";
        for (char c = ' '; c <= '~'; c++) chars += c;
        for (char c = 'А'; c <= 'я'; c++) chars += c;
        chars += "ЄєІіЇїҐґЁё«»–—’ʼ…№°×±→←↑↓✓✔•·€₴";
        fa.TryAddCharacters(chars, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.Log("Шрифт: відсутні символи " + missing);
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();

        // робимо шрифт типовим для нових текстів TMP
        var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings)
        {
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = fa;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return fa;
    }

    // Рендер кадру камери в PNG (для ілюстрацій звіту)
    public static void Capture(Camera cam, string outPath, int w = 1600, int h = 900)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        cam.targetTexture = prev;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
