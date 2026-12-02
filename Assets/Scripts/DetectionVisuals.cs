using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Highlights controller-ray targets and displays only the user's selected water visualization.</summary>
public class DetectionVisuals : MonoBehaviour
{
    public QuestDetectionResults source;
    public GameObject visualizationPrefab;
    public bool followCamera = false;
    public Transform displayAnchor;
    public Vector3 initialDisplayOffset = new Vector3(0.6f, -0.2f, 1.5f);
    public float fallbackDistance = 2;
    // public float cubeSize = 0.08f;
    public float cubeSize = 1f;
    public float cubeGap = 0.04f;
    private readonly List<LineRenderer> markers = new List<LineRenderer>();
    private readonly List<DetectedWorldObject> current = new List<DetectedWorldObject>();
    private DataManager dataManager;
    private Material lineMaterial;
    private Material focusedMaterial;
    private Material cubeMaterial;
    private GameObject selectedCube;
    private WaterVisualizer selectedVisualizer;
    private InputActionMap controllerActions;
    private string leftInputState = "waiting";
    private string rightInputState = "waiting";
    private LiveCameraViewer viewer;
    private float nextInputLog;
    private bool leftWasPressed;
    private bool rightWasPressed;
    private LineRenderer leftPointer;
    private LineRenderer rightPointer;

    private void Awake()
    {
        dataManager = GetComponent<DataManager>();
        viewer = GetComponent<LiveCameraViewer>();
        controllerActions = new InputActionMap("WaterVis selection");
        foreach (string hand in new[] { "Left", "Right" })
        {
            string device = "<XRController>{" + hand + "Hand}";
            controllerActions.AddAction(hand + "Position", InputActionType.Value, device + "/pointerPosition");
            controllerActions.AddAction(hand + "Rotation", InputActionType.Value, device + "/pointerRotation");
            controllerActions.AddAction(hand + "Tracked", InputActionType.Button, device + "/isTracked");
            controllerActions.AddAction(hand + "Trigger", InputActionType.Button, device + "/triggerPressed");
        }
        lineMaterial = new Material(Resources.Load<Material>("DetectionOutline"));
        lineMaterial.SetColor("_BaseColor", Color.green);
        focusedMaterial = new Material(lineMaterial);
        focusedMaterial.SetColor("_BaseColor", Color.yellow);
        cubeMaterial = new Material(Resources.Load<Material>("DetectionCube"));
        cubeMaterial.SetColor("_BaseColor", new Color(0.05f, 0.65f, 1));
    }

    private void OnEnable()
    {
        controllerActions.Enable();
        if (source == null) source = GetComponent<QuestDetectionResults>();
        if (source != null) source.ResultsUpdated += Draw;
        leftWasPressed = true;
        rightWasPressed = true;
        if (selectedCube != null) selectedCube.SetActive(true);
    }

    private void OnDisable()
    {
        controllerActions.Disable();
        if (source != null) source.ResultsUpdated -= Draw;
        current.Clear();
        foreach (var marker in markers) marker.gameObject.SetActive(false);
        if (selectedCube != null) selectedCube.SetActive(false);
        if (leftPointer != null) leftPointer.gameObject.SetActive(false);
        if (rightPointer != null) rightPointer.gameObject.SetActive(false);
    }

    private LineRenderer CreateMarker()
    {
        var marker = new GameObject("Detection outline").AddComponent<LineRenderer>();
        marker.transform.SetParent(transform, false);
        marker.sharedMaterial = lineMaterial;
        marker.useWorldSpace = true;
        marker.loop = true;
        marker.positionCount = 4;
        marker.widthMultiplier = 0.006f;
        marker.numCornerVertices = 3;
        markers.Add(marker);
        return marker;
    }

