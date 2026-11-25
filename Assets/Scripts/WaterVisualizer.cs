using TMPro;
using UnityEngine;

public class WaterVisualizer : MonoBehaviour
{
    [SerializeField] private TextMeshPro label;
    [SerializeField] private GameObject waterCube;
    [SerializeField] private float maxSize = 5.0f;
    private ObjectData data;

    private int multiplier;

    void SetData(ObjectData inData)
    {
        data = inData;
    }

    void MoveCube(Vector3 pos)
    {
        waterCube.transform.position = pos;
    }

    void ScaleCube(float inSize)
    {
        Vector3 newSize;
        if(inSize > maxSize)
        {
            newSize = new Vector3(maxSize, maxSize, maxSize);
            multiplier = (int)(inSize / maxSize);
            return;
        }

        newSize = new Vector3(inSize, inSize, inSize);
        multiplier = 1;
    }

    void UpdateUI()
    {
        string content = data.objectType.ToString();
        content += "\n\n";
        content += "Liters: ";
        content += data.Liters;

        label.text = content;
    }
}