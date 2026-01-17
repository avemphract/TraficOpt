namespace TraficOpt;

public enum LightState
{
    Red,
    Yellow,
    Green
}

public enum Orientation
{
    Horizontal,
    Vertical
}

public class TraficLight
{
    private static int NEXT_ID = 0;
    public required GridNode Location { get; set; }
    public required int Position { get; set; }
    public LightState State { get; set; }
    public float Timer { get; set; }
    public int Id { get; private set; }

    public TraficLight()
    {
        Id = NEXT_ID++;
        State = LightState.Red;
        Timer = 0;
    }

    public void Switch()
    {
        State = State == LightState.Green ? LightState.Red : LightState.Green;
        Timer = 0;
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
    }
}