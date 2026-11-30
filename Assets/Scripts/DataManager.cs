using System.Collections.Generic;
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
    Unknown,
    Table,
    Computer,
    Chair
}

public struct ObjectData{
    public WorldObject objectType;
    uint servingSize;
    uint liters;
    public uint Liters => liters;
    public bool UsesTemporaryBeefData => objectType == WorldObject.Table ||
        objectType == WorldObject.Computer;
    public string DataNote => UsesTemporaryBeefData ? " [temporary beef data]" : "";
    
    uint production;    // Percentage of water needed to grow materials.
    uint manufacturing; // Percentage of water needed to process materials.
    uint treatment;     // Percentage of water needed to dilute waste water produced by manufacturing.

    float prodLiters;
    float manuLiters;
    float treatLiters;

    // Constructor.
    public ObjectData(WorldObject type, uint inLiters, uint inProd, uint inManu, uint inTreat, uint size = 4)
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
    public Dictionary<WorldObject, ObjectData> data = new Dictionary<WorldObject, ObjectData>();

    // Awake is called before Start.
    void Awake()
    {
        // Initialize demonstration object data.
        data.Add(WorldObject.Apple, new ObjectData(WorldObject.Apple, 822, 68, 16, 15));            // Per kg.
        data.Add(WorldObject.Beef, new ObjectData(WorldObject.Beef, 15415, 94, 4, 3));              // Per kg.
        data.Add(WorldObject.Beer, new ObjectData(WorldObject.Beer, 298, 85, 6, 9, 250));           // For one cup.
        data.Add(WorldObject.Chocolate, new ObjectData(WorldObject.Chocolate, 17196, 98, 1, 1));    // Per kg.
        data.Add(WorldObject.Coffee, new ObjectData(WorldObject.Coffee, 132, 96, 1, 3));            // For one cup.
        data.Add(WorldObject.Eggs, new ObjectData(WorldObject.Eggs, 822, 68, 16, 15));              // Per egg.
        data.Add(WorldObject.Pasta, new ObjectData(WorldObject.Pasta, 1849, 70, 19, 11));           // Per kg.
        data.Add(WorldObject.Pizza, new ObjectData(WorldObject.Pizza, 1259, 76, 14, 10));           // Per pizza.
        data.Add(WorldObject.Rice, new ObjectData(WorldObject.Rice, 2497, 68, 20, 11));             // Per kg.
        data.Add(WorldObject.Tofu, new ObjectData(WorldObject.Tofu, 2520, 3, 95, 2));               // Per kg.
        data.Add(WorldObject.Chair, new ObjectData(WorldObject.Chair, 2765, 94, 4, 3)); // Per chair; retains previous stage percentages.
        // Temporary visualization values copied from Beef, retaining each detected category.
        foreach (var type in new[] { WorldObject.Table, WorldObject.Computer })
        {
            ObjectData placeholder = data[WorldObject.Beef];
            placeholder.objectType = type;
            data.Add(type, placeholder);
        }
        data.Add(WorldObject.Unknown, new ObjectData(WorldObject. Unknown, 0, 0, 0, 0, 0));         
    }
}

