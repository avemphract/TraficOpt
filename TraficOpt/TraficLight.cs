namespace TraficOpt;

public enum LightState
{
    Red,
    Green
}

public class TraficLight
{
    public GridNode Location { get; set; }
    public LightState State { get; set; }
    public float Timer { get; set; } // Time spent in current state
    public int Id { get; set; }

    public TraficLight(int id, GridNode location)
    {
        Id = id;
        Location = location;
        State = LightState.Red; // Default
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