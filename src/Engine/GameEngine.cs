using Minicraft.Engine.Configuration;
using Minicraft.Engine.Gameplay;
using Minicraft.Engine.Input;
using Minicraft.Engine.World;

namespace Minicraft.Engine;

public sealed class GameEngine(GameSettings? settings = null)
{
    public GameSettings Settings { get; } = settings ?? new GameSettings();
    public InputSystem Input { get; } = new();
    public Player Player { get; } = new((settings ?? new GameSettings()).Gameplay);
    public VoxelWorld World { get; } = new((settings ?? new GameSettings()).World);
    
    public void Initialize()
    {
        World.Initialize();
    }

    public void Update(double deltaTime)
    {
        Player.Update(deltaTime, Input.State, World);
        World.Update(deltaTime, Player.Camera.Position);
        
        Input.EndFrame();
    }
    
    public void Shutdown()
    {
        World.Dispose();
    }
}