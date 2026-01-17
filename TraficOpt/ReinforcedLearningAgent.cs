namespace TraficOpt;

public class ReinforcedLearningAgent
{

    private Random _random = new Random();
    // Q-Learning / MC Data
    private Dictionary<Switcher, Dictionary<string, Dictionary<PossibleAction, double>>> _qTable = new();

    // Hyperparameters
    private double _epsilon = 1.0; 
    private double _minEpsilon = 0.01;
    private double _epsilonDecayRate = 0.9995;
    private double _gamma = 0.9;
    private double _alpha = 0.1;


    // MC Episode Data
    private List<Tuple<string, int, double>> _currentEpisodeBuffer = new();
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
        return qValues.OrderBy(i => i.Value).First().Key;
    }

    public void AddRecord(List<(Switcher Switcher, string State, PossibleAction Action)> state, double reward)
    {
        episodeRecord.Add((state, reward));
    }

    public void TrainMonteCarlo()
    {
        double G = 0;

        episodeRecord.Reverse();
        foreach (var step in episodeRecord)
        {
            var reward = step.Reward;
            foreach (var item in step.State)
            {
                var switcher = item.Switcher;
                var state = item.State;
                var action = item.Action;

                G = _gamma * G + reward;

                if (!_qTable[switcher].ContainsKey(state))
                {
                    _qTable[switcher][state] = Enum.GetValues<PossibleAction>()
                        .Select(i => KeyValuePair.Create(i, 0d))
                        .ToDictionary();
                }

                _qTable[switcher][state][action] += _alpha * (G - _qTable[switcher][state][action]);
            }
        }
        episodeRecord.Clear();
    }
}
