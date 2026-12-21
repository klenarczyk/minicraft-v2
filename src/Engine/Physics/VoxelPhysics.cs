using System.Numerics;
using Minicraft.Engine.World;
using Minicraft.Engine.World.Blocks;

namespace Minicraft.Engine.Physics;

public static class VoxelPhysics
{
    public static bool OverlapsBlock(Vector3 position, Vector3 halfExtents, int blockX, int blockY, int blockZ)
    {
        var min = position - halfExtents;
        var max = position + halfExtents;

        return max.X > blockX && min.X < blockX + 1f &&
               max.Y > blockY && min.Y < blockY + 1f &&
               max.Z > blockZ && min.Z < blockZ + 1f;
    }

    public static Vector3 MoveWithCollision(
        VoxelWorld world, Vector3 position, ref Vector3 velocity,
        float deltaTime, Vector3 halfExtents, out bool isGrounded)
    {
        isGrounded = false;

        // Y axis
        position.Y += velocity.Y * deltaTime;
        if (Collides(world, position, halfExtents))
        {
            if (velocity.Y < 0f)
                isGrounded = true;

            position.Y -= velocity.Y * deltaTime;
            velocity.Y = 0f;
        }

        // X axis
        position.X += velocity.X * deltaTime;
        if (Collides(world, position, halfExtents))
        {
            position.X -= velocity.X * deltaTime;
            velocity.X = 0f;
        }

        // Z axis
        position.Z += velocity.Z * deltaTime;
        if (Collides(world, position, halfExtents))
        {
            position.Z -= velocity.Z * deltaTime;
            velocity.Z = 0f;
        }

        return position;
    }

    // -
    
    private static bool Collides(VoxelWorld world, Vector3 position, Vector3 halfExtents)
    {
        var min = position - halfExtents;
        var max = position + halfExtents;

        var minX = (int)MathF.Floor(min.X);
        var maxX = (int)MathF.Floor(max.X - 1e-5f);
        var minY = (int)MathF.Floor(min.Y);
        var maxY = (int)MathF.Floor(max.Y - 1e-5f);
        var minZ = (int)MathF.Floor(min.Z);
        var maxZ = (int)MathF.Floor(max.Z - 1e-5f);

        for (var x = minX; x <= maxX; x++)
        for (var y = minY; y <= maxY; y++)
        for (var z = minZ; z <= maxZ; z++)
        {
            if (world.GetBlock(x, y, z) != BlockId.Air)
                return true;
        }

        return false;
    }
}
