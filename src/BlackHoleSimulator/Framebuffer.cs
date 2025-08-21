using OpenTK.Graphics.OpenGL4;

namespace BlackHoleSimulator;

public class Framebuffer : IDisposable
{
    public int Handle { get; private set; }
    public Texture ColorTexture { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    private bool _disposed = false;
    private int _depthBuffer = 0;

    public Framebuffer(int width, int height, bool hdr = true, bool createDepthBuffer = false)
    {
        Width = width;
        Height = height;
        
        ColorTexture = new Texture(width, height, hdr: hdr);
        
        Handle = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, Handle);
        
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0,
            TextureTarget.Texture2D, ColorTexture.Handle, 0);

        if (createDepthBuffer)
        {
            _depthBuffer = GL.GenRenderbuffer();
            GL.BindRenderbuffer(RenderbufferTarget.Renderbuffer, _depthBuffer);
            GL.RenderbufferStorage(RenderbufferTarget.Renderbuffer, RenderbufferStorage.Depth24Stencil8, width, height);
            GL.FramebufferRenderbuffer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthStencilAttachment,
                RenderbufferTarget.Renderbuffer, _depthBuffer);
        }

        if (GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete)
        {
            throw new Exception("Framebuffer is not complete!");
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Bind()
    {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, Handle);
        GL.Viewport(0, 0, Width, Height);
    }

    public void Unbind()
    {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (_depthBuffer != 0)
            {
                GL.DeleteRenderbuffer(_depthBuffer);
            }
            ColorTexture?.Dispose();
            GL.DeleteFramebuffer(Handle);
            _disposed = true;
        }
    }

    ~Framebuffer()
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