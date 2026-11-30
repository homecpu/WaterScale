using TMPro;
using UnityEngine;

public class WaterVisualizer : MonoBehaviour
{
    // [SerializeField] private QuestDetectionResults qdr;
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject waterCube;
    [SerializeField] private float maxSize = 5.0f;
    private Camera camera;
    private DataManager dataManager;
    private ObjectData data;
    private int multiplier;

    // test
    float size = 0f;

    void Start()
    {
        camera = Camera.main;
        dataManager = GetComponent<DataManager>();
        data = dataManager.data[WorldObject.Rice];
        UpdateUI();
    }

    void Update()
    {
        size += Time.deltaTime / 5;
        RotateCube(1);
        ScaleCube(size);
        UpdateUI();
    }

    void LateUpdate()
    {
        // Keep UI aligned to camera.
        Transform canvas = waterCube.transform.GetChild(1);
        Vector3 adjusted = new Vector3(camera.transform.position.x, canvas.position.y, camera.transform.position.z);
        canvas.LookAt(adjusted);
        canvas.Rotate(new Vector3(0f, 180f, 0f));
    }

    public void UpdateVis(ObjectData inData)
    {
        data = inData;
        ScaleCube(data.Liters / 1000f);
        UpdateUI();
    }

    public void MoveCube(Vector3 pos)
    {
        waterCube.transform.position = pos;
    }

    public void RotateCube(float delta)
    {
        delta *= Time.deltaTime * 25f;
        waterCube.transform.Rotate(0f, delta, 0f);
    }

    void ScaleCube(float inSize)
    {
        Vector3 newSize;
        if(inSize > maxSize)
        {
            newSize = new Vector3(maxSize, maxSize, maxSize);
            multiplier = Mathf.CeilToInt(inSize / maxSize);
            return;
        }

        newSize = new Vector3(inSize, inSize, inSize);
        waterCube.transform.localScale = newSize;
        multiplier = 1;
    }

    void UpdateUI()
    {
        string content = data.objectType.ToString();
        content += "\n";
        content += "Liters: ";
        content += data.Liters;
        content += "\n";
        if(multiplier > 1)
            content += "x" + multiplier.ToString();

        label.text = content;
    }
}