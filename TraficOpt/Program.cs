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
            
            var engine = new CrossRoadTwoIntersectionMap();
            //var engine = new CrossroadMap();
            var agent = new ReinforcedLearningAgent();

            var visualizer = new TerminalVisualizer(engine, 20); // GridSize 20

            Console.WriteLine("Starting Training...");
            
            List<double> rewardHistory = new List<double>();
            List<int> policyChangeHistory = new List<int>();
            
            int episodes = 100;
            for (int e = 0; e < episodes; e++)
            {
                engine.ResetEngine();

                var currentStates = engine.Switchers.ToDictionary(s => s, s => (State: "Init", Action: PossibleAction.STAY));
                double totalEpisodeReward = 0;

                for (int step = 0; step < 1000; step++)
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
                    
                    var snapshot = currentStates.Select(kvp => (Switcher: kvp.Key, kvp.Value.State, kvp.Value.Action)).ToList();
                    agent.AddRecord(snapshot, reward);

                    if (step % 1000 == -1)
                    {
                        visualizer.Render(e, step);

                        await Task.Delay(50);
                    }
                }
                int policyChanges = agent.TrainMonteCarlo();
                policyChangeHistory.Add(policyChanges);
                
                double averageRewardPerCar = engine.TotalCarsSpawned > 0 ? totalEpisodeReward / engine.TotalCarsSpawned : 0;
                rewardHistory.Add(averageRewardPerCar);
                if (e % 100 == 0)
                {
                    int top = Math.Max(0, Console.WindowHeight - 2);
                    Console.SetCursorPosition(0, top);
                    Console.WriteLine($"Episode {e}: Total: {totalEpisodeReward:F0} | Avg/Car: {averageRewardPerCar:F2} | Cars: {engine.TotalCarsSpawned} | Policy Changes: {policyChanges}/{agent.GetTotalPolicy()}  ");
                    await Task.Delay(1000);
                }
            }

            string exportName = $"training_results_{engine.GetName()}";
            File.WriteAllLines($"{exportName}.csv", rewardHistory.Select((r, i) => $"{i},{r}"));
            Console.WriteLine("Training data saved to training_results.csv");
            
            var plt = new Plot();
            double[] xs = Enumerable.Range(0, rewardHistory.Count).Select(x => (double)x).ToArray();
            double[] ys = rewardHistory.ToArray();
            
            plt.Add.Scatter(xs, ys);
            plt.Title("Training Progress (Average Reward Per Car)");
            plt.XLabel("Episode");
            plt.YLabel("Avg Reward");
            
            string plotPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), $"{exportName}.png");
            plt.SavePng(plotPath, 800, 600);
            Console.WriteLine($"Plot saved to: {plotPath}");

            string policyExportName = $"policy_changes_{engine.GetName()}";
            File.WriteAllLines($"{policyExportName}.csv", policyChangeHistory.Select((p, i) => $"{i},{p}"));
            Console.WriteLine("Policy change data saved to policy_changes.csv");

            var policyPlt = new Plot();
            double[] policyXs = Enumerable.Range(0, policyChangeHistory.Count).Select(x => (double)x).ToArray();
            double[] policyYs = policyChangeHistory.Select(p => (double)p).ToArray();

            policyPlt.Add.Scatter(policyXs, policyYs);
            policyPlt.Title("Policy Changes Per Episode");
            policyPlt.XLabel("Episode");
            policyPlt.YLabel("Policy Changes");

            string policyPlotPath = System.IO.Path.Combine(Directory.GetCurrentDirectory(), $"{policyExportName}.png");
            policyPlt.SavePng(policyPlotPath, 800, 600);
            Console.WriteLine($"Policy change plot saved to: {policyPlotPath}");


            Console.WriteLine("Press Enter to start Final Test...");
            Console.ReadLine();

            Console.Clear();
            Console.WriteLine("--- STARTING FINAL EXPLOITATION TEST (Epsilon = 0) ---");
            await Task.Delay(2000);
            
            agent.Epsilon = 0;
            engine.ResetEngine();
            double finalReward = 0;

            var finalStates = engine.Switchers.ToDictionary(s => s, s => (State: "Init", Action: PossibleAction.STAY));

            for (int step = 0; step < 1000; step++)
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
                visualizer.Render(999, step);
                await Task.Delay(50);
            }

            int finalTop = Math.Max(0, Console.WindowHeight - 2);
            Console.SetCursorPosition(0, finalTop);
            double finalAvg = engine.TotalCarsSpawned > 0 ? finalReward / engine.TotalCarsSpawned : 0;
            Console.WriteLine($"FINAL TEST COMPLETE. Avg/Car: {finalAvg:F2}      ");
            Console.ReadLine();
        }
    }
}