namespace TraficOpt;

public class CrossroadMap : SimulationEngine
{
    private const int GridSize = 20;

    private TraficLight verticalLight;
    private Path verticalPath;


    private TraficLight horizontalLight;
    private Path horizontalPath;

    public override string GetCurrentState(Switcher switcher)
    {
        throw new NotImplementedException();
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


}
