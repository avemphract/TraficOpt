namespace TraficOpt;

public class Vehicle
{
    public float MaxSpeed { get; set; }
    public float Acceleration { get; set; }
    public float Width { get; set; }


    public VehicleStatus Status { get; set; }
    public float Speed { get; set; }
    public float Position { get; set; }
    public IReadOnlyList<GridNode> Path { get; set; } = new List<GridNode>();

    public void Tick(float deltaTime)
    {
        switch (Status)
        {
            case VehicleStatus.Forward:
                Speed += Acceleration * deltaTime;
                if(MaxSpeed < Speed)
                {
                    Speed = MaxSpeed;
                }
                break;
            case VehicleStatus.Stopping:
                Speed -= Acceleration * deltaTime;
                if (Speed < 0)
                {
                    Speed = 0;
                }
                break;
        }
        Position += Speed * deltaTime;

        
    }

    public float StoppingDistance()
    {
        return (Speed / Acceleration) * (Speed / 2);
    }
}

public enum VehicleStatus
{
    Forward, Stopping
}