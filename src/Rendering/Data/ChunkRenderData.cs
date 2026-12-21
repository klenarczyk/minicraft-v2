using Minicraft.Engine.Geometry;
using Minicraft.Engine.World.Chunks;

namespace Minicraft.Rendering.Data;

public readonly record struct ChunkRenderData(ChunkPosition Position, MeshData Mesh, int MeshVersion)
{
    public static IEnumerable<ChunkRenderData> Convert(IEnumerable<Chunk> chunks)
    {
        foreach (var chunk in chunks)
        {
            if (chunk.Mesh is null) continue;
            
            yield return new ChunkRenderData(chunk.Position, chunk.Mesh, chunk.MeshVersion);
        }
    }
};