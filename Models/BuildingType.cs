using System.Collections.Generic;

public class BuildingLevelDef
{
    public float buildTime { get; set; }
    public int capacity { get; set; }
}

public class BuildingTypeDef
{
    public string displayName { get; set; }
    public List<BuildingLevelDef> levels { get; set; } = new List<BuildingLevelDef>();

    public BuildingLevelDef GetLevel(int level)
    {
        if (level <= 0) level = 1;
        if (levels == null || levels.Count == 0) return new BuildingLevelDef { buildTime = 0, capacity = 0 };
        int idx = System.Math.Min(levels.Count, level) - 1;
        return levels[idx];
    }
}
