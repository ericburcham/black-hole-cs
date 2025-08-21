using OpenTK.Graphics.OpenGL4;

namespace BlackHoleSimulator;

public class ImGuiShader : IDisposable
{
    public int Handle { get; private set; }
    private bool _disposed = false;

    public ImGuiShader(int handle)
    {
        Handle = handle;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            GL.DeleteProgram(Handle);
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}