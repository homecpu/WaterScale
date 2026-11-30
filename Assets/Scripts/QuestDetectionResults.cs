using System;
using System.Collections.Generic;
using Meta.XR;
using UnityEngine;
using UnityEngine.Events;

public struct DetectedWorldObject
{
    public WorldObject Type;
    public float Confidence;
    // Image coordinates use a top-left origin and are normalized to [0, 1].
    public Rect ImageBounds;
    public Ray WorldRay;
    public Ray[] CornerRays;
    public Vector3 CaptureForward;
    public Vector3 CaptureUp;
    public bool HasWorldPosition;
    public Vector3 WorldPosition;
}

/// <summary>Bridges YOLO detections to WaterVis rendering, using the pose at capture time.</summary>
public class QuestDetectionResults : MonoBehaviour
{
    public LayerMask placementLayers = ~0;
    public float maxPlacementDistance = 10;
    public float staleAfterSeconds = 3;
    public UnityEvent<WorldObject> onObjectDetected = new UnityEvent<WorldObject>();
    public event Action<IReadOnlyList<DetectedWorldObject>> ResultsUpdated;
    public IReadOnlyList<DetectedWorldObject> Current => current;
    private readonly List<DetectedWorldObject> current = new List<DetectedWorldObject>();
    private float lastUpdate;

    [SerializeField] private WaterVisualizer visualizer;
    [SerializeField] private bool updateVisualizerAutomatically = false;

    public void UpdateResults(string json, PassthroughCameraAccess cameraAccess, Pose capturePose)
    {
        LiveCameraFrame frame;
        try { frame = JsonUtility.FromJson<LiveCameraFrame>(json); }
        catch (Exception exception)
        {
            Debug.LogWarning("Invalid Quest detection response: " + exception.Message);
            Clear();
            return;
        }
        if (frame == null || !string.IsNullOrEmpty(frame.error) || frame.detections == null)
        {
            Clear();
            return;
        }
        current.Clear();
        foreach (var detection in frame.detections)
        {
            if (!Enum.TryParse(detection.objectType, out WorldObject type) || type == WorldObject.Unknown)
                continue;
            Vector2 center = new Vector2(detection.x + detection.width * 0.5f,
                1 - detection.y - detection.height * 0.5f);
            Ray ray = cameraAccess.ViewportPointToRay(center, capturePose);
            bool hasPosition = Physics.Raycast(ray, out RaycastHit hit, maxPlacementDistance,
                placementLayers, QueryTriggerInteraction.Ignore);
            current.Add(new DetectedWorldObject
            {
                Type = type,
                Confidence = detection.confidence,
                ImageBounds = new Rect(detection.x, detection.y, detection.width, detection.height),
                WorldRay = ray,
                CaptureForward = capturePose.rotation * Vector3.forward,
                CaptureUp = capturePose.rotation * Vector3.up,
                CornerRays = new[]
                {
                    cameraAccess.ViewportPointToRay(new Vector2(detection.x, 1 - detection.y), capturePose),
                    cameraAccess.ViewportPointToRay(new Vector2(detection.x + detection.width, 1 - detection.y), capturePose),
                    cameraAccess.ViewportPointToRay(new Vector2(detection.x + detection.width, 1 - detection.y - detection.height), capturePose),
                    cameraAccess.ViewportPointToRay(new Vector2(detection.x, 1 - detection.y - detection.height), capturePose)
                },
                HasWorldPosition = hasPosition,
                WorldPosition = hasPosition ? hit.point : Vector3.zero
            });
        }
        lastUpdate = Time.realtimeSinceStartup;
        ResultsUpdated?.Invoke(current);
        foreach (DetectedWorldObject item in current){
            onObjectDetected.Invoke(item.Type);
            if (updateVisualizerAutomatically && visualizer != null)
                visualizer.UpdateVis(item.Type);
        }
    }

    public void Clear()
    {
        current.Clear();
        ResultsUpdated?.Invoke(current);
    }

    private void Update()
    {
        if (current.Count > 0 && Time.realtimeSinceStartup - lastUpdate > staleAfterSeconds)
            Clear();
    }
}
