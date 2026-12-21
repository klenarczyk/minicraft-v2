using System.Numerics;
using Minicraft.Engine.World.Blocks;

namespace Minicraft.Engine.World;

public readonly record struct RaycastHit(
    int X, int Y, int Z,
    int NormalX, int NormalY, int NormalZ,
    BlockId Block
);

public static class VoxelRaycast
{
    public static RaycastHit? Cast(VoxelWorld world, Vector3 origin, Vector3 direction, float maxDistance)
    {
        if (direction.LengthSquared() < 1e-6f) return null;

        direction = Vector3.Normalize(direction);

        var x = (int)MathF.Floor(origin.X);
        var y = (int)MathF.Floor(origin.Y);
        var z = (int)MathF.Floor(origin.Z);

        var stepX = direction.X >= 0 ? 1 : -1;
        var stepY = direction.Y >= 0 ? 1 : -1;
        var stepZ = direction.Z >= 0 ? 1 : -1;

        var tDeltaX = direction.X == 0 ? float.PositiveInfinity : MathF.Abs(1f / direction.X);
        var tDeltaY = direction.Y == 0 ? float.PositiveInfinity : MathF.Abs(1f / direction.Y);
        var tDeltaZ = direction.Z == 0 ? float.PositiveInfinity : MathF.Abs(1f / direction.Z);

        var tMaxX = direction.X == 0
            ? float.PositiveInfinity
            : ((direction.X > 0 ? x + 1 - origin.X : origin.X - x) * tDeltaX);
        var tMaxY = direction.Y == 0
            ? float.PositiveInfinity
            : ((direction.Y > 0 ? y + 1 - origin.Y : origin.Y - y) * tDeltaY);
        var tMaxZ = direction.Z == 0
            ? float.PositiveInfinity
            : ((direction.Z > 0 ? z + 1 - origin.Z : origin.Z - z) * tDeltaZ);

        int normalX = 0, normalY = 0, normalZ = 0;
        var distance = 0f;

        while (distance <= maxDistance)
        {
            var block = world.GetBlock(x, y, z);
            if (block != BlockId.Air)
                return new RaycastHit(x, y, z, normalX, normalY, normalZ, block);

            if (tMaxX < tMaxY && tMaxX < tMaxZ)
            {
                distance = tMaxX;
                tMaxX += tDeltaX;
                x += stepX;
                normalX = -stepX;
                normalY = 0;
                normalZ = 0;
            }
            else if (tMaxY < tMaxZ)
            {
                distance = tMaxY;
                tMaxY += tDeltaY;
                y += stepY;
                normalX = 0;
                normalY = -stepY;
                normalZ = 0;
            }
            else
            {
                distance = tMaxZ;
                tMaxZ += tDeltaZ;
                z += stepZ;
                normalX = 0;
                normalY = 0;
                normalZ = -stepZ;
            }
        }

        return null;
    }
}
