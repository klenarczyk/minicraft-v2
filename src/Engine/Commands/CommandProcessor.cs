using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using Minicraft.Engine.Gameplay;
using Minicraft.Engine.World.Blocks;

namespace Minicraft.Engine.Commands;

public sealed class CommandProcessor
{
    private readonly ConcurrentQueue<string> _queue = new();

    public void Enqueue(string commandLine)
    {
        if (!string.IsNullOrWhiteSpace(commandLine))
            _queue.Enqueue(commandLine.Trim());
    }

    public void ProcessPending(GameEngine engine)
    {
        while (_queue.TryDequeue(out var line))
        {
            Execute(line, engine);
        }
    }

    private static void Execute(string line, GameEngine engine)
    {
        if (line.StartsWith('/')) line = line[1..];

        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;

        switch (parts[0].ToLowerInvariant())
        {
            case "setblock":
                HandleSetBlock(parts, engine);
                break;
            
            case "tp":
            case "teleport":
                HandleTeleport(parts, engine);
                break;
            
            case "gamemode":
                HandleGameMode(parts, engine);
                break;
            
            default:
                Console.WriteLine($"Unknown command: {parts[0]}");
                break;
        }
    }

    // -
    
    private static void HandleSetBlock(string[] parts, GameEngine engine)
    {
        if (parts.Length < 5 ||
            !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y) ||
            !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int z))
        {
            Console.WriteLine("Usage: setblock <x> <y> <z> <air|dirt|id>");
            return;
        }

        BlockId blockId;
        var arg = parts[4].ToLowerInvariant();
        if (arg == "air")
            blockId = BlockId.Air;
        else if (arg == "dirt")
            blockId = new BlockId(1);
        else if (ushort.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort rawId))
            blockId = new BlockId(rawId);
        else
        {
            Console.WriteLine($"Unknown block: {parts[4]}");
            return;
        }

        engine.World.SetBlock(x, y, z, blockId);
        Console.WriteLine($"Set block at ({x}, {y}, {z}) to {arg}");
    }

    private static void HandleTeleport(string[] parts, GameEngine engine)
    {
        if (parts.Length < 4 ||
            !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
            !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ||
            !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
        {
            Console.WriteLine("Usage: tp <x> <y> <z>");
            return;
        }

        engine.Player.Teleport(new Vector3(x, y, z));
        Console.WriteLine($"Teleported player to ({x}, {y}, {z})");
    }

    private static void HandleGameMode(string[] parts, GameEngine engine)
    {
        if (parts.Length < 2 || !Enum.TryParse<GameMode>(parts[1], ignoreCase: true, out var mode))
        {
            Console.WriteLine("Usage: gamemode <survival|spectator>");
            return;
        }

        engine.Player.Mode = mode;
        Console.WriteLine($"GameMode set to {mode}");
    }
}
