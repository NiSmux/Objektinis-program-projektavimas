using System.Diagnostics;
using System.Runtime.CompilerServices;
using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>
/// Console demo of the Flyweight pattern: shows that tiles share one <see cref="TileKind"/>
/// per type, then measures time and memory for many tiles with and without sharing.
/// Run with: dotnet run --project Rogue.Server -- --flyweight-demo
/// </summary>
public static class FlyweightDemo
{
    private const int TileCount = 1_000_000;
    private const int Runs = 3;

    public static void Run()
    {
        Console.WriteLine("=== Tiles share one TileKind per type ===\n");
        Tile a = new LavaWall { X = 1, Y = 1 };
        Tile b = new LavaWall { X = 7, Y = 2 };
        Tile c = new WaterFloor { X = 3, Y = 5 };
        foreach (var tile in new[] { a, b, c })
            Console.WriteLine($"  tile #{RuntimeHelpers.GetHashCode(tile),-9} ({tile.X}, {tile.Y})  kind #{RuntimeHelpers.GetHashCode(tile.Kind),-9} {tile.Kind.Name}");
        Console.WriteLine($"\n  Two lava walls, same kind object: {ReferenceEquals(a.Kind, b.Kind)}");
        Console.WriteLine($"  Lava wall vs water floor, same kind object: {ReferenceEquals(a.Kind, c.Kind)}");
        Console.WriteLine($"  {c.Kind.Describe(c.X, c.Y)}\n");

        Console.WriteLine($"=== {TileCount:N0} tiles, best of {Runs} runs ===\n");
        Measure(BuildNaive);   // warm-up, so JIT time is not counted
        Measure(BuildFlyweight);

        var naive = Measure(BuildNaive);
        var shared = Measure(BuildFlyweight);

        Console.WriteLine($"  {"",-22}{"Time",10}{"Allocated",14}{"Retained",14}{"Per tile",12}");
        Print("Without Flyweight", naive);
        Print("With Flyweight", shared);
        Console.WriteLine();
        Console.WriteLine($"  Shared TileKind objects in the pool: {TileKindFactory.Shared.CreatedCount}");
        Console.WriteLine($"  Memory saved: {100.0 * (naive.Retained - shared.Retained) / naive.Retained:0.0} %");
        Console.WriteLine($"  Time saved:   {100.0 * (naive.Millis - shared.Millis) / naive.Millis:0.0} %\n");
    }

    private static object BuildNaive()
    {
        var tiles = new NaiveTile[TileCount];
        for (int i = 0; i < TileCount; i++)
        {
            TileType type = (TileType)(i % 4);
            bool isWall = type is TileType.WaterWall or TileType.LavaWall;
            string theme = type is TileType.WaterWall or TileType.WaterFloor ? "Water" : "Lava";

            // Every tile carries its own copy of the data its type has in common.
            tiles[i] = new NaiveTile
            {
                X = i % 1000,
                Y = i / 1000,
                Type = type,
                IsBlocking = isWall,
                Name = $"{theme} {(isWall ? "wall" : "floor")}",
                Glyph = isWall ? '#' : '~'
            };
        }
        return tiles;
    }

    private static object BuildFlyweight()
    {
        var tiles = new Tile[TileCount];
        for (int i = 0; i < TileCount; i++)
        {
            int x = i % 1000, y = i / 1000;
            tiles[i] = (TileType)(i % 4) switch
            {
                TileType.WaterWall  => new WaterWall { X = x, Y = y },
                TileType.LavaWall   => new LavaWall { X = x, Y = y },
                TileType.WaterFloor => new WaterFloor { X = x, Y = y },
                _                   => new LavaFloor { X = x, Y = y }
            };
        }
        return tiles;
    }

    private static Result Measure(Func<object> build)
    {
        var best = new Result(double.MaxValue, 0, 0);
        for (int run = 0; run < Runs; run++)
        {
            var result = MeasureOnce(build);
            if (result.Millis < best.Millis)
                best = result;
        }
        return best;
    }

    // Separate method, so the tiles of one run are garbage before the next run starts.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Result MeasureOnce(Func<object> build)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        long retainedBefore = GC.GetTotalMemory(forceFullCollection: true);
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        var watch = Stopwatch.StartNew();
        object tiles = build();
        watch.Stop();

        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        long retained = GC.GetTotalMemory(forceFullCollection: true) - retainedBefore;
        GC.KeepAlive(tiles);

        return new Result(watch.Elapsed.TotalMilliseconds, allocated, retained);
    }

    private static void Print(string label, Result r) =>
        Console.WriteLine($"  {label,-22}{r.Millis,8:0.0} ms{Mb(r.Allocated),11} MB{Mb(r.Retained),11} MB{(double)r.Retained / TileCount,8:0.0} B");

    private static string Mb(long bytes) => (bytes / 1024.0 / 1024.0).ToString("0.0");

    private readonly record struct Result(double Millis, long Allocated, long Retained);

    /// <summary>A tile as it would look without Flyweight: all type data stored in every tile.</summary>
    private sealed class NaiveTile
    {
        public int X;
        public int Y;
        public TileType Type;
        public bool IsBlocking;
        public string Name = "";
        public char Glyph;
    }
}
