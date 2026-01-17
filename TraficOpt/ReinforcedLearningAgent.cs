namespace TraficOpt;

public class ReinforcedLearningAgent
{
    public SimulationEngine SimulationEngine { get; set; } = new CrossroadMap();
    public List<Vehicle> VehicleList { get; set; } = new();

    // Q-Learning / MC Data
    private Dictionary<string, double[]> _qTable = new();
    private Random _random = new Random();
    
    // State & Decision tracking
    public int CurrentAction { get; private set; } = 0; // 0: Keep, 1: Switch
    public bool ActionChanged { get; set; } = false;
    public LightState CurrentLightState { get; set; } // Input from Environment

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
        // 1. Initialize "Road Grids"
        // We use 3 segments per approach to represent Position.
        // Index 0: Near Light (0-3 units)
        // Index 1: Mid Approach (3-6 units)
        // Index 2: Far Approach (6-9 units)
        // Value: Max Speed in that segment (0 to 5)
        int[] hRoad = new int[] { 0, 0, 0 };
        int[] vRoad = new int[] { 0, 0, 0 };

        int mid = 10;
        float maxDist = 9.0f; 

        foreach (var v in VehicleList)
        {
            // 2. Calculate Distance to Center
            // We only care about incoming traffic
            // Find current index
            int idx = (int)v.Position;
            if (idx < 0 || idx >= v.Path.Count) continue;

            GridNode currentNode = v.Path[idx];
            float dist = Math.Abs(currentNode.X - mid) + Math.Abs(currentNode.Y - mid);

            // Ignore cars moving away from intersection or too far
            if (dist > maxDist) continue;

            // 3. Map Distance to Segment Index (Position)
            // Dist 0-3 -> Seg 0
            // Dist 3-6 -> Seg 1
            // Dist 6-9 -> Seg 2
            int segmentIdx = (int)(dist / 3.0f);
            if (segmentIdx > 2) segmentIdx = 2; // Clamp

            // 4. Determine Speed Value
            int speedVal = (int)Math.Round(v.Speed);
            if (speedVal > 5) speedVal = 5; // Cap at 5

            // 5. Fill the Grid
            bool isHorizontal = (v.Path[0].Y == mid);
            
            if (isHorizontal)
            {
                // We track the MAX speed in a segment (e.g., if a car is stopped, 0, but another is flying, 5)
                // Actually, for traffic logic, seeing a STOPPED car is most critical.
                // However, user asked for "Set Speed". Let's store the MAX speed to detect incoming flow,
                // BUT if there is a stopped car (Speed 0), that's a special blockage.
                // Let's stick to strict Max Speed for now as requested. 
                // Wait, if I have a stopped car (0) and no other car, Max is 0. 
                // If I have a fast car (5), Max is 5. This works.
                if (speedVal > hRoad[segmentIdx]) hRoad[segmentIdx] = speedVal;
            }
            else
            {
                if (speedVal > vRoad[segmentIdx]) vRoad[segmentIdx] = speedVal;
            }
        }

        // 6. Construct State String
        // Format: "LightState_H[s0,s1,s2]_V[s0,s1,s2]"
        string hStr = string.Join(",", hRoad);
        string vStr = string.Join(",", vRoad);

        return $"{CurrentLightState}_H[{hStr}]_V[{vStr}]";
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
