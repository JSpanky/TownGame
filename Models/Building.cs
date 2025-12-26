public class Building
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Type { get; set; }
    // level of the building (1-based)
    public int Level { get; set; } = 1;

    // Construction state
    public bool IsConstructed { get; set; } = true;
    public float BuildTimeSeconds { get; set; } = 0f;
    public float RemainingBuildTime { get; set; } = 0f;

    // Capacity for housing troops (0 if none)
    public int Capacity { get; set; } = 0;
    // Current number of troops garrisoned in this building
    public int Occupied { get; set; } = 0;

    public bool HasSpace() => Capacity > 0 && Occupied < Capacity;

    public void ApplyDefinition(BuildingTypeDef def)
    {
        if (def == null) return;
        var lv = def.GetLevel(Level);
        BuildTimeSeconds = lv.buildTime;
        RemainingBuildTime = lv.buildTime;
        Capacity = lv.capacity;
    }
}

