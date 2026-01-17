namespace TraficOpt;

public class CrossroadMap : SimulationEngine
{
    private TraficLight verticalTraficLight;
    private TraficLight horizontalTraficLight;
    private const int GridSize = 20;

    private Path verticalPath;
    private Path horizontalPath;

    protected void InitializeEnvironment()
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

        verticalPath = new Path
        {
            Nodes = verticalPathNodes,
            TraficLights = new Dictionary<int, TraficLight> 
            {
                { 
                    GridSize/2, 
                    new TraficLight
                    {
                        Location = centerNode
                    } 
                }
            },
        };

        horizontalPath = new Path
        {
            Nodes = horizontalPathNodes,
            TraficLights = new Dictionary<int, TraficLight>
            {
                {
                    GridSize/2,
                    new TraficLight
                    {
                        Location = centerNode
                    }
                }
            },
        };

        Paths.Add(verticalPath);
        Paths.Add(horizontalPath);
    }
}
