namespace TraficOpt;

public enum LightState
{
    Red,
    TempRed,
    Yellow,
    Green
}

public class TraficLight
{
    private static int NEXT_ID = 0;
    public Path Path { get; set; }
    public required GridNode Location { get; set; }
    public required GridNode VisualLocation { get; set; }
    public required int Position { get; set; }
    public LightState State { get; set; }
    public float Timer { get; set; }
    public float LastStateTime { get; set; }
    public int Id { get; private set; }

    public TraficLight()
    {
        Id = NEXT_ID++;
        State = LightState.Red;
        Timer = 0;
        LastStateTime = 0;
    }

    public void SetState(LightState newState)
    {
        if (State != newState)
        {
            State = newState;
            Timer = 0;
        }
    }

    public void Tick(float deltaTime)
    {
        Timer += deltaTime;
        if(Timer >= 3 && State == LightState.Yellow)
        {
            SetState(LightState.Red);
        }
        if(Timer >= 3 && State == LightState.TempRed)
        {
            SetState(LightState.Green);
        }
    }
}