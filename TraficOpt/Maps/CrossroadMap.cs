namespace TraficOpt.Maps;

public class CrossroadMap : SimulationEngine
{
    private const int GridSize = 20;

    private TraficLight verticalLight;
    private Path verticalPath;


    private TraficLight horizontalLight;
    private Path horizontalPath;

    public override string GetCurrentState(Switcher switcher)
    {
        int[] hRoad = new int[3];
        int[] vRoad = new int[3];
        
        // Track deep queues (cars beyond the detailed sensor range)
        int hQueue = 0;
        int vQueue = 0;

        FillRoadState(switcher.TraficLight1, hRoad, ref hQueue);
        FillRoadState(switcher.TraficLight2, vRoad, ref vQueue);

        string hStr = string.Join(",", hRoad);
        string vStr = string.Join(",", vRoad);
        
        // Discretize Queue: 0-2 -> 0, 3-6 -> 1, 7+ -> 2
        int hQLevel = hQueue > 6 ? 2 : (hQueue > 2 ? 1 : 0);
        int vQLevel = vQueue > 6 ? 2 : (vQueue > 2 ? 1 : 0);

        return $"{switcher.TraficLight1.State}_H[{hStr}]_V[{vStr}]_Q[{hQLevel},{vQLevel}]";
    }

    private void FillRoadState(TraficLight light, int[] segments, ref int queueCount)
    {
        if (light.Path == null) return;

        foreach (var v in light.Path.Vehicles)
        {
            float dist = (float)light.Position - v.Position;

            // Ignore cars that have passed the light
            if (dist <= 0) continue;
            // Deep Queue Detection: Cars beyond 12m
            if (dist > 8)
            {
                continue;
            }
            queueCount++;


            // Detailed Sensor: 0-12m
            int segmentIdx = (int)(dist / 4.0f);
            if (segmentIdx > 2) segmentIdx = 2;

            int speedVal = (int)Math.Round(v.Speed);
            if (speedVal > 5) speedVal = 5;

            if (speedVal > segments[segmentIdx])
            {
                segments[segmentIdx] = speedVal;
            }
        }
    }

    public override void ResetEngine()
    {
        base.ResetEngine();
        
        verticalLight.Timer = 0;
        verticalLight.State = LightState.Green;

        horizontalLight.Timer = 0;
        horizontalLight.State = LightState.Red;
    }

    protected override void InitializeEnvironment()
    {
        for (int x = 0; x < GridSize; x++)
        {
            for (int y = 0; y < GridSize; y++)
            {
                var node = new GridNode { X = x, Y = y };
                Grid[Tuple.Create(x, y)] = node;
            }
        }
        var verticalPathNodes = new List<GridNode>();
        var horizontalPathNodes = new List<GridNode>();
        for (int i = 0; i < GridSize; i++)
        {
            verticalPathNodes.Add(Grid[Tuple.Create(GridSize / 2, i)]);
            horizontalPathNodes.Add(Grid[Tuple.Create(i, GridSize / 2)]);
        }

        var centerNode = Grid[Tuple.Create(GridSize / 2, GridSize / 2)];

        verticalLight = new TraficLight
        {
            Location = centerNode,
            VisualLocation = Grid[Tuple.Create(GridSize / 2 - 1, GridSize / 2 - 3)],
            Position = GridSize / 2,
            State = LightState.Green,
        };
        TraficLights.Add(verticalLight);
        verticalPath = new Path
        {
            Nodes = verticalPathNodes,
            TraficLights = new Dictionary<int, TraficLight> 
            {
                {
                    verticalLight.Position,
                    verticalLight
                }
            },
        };
        Paths.Add(verticalPath);

        horizontalLight = new TraficLight
        {
            Location = centerNode,
            VisualLocation = Grid[Tuple.Create(GridSize / 2 - 3, GridSize / 2 + 1)],
            Position = GridSize / 2,
            State = LightState.Red,
        };
        TraficLights.Add(horizontalLight);
        horizontalPath = new Path
        {
            Nodes = horizontalPathNodes,
            TraficLights = new Dictionary<int, TraficLight>
            {
                {
                    horizontalLight.Position,
                    horizontalLight
                }
            },
        };
        Paths.Add(horizontalPath);

        Switchers.Add(new Switcher { TraficLight1 = horizontalLight, TraficLight2 = verticalLight });

    }

    public override float CalculateReward()
    {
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

    public override string GetName()
    {
        return nameof(CrossroadMap);
    }
}
