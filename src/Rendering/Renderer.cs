using System.Numerics;
using Minicraft.Engine.Gameplay;
using Minicraft.Engine.World;
using Minicraft.Engine.World.Chunks;
using Minicraft.Rendering.Assets;
using Minicraft.Rendering.Data;
using Minicraft.Rendering.OpenGL;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Shader = Minicraft.Rendering.OpenGL.Shader;
using Texture = Minicraft.Rendering.OpenGL.Texture;

namespace Minicraft.Rendering;

public sealed class Renderer(GL gl) : IDisposable
{
    private static readonly Vector3 SkyHorizonColor = new(0.65f, 0.80f, 1.0f);
    private static readonly Vector3 SkyZenithColor = new(0.15f, 0.35f, 0.75f);
    private static readonly Vector3 LightDirection = new(0.5f, 1.0f, 0.3f);

    private readonly Dictionary<ChunkPosition, ChunkMeshEntry> _chunkEntries = new();
    private readonly HashSet<ChunkPosition> _activePositions = [];

    private Shader? _skyShader;
    private Shader? _blockShader;
    private Shader? _outlineShader;
    private Shader? _crosshairShader;

    private Texture? _dirtTexture;
    private Texture? _crosshairTexture;

    private uint _skyVao;
    private uint _crosshairVao;
    private uint _crosshairVbo;
    private uint _outlineVao;
    private uint _outlineVbo;

    private int _viewportWidth = 1280;
    private int _viewportHeight = 720;
    private bool _disposed;

    public void Initialize()
    {
        if (!AssetManager.IsInitialized) AssetManager.Initialize(gl);

        _skyShader = AssetManager.LoadShader("sky.vert", "sky.frag");
        _blockShader = AssetManager.LoadShader("block.vert", "block.frag");
        _outlineShader = AssetManager.LoadShader("outline.vert", "outline.frag");
        _crosshairShader = AssetManager.LoadShader("crosshair.vert", "crosshair.frag");

        _dirtTexture = AssetManager.LoadTexture("blocks/dirt.png");
        _crosshairTexture = AssetManager.LoadTexture("gui/crosshair.png");

        _skyVao = gl.GenVertexArray();
        CreateCrosshairBuffers();
        CreateOutlineBuffers();

        gl.Enable(EnableCap.DepthTest);
        gl.Enable(EnableCap.CullFace);
        gl.CullFace(TriangleFace.Back);
        gl.FrontFace(FrontFaceDirection.Ccw);
    }

    public void Render(Camera camera, IEnumerable<ChunkRenderData> chunks, double deltaTime, RaycastHit? targetedBlock = null)
    {
        if (_blockShader is null || _skyShader is null || _dirtTexture is null)
            throw new InvalidOperationException("Renderer has not been initialized.");

        gl.ClearColor(0, 0, 0, 1);
        gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        var view = camera.CreateViewMatrix();
        var projection = camera.CreateProjectionMatrix();

        RenderSky(view, projection);
        RenderChunks(chunks, camera.Position, view, projection);

        if (targetedBlock is { } hit)
            RenderBlockOutline(view, projection, hit);

        RenderCrosshair();
    }

    public void Resize(int width, int height)
    {
        if (width <= 0 || height <= 0) return;

        _viewportWidth = width;
        _viewportHeight = height;
        gl.Viewport(new Vector2D<int>(width, height));
    }

    public void Shutdown() => Dispose();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (var entry in _chunkEntries.Values)
            entry.Mesh.Dispose();
        _chunkEntries.Clear();

        if (_skyVao != 0) gl.DeleteVertexArray(_skyVao);
        if (_crosshairVao != 0) gl.DeleteVertexArray(_crosshairVao);
        if (_crosshairVbo != 0) gl.DeleteBuffer(_crosshairVbo);
        if (_outlineVao != 0) gl.DeleteVertexArray(_outlineVao);
        if (_outlineVbo != 0) gl.DeleteBuffer(_outlineVbo);

