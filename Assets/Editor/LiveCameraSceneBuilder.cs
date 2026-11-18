using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

public static class LiveCameraSceneBuilder
{
    [MenuItem("WaterVis/Create Live Camera Scene")]
    public static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
        camera.nearClipPlane = 0.05f;
        var driver = cameraObject.AddComponent<TrackedPoseDriver>();
        driver.positionInput = new InputActionProperty(new InputAction("Head position", binding: "<XRHMD>/centerEyePosition"));
        driver.rotationInput = new InputActionProperty(new InputAction("Head rotation", binding: "<XRHMD>/centerEyeRotation"));
        driver.trackingStateInput = new InputActionProperty(new InputAction("Tracking", binding: "<XRHMD>/trackingState"));

        var canvasObject = new GameObject("Camera Panel", typeof(Canvas));
        canvasObject.transform.SetParent(cameraObject.transform, false);
        canvasObject.transform.localPosition = new Vector3(0, 0, 2);
        canvasObject.transform.localScale = Vector3.one * 0.0018f;
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvasObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1000, 800);

        var videoObject = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        videoObject.transform.SetParent(canvasObject.transform, false);
        var videoRect = videoObject.GetComponent<RectTransform>();
        videoRect.sizeDelta = new Vector2(1000, 580);
        videoRect.anchoredPosition = new Vector2(0, 100);
        var fitter = videoObject.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        fitter.aspectRatio = 4f / 3f;

        var statusObject = new GameObject("Status", typeof(RectTransform), typeof(Text));
        statusObject.transform.SetParent(canvasObject.transform, false);
        var statusRect = statusObject.GetComponent<RectTransform>();
        statusRect.sizeDelta = new Vector2(1000, 200);
        statusRect.anchoredPosition = new Vector2(0, -300);
        var text = statusObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 23;
        text.alignment = TextAnchor.UpperLeft;
        text.text = "Connecting to computer camera...";
        var manager = new GameObject("Live Camera").AddComponent<LiveCameraViewer>();
        manager.video = videoObject.GetComponent<RawImage>();
        manager.status = text;
        manager.dataManager = manager.gameObject.AddComponent<DataManager>();
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
        PlayerSettings.Android.forceInternetPermission = true;
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/LiveCamera.unity");
        Selection.activeGameObject = manager.gameObject;
    }
}
