using System.Collections;
using Meta.XR;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>Uploads Quest camera images, one request at a time, and displays matching results.</summary>
public class QuestCameraUploader : MonoBehaviour
{
    public LiveCameraViewer viewer;
    public PassthroughCameraAccess cameraAccess;
    public GameObject visualizationPrefab;
    public Transform visualizationAnchor;
    public bool showCameraPreview = false;
    private QuestDetectionResults detectionResults;
    private RenderTexture captureTarget;
    private Texture2D captureImage;
    private const string CameraPermission = "horizonos.permission.HEADSET_CAMERA";
    public bool scanning = true;

    public void StartScanning()
    {
        scanning = true;
    }

    public void StopScanning()
    {
        scanning = false;
    }

    private IEnumerator Start()
    {
        viewer.enabled = false;
        viewer.selectionOnly = true;
        viewer.sourceLabel = "Quest 3 detection";
        detectionResults = GetComponent<QuestDetectionResults>();
        if (detectionResults == null) detectionResults = gameObject.AddComponent<QuestDetectionResults>();
        var visuals = GetComponent<DetectionVisuals>();
        if (visuals == null) visuals = gameObject.AddComponent<DetectionVisuals>();
        visuals.visualizationPrefab = visualizationPrefab;
        if (visualizationAnchor != null) visuals.displayAnchor = visualizationAnchor;
        viewer.video.gameObject.SetActive(showCameraPreview);
        var mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = Color.clear;
            // Post-processing can overwrite the alpha needed by the passthrough underlay.
            var additional = mainCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (additional != null) additional.renderPostProcessing = false;
        }
        var manager = FindFirstObjectByType<OVRManager>();
        if (manager != null) manager.isInsightPassthroughEnabled = true;
        var passthrough = FindFirstObjectByType<OVRPassthroughLayer>();
        if (passthrough == null) passthrough = gameObject.AddComponent<OVRPassthroughLayer>();
        passthrough.hidden = false;
        passthrough.textureOpacity = 1;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(CameraPermission))
            Permission.RequestUserPermission(CameraPermission);
        float permissionDeadline = Time.realtimeSinceStartup + 60;
        while (!Permission.HasUserAuthorizedPermission(CameraPermission))
        {
            viewer.ShowError("Allow headset camera permission to start detection.");
            if (Time.realtimeSinceStartup > permissionDeadline)
            {
                viewer.ShowError("Camera permission missing. Allow it in app permissions, then restart the app.");
                yield break;
            }
            yield return null;
        }
#else
        viewer.ShowError("Quest camera requires a Quest 3 device build. Use Build And Run.");
        yield break;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        cameraAccess.enabled = true;
        captureTarget = new RenderTexture(640, 480, 0, RenderTextureFormat.ARGB32);
        captureImage = new Texture2D(640, 480, TextureFormat.RGB24, false);
        float cameraDeadline = Time.realtimeSinceStartup + 30;
        while (!cameraAccess.IsPlaying)
        {
            viewer.ShowError("Starting Quest headset camera...");
            if (Time.realtimeSinceStartup > cameraDeadline)
            {
                viewer.ShowError("Quest camera did not start. Check permission and Horizon OS v74+.");
                yield break;
            }
            yield return null;
        }
        while (scanning)
        {
            Texture source = cameraAccess.GetTexture();
            if (source == null)
            {
                detectionResults.Clear();
                viewer.ShowError("Waiting for headset camera frame...");
                yield return new WaitForSecondsRealtime(0.25f);
                continue;
            }
            // Preserve the camera aspect ratio, including newer square resolutions.
            int height = Mathf.RoundToInt(640f * source.height / source.width);
            if (captureTarget.height != height)
            {
                captureTarget.Release();
                Destroy(captureTarget);
                Destroy(captureImage);
                captureTarget = new RenderTexture(640, height, 0, RenderTextureFormat.ARGB32);
                captureImage = new Texture2D(640, height, TextureFormat.RGB24, false);
            }
            Graphics.Blit(source, captureTarget);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = captureTarget;
            captureImage.ReadPixels(new Rect(0, 0, captureTarget.width, captureTarget.height), 0, 0);
            captureImage.Apply();
            RenderTexture.active = previous;
            Pose capturePose = cameraAccess.GetCameraPose();
            byte[] jpeg = captureImage.EncodeToJPG(75);
            using (var request = new UnityWebRequest(viewer.serverUrl.TrimEnd('/') + "/detect", "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(jpeg);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "image/jpeg");
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    viewer.ApplyFrame(request.downloadHandler.text);
                    detectionResults.UpdateResults(request.downloadHandler.text, cameraAccess, capturePose);
                    scanning = false;
                }
                else
                {
                    detectionResults.Clear();
                    viewer.ShowError("Quest upload failed. Start quest_server.py and USB reverse. " + request.error);
                }
            }
            yield return new WaitForSecondsRealtime(0.1f);
        }
#endif
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && detectionResults != null) detectionResults.Clear();
    }

    private void OnDestroy()
    {
        if (captureImage != null) Destroy(captureImage);
        if (captureTarget != null)
        {
            captureTarget.Release();
            Destroy(captureTarget);
        }
    }
}
