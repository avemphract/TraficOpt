using System.Text;

namespace TraficOpt;

public class SimulationEngine
{
    public List<Vehicle> Vehicles { get; private set; } = new();
    public List<TraficLight> TrafficLights { get; private set; } = new();
    public ReinforcedLearningAgent Agent { get; private set; }
    public Dictionary<Tuple<int, int>, GridNode> Grid { get; private set; } = new();

    private Random _random = new Random();
    private const int MaxStepsPerEpisode = 1000;
    private const float DeltaTime = 0.5f; // Simulation step size
    private const int GridSize = 20;

    public SimulationEngine()
    {
        Agent = new ReinforcedLearningAgent();
        InitializeEnvironment();
    }

    private void InitializeEnvironment()
    {
        // 1. Create Grid Nodes
        for (int x = 0; x < GridSize; x++)
        {
            for (int y = 0; y < GridSize; y++)
            {
                var node = new GridNode { X = x, Y = y };
                Grid[Tuple.Create(x, y)] = node;
                
                // Agent Sensing: Register node
                Agent.Add(x, y);
            }
        }

        // 2. Create Traffic Light at center (10, 10)
        var centerNode = Grid[Tuple.Create(GridSize / 2, GridSize / 2)];
        TrafficLights.Add(new TraficLight(1, centerNode));
        
        // Agent Sensing: Register Vehicles List
        Agent.VehicleList = Vehicles;
    }

    public void Train(int episodes)
    {
        for (int e = 0; e < episodes; e++)
        {
            RunEpisode();
            Console.WriteLine($"Episode {e} completed.");
        }
    }

    public void RunEpisode()
    {
        // Reset Environment
        Vehicles.Clear();
        foreach (var light in TrafficLights) light.State = LightState.Red; 
        
        // Episode Loop
        for (int step = 0; step < MaxStepsPerEpisode; step++)
        {
            // 1. Spawn Vehicles (Randomly)
            if (_random.NextDouble() < 0.1) 
            {
                SpawnRandomVehicle();
            }

            // 2. Agent Update (Sensing & Decision)
            // The Agent decides internally when to act inside Tick
            Agent.Tick(DeltaTime);

            // 3. Execute Agent Action if changed
            if (Agent.ActionChanged)
            {
                // Action 1: Switch Light. Action 0: Keep.
                if (Agent.CurrentAction == 1)
                {
                     TrafficLights[0].Switch();
                }
                Agent.ActionChanged = false; // Reset flag
            }

            // 4. Move Vehicles & Update Physics
            UpdateVehicles();
            
            // 5. Update Lights (Timer)
            foreach (var light in TrafficLights) light.Tick(DeltaTime);
        }

        // End of Episode - Train Agent
        Agent.EndEpisodeAndTrain();
    }

    private void SpawnRandomVehicle()
    {
        // Simple Logic: Spawn at edges, set path to opposite edge
        // Directions: 0: West->East, 1: East->West, 2: North->South, 3: South->North
        int direction = _random.Next(4);
        var path = new List<GridNode>();
        int startX = 0, startY = 0;

        int mid = GridSize / 2;

        switch (direction)
        {
            case 0: // W -> E
                startX = 0; startY = mid;
                for (int x = 0; x < GridSize; x++) path.Add(Grid[Tuple.Create(x, mid)]);
                break;
            case 1: // E -> W
                startX = GridSize - 1; startY = mid;
                for (int x = GridSize - 1; x >= 0; x--) path.Add(Grid[Tuple.Create(x, mid)]);
                break;
            case 2: // N -> S
                startX = mid; startY = 0;
                for (int y = 0; y < GridSize; y++) path.Add(Grid[Tuple.Create(mid, y)]);
                break;
            case 3: // S -> N
                startX = mid; startY = GridSize - 1;
                for (int y = GridSize - 1; y >= 0; y--) path.Add(Grid[Tuple.Create(mid, y)]);
                break;
        }

        var vehicle = new Vehicle
        {
            Position = 0,
            Speed = 0,
            MaxSpeed = 5.0f,
            Acceleration = 2.0f,
            Width = 1.0f,
            Status = VehicleStatus.Forward,
            Path = path
        };
        Vehicles.Add(vehicle);
    }

    private void UpdateVehicles()
    {
        var mid = GridSize / 2;
        var centerNode = Grid[Tuple.Create(mid, mid)];
        var light = TrafficLights[0]; // Assuming 1 light at center

        for (int i = Vehicles.Count - 1; i >= 0; i--)
        {
            var v = Vehicles[i];
            
            // Basic Collision/Traffic Light Logic
            // Check if vehicle is approaching the intersection
            // Find current node index
            // Assuming Resolution 1.0, Position roughly maps to Path index.
            int currentPathIndex = (int)v.Position;
            if (currentPathIndex >= v.Path.Count - 1)
            {
                Vehicles.RemoveAt(i); // Reached destination
                continue;
            }

            GridNode nextNode = v.Path[currentPathIndex + 1];

            // Check if next node is the intersection (Light)
            bool approachingLight = nextNode == centerNode;
            
            if (approachingLight)
            {
                // Determine if light allows passage
                // Horizontal Roads: Y = mid. Vertical Roads: X = mid.
                bool isHorizontal = v.Path[0].Y == mid && v.Path[1].Y == mid;
                
                // Light Logic:
                // State Green: Let's say Green means Horizontal moves.
                // State Red: Vertical moves.
                bool greenForMe = (light.State == LightState.Green && isHorizontal) ||
                                  (light.State == LightState.Red && !isHorizontal);

                if (!greenForMe)
                {
                    // Stop before intersection
                     v.Status = VehicleStatus.Stopping;
                }
                else
                {
                    v.Status = VehicleStatus.Forward;
                }
            }
            else
            {
                // Simple car following logic could go here
                 v.Status = VehicleStatus.Forward;
            }

                        v.Tick(DeltaTime);

                    }

                }

            }

            