using System.Numerics;
using Minicraft.Engine;
using Minicraft.Engine.Configuration;
using Minicraft.Engine.Input;
using Minicraft.Rendering;
using Minicraft.Rendering.Data;
using Silk.NET.Input;
using Silk.NET.Input.Sdl;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Windowing.Sdl;

namespace Minicraft.Applications.Client;

public sealed class ClientApplication
{
    private readonly IWindow _window;
    private readonly GameSettings _settings;
    private readonly GameEngine _engine;
    private Renderer? _renderer;
    
    private IKeyboard? _keyboard;
    private IMouse? _mouse;

    private Vector2 _lastMousePosition;
    private bool _firstMouseMove = true;
    
    public ClientApplication()
    {
        _settings = SettingsStorage.Load();
        _engine = new GameEngine(_settings);

        SdlWindowing.RegisterPlatform();
        SdlWindowing.Use();
        SdlInput.RegisterPlatform();
        
        var options = WindowOptions.Default;
        options.Title = "Minicraft";
        options.Size = new Silk.NET.Maths.Vector2D<int>(_settings.Video.Width, _settings.Video.Height);
        options.VSync = _settings.Video.VSync;
        if (_settings.Video.Fullscreen)
            options.WindowState = WindowState.Fullscreen;

        _window = Window.Create(options);

        _window.Load += Load;
        _window.Update += Update;
        _window.Render += Render;
        _window.Closing += Close;
        
        _window.FramebufferResize += size =>
        {
            _renderer?.Resize(size.X, size.Y);
            _engine.Player.Camera.Resize(size.X, size.Y);
        };
    }

    public void Run() => _window.Run();
    
    // ---

    private void Load()
    {
        ConfigureInput();
        
        var size = _window.FramebufferSize;
        var gl = _window.CreateOpenGL(); // Only OpenGL is supported
        
        _renderer = new Renderer(gl);
        _renderer.Initialize();
        
        _engine.Initialize();
        
        _engine.Player.Camera.Resize(size.X, size.Y);
        _renderer.Resize(size.X, size.Y);
        
        ConfigureDefaultBindings();
        StartConsoleReader();
    }

    private void StartConsoleReader()
    {
        var thread = new Thread(() =>
        {
            while (Console.ReadLine() is { } line)
            {
                _engine.Commands.Enqueue(line);
            }
        })
        {
            IsBackground = true,
            Name = "ConsoleCommandReader"
        };
        thread.Start();
    }

    private void Update(double deltaTime)
    {
        _engine.Update(deltaTime);
    }
    
    private void Render(double deltaTime)
    {
        if (_renderer is null) 
            throw new InvalidOperationException("Renderer has not been initialized.");

        var chunks = ChunkRenderData.Convert(_engine.World.Chunks.LoadedChunks);
        
        _renderer.Render(_engine.Player.Camera, chunks, deltaTime, _engine.Player.TargetedBlock);
    }
    
    private void Close()
    {
        _engine.Shutdown();
        _renderer?.Shutdown();
    }
    
    // --- Config ---

    private void ConfigureInput()
    {
        var input = _window.CreateInput();
        _keyboard = input.Keyboards[0];
        _mouse = input.Mice[0];
        
        // Keyboard
        _keyboard.KeyDown += (_, key, _) =>
        {
            if (key == Key.Escape) _window.Close();
            _engine.Input.HandleInput(InputAdapter.ToPhysicalInput(key), true);
        };
        
        _keyboard.KeyUp += (_, key, _) =>
        {
            _engine.Input.HandleInput(InputAdapter.ToPhysicalInput(key), false);
        };
        
        // Mouse
        _mouse.Cursor.CursorMode = CursorMode.Raw;

        _mouse.MouseDown += (_, button) =>
        {
            _engine.Input.HandleInput(InputAdapter.ToPhysicalInput(button), true);
        };

        _mouse.MouseUp += (_, button) =>
        {
            _engine.Input.HandleInput(InputAdapter.ToPhysicalInput(button), false);
        };
        
        _mouse.MouseMove += (_, position) =>
        {
            if (_firstMouseMove)
            {
                _lastMousePosition = position;
                _firstMouseMove = false;
                return;
            }
            
            _engine.Input.AddMouseDelta(position - _lastMousePosition);
            _lastMousePosition = position;
        };
    }
    
    private void ConfigureDefaultBindings()
    {
        var bindings = _engine.Input.Bindings;

        BindKey(GameAction.MoveForward, Key.W);
        BindKey(GameAction.MoveBackward, Key.S);
        BindKey(GameAction.MoveLeft, Key.A);
        BindKey(GameAction.MoveRight, Key.D);
        BindKey(GameAction.Jump, Key.Space);
        BindKey(GameAction.Crouch, Key.ControlLeft);
        
        BindBtn(GameAction.BreakBlock, MouseButton.Left);
        BindBtn(GameAction.PlaceBlock, MouseButton.Right);
        
        return;

        void BindKey(GameAction action, Key key) => bindings.Bind(action, InputAdapter.ToPhysicalInput(key));
        void BindBtn(GameAction action, MouseButton btn) => bindings.Bind(action, InputAdapter.ToPhysicalInput(btn));
    }
}