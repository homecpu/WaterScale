using TMPro;
using UnityEngine;

public class WaterVisualizer : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    public GameObject waterCube;
    [SerializeField] private float maxSize = 27.0f;
    private Camera viewCamera;
    private ObjectData data;
    private int multiplier = 1;
    private bool initialized;
    private Transform labelCanvas;

    void Start()
    {
        viewCamera = Camera.main;
        if (label != null) labelCanvas = label.GetComponentInParent<Canvas>()?.transform;
        // Preserve the original standalone sample's initial Rice visualization.
        var manager = GetComponent<DataManager>();
        if (!initialized && manager != null && manager.data.TryGetValue(WorldObject.Rice, out var rice))
            UpdateVis(rice);
    }

    public void ConfigureForDetection(GameObject root)
    {
        label = root.GetComponentInChildren<TMP_Text>(true);
        var mesh = root.transform.Find("WaterCube");
        waterCube = mesh != null ? mesh.gameObject : root;
        if (label != null) labelCanvas = label.GetComponentInParent<Canvas>()?.transform;
        viewCamera = Camera.main;
    }

    void Update()
    {
        if (waterCube != null) RotateCube(1);
    }

    void LateUpdate()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null || labelCanvas == null) return;
        Vector3 target = new Vector3(viewCamera.transform.position.x,
            labelCanvas.position.y, viewCamera.transform.position.z);
        if ((target - labelCanvas.position).sqrMagnitude < 0.0001f) return;
        labelCanvas.LookAt(target);
        labelCanvas.Rotate(0, 180, 0);
    }

    public void UpdateVis(WorldObject type)
    {
        var manager = GetComponent<DataManager>();
        if (manager == null) manager = FindFirstObjectByType<DataManager>();
        if (manager != null && manager.data.TryGetValue(type, out var value))
            UpdateVis(value);
        else
            ShowUnavailable(type);
    }

    public void UpdateVis(ObjectData inData)
    {
        initialized = true;
        data = inData;
        ScaleCube(data.Liters / 1000f);
        if (label != null)
            UpdateUI();
            // label.text = data.objectType + data.DataNote + "\nLiters: " + data.Liters +
            //     (multiplier > 1 ? "\nx" + multiplier : "");
    }

    public void ShowUnavailable(WorldObject type)
    {
        initialized = true;
        if (waterCube != null) waterCube.transform.localScale = Vector3.one;
        if (label != null) label.text = type + "\nWater data unavailable";
    }

    public void MoveCube(Vector3 pos)
    {
        if (waterCube != null)
            waterCube.transform.position = pos;
    }

    public void RotateCube(float delta)
    {
        if(waterCube == null)
            return;
    
        delta *= Time.deltaTime * 25f;
        waterCube.transform.Rotate(0f, delta, 0f);
    }

    void ScaleCube(float inSize)
    {
        if(waterCube == null)
            return;

        Vector3 newSize;
        float length = 0f;
        if(inSize > maxSize)
        {
            length = Mathf.Pow(maxSize, 1f/3f);
            newSize = new Vector3(length, length, length);
            multiplier = Mathf.CeilToInt(inSize / maxSize);
            waterCube.transform.localScale = newSize;
            return;
        }

        length = Mathf.Pow(inSize, 1f/3f);
        newSize = new Vector3(length, length, length);
        waterCube.transform.localScale = newSize;
        multiplier = 1;
    }

    void UpdateUI()
    {
        string content = data.objectType.ToString();
        // content += "\n";
        // content += "Liters: ";
        // content += data.Liters;
        // content += "\n";
        if(multiplier > 1)
            content = "x" + multiplier.ToString();
        else
            content = "";

        label.text = content;
    }
}
