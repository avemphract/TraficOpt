namespace TraficOpt;

public class ReinforcedLearningAgent
{
    public required List<Switcher> Switchers { get; set; }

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

    public int GetAction(string state)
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
