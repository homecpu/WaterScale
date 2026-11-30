using System.Collections.Generic;
using UnityEngine;

/// <summary>Draws detection rectangles and a uniform cube beside each rectangle.</summary>
public class DetectionVisuals : MonoBehaviour
{
    public QuestDetectionResults source;
    public GameObject visualizationPrefab;
    public float fallbackDistance = 2;
    public float cubeSize = 0.08f;
    public float cubeGap = 0.04f;
    private readonly List<GameObject> markers = new List<GameObject>();
    private DataManager dataManager;
    private Material lineMaterial;
    private Material cubeMaterial;

    private void Awake()
    {
        dataManager = GetComponent<DataManager>();
        lineMaterial = new Material(Resources.Load<Material>("DetectionOutline"));
        lineMaterial.SetColor("_BaseColor", Color.green);
        cubeMaterial = new Material(Resources.Load<Material>("DetectionCube"));
        cubeMaterial.SetColor("_BaseColor", new Color(0.05f, 0.65f, 1));
    }

    private void OnEnable()
    {
        if (source == null) source = GetComponent<QuestDetectionResults>();
        if (source != null) source.ResultsUpdated += Draw;
    }

    private void OnDisable()
    {
        if (source != null) source.ResultsUpdated -= Draw;
        foreach (var marker in markers) marker.SetActive(false);
    }

    private GameObject CreateMarker()
    {
        var marker = new GameObject("Detection marker");
        marker.transform.SetParent(transform, false);
        var line = marker.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = 4;
        line.widthMultiplier = 0.006f;
        line.numCornerVertices = 3;
        var cube = visualizationPrefab != null
            ? Instantiate(visualizationPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "WaterVis cube";
        cube.transform.SetParent(marker.transform, false);
        cube.transform.localScale = Vector3.one * cubeSize;
        // Visual geometry must not become a placement surface for subsequent detections.
        foreach (var collider in cube.GetComponentsInChildren<Collider>())
        {
            collider.enabled = false;
            Destroy(collider);
        }
        if (visualizationPrefab == null)
            cube.GetComponent<Renderer>().sharedMaterial = cubeMaterial;
        if (visualizationPrefab != null)
        {
            var visualizer = cube.GetComponent<WaterVisualizer>();
            if (visualizer == null) visualizer = cube.AddComponent<WaterVisualizer>();
            visualizer.ConfigureForDetection(cube);
        }
        markers.Add(marker);
        return marker;
    }

    private void Draw(IReadOnlyList<DetectedWorldObject> detections)
    {
        for (int i = 0; i < detections.Count; i++)
        {
            var detection = detections[i];
            var marker = i < markers.Count ? markers[i] : CreateMarker();
            marker.SetActive(true);
            marker.name = detection.Type + " detection";
            Vector3 center = detection.HasWorldPosition
                ? detection.WorldPosition : detection.WorldRay.GetPoint(fallbackDistance);
            var plane = new Plane(detection.CaptureForward, center);
            var corners = new Vector3[4];
            bool valid = true;
            for (int corner = 0; corner < 4; corner++)
            {
                Ray ray = detection.CornerRays[corner];
                if (!plane.Raycast(ray, out float distance))
                {
                    valid = false;
                    break;
                }
                corners[corner] = ray.GetPoint(distance);
            }
            if (!valid)
            {
                marker.SetActive(false);
                continue;
            }
            marker.GetComponent<LineRenderer>().SetPositions(corners);
            Vector3 right = (corners[1] - corners[0]).normalized;
            Vector3 rightCenter = (corners[1] + corners[2]) * 0.5f;
            Transform cube = marker.transform.GetChild(0);
            var visualizer = cube.GetComponent<WaterVisualizer>();
            float visualScale = 1;
            if (visualizer != null)
            {
                if (dataManager != null && dataManager.data.TryGetValue(detection.Type, out var water))
                    visualizer.UpdateVis(water);
                else
                    visualizer.ShowUnavailable(detection.Type);
                var mesh = cube.Find("WaterCube");
                if (mesh != null) visualScale = mesh.localScale.x;
            }
            cube.position = rightCenter + right * (cubeGap + cubeSize * visualScale * 0.5f);
            cube.rotation = Quaternion.LookRotation(detection.CaptureForward, detection.CaptureUp);
            cube.localScale = Vector3.one * cubeSize;
        }
        for (int i = detections.Count; i < markers.Count; i++) markers[i].SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var marker in markers) if (marker != null) Destroy(marker);
        if (lineMaterial != null) Destroy(lineMaterial);
        if (cubeMaterial != null) Destroy(cubeMaterial);
    }
}
