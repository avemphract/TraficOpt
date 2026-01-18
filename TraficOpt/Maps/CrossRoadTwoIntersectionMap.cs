namespace TraficOpt.Maps;

public class CrossRoadTwoIntersectionMap : SimulationEngine
{
    private const int GridSize = 20;

    private TraficLight verticalLight1;
    private Path verticalPath1;

    private TraficLight verticalLight2;
    private Path verticalPath2;


    private TraficLight horizontalLight1;
    private TraficLight horizontalLight2;
    private Path horizontalPath;

    public override string GetCurrentState(Switcher switcher)
    {
        int[] hRoad = new int[3];
        int[] vRoad = new int[3];
        
        int hQueue = 0;
        int vQueue = 0;

        FillRoadState(switcher.TraficLight1, hRoad, ref hQueue);
        FillRoadState(switcher.TraficLight2, vRoad, ref vQueue);

        string hStr = string.Join(",", hRoad);
        string vStr = string.Join(",", vRoad);
        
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

            if (dist <= 0) continue;

            if (dist > 8)
            {
                continue;
            }
            queueCount++;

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

        verticalLight1.Timer = 0;
        verticalLight1.State = LightState.Green;

        horizontalLight1.Timer = 0;
        horizontalLight1.State = LightState.Red;

        verticalLight2.Timer = 0;
        verticalLight2.State = LightState.Green;

        horizontalLight2.Timer = 0;
        horizontalLight2.State = LightState.Red;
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
        
        // 1. Horizontal Path (Y = GridSize / 2 = 10)
        var horizontalPathNodes = new List<GridNode>();
        for (int i = 0; i < GridSize; i++)
        {
            horizontalPathNodes.Add(Grid[Tuple.Create(i, GridSize / 2)]);
        }

        // Intersection 1: X = GridSize / 3 = 6, Y = 10
        var intersectionGrid1 = Grid[Tuple.Create(GridSize / 3, GridSize / 2)];
        
        // Intersection 2: X = GridSize / 3 * 2 = 13, Y = 10
        var intersectionGrid2 = Grid[Tuple.Create(GridSize / 3 * 2, GridSize / 2)];

        horizontalLight1 = new TraficLight
        {
            Location = intersectionGrid1,
            VisualLocation = Grid[Tuple.Create(GridSize / 3 * 2 - 2, GridSize / 2 + 1)],
            Position = GridSize / 3,
            State = LightState.Red,
        };
        TraficLights.Add(horizontalLight1);

        horizontalLight2 = new TraficLight
        {
            Location = intersectionGrid2,
            VisualLocation = Grid[Tuple.Create(GridSize / 3 * 2 + 2, GridSize / 2 + 1)],
            Position = GridSize / 3 * 2,
            State = LightState.Red,
        };
        TraficLights.Add(horizontalLight2);

        horizontalPath = new Path
        {
            Nodes = horizontalPathNodes,
            TraficLights = new Dictionary<int, TraficLight>
            {
                {
                    horizontalLight1.Position,
                    horizontalLight1
                },
                {
                    horizontalLight2.Position,
                    horizontalLight2
                },
            },
        };
        Paths.Add(horizontalPath);

        // 2. Vertical Paths (Iterate Y)
        var verticalPathNodes1 = new List<GridNode>();
        var verticalPathNodes2 = new List<GridNode>();
        
        for (int i = 0; i < GridSize; i++)
        {
            // Vertical 1: X = 6
            verticalPathNodes1.Add(Grid[Tuple.Create(GridSize / 3, i)]);
            
            // Vertical 2: X = 13
            verticalPathNodes2.Add(Grid[Tuple.Create(GridSize / 3 * 2, i)]);
        }


        verticalLight1 = new TraficLight
        {
            Location = intersectionGrid1,
            VisualLocation = Grid[Tuple.Create(GridSize / 3 - 1, GridSize / 2 + 2)],
            Position = GridSize / 2,
            State = LightState.Green,
        };
        TraficLights.Add(verticalLight1);
        verticalPath1 = new Path
        {
            Nodes = verticalPathNodes1,
            TraficLights = new Dictionary<int, TraficLight>
            {
                {
                    verticalLight1.Position,
                    verticalLight1
                }
            },
        };
        Paths.Add(verticalPath1);


        verticalLight2 = new TraficLight
        {
            Location = intersectionGrid2,
            VisualLocation = Grid[Tuple.Create(GridSize / 3 * 2 - 1, GridSize / 2 + 2)],
            Position = GridSize / 2, // At Y=10
            State = LightState.Green,
        };
        TraficLights.Add(verticalLight2);
        verticalPath2 = new Path
        {
            Nodes = verticalPathNodes2,
            TraficLights = new Dictionary<int, TraficLight>
            {
                {
                    verticalLight2.Position,
                    verticalLight2
                }
            },
        };
        Paths.Add(verticalPath2);


        Switchers.Add(new Switcher { TraficLight1 = horizontalLight1, TraficLight2 = verticalLight1 });
        Switchers.Add(new Switcher { TraficLight1 = horizontalLight2, TraficLight2 = verticalLight2 });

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
        return nameof(CrossRoadTwoIntersectionMap);
    }
}
