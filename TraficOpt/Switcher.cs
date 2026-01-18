namespace TraficOpt;

public class Switcher
{
    public required TraficLight TraficLight1 { get; set; }
    
    public required TraficLight TraficLight2 { get; set; }


    public void Switch()
    {
        var greenLight = TraficLight1.State == LightState.Green ? TraficLight1 : TraficLight2;
        var redLight = TraficLight1 == greenLight ? TraficLight2 : TraficLight1;

        greenLight.SetState(LightState.Yellow);
        redLight.SetState(LightState.TempRed);
    }
}