        AssetManager.Shutdown();
    }

    // -
    
    private void RenderSky(Matrix4x4 view, Matrix4x4 projection)
    {
        if (!Matrix4x4.Invert(view, out var invView))
            throw new InvalidOperationException("Could not invert view matrix.");
        if (!Matrix4x4.Invert(projection, out var invProjection))
            throw new InvalidOperationException("Could not invert projection matrix.");

        _skyShader!.Use();
        _skyShader.SetMatrix4("uInvView", invView);
        _skyShader.SetMatrix4("uInvProjection", invProjection);
        _skyShader.SetVector3("uHorizonColor", SkyHorizonColor);
        _skyShader.SetVector3("uZenithColor", SkyZenithColor);

        gl.Disable(EnableCap.DepthTest);
        gl.BindVertexArray(_skyVao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, 3);
        gl.BindVertexArray(0);
        gl.Enable(EnableCap.DepthTest);
    }

    private void RenderChunks(IEnumerable<ChunkRenderData> chunks, Vector3 cameraPos, Matrix4x4 view, Matrix4x4 projection)
    {
        _blockShader!.Use();
        _dirtTexture!.Bind();

        _blockShader.SetInt("uTexture", 0);
        _blockShader.SetVector3("uLightDirection", LightDirection);
        _blockShader.SetMatrix4("uView", view);
        _blockShader.SetMatrix4("uProjection", projection);
        _blockShader.SetVector3("uCameraPosition", cameraPos);
        _blockShader.SetVector3("uFogColor", SkyHorizonColor);
        _blockShader.SetFloat("uFogStart", 102.4f);
        _blockShader.SetFloat("uFogEnd", 121.6f);

        _activePositions.Clear();

        foreach (var chunk in chunks)
        {
            _activePositions.Add(chunk.Position);

            var mesh = GetOrCreateMesh(chunk);
            var model = Matrix4x4.CreateTranslation(
                chunk.Position.X * Chunk.SizeX, 
                0f, 
                chunk.Position.Z * Chunk.SizeZ
            );
            
            _blockShader.SetMatrix4("uModel", model);
            mesh.Draw();
        }

        // Remove stale entries
        List<ChunkPosition>? toRemove =
        [
            .. _chunkEntries.Keys.Where(position => !_activePositions.Contains(position))
        ];

        foreach (var position in toRemove)
        {
            _chunkEntries[position].Mesh.Dispose();
            _chunkEntries.Remove(position);
        }
    }

    private Mesh GetOrCreateMesh(ChunkRenderData chunk)
    {
        if (_chunkEntries.TryGetValue(chunk.Position, out var entry))
        {
            if (entry.MeshVersion == chunk.MeshVersion)
                return entry.Mesh;

            entry.Mesh.Dispose();
            entry.Mesh = new Mesh(gl, chunk.Mesh.Vertices, chunk.Mesh.Indices);
            entry.MeshVersion = chunk.MeshVersion;
            return entry.Mesh;
        }

        var mesh = new Mesh(gl, chunk.Mesh.Vertices, chunk.Mesh.Indices);
        _chunkEntries.Add(chunk.Position, new ChunkMeshEntry
        {
            Mesh = mesh,
            MeshVersion = chunk.MeshVersion
        });
        return mesh;
    }

    private void RenderBlockOutline(Matrix4x4 view, Matrix4x4 projection, RaycastHit hit)
    {
        if (_outlineShader is null) return;

        _outlineShader.Use();
        _outlineShader.SetMatrix4("uView", view);
        _outlineShader.SetMatrix4("uProjection", projection);
        _outlineShader.SetMatrix4("uModel", Matrix4x4.CreateTranslation(hit.X, hit.Y, hit.Z));

        gl.BindVertexArray(_outlineVao);
        gl.DrawArrays(PrimitiveType.Lines, 0, 24);
        gl.BindVertexArray(0);
    }

    private void RenderCrosshair()
    {
        if (_crosshairShader is null || _crosshairTexture is null) return;

        gl.Disable(EnableCap.DepthTest);
        gl.Enable(EnableCap.Blend);
        gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        _crosshairShader.Use();
        _crosshairTexture.Bind();
        _crosshairShader.SetInt("uTexture", 0);
        _crosshairShader.SetVector2("uScale", new Vector2(32f * 2f / _viewportWidth, 32f * 2f / _viewportHeight));

        gl.BindVertexArray(_crosshairVao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, 6);
        gl.BindVertexArray(0);

        gl.Disable(EnableCap.Blend);
        gl.Enable(EnableCap.DepthTest);
    }

    // -
    
    private unsafe void CreateOutlineBuffers()
    {
        const float min = -0.002f;
        const float max = 1.002f;

        ReadOnlySpan<float> vertices =
        [
            // Bottom
            min, min, min,  max, min, min,
            max, min, min,  max, min, max,
            max, min, max,  min, min, max,
            min, min, max,  min, min, min,
            // Top
            min, max, min,  max, max, min,
            max, max, min,  max, max, max,
            max, max, max,  min, max, max,
            min, max, max,  min, max, min,
            // Vertical
            min, min, min,  min, max, min,
            max, min, min,  max, max, min,
            max, min, max,  max, max, max,
            min, min, max,  min, max, max
        ];

        _outlineVao = gl.GenVertexArray();
        _outlineVbo = gl.GenBuffer();

        gl.BindVertexArray(_outlineVao);
        gl.BindBuffer(BufferTargetARB.ArrayBuffer, _outlineVbo);
        fixed (float* ptr = vertices)
            gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), ptr, BufferUsageARB.StaticDraw);

        gl.EnableVertexAttribArray(0);
        gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), (void*)0);

        gl.BindVertexArray(0);
    }
    
    private unsafe void CreateCrosshairBuffers()
    {
        ReadOnlySpan<float> vertices =
        [
            -0.5f,  0.5f, 0f, 0f,
            -0.5f, -0.5f, 0f, 1f,
            0.5f, -0.5f, 1f, 1f,

            -0.5f,  0.5f, 0f, 0f,
            0.5f, -0.5f, 1f, 1f,
            0.5f,  0.5f, 1f, 0f
        ];

        _crosshairVao = gl.GenVertexArray();
        _crosshairVbo = gl.GenBuffer();

        gl.BindVertexArray(_crosshairVao);
        gl.BindBuffer(BufferTargetARB.ArrayBuffer, _crosshairVbo);
        fixed (float* ptr = vertices)
            gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), ptr, BufferUsageARB.StaticDraw);

        gl.EnableVertexAttribArray(0);
        gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), (void*)0);
        gl.EnableVertexAttribArray(1);
        gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), (void*)(2 * sizeof(float)));

        gl.BindVertexArray(0);
    }
}