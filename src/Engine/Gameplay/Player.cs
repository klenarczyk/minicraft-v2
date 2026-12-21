using System.Numerics;
using Minicraft.Engine.Configuration;
using Minicraft.Engine.Input;
using Minicraft.Engine.Physics;
using Minicraft.Engine.World;
using Minicraft.Engine.World.Blocks;

namespace Minicraft.Engine.Gameplay;

public sealed class Player(GameplaySettings settings)
{
    private static readonly Vector3 HalfExtents = new(0.3f, 0.9f, 0.3f);
    private static readonly Vector3 EyeOffset = new(0f, 0.7f, 0f);
    
    private const float Gravity = -24f;
    private const float JumpSpeed = 8.5f;
    
    private const float ReachDistance = 4f;
    private const float BreakCooldownSeconds = 0.20f;
    private const float PlaceCooldownSeconds = 0.20f;
    
    private Vector3 _position = new(0f, 24f, 0f);
    private Vector3 _velocity;
    private bool _isGrounded;

    private float _breakCooldown;
    private float _placeCooldown;
    
    public GameMode Mode { get; set; } = GameMode.Survival;
    
    public Camera Camera { get; } = new(new Vector3(0f, 24f, 0f) + EyeOffset, settings.FieldOfViewDegrees);
    public RaycastHit? TargetedBlock { get; private set; }

    public void Update(double deltaTime, InputState input, VoxelWorld world)
    {
        var dt = MathF.Min((float)deltaTime, 0.05f);

        _breakCooldown = MathF.Max(0f, _breakCooldown - dt);
        _placeCooldown = MathF.Max(0f, _placeCooldown - dt);
        
        Camera.Rotate(
            input.MouseDelta.X * settings.MouseSensitivity, 
            -input.MouseDelta.Y * settings.MouseSensitivity
        );
        
        var movement = Vector3.Zero;

        var forward = Camera.Forward;
        forward.Y = 0;
        
        if (forward.LengthSquared() > 0)
            forward = Vector3.Normalize(forward);
        
        var right = Camera.Right;

        if (input.IsActive(GameAction.MoveForward))
            movement += forward;

        if (input.IsActive(GameAction.MoveBackward))
            movement -= forward;

        if (input.IsActive(GameAction.MoveRight))
            movement += right;

        if (input.IsActive(GameAction.MoveLeft))
            movement -= right;

        if (movement.LengthSquared() > 0)
            movement = Vector3.Normalize(movement);

        _velocity.X = movement.X * settings.MoveSpeed;
        _velocity.Z = movement.Z * settings.MoveSpeed;

        if (Mode == GameMode.Survival)
        {
            if (_isGrounded && input.IsActive(GameAction.Jump))
                _velocity.Y = JumpSpeed;

            _velocity.Y += Gravity * dt;
            _position = VoxelPhysics.MoveWithCollision(world, _position, ref _velocity, dt, HalfExtents, out _isGrounded);
        }
        else
        {
            float vertical = 0f;
            if (input.IsActive(GameAction.Jump)) vertical += 1f;
            if (input.IsActive(GameAction.Crouch)) vertical -= 1f;
            _velocity.Y = vertical * settings.MoveSpeed;
            _isGrounded = false;

            _position += _velocity * dt;
        }

        Camera.Move((_position + EyeOffset) - Camera.Position);

        TargetedBlock = Mode == GameMode.Spectator
            ? null
            : VoxelRaycast.Cast(world, Camera.Position, Camera.Forward, ReachDistance);
        HandleBlockInteraction(input, world);
    }

    public void Teleport(Vector3 position)
    {
        _position = position;
        _velocity = Vector3.Zero;
        Camera.Move((_position + EyeOffset) - Camera.Position);
    }
    
    // -
    
    private void HandleBlockInteraction(InputState input, VoxelWorld world)
    {
        if (input.IsActive(GameAction.BreakBlock) && _breakCooldown <= 0f)
        {
            var hit = VoxelRaycast.Cast(world, Camera.Position, Camera.Forward, ReachDistance);
            if (hit is not null)
            {
                world.SetBlock(hit.Value.X, hit.Value.Y, hit.Value.Z, BlockId.Air);
                _breakCooldown = BreakCooldownSeconds;
            }
        }
        else if (input.IsActive(GameAction.PlaceBlock) && _placeCooldown <= 0f)
        {
            var hit = VoxelRaycast.Cast(world, Camera.Position, Camera.Forward, ReachDistance);
            if (hit is not null)
            {
                var tx = hit.Value.X + hit.Value.NormalX;
                var ty = hit.Value.Y + hit.Value.NormalY;
                var tz = hit.Value.Z + hit.Value.NormalZ;

                if (!VoxelPhysics.OverlapsBlock(_position, HalfExtents, tx, ty, tz))
                {
                    world.SetBlock(tx, ty, tz, new BlockId(1));
                    _placeCooldown = PlaceCooldownSeconds;
                }
            }
        }
    }
}
