using System.Text;

namespace TraficOpt;

public abstract class SimulationEngine
{
    public List<Vehicle> Vehicles { get; private set; } = new();
    public List<TraficLight> TraficLights { get; private set; } = new();
    public Dictionary<Tuple<int, int>, GridNode> Grid { get; private set; } = new();
    public List<Path> Paths { get; private set; } = new();
    public List<Switcher> Switchers { get; private set; } = new();


    private Random _random = new Random();
    private const float DeltaTime = 0.2f;

    public SimulationEngine()
    {
        InitializeEnvironment();
    }

    protected abstract void InitializeEnvironment();
    public virtual void ResetEngine()
    {
        Vehicles.Clear();
        foreach (var path in Paths)
        {
            path.Vehicles.Clear();
        }
    }
    public float Step()
    {
        SpawnRandomVehicle();

        UpdateVehicles();
        
        foreach (var light in TraficLights) 
            light.Tick(DeltaTime);

        int stoppedCount = 0;
        foreach (var v in Vehicles)
        {
            if (v.Status == VehicleStatus.Stopping || v.Speed < 0.1f)
            {
                stoppedCount++;
            }
        }
        return -stoppedCount;
    }

    public abstract string GetCurrentState(Switcher switcher);

    private void SpawnRandomVehicle()
    {
        foreach (var path in Paths)
        {
            if(_random.NextDouble() < 0.1)
            {
                var vehicle = new Vehicle
                {
                    Position = 0,
                    Speed = 0,
                    MaxSpeed = 1.0f,
                    Acceleration = 4.0f,
                    Width = 1.0f,
                    Status = VehicleStatus.Forward,
                    Path = path
                };
                Vehicles.Add(vehicle);
                path.Vehicles.Add(vehicle);
            }
        } 
    }

    private void UpdateVehicles()
    {
        for (int i = Vehicles.Count - 1; i >= 0; i--)
        {
            Vehicle v = Vehicles[i];
            if (v.Path == null)
            {
                Vehicles.RemoveAt(i);
                continue;
            }
            if ((int)v.Position >= (v.Path.Nodes.Count - 1))
            {
                Vehicles.RemoveAt(i);
                v.Path.Vehicles.Remove(v);
                continue;
            }

            var nextTraficLight = v.Path.NextLight(v);
            var nextVehicle = v.Path.NextVehicle(v);

            if(nextVehicle != null && (nextTraficLight == null || nextVehicle.Position < nextTraficLight.Position))
            {
                var distanceSqrt = Math.Pow(nextVehicle.Position - v.Position, 2);
                var stoppingDistanceSqrt = Math.Pow(v.StoppingDistance(), 2);
                if (distanceSqrt < stoppingDistanceSqrt)
                {
                    v.Status = VehicleStatus.Forward;
                }
                else if (distanceSqrt < stoppingDistanceSqrt * 2)
                {
                    v.Status = VehicleStatus.Stopping;
                }
                else
                {
                    v.Status = VehicleStatus.Forward;
                }
            }
            else if(nextTraficLight != null && (nextVehicle == null || nextTraficLight.Position < nextVehicle.Position))
            {
                var distanceSqrt = Math.Pow(nextTraficLight.Position - v.Position, 2);
                var stoppingDistanceSqrt = Math.Pow(v.StoppingDistance(), 2);
                switch (nextTraficLight.State)
                {
                    case LightState.Red:
                        if (distanceSqrt < stoppingDistanceSqrt)
                            v.Status = VehicleStatus.Stopping;
                        else
                        {
                            v.Status = VehicleStatus.Forward;
                        }
                        break;

                    case LightState.Yellow:
                        if (distanceSqrt < (stoppingDistanceSqrt))
                        {
                            v.Status = VehicleStatus.Forward;
                        }
                        else if (distanceSqrt < stoppingDistanceSqrt)
                        {
                            v.Status = VehicleStatus.Stopping;
                        }
                        else
                        {
                            v.Status = VehicleStatus.Forward;
                        }
                        break;
                    case LightState.Green:
                        v.Status = VehicleStatus.Forward;
                        break;
                }
            }
            else
            {
                v.Status = VehicleStatus.Forward;
            }
            v.Tick(DeltaTime);
        }

    }

}

            