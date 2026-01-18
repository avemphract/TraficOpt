using System;
using System.Text;

namespace TraficOpt;

public class TerminalVisualizer
{
    private SimulationEngine _engine;
    private int _gridSize;

    public TerminalVisualizer(SimulationEngine engine, int gridSize)
    {
        _engine = engine;
        _gridSize = gridSize;
        Console.CursorVisible = false;
        Console.Clear();
    }

    public void Render(int episode, int step)
    {
        Console.SetCursorPosition(0, 0);
        var sb = new StringBuilder();

        sb.AppendLine($"--- TraficOpt Simulation ---".PadRight(40));
        sb.AppendLine($"Episode: {episode} | Step: {step}".PadRight(40));
        sb.AppendLine($"Light State: H:{_engine.TraficLights[0].State} | V:{_engine.TraficLights[1].State}".PadRight(40));
        sb.AppendLine($"Vehicles: {_engine.Vehicles.Count}".PadRight(40));
        sb.AppendLine();

        // Build Grid Display buffer
        char[,] buffer = new char[_gridSize, _gridSize];
        for (int y = 0; y < _gridSize; y++)
            for (int x = 0; x < _gridSize; x++)
                buffer[x, y] = ' ';

        foreach (var path in _engine.Paths)
        {
            foreach (var grid in path.Nodes)
            {
                buffer[grid.X, grid.Y] = '.';
            }
        }

        foreach (var v in _engine.Vehicles)
        {
            int vx = (int)Math.Round(v.Position);
            if (v.Path != null && vx >= 0 && vx < v.Path.Nodes.Count)
            {
                var node = v.Path.Nodes[vx];
                char symbol = v.Status == VehicleStatus.Stopping ? 'X' : 'o';
                buffer[node.X, node.Y] = symbol;
            }
        }

        foreach(var traficLight in _engine.TraficLights)
        {
            buffer[traficLight.VisualLocation.X, traficLight.VisualLocation.Y] = traficLight.State switch { LightState.Red => 'R', LightState.TempRed => 'R', LightState.Yellow => 'Y', LightState.Green => 'G'};
        }

        for (int y = 0; y < _gridSize; y++)
        {
            for (int x = 0; x < _gridSize; x++)
            {
                char c = buffer[x, y];
                if (c == 'X') Console.ForegroundColor = ConsoleColor.Red;
                else if (c == 'o') Console.ForegroundColor = ConsoleColor.Yellow;
                else Console.ForegroundColor = ConsoleColor.Gray;

                sb.Append(c);
                sb.Append(' ');
            }
            sb.AppendLine();
        }

        Console.Write(sb.ToString());
        Console.ResetColor();
    }
}