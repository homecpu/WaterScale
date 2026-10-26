using UnityEngine;

/*
    This component is responsible for managing and retrieving data when necessary.
    We define data structures here which hold all the necessary data needed for a visualization.
*/

public enum WorldObject
{
    Apple,
    Beef,
    Beer,
    Chocolate,
    Coffee,
    Eggs,
    Pasta,
    Pizza,
    Rice,
    Tofu,
    Unknown
}

struct ObjectData{
    WorldObject objectType;
    uint servingSize;
    uint liters;
    
    uint production;    // Percentage of water needed to grow materials.
    uint manufacturing; // Percentage of water needed to process materials.
    uint treatment;     // Percentage of water needed to dilute waste water produced by manufacturing.

    float prodLiters;
    float manuLiters;
    float treatLiters;

    // Constructor.
    ObjectData(WorldObject type, uint size, uint inLiters, uint inProd, uint inManu, uint inTreat)
    {
        objectType = type;
        servingSize = size;
        liters = inLiters;
        production = inProd;
        manufacturing = inManu;
        treatment = inTreat;

        prodLiters = (float)liters * ((float)production / 100f);
        manuLiters = (float)liters * ((float)manufacturing / 100f);
        treatLiters = (float)liters * ((float)treatment / 100f);
    }
}

public class DataManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