    private void Draw(IReadOnlyList<DetectedWorldObject> detections)
    {
        current.Clear();
        current.AddRange(detections);
        for (int i = 0; i < current.Count; i++)
        {
            var detection = current[i];
            var marker = i < markers.Count ? markers[i] : CreateMarker();
            marker.gameObject.SetActive(true);
            marker.name = detection.Type + " detection";
            Vector3 center = detection.HasWorldPosition
                ? detection.WorldPosition : detection.WorldRay.GetPoint(fallbackDistance);
            var plane = new Plane(detection.CaptureForward, center);
            var corners = new Vector3[4];
            bool valid = detection.CornerRays != null && detection.CornerRays.Length == 4;
            for (int corner = 0; valid && corner < 4; corner++)
            {
                if (!plane.Raycast(detection.CornerRays[corner], out float distance))
                {
                    valid = false;
                    break;
                }
                corners[corner] = detection.CornerRays[corner].GetPoint(distance);
            }
            marker.gameObject.SetActive(valid);
            if (valid) marker.SetPositions(corners);
        }
        for (int i = current.Count; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
        // The selected visualization persists even when detections disappear.
    }

    private void Update()
    {
        var camera = Camera.main;
        if (camera == null) return;
        int leftFocus = UpdatePointer("Left", camera, ref leftPointer, out bool leftPressed);
        int rightFocus = UpdatePointer("Right", camera, ref rightPointer, out bool rightPressed);
        for (int i = 0; i < current.Count; i++)
            markers[i].sharedMaterial = i == leftFocus || i == rightFocus ? focusedMaterial : lineMaterial;
        if (rightPressed && !rightWasPressed && rightFocus >= 0)
            Select(current[rightFocus], camera);
        else if (leftPressed && !leftWasPressed && leftFocus >= 0)
            Select(current[leftFocus], camera);
        if (viewer != null)
            viewer.sourceLabel = "Quest selection v2 | L: " + leftInputState + " | R: " + rightInputState;
        if (Time.unscaledTime >= nextInputLog)
        {
            Debug.Log("[WaterVis input] L=" + leftInputState + " R=" + rightInputState +
                " connected=" + OVRInput.GetConnectedControllers());
            nextInputLog = Time.unscaledTime + 5;
        }
        leftWasPressed = leftPressed;
        rightWasPressed = rightPressed;
    }

    private int UpdatePointer(string hand, Camera camera, ref LineRenderer pointer, out bool pressed)
    {
        pressed = controllerActions[hand + "Trigger"].IsPressed();
        bool tracked = controllerActions[hand + "Tracked"].IsPressed();
        var positionAction = controllerActions[hand + "Position"];
        var rotationAction = controllerActions[hand + "Rotation"];
        bool bound = positionAction.activeControl != null && rotationAction.activeControl != null;
        Vector3 position;
        Quaternion rotation;
        string state;
        if (tracked && bound)
        {
            position = positionAction.ReadValue<Vector3>();
            rotation = rotationAction.ReadValue<Quaternion>();
            state = "OpenXR";
        }
        else
        {
            var controller = hand == "Left" ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            bool metaTracked = OVRInput.GetControllerPositionTracked(controller) &&
                OVRInput.GetControllerOrientationTracked(controller);
            if (!metaTracked)
            {
                state = "not tracked (bindings " + positionAction.controls.Count + ")";
                if (hand == "Left") leftInputState = state; else rightInputState = state;
                pressed = false;
                if (pointer != null) pointer.gameObject.SetActive(false);
                return -1;
            }
            position = OVRInput.GetLocalControllerPosition(controller);
            rotation = OVRInput.GetLocalControllerRotation(controller);
            pressed = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, controller) > 0.65f;
            state = "Meta";
        }
        if (hand == "Left") leftInputState = state; else rightInputState = state;
        // Controller and head poses share the tracking space used by TrackedPoseDriver.
        Transform trackingSpace = camera.transform.parent;
        if (trackingSpace != null)
        {
            position = trackingSpace.TransformPoint(position);
            rotation = trackingSpace.rotation * rotation;
        }
        var ray = new Ray(position, rotation * Vector3.forward);
        int focus = FindTarget(ray, out float hitDistance);
        if (pointer == null)
        {
            pointer = new GameObject(hand + " selection ray").AddComponent<LineRenderer>();
            pointer.transform.SetParent(transform, false);
            pointer.useWorldSpace = true;
            pointer.positionCount = 2;
            pointer.widthMultiplier = 0.008f;
        }
        pointer.gameObject.SetActive(true);
        pointer.sharedMaterial = focus >= 0 ? focusedMaterial : cubeMaterial;
        pointer.SetPosition(0, ray.GetPoint(0.05f));
        pointer.SetPosition(1, ray.GetPoint(focus >= 0 ? hitDistance : 3f));
        return focus;
    }

