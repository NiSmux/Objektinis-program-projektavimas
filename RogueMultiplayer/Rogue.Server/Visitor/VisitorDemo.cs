using Rogue.Server.Composite;
using Rogue.Shared.Models;

namespace Rogue.Server.Visitor;

/// <summary>
/// Console demo of the Visitor pattern on the enemy wave tree (Composite).
/// Four different operations run over the same tree; the Composite classes only have Accept().
/// Run with: dotnet run --project Rogue.Server -- --visitor-demo
/// </summary>
public static class VisitorDemo
{
    public static void Run()
    {
        SpawnComponent[] parts =
        {
            new EnemySpawnLeaf(EnemyType.Tank),
            EnemyWaves.Create(1),
            EnemyWaves.Create(3)
        };

        foreach (var part in parts)
        {
            Console.WriteLine($"=== {part.Name} ===\n");

            // The client code is the same for every visitor and for a leaf or a whole wave:
            // create the visitor, call Accept, read the result.
            var printer = new WaveTreePrintVisitor();
            part.Accept(printer);
            Console.Write(printer.Result);

            var counter = new EnemyCountVisitor();
            part.Accept(counter);
            Console.WriteLine($"  EnemyCountVisitor:     {counter.Count} enemies");

            var stats = new EnemyTypeStatsVisitor();
            part.Accept(stats);
            Console.WriteLine($"  EnemyTypeStatsVisitor: {stats}");

            var threat = new ThreatScoreVisitor();
            part.Accept(threat);
            Console.WriteLine($"  ThreatScoreVisitor:    {threat.Score:0.##} ({threat.Rating})\n");
        }

        Console.WriteLine("=== Double dispatch ===\n");
        Console.WriteLine("  part.Accept(v)  -> 1st dispatch: chooses the element's Accept by the element's runtime type");
        Console.WriteLine("  v.Visit(this)   -> 2nd dispatch: chooses Visit(EnemySpawnLeaf) or Visit(SpawnGroup)");
        Console.WriteLine("                     and the visitor class (count / print / stats / threat) by the visitor's runtime type\n");
    }
}
