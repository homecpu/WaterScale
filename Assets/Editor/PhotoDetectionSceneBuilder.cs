using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PhotoDetectionSceneBuilder
{
    [MenuItem("WaterVis/Create Photo Detection Scene")]
    public static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Camera", typeof(Camera));
        camera.tag = "MainCamera";
        camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 800);
        var area = new GameObject("Photo Area", typeof(RectTransform));
        area.transform.SetParent(canvasObject.transform, false);
        var areaRect = area.GetComponent<RectTransform>();
        areaRect.anchorMin = Vector2.zero;
        areaRect.anchorMax = Vector2.one;
        areaRect.offsetMin = new Vector2(20, 20);
        areaRect.offsetMax = new Vector2(-20, -70);
        var photoObject = new GameObject("Photo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        photoObject.transform.SetParent(area.transform, false);
        photoObject.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var statusObject = new GameObject("Status", typeof(RectTransform), typeof(Text));
        statusObject.transform.SetParent(canvasObject.transform, false);
        var statusRect = statusObject.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0, 1);
        statusRect.anchorMax = Vector2.one;
        statusRect.pivot = new Vector2(0.5f, 1);
        statusRect.offsetMin = new Vector2(20, -60);
        statusRect.offsetMax = new Vector2(-20, -10);
        var status = statusObject.GetComponent<Text>();
        status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        status.fontSize = 22;
        status.text = "Loading offline photo detection...";
        var preview = new GameObject("Photo Detection").AddComponent<PhotoDetectionPreview>();
        preview.dataManager = preview.gameObject.AddComponent<DataManager>();
        preview.imageArea = areaRect;
        preview.photo = photoObject.GetComponent<RawImage>();
        preview.status = status;
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/PhotoDetection.unity");
    }
}
