using UnityEditor;
using UnityEngine;

public static class DetectionVisualAssets
{
    [InitializeOnLoadMethod]
    private static void EnsureMaterials()
    {
        EditorApplication.delayCall += Create;
    }

    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        Save("DetectionOutline", Color.green);
        Save("DetectionCube", new Color(0.05f, 0.65f, 1));
    }

    private static void Save(string name, Color color)
    {
        string path = "Assets/Resources/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
    }
}
