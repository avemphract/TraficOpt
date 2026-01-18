namespace TraficOpt;

public class ReinforcedLearningAgent
{

    private Random _random = new Random();
    // Q-Learning / MC Data
    private Dictionary<Switcher, Dictionary<string, Dictionary<PossibleAction, double>>> _qTable = new();

    // Hyperparameters
    public double Epsilon { get => _epsilon; set => _epsilon = value; }
    private double _epsilon = 1.0; 
    private double _minEpsilon = 0.01;
    private readonly double _epsilonDecayRate = 0.9995;
    private double _gamma = 0.9;
    private double _alpha = 0.1;


    // MC Episode Data
    private readonly List<Tuple<string, int, double>> _currentEpisodeBuffer = new();
    private List<(List<(Switcher Switcher, string State, PossibleAction Action)> State, double Reward)> episodeRecord = new();
    private string _lastState = "";
    private int _lastAction = 0;

    public PossibleAction GetAction(Switcher switcher, string state)
    {
        if (!_qTable.ContainsKey(switcher))
        {
            _qTable[switcher] = new Dictionary<string, Dictionary<PossibleAction, double>>();
        }
        if (!_qTable[switcher].ContainsKey(state))
        {
            _qTable[switcher][state] = Enum.GetValues<PossibleAction>()
                .Select(i => KeyValuePair.Create(i, 0d))
                .ToDictionary();
        }

        if (_random.NextDouble() < _epsilon)
        {
            return Enum.GetValues<PossibleAction>()[_random.Next(2)];
        }

        var qValues = _qTable[switcher][state];
        return qValues.OrderByDescending(i => i.Value).First().Key;
    }

    public void AddRecord(List<(Switcher Switcher, string State, PossibleAction Action)> state, double reward)
    {
        episodeRecord.Add((state, reward));
    }

    public int GetTotalPolicy()
    {
        return _qTable.Sum(i => i.Value.Sum(j => j.Value.Count));
    }

    public int TrainMonteCarlo()
    {
        double G = 0;
        int policyChanges = 0;

        // Iterate backwards from the end of the episode to calculate future returns
        for (int i = episodeRecord.Count - 1; i >= 0; i--)
        {
            var step = episodeRecord[i];
            G = step.Reward + (_gamma * G);

            foreach (var item in step.State)
            {
                var switcher = item.Switcher;
                var state = item.State;
                var action = item.Action;

                if (!_qTable[switcher].ContainsKey(state))
                {
                    _qTable[switcher][state] = Enum.GetValues<PossibleAction>()
                        .Select(i => KeyValuePair.Create(i, 0d))
                        .ToDictionary();
                }

                // 1. Determine "Best Action" BEFORE update
                var oldBestAction = _qTable[switcher][state].OrderByDescending(kv => kv.Value).First().Key;

                // 2. Update Q-Value
                _qTable[switcher][state][action] += _alpha * (G - _qTable[switcher][state][action]);

                // 3. Determine "Best Action" AFTER update
                var newBestAction = _qTable[switcher][state].OrderByDescending(kv => kv.Value).First().Key;

                // 4. Did the policy flip?
                if (oldBestAction != newBestAction)
                {
                    policyChanges++;
                }
            }
        }
        episodeRecord.Clear();

        // Epsilon Decay
        if (_epsilon > _minEpsilon)
        {
            _epsilon *= 0.95; 
        }

        return policyChanges;
    }
}
