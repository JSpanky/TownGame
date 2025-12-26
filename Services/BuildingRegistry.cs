using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

public static class BuildingRegistry
{
    private static Dictionary<string, BuildingTypeDef> defs;
    private static readonly string path = Path.Combine("Assets", "buildings.json");

    public static void EnsureLoaded()
    {
        if (defs != null) return;
        defs = new Dictionary<string, BuildingTypeDef>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(path)) return;
            var text = File.ReadAllText(path);
            defs = JsonSerializer.Deserialize<Dictionary<string, BuildingTypeDef>>(text) ?? defs;
        }
        catch
        {
            // ignore on error, keep empty defs
        }
    }

    public static BuildingTypeDef Get(string typeName)
    {
        EnsureLoaded();
        if (typeName == null) return null;
        defs.TryGetValue(typeName, out var def);
        return def;
    }
}
