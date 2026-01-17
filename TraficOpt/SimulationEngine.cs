using System.Text;

namespace TraficOpt;

public abstract class SimulationEngine
{
    public List<Vehicle> Vehicles { get; private set; } = new();
    public List<TraficLight> TrafficLights { get; private set; } = new();
    public Dictionary<Tuple<int, int>, GridNode> Grid { get; private set; } = new();
    public List<Path> Paths { get; private set; } = new();
    public List<Switcher> Switchers { get; private set; } = new();


    private Random _random = new Random();
    private const int MaxStepsPerEpisode = 1000;
    private const float DeltaTime = 0.5f; // Simulation step size

    public SimulationEngine()
    {
        InitializeEnvironment();
    }

    protected abstract void InitializeEnvironment();

    public void Train(int episodes)
    {
        for (int e = 0; e < episodes; e++)
        {
            RunEpisode();
            Console.WriteLine($"Episode {e} completed.");
        }
    }

    public void Step(ReinforcedLearningAgent agent)
    {
        if (_random.NextDouble() < 0.5) 
        {
            SpawnRandomVehicle();
        }


        agent.CurrentLightState = TrafficLights[0].State;
        agent.Tick(DeltaTime);

        // 3. Execute Agent Action if changed
        if (Agent.ActionChanged)
        {
            if (Agent.CurrentAction == 1)
            {
                TrafficLights[0].Switch();
                TrafficLights[1].Switch();
            }
            Agent.ActionChanged = false; 
        }

        // 4. Move Vehicles & Update Physics
        UpdateVehicles();
        
        // 5. Update Lights (Timer)
        foreach (var light in TrafficLights) light.Tick(DeltaTime);
    }

    public void RunEpisode()
    {
        // Reset Environment
        Vehicles.Clear();
        // Reset Lights: Horizontal Green, Vertical Red
        TrafficLights[0].State = LightState.Green; 
        TrafficLights[1].State = LightState.Red;
        
        // Episode Loop
        for (int step = 0; step < MaxStepsPerEpisode; step++)
        {
            Step();
        }

        // End of Episode - Train Agent
        Agent.EndEpisodeAndTrain();
    }

    private void SpawnRandomVehicle()
    {


        foreach (var path in Paths)
        {
            if(_random.NextDouble() < 0.5)
            {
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

        foreach (Vehicle v in Vehicles)
        {
            if (v.Path == null)
            {
                Vehicles.Remove(v);
                continue;
            }
            if ((int)v.Position == (v.Path.Nodes.Count - 1))
            {
                Vehicles.Remove(v);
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
                if(distanceSqrt < stoppingDistanceSqrt)
                {
                    v.Status = VehicleStatus.Forward;
                }
                else if(distanceSqrt < stoppingDistanceSqrt * 2)
                {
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

            