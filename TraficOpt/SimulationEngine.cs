using System.Text;

namespace TraficOpt;

public abstract class SimulationEngine
{
    public List<Vehicle> Vehicles { get; private set; } = new();
    public List<TraficLight> TraficLights { get; private set; } = new();
    public Dictionary<Tuple<int, int>, GridNode> Grid { get; private set; } = new();
    public List<Path> Paths { get; private set; } = new();
        public List<Switcher> Switchers { get; private set; } = new();
        
        public int TotalCarsSpawned { get; private set; } = 0;
    
    
        private Random _random = new Random();
        private const float DeltaTime = 0.5f;
    
        public SimulationEngine()
        {
            InitializeEnvironment();
        }
    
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
                }
            }
        }
    private void UpdateVehicles()
    {
        float minGap = 2.0f; // Minimum safety distance to keep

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

            // 1. Check Vehicle Ahead
            if (nextVehicle != null)
            {
                float dist = nextVehicle.Position - v.Position;
                // If closer than light, this is our primary obstacle
                if (nextTraficLight == null || dist < (nextTraficLight.Position - v.Position))
                {
                    distanceToObstacle = dist;
                    mustStopForObstacle = true; // Always stop for a car
                }
            }

            // 2. Check Traffic Light (if no vehicle is closer)
            if (!mustStopForObstacle && nextTraficLight != null)
            {
                float dist = nextTraficLight.Position - v.Position;
                distanceToObstacle = dist;
                
                // Determine if we *must* stop for this light
                if (nextTraficLight.State == LightState.Red)
                {
                    mustStopForObstacle = true;
                }
                else if (nextTraficLight.State == LightState.Yellow)
                {
                    // Yellow Dilemma: Stop if we can safely do so
                    if (distanceToObstacle > v.StoppingDistance())
                    {
                        mustStopForObstacle = true;
                    }
                    else
                    {
                        mustStopForObstacle = false; // Point of no return -> Go
                    }
                }
                else // Green
                {
                    mustStopForObstacle = false;
                }
            }

            // 3. Apply Control Logic
            if (mustStopForObstacle)
            {
                // We want to stop BEFORE hitting the minGap.
                // Required Distance = StoppingDistance + minGap.
                // If we are within this range, we brake.
                float requiredDistance = v.StoppingDistance() + minGap;
                
                if (distanceToObstacle < requiredDistance)
                {
                    // Smooth braking: The physics engine will reduce speed over time.
                    v.Status = VehicleStatus.Stopping;
                }
                else
                {
                    v.Status = VehicleStatus.Forward;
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

            