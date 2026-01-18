using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.SignalR;
using TraficOpt.Maps;
using ScottPlot;

namespace TraficOpt
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Initializing TraficOpt Simulation...");
            
            //var engine = new CrossRoadTwoIntersectionMap();
            var engine = new CrossroadMap();
            var agent = new ReinforcedLearningAgent();

            var visualizer = new TerminalVisualizer(engine, 20); // GridSize 20

            Console.WriteLine("Starting Training...");
            
            List<double> rewardHistory = new List<double>();
            
            int episodes = 100;
            for (int e = 0; e < episodes; e++)
            {
                engine.ResetEngine();

                // Track the most recent state and action for each switcher
                var currentStates = engine.Switchers.ToDictionary(s => s, s => (State: "Init", Action: PossibleAction.STAY));
                double totalEpisodeReward = 0;

                for (int step = 0; step < 500; step++) // 500 steps per episode
                {
                    if (step % (3 / SimulationEngine.DeltaTime + 1) == 0)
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
                    totalEpisodeReward += reward;
                    
                    // Create a snapshot of current switcher data to store in history
                    var snapshot = currentStates.Select(kvp => (Switcher: kvp.Key, kvp.Value.State, kvp.Value.Action)).ToList();
                    agent.AddRecord(snapshot, reward);

                    if (step % 1000 == -1)
                    {
                        // 2. Render
                        visualizer.Render(e, step);

                        // 3. Delay for visual
                        await Task.Delay(50);
                    }
                }
                int policyChanges = agent.TrainMonteCarlo();
                
                // Logging
                double averageRewardPerCar = engine.TotalCarsSpawned > 0 ? totalEpisodeReward / engine.TotalCarsSpawned : 0;
                rewardHistory.Add(averageRewardPerCar);
                if (e % 100 == 0)
                {

                    Console.SetCursorPosition(0, Console.WindowHeight - 2);
                    Console.WriteLine($"Episode {e}: Total: {totalEpisodeReward:F0} | Avg/Car: {averageRewardPerCar:F2} | Cars: {engine.TotalCarsSpawned} | Policy Changes: {policyChanges}/{agent.GetTotalPolicy()}  ");
                    await Task.Delay(1000);
                }
            }

            // Export Data & Plot
            string exportName = $"training_results_{engine.GetName()}";
            File.WriteAllLines($"{exportName}.csv", rewardHistory.Select((r, i) => $"{i},{r}"));
            Console.WriteLine("Training data saved to training_results.csv");
            
            // Generate Plot with ScottPlot
            var plt = new Plot();
            double[] xs = Enumerable.Range(0, rewardHistory.Count).Select(x => (double)x).ToArray();
            double[] ys = rewardHistory.ToArray();
            
            plt.Add.Scatter(xs, ys);
            plt.Title("Training Progress (Average Reward Per Car)");
            plt.XLabel("Episode");
            plt.YLabel("Avg Reward");
            
            // Save
            string plotPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), $"{exportName}.png");
            plt.SavePng(plotPath, 800, 600);
            Console.WriteLine($"Plot saved to: {plotPath}");

            Console.WriteLine("Press Enter to start Final Test...");
            Console.ReadLine();

            // FINAL EXPLOITATION TEST
            Console.Clear();
            Console.WriteLine("--- STARTING FINAL EXPLOITATION TEST (Epsilon = 0) ---");
            await Task.Delay(2000);
            
            agent.Epsilon = 0; // Pure exploitation
            engine.ResetEngine();
            double finalReward = 0;

            var finalStates = engine.Switchers.ToDictionary(s => s, s => (State: "Init", Action: PossibleAction.STAY));

            for (int step = 0; step < 1000; step++) // Longer test run
            {
                if (step % (3 / SimulationEngine.DeltaTime + 1) == 0)
                {
                    foreach (var switcher in engine.Switchers)
                    {
                        var state = engine.GetCurrentState(switcher);
                        var action = agent.GetAction(switcher, state);
                        if (action == PossibleAction.SWITCH) switcher.Switch();
                    }
                }
                finalReward += engine.Step();
                visualizer.Render(999, step); // 999 as ID for final test
                await Task.Delay(50);
            }

            Console.SetCursorPosition(0, Console.WindowHeight - 2);
            double finalAvg = engine.TotalCarsSpawned > 0 ? finalReward / engine.TotalCarsSpawned : 0;
            Console.WriteLine($"FINAL TEST COMPLETE. Avg/Car: {finalAvg:F2}      ");
            Console.ReadLine();
        }
    }
}