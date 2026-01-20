using System.Text;

namespace TraficOpt;

public abstract class SimulationEngine
{
    public const float DeltaTime = 0.25f;

    public List<Vehicle> Vehicles { get; private set; } = new();
    public List<TraficLight> TraficLights { get; private set; } = new();
    public Dictionary<Tuple<int, int>, GridNode> Grid { get; private set; } = new();
    public List<Path> Paths { get; private set; } = new();
    public List<Switcher> Switchers { get; private set; } = new();
    
    public int TotalCarsSpawned { get; private set; } = 0;
    
    
    private Random _random = new Random();
    
    public SimulationEngine()
    {
        InitializeEnvironment();
    }

    public abstract string GetName();
    
    protected abstract void InitializeEnvironment();
    public virtual void ResetEngine()
    {
        Vehicles.Clear();
        TotalCarsSpawned = 0;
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

        return CalculateReward();
    }
    public abstract float CalculateReward();
    
    public abstract string GetCurrentState(Switcher switcher);
    private Dictionary<Path, float> _pathSpawnTimers = new();
    
    private float _baseSpawnInterval = 3.0f; 

    private void SpawnRandomVehicle()
    {
        foreach (var path in Paths)
        {
            if (!_pathSpawnTimers.ContainsKey(path)) _pathSpawnTimers[path] = 0f;
        }

        foreach (var path in Paths)
        {
            _pathSpawnTimers[path] += DeltaTime;

            if (_pathSpawnTimers[path] >= _baseSpawnInterval)
            {
                if (!path.Vehicles.Any(i => (int)i.Position == 0))
                {
                    TotalCarsSpawned++;
                    var vehicle = new Vehicle
                    {
                        Position = 0,
                        Speed = 0,
                        MaxSpeed = 3.0f,
                        Acceleration = 2.0f,
                        Width = 1.0f,
                        Status = VehicleStatus.Forward,
                        Path = path
                    };
                    Vehicles.Add(vehicle);
                    path.Vehicles.Add(vehicle);
                    
                    _pathSpawnTimers[path] = (float)(_random.NextDouble() * 2.0 - 1.0); 
                }
            }
        }
    }
    private void UpdateVehicles()
    {
        float minGap = 1.1f;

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

            float distanceToObstacle = float.MaxValue;
            bool mustStopForObstacle = false;

            if (nextVehicle != null)
            {
                float dist = nextVehicle.Position - v.Position;
                if (nextTraficLight == null || dist < (nextTraficLight.Position - v.Position))
                {
                    distanceToObstacle = dist;
                    mustStopForObstacle = true;
                }
            }

            if (!mustStopForObstacle && nextTraficLight != null)
            {
                float dist = nextTraficLight.Position - v.Position;
                distanceToObstacle = dist;
                
                if (nextTraficLight.State == LightState.Red || nextTraficLight.State == LightState.TempRed)
                {
                    if(distanceToObstacle < 3)
                        mustStopForObstacle = true;
                }
                else if (nextTraficLight.State == LightState.Yellow)
                {
                    if (v.StoppingDistance() < distanceToObstacle && distanceToObstacle < 3)
                    {
                        v.Status = VehicleStatus.Stopping;
                        v.Tick(DeltaTime);
                        continue;
                    }
                }
            }

            if (mustStopForObstacle)
            {
                float requiredDistance = v.StoppingDistance() + minGap;
                
                if (distanceToObstacle < requiredDistance)
                {
                    v.Status = VehicleStatus.Stopping;
                }
                else
                {
                    v.Status = VehicleStatus.Forward;
                }
            }
            else if (v.Status != VehicleStatus.Stopping || !mustStopForObstacle) 
            {
                v.Status = VehicleStatus.Forward;
            }

            v.Tick(DeltaTime);
        }
    }

}

