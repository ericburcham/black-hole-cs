using BlackHoleSimulator;

namespace BlackHoleSimulator;

public class Program
{
    public static void Main(string[] args)
    {
        using var app = new BlackHoleApp();
        app.Run();
    }
}