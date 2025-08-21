using OpenTK.Graphics.OpenGL4;
using System.Text;

namespace BlackHoleSimulator;

public class Shader : IDisposable
{
    public int Handle { get; private set; }
    
    private bool _disposed = false;
    private readonly Dictionary<string, int> _uniformLocations = new();

    public Shader(string vertexPath, string fragmentPath)
    {
        string vertexSource = LoadShaderSource(vertexPath);
        string fragmentSource = LoadShaderSource(fragmentPath);
        
        int vertexShader = CompileShader(ShaderType.VertexShader, vertexSource);
        int fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentSource);
        
        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vertexShader);
        GL.AttachShader(Handle, fragmentShader);
        GL.LinkProgram(Handle);
        
        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int success);
        if (success == 0)
        {
            string infoLog = GL.GetProgramInfoLog(Handle);
            throw new Exception($"Error linking shader program: {infoLog}");
        }
        
        GL.DetachShader(Handle, vertexShader);
        GL.DetachShader(Handle, fragmentShader);
        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);
    }

    private string LoadShaderSource(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Shader file not found: {path}");
        }
        return File.ReadAllText(path);
    }

    private int CompileShader(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int success);
        if (success == 0)
        {
            string infoLog = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new Exception($"Error compiling {type} shader: {infoLog}");
        }
        
        return shader;
    }

    public void Use()
    {
        GL.UseProgram(Handle);
    }

    public int GetUniformLocation(string name)
    {
        if (!_uniformLocations.TryGetValue(name, out int location))
        {
            location = GL.GetUniformLocation(Handle, name);
            _uniformLocations[name] = location;
            if (location == -1)
            {
                Console.WriteLine($"Warning: Uniform '{name}' not found in shader");
            }
        }
        return location;
    }

    public void SetFloat(string name, float value)
    {
        GL.UseProgram(Handle);
        GL.Uniform1(GetUniformLocation(name), value);
    }

    public void SetInt(string name, int value)
    {
        GL.UseProgram(Handle);
        GL.Uniform1(GetUniformLocation(name), value);
    }

    public void SetVector2(string name, System.Numerics.Vector2 value)
    {
        GL.UseProgram(Handle);
        GL.Uniform2(GetUniformLocation(name), value.X, value.Y);
    }

    public void SetVector3(string name, System.Numerics.Vector3 value)
    {
        GL.UseProgram(Handle);
        GL.Uniform3(GetUniformLocation(name), value.X, value.Y, value.Z);
    }

    public void SetBool(string name, bool value)
    {
        GL.UseProgram(Handle);
        GL.Uniform1(GetUniformLocation(name), value ? 1.0f : 0.0f);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            GL.DeleteProgram(Handle);
            _disposed = true;
        }
    }

    ~Shader()
    {
        if (!_disposed)
        {
            Console.WriteLine("GPU Resource leak! Did you forget to call Dispose()?");
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}