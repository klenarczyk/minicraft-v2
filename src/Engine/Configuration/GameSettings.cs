namespace Minicraft.Engine.Configuration;

public sealed class GameSettings
{
    public GameplaySettings Gameplay { get; set; } = new();
    public WorldSettings World { get; set; } = new();
    public VideoSettings Video { get; set; } = new();
}