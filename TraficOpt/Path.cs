namespace TraficOpt;

public class Path
{
    private static int IdGenerator = 0;

    public int Id { get; } = IdGenerator++;
    public required List<GridNode> Nodes { get; init; }
    public required Dictionary<int,TraficLight> TraficLights { get; init; }
    public List<Vehicle> Vehicles { get; }

    public GridNode StartNode { get => Nodes.First(); }
    public GridNode EndNode { get => Nodes.Last(); }

    public Path()
    {
        Vehicles = new List<Vehicle>();
    }

    public TraficLight NextLight(Vehicle vehicle)
    {
        var vehiclePosition = vehicle.Position;

        var nextLight = TraficLights.Where(i => i.Key > vehicle.Position).FirstOrDefault()?.Value;

        return nextLight;
    }

    public Vehicle? NextVehicle(Vehicle vehicle)
    {
        var nextVehicle = Vehicles.Where(i => i.Position > vehicle.Position).OrderBy(i => i.Position).FirstOrDefault();
        return nextVehicle;
    }
}
