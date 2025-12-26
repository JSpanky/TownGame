public class Troop
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Type { get; set; }
    // If true the troop is garrisoned in a building and should not wander
    public bool IsGarrisoned { get; set; } = false;
}
