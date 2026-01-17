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

                List<(Switcher Switcher, string State, PossibleAction Action)> stepRecord = engine.Switchers.Select(i => (Switcher: i, State: string.Empty, Action: PossibleAction.STAY)).ToList();

                for (int step = 0; step < 500; step++) // 500 steps per episode
                {
                    if (step % 6 == 0)
                    {
                        foreach (var switcher in engine.Switchers)
                        {
                            var state = engine.GetCurrentState(switcher);
                            var action = agent.GetAction(switcher, state);
                            if (action == PossibleAction.SWITCH)
                            {
                                switcher.Switch();
                            }
                            var record = stepRecord.First(i => i.Switcher == switcher);
                            record.State = state;
                            record.Action = action;

                        }
                    }
                    var reward = engine.Step();
                    agent.AddRecord(stepRecord, reward);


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
