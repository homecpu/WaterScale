using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[Serializable]
public class LiveCameraFrame
{
    public string error;
    public string image;
    public long sequence;
    public PhotoDetection[] detections;
}

/// <summary>Receives an annotated frame and its matching detections in one response.</summary>
public class LiveCameraViewer : MonoBehaviour
{
    public string serverUrl = "http://127.0.0.1:8765";
    public string sourceLabel = "Computer camera";
    public bool selectionOnly;
    private string selectedSummary;
    public RawImage video;
    public Text status;
    public DataManager dataManager;
    private Texture2D texture;
    private long lastSequence = -1;
    private float lastNewFrame;

    private IEnumerator Start()
    {
        texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        lastNewFrame = Time.realtimeSinceStartup;
        while (true)
        {
            using (var request = UnityWebRequest.Get(serverUrl.TrimEnd('/') + "/frame"))
            {
                request.timeout = 5;
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                    ShowError("Connection failed. Check server URL and camera script. " + request.error);
                else
                    ApplyFrame(request.downloadHandler.text);
            }
            yield return new WaitForSecondsRealtime(0.1f);
        }
    }

    public void ApplyFrame(string json)
    {
        try
        {
            var frame = JsonUtility.FromJson<LiveCameraFrame>(json);
            if (frame == null) throw new FormatException("Empty response");
            if (!string.IsNullOrEmpty(frame.error))
            {
                ShowError(frame.error);
                return;
            }
            if (frame.sequence == lastSequence && Time.realtimeSinceStartup - lastNewFrame > 5)
            {
                ShowError("Camera stopped updating.");
                return;
            }
            if (texture == null)
                texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (frame.sequence != lastSequence)
            {
                if (string.IsNullOrEmpty(frame.image) ||
                    !texture.LoadImage(Convert.FromBase64String(frame.image)))
                    throw new FormatException("Invalid image");
                lastSequence = frame.sequence;
                lastNewFrame = Time.realtimeSinceStartup;
            }
            video.enabled = true;
            video.texture = texture;
            video.GetComponent<AspectRatioFitter>().aspectRatio = (float)texture.width / texture.height;
            if (selectionOnly)
            {
                status.text = selectedSummary ?? "Point at an object and press the trigger to show its water visualization.";
                return;
            }
            string summary = sourceLabel + " | frame " + frame.sequence;
            foreach (var detection in frame.detections ?? Array.Empty<PhotoDetection>())
            {
                if (!Enum.TryParse(detection.objectType, out WorldObject type) || type == WorldObject.Unknown)
                    continue;
                summary += $"\n{type} {detection.confidence:P0}";
                if (dataManager.data.TryGetValue(type, out ObjectData water))
                    summary += $" | {water.Liters} L ({Unit(type)})" + water.DataNote;
                else
                    summary += " | Water data unavailable";
            }
            status.text = summary;
        }
        catch (Exception exception)
        {
            ShowError("Invalid frame: " + exception.Message);
        }
    }

    public void ShowSelection(WorldObject type, float confidence)
    {
        selectedSummary = "Selected: " + type;
        if (dataManager != null && dataManager.data.TryGetValue(type, out ObjectData water))
            selectedSummary += $"\nWater: {water.Liters:N0} L ({Unit(type)})" + water.DataNote;
        else
            selectedSummary += "\nWater data unavailable";
        if (status != null) status.text = selectedSummary;
    }

    private static string Unit(WorldObject type)
    {
        switch (type)
        {
            case WorldObject.Chair: return "per chair";
            case WorldObject.Beer: return "per 250 ml";
            case WorldObject.Coffee: return "per cup";
            case WorldObject.Eggs: return "per egg";
            case WorldObject.Pizza: return "per pizza";
            default: return "per kg";
        }
    }

    public void ShowError(string message)
    {
        video.enabled = false;
        status.text = message;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }
}
