using Minicraft.Rendering.OpenGL;
using Silk.NET.OpenGL;

namespace Minicraft.Rendering.Assets;

public static class AssetManager
{
    private static GL? _gl;
    private static readonly string AssetsRoot = Path.Combine(AppContext.BaseDirectory, "assets");
    
    private static readonly Dictionary<(string Vert, string Frag), OpenGlShader> Shaders = new();
    private static readonly Dictionary<string, OpenGlTexture> Textures = new(StringComparer.OrdinalIgnoreCase);
    
    public static bool IsInitialized => _gl is not null;
    
    public static void Initialize(GL gl)
    {
        if (_gl is not null)
            throw new InvalidOperationException("AssetManager is already initialized.");

        _gl = gl;
    }

    public static OpenGlShader LoadShader(string vertexRelativePath, string fragmentRelativePath)
    {
        var gl = RequireGl();
        var key = (Normalize(vertexRelativePath), Normalize(fragmentRelativePath));

        if (Shaders.TryGetValue(key, out var cached))
            return cached;

        var vertFullPath = ResolveAssetPath("shaders", vertexRelativePath);
        var fragFullPath = ResolveAssetPath("shaders", fragmentRelativePath);

        var vertexSource = File.ReadAllText(vertFullPath);
        var fragmentSource = File.ReadAllText(fragFullPath);

        var shader = new OpenGlShader(gl, vertexSource, fragmentSource);
        
        Shaders[key] = shader;
        return shader;
    }

    public static OpenGlTexture LoadTexture(string relativePath)
    {
        var gl = RequireGl();
        var key = Normalize(relativePath);

        if (Textures.TryGetValue(key, out var cached))
            return cached;

        var fullPath = ResolveAssetPath("textures", relativePath);
        var texture = new OpenGlTexture(gl, fullPath);
        
        Textures[key] = texture;
        return texture;
    }

    public static void Shutdown()
    {
        foreach (var shader in Shaders.Values)
            shader.Dispose();
        Shaders.Clear();

        foreach (var texture in Textures.Values)
            texture.Dispose();
        Textures.Clear();

        _gl = null;
    }

    // -
    
    private static GL RequireGl() =>
        _gl ?? throw new InvalidOperationException("AssetManager has not been initialized.");

    private static string ResolveAssetPath(string category, string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(AssetsRoot, category, relativePath));
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Missing {category} asset at '{fullPath}'.", fullPath);

        return fullPath;
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}