    private int FindTarget(Ray ray, out float hitDistance)
    {
        int focused = -1;
        hitDistance = 3;
        float smallestArea = float.PositiveInfinity;
        for (int i = 0; i < current.Count; i++)
        {
            var marker = markers[i];
            if (!marker.gameObject.activeSelf) continue;
            Vector3 a = marker.GetPosition(0);
            Vector3 horizontal = marker.GetPosition(1) - a;
            Vector3 vertical = marker.GetPosition(3) - a;
            var plane = new Plane(a, marker.GetPosition(1), marker.GetPosition(2));
            if (!plane.Raycast(ray, out float distance)) continue;
            Vector3 offset = ray.GetPoint(distance) - a;
            float x = Vector3.Dot(offset, horizontal.normalized);
            float y = Vector3.Dot(offset, vertical.normalized);
            bool inside = x >= 0 && x <= horizontal.magnitude && y >= 0 && y <= vertical.magnitude;
            float area = horizontal.magnitude * vertical.magnitude;
            if (inside && area < smallestArea)
            {
                focused = i;
                smallestArea = area;
                hitDistance = distance;
            }
        }
        return focused;
    }

    private void Select(DetectedWorldObject detection, Camera camera)
    {
        if (viewer != null) viewer.ShowSelection(detection.Type, detection.Confidence);
        if (selectedCube == null)
        {
            selectedCube = visualizationPrefab != null
                ? Instantiate(visualizationPrefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            selectedCube.name = "Selected Water Visualization";
            if (followCamera)
            {
                selectedCube.transform.SetParent(camera.transform, false);
                selectedCube.transform.localPosition = initialDisplayOffset;
                selectedCube.transform.localRotation = Quaternion.identity;
                selectedCube.transform.localScale = Vector3.one * cubeSize;
            }
            else
            {
                Quaternion yaw = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
                selectedCube.transform.position = displayAnchor != null
                    ? displayAnchor.position : camera.transform.position + yaw * initialDisplayOffset;
                selectedCube.transform.rotation = displayAnchor != null ? displayAnchor.rotation : yaw;
                selectedCube.transform.localScale = Vector3.one * cubeSize;
                selectedCube.transform.SetParent(displayAnchor != null ? displayAnchor : transform, true);
            }
            foreach (var collider in selectedCube.GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
                Destroy(collider);
            }
            if (visualizationPrefab != null)
            {
                selectedVisualizer = selectedCube.GetComponent<WaterVisualizer>();
                if (selectedVisualizer == null) selectedVisualizer = selectedCube.AddComponent<WaterVisualizer>();
                selectedVisualizer.ConfigureForDetection(selectedCube);
            }
            else selectedCube.GetComponent<Renderer>().sharedMaterial = cubeMaterial;
        }
        if (selectedVisualizer != null)
        {
            if (dataManager != null && dataManager.data.TryGetValue(detection.Type, out var data))
                selectedVisualizer.UpdateVis(data);
            else selectedVisualizer.ShowUnavailable(detection.Type);
        }
    }

    private void OnDestroy()
    {
        controllerActions?.Dispose();
        if (selectedCube != null) Destroy(selectedCube);
        if (leftPointer != null) Destroy(leftPointer.gameObject);
        if (rightPointer != null) Destroy(rightPointer.gameObject);
        foreach (var marker in markers) if (marker != null) Destroy(marker.gameObject);
        if (lineMaterial != null) Destroy(lineMaterial);
        if (focusedMaterial != null) Destroy(focusedMaterial);
        if (cubeMaterial != null) Destroy(cubeMaterial);
    }
}
