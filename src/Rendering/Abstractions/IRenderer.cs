using Minicraft.Engine.Gameplay;
using Minicraft.Engine.World;
using Minicraft.Rendering.Abstractions;

namespace Minicraft.Rendering.Abstractions;

public interface IRenderer
{
    void Initialize();
    void Render(Camera camera, IEnumerable<ChunkRenderData> chunks, double deltaTime, RaycastHit? targetedBlock = null);
    void Resize(int width, int height);
    void Shutdown();
}