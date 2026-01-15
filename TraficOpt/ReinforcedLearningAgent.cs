namespace TraficOpt;

public class ReinforcedLearningAgent
{
    // Internal Knowledge Base
    private Dictionary<Tuple<int, int>, GridNode> _environment = new();
    public List<Vehicle> VehicleList { get; set; } = new();

    // Q-Learning / MC Data
    private Dictionary<string, double[]> _qTable = new();
    private Random _random = new Random();
    
    // State & Decision tracking
    public int CurrentAction { get; private set; } = 0; // 0: Keep, 1: Switch
    public bool ActionChanged { get; set; } = false;

    // Hyperparameters
    private double _epsilon = 1.0; 
    private double _minEpsilon = 0.01;
    private double _epsilonDecayRate = 0.9995;
    private double _gamma = 0.9;
    private double _alpha = 0.1;

    // Timers
    private float _decisionTimer = 0f;
    private const float DecisionInterval = 2.0f; // Make a decision every 2 seconds

    // MC Episode Data
    private List<Tuple<string, int, double>> _currentEpisodeBuffer = new();
    private string _lastState = "";
    private int _lastAction = 0;

    public void Add(int x, int y)
    {
        // Agent builds its own map of the world
        var node = new GridNode { X = x, Y = y };
        _environment[Tuple.Create(x, y)] = node;
    }

    public void Tick(float deltaTime)
    {
        // 1. Epsilon Decay
        if (_epsilon > _minEpsilon)
        {
            _epsilon *= _epsilonDecayRate;
        }

        // 2. Decision Logic
        _decisionTimer += deltaTime;
        if (_decisionTimer >= DecisionInterval)
        {
            _decisionTimer = 0;
            MakeDecision();
        }
    }

    private void MakeDecision()
    {
        // Observe Environment (Internal Sensing)
        string currentState = CalculateState();
        
        // Calculate Reward for the *previous* action taken
        double reward = CalculateReward();

        // Store previous step for Monte Carlo (State, Action, Reward)
        if (!string.IsNullOrEmpty(_lastState))
        {
            _currentEpisodeBuffer.Add(Tuple.Create(_lastState, _lastAction, reward));
        }

        // Select New Action
        int action = GetAction(currentState, 2);
        
        // Update Output
        if (action != CurrentAction)
        {
            CurrentAction = action;
            ActionChanged = true;
        }

        // Update Memory
        _lastState = currentState;
        _lastAction = action;
    }

    private string CalculateState()
    {
        // Agent analyzes the VehicleList relative to its known Environment
        int waitingHorizontal = 0;
        int waitingVertical = 0;
        
        // Assuming we control the center intersection. 
        // We need to find the center from our internal map or assume logic.
        // For simplicity, we assume the map is populated and 20x20.
        int mid = 10; 

        foreach (var v in VehicleList)
        {
            if (v.Status == VehicleStatus.Stopping || v.Speed < 0.5f)
            {
                // Check if vehicle is on a known horizontal road
                if (v.Path != null && v.Path.Count > 0)
                {
                    // Heuristic: If Y is mid, it's horizontal
                    if (v.Path[0].Y == mid) waitingHorizontal++;
                    else waitingVertical++;
                }
            }
        }

        string hState = waitingHorizontal > 2 ? "High" : "Low";
        string vState = waitingVertical > 2 ? "High" : "Low";
        // Note: The agent doesn't intrinsically know the Light State unless we pass it, 
        // but for now we'll stick to Traffic Density state.
        return $"{hState}_{vState}"; 
    }

    private double CalculateReward()
    {
        // Negative reward for total stopped cars
        int stoppedCount = 0;
        foreach (var v in VehicleList)
        {
            if (v.Status == VehicleStatus.Stopping || v.Speed < 0.1f)
            {
                stoppedCount++;
            }
        }
        return -stoppedCount;
    }

    public int GetAction(string state, int actionCount)
    {
        if (!_qTable.ContainsKey(state))
        {
            _qTable[state] = new double[actionCount];
        }

        if (_random.NextDouble() < _epsilon)
        {
            return _random.Next(actionCount);
        }

        var qValues = _qTable[state];
        return Array.IndexOf(qValues, qValues.Max());
    }

    public void EndEpisodeAndTrain()
    {
        // Final reward step
        if (!string.IsNullOrEmpty(_lastState))
        {
            double reward = CalculateReward();
            _currentEpisodeBuffer.Add(Tuple.Create(_lastState, _lastAction, reward));
        }

        TrainMonteCarlo(_currentEpisodeBuffer);
        _currentEpisodeBuffer.Clear();
        _lastState = "";
    }

    private void TrainMonteCarlo(List<Tuple<string, int, double>> episode)
    {
        double G = 0;
        for (int i = episode.Count - 1; i >= 0; i--)
        {
            var step = episode[i];
            var state = step.Item1;
            var action = step.Item2;
            var reward = step.Item3;

            G = _gamma * G + reward;

            if (!_qTable.ContainsKey(state))
            {
                _qTable[state] = new double[2];
            }

            _qTable[state][action] += _alpha * (G - _qTable[state][action]);
        }
    }
}
