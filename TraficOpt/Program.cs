using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.SignalR;

namespace TraficOpt
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Initializing TraficOpt Simulation...");
            
            var engine = new SimulationEngine();
            var visualizer = new TerminalVisualizer(engine, 20); // GridSize 20

            Console.WriteLine("Starting Training...");
            
            int episodes = 100;
            for (int e = 0; e < episodes; e++)
            {
                // We need to manually run the episode loop here to inject visualization
                // Or modify SimulationEngine to accept a callback/event.
                // For simplicity, let's just modify the RunEpisode inside Engine or 
                // re-implement the loop here if Engine exposes enough.
                
                // Better: Let's run the engine's Train method but we won't see realtime visuals 
                // unless we inject a renderer.
                
                // Let's manually run an episode here:
                engine.Vehicles.Clear();
                engine.TrafficLights[0].State = LightState.Green;
                engine.TrafficLights[1].State = LightState.Red;
                
                for (int step = 0; step < 500; step++) // 500 steps per episode
                {
                    // 1. Simulation Step
                    // We need access to internal step logic or duplicate it.
                    // Ideally, SimulationEngine should have a 'Step()' method.
                    engine.Step(); 

                    // 2. Render
                    visualizer.Render(e, step);
                    
                    // 3. Delay for visual
                    await Task.Delay(50); 
                }
                
                engine.Agent.EndEpisodeAndTrain();
            }
        }
    }
}
