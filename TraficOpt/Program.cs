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
            
            var engine = new CrossroadMap();
            var agent = new ReinforcedLearningAgent();

            var visualizer = new TerminalVisualizer(engine, 20); // GridSize 20

            Console.WriteLine("Starting Training...");
            
            int episodes = 100;
            for (int e = 0; e < episodes; e++)
            {
                engine.ResetEngine();

                // Track the most recent state and action for each switcher
                var currentStates = engine.Switchers.ToDictionary(s => s, s => (State: "Init", Action: PossibleAction.STAY));

                for (int step = 0; step < 500; step++) // 500 steps per episode
                {
                    if (step % 500 == 0)
                    {
                        foreach (var switcher in engine.Switchers)
                        {
                            var state = engine.GetCurrentState(switcher);
                            var action = agent.GetAction(switcher, state);
                            if (action == PossibleAction.SWITCH)
                            {
                                switcher.Switch();
                            }
                            currentStates[switcher] = (state, action);
                        }
                    }
                    
                    var reward = engine.Step();
                    
                    // Create a snapshot of current switcher data to store in history
                    var snapshot = currentStates.Select(kvp => (Switcher: kvp.Key, kvp.Value.State, kvp.Value.Action)).ToList();
                    agent.AddRecord(snapshot, reward);


                    // 2. Render
                    visualizer.Render(e, step);
                    
                    // 3. Delay for visual
                    await Task.Delay(50); 
                }
                agent.TrainMonteCarlo();
            }
        }
    }
}
