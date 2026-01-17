namespace TraficOpt;

public class Path
{
    private static int IdGenerator = 0;

    public int Id { get; } = IdGenerator++;
    public required List<GridNode> Nodes { get; init; }
    public required Dictionary<int,TraficLight> TraficLights 
    { 
        get => _traficLights;
        init
        {
            _traficLights = value; 
            foreach (var item in _traficLights)
            {
                item.Value.Path = this;
            }
        } 
    }

    public List<Vehicle> Vehicles { get; }

    public GridNode StartNode { get => Nodes.First(); }
    public GridNode EndNode { get => Nodes.Last(); }

    private Dictionary<int, TraficLight> _traficLights;

    public Path()
    {
        Vehicles = new List<Vehicle>();
    }

    public TraficLight? NextLight(Vehicle vehicle)
    {
        var nextLightEntry = TraficLights
            .Where(i => i.Key > vehicle.Position)
            .OrderBy(i => i.Key)
            .Cast<KeyValuePair<int, TraficLight>?>()
            .FirstOrDefault();

        return nextLightEntry?.Value;
    }

    public Vehicle? NextVehicle(Vehicle vehicle)
    {
        var nextVehicle = Vehicles.Where(i => i.Position > vehicle.Position).OrderBy(i => i.Position).FirstOrDefault();
        return nextVehicle;
    }
}
