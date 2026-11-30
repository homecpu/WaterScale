using System.IO;
using System.Xml;
using Meta.XR;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class QuestCameraSetup
{
    [MenuItem("WaterVis/Create Quest 3 Detection Scene")]
    public static void Create()
    {
        // Build the existing panel in its own scene first, preserving the live-camera scene.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var copyPath = "Assets/Scenes/QuestDetection.unity";
        if (!AssetDatabase.CopyAsset("Assets/Scenes/LiveCamera.unity", copyPath))
        {
            if (!File.Exists(copyPath))
                throw new FileNotFoundException("Create the Live Camera scene first.");
        }
        var scene = EditorSceneManager.OpenScene(copyPath);
        var viewer = Object.FindFirstObjectByType<LiveCameraViewer>();
        if (viewer == null) throw new System.InvalidOperationException("LiveCameraViewer missing in scene.");
        viewer.enabled = false;
        viewer.serverUrl = "http://127.0.0.1:8765";
        viewer.sourceLabel = "Quest 3 camera";
        viewer.status.text = "Starting Quest 3 camera...";
        var cameraObject = new GameObject("Quest Passthrough Camera");
        cameraObject.SetActive(false);
        var access = cameraObject.AddComponent<PassthroughCameraAccess>();
        access.RequestedResolution = new Vector2Int(1280, 960);
        access.enabled = false;
        cameraObject.SetActive(true);
        var uploader = viewer.GetComponent<QuestCameraUploader>();
        if (uploader == null) uploader = viewer.gameObject.AddComponent<QuestCameraUploader>();
        uploader.visualizationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/WaterParent.prefab");
        uploader.viewer = viewer;
        uploader.cameraAccess = access;
        var manager = Object.FindFirstObjectByType<OVRManager>();
        if (manager == null) manager = new GameObject("OVR Manager").AddComponent<OVRManager>();
        manager.isInsightPassthroughEnabled = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        PlayerSettings.Android.forceInternetPermission = true;
        EditorSceneManager.SaveScene(scene, copyPath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(copyPath, true) };
        Selection.activeGameObject = uploader.gameObject;
        Debug.Log("Quest camera scene ready. Run quest_server.py --eggs on Mac, USB reverse 8765, then Build And Run.");
    }
}

/// <summary>Declares access to headset cameras in the generated Android application.</summary>
public class QuestCameraManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifest = Path.Combine(path, "src/main/AndroidManifest.xml");
        var document = new XmlDocument();
        document.Load(manifest);
        var root = document.DocumentElement;
        const string android = "http://schemas.android.com/apk/res/android";
        bool exists = false;
        foreach (XmlNode child in root.ChildNodes)
            if (child.Name == "uses-permission" &&
                child.Attributes?["name", android]?.Value == "horizonos.permission.HEADSET_CAMERA")
                exists = true;
        if (!exists)
        {
            var permission = document.CreateElement("uses-permission");
            permission.SetAttribute("name", android, "horizonos.permission.HEADSET_CAMERA");
            root.AppendChild(permission);
        }
        bool featureExists = false;
        foreach (XmlNode child in root.ChildNodes)
            if (child.Name == "uses-feature" &&
                child.Attributes?["name", android]?.Value == "com.oculus.feature.PASSTHROUGH")
                featureExists = true;
        if (!featureExists)
        {
            var feature = document.CreateElement("uses-feature");
            feature.SetAttribute("name", android, "com.oculus.feature.PASSTHROUGH");
            feature.SetAttribute("required", android, "true");
            root.AppendChild(feature);
        }
        document.Save(manifest);
    }
}
