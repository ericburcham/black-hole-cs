using OpenTK.Graphics.OpenGL4;
using StbImageSharp;

namespace BlackHoleSimulator;

public class Texture : IDisposable
{
    public int Handle { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    private bool _disposed = false;

    public Texture(int width, int height, IntPtr data = default, bool hdr = true)
    {
        Width = width;
        Height = height;
        
        Handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, Handle);

        if (data != IntPtr.Zero)
        {
            GL.TexImage2D(TextureTarget.Texture2D, 0, 
                hdr ? PixelInternalFormat.Rgb16f : PixelInternalFormat.Rgb, 
                width, height, 0, PixelFormat.Rgb, 
                hdr ? PixelType.Float : PixelType.UnsignedByte, data);
        }
        else
        {
            GL.TexImage2D(TextureTarget.Texture2D, 0,
                hdr ? PixelInternalFormat.Rgb16f : PixelInternalFormat.Rgb,
                width, height, 0, PixelFormat.Rgb,
                hdr ? PixelType.Float : PixelType.UnsignedByte, IntPtr.Zero);
        }

        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public static Texture LoadFromFile(string path)
    {
        using var stream = File.OpenRead(path);
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlue);
        
        var texture = new Texture(image.Width, image.Height, hdr: false);
        GL.BindTexture(TextureTarget.Texture2D, texture.Handle);
        
        unsafe
        {
            fixed (byte* ptr = image.Data)
            {
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgb,
                    image.Width, image.Height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, (IntPtr)ptr);
            }
        }
        
        GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);
        GL.BindTexture(TextureTarget.Texture2D, 0);
        
        return texture;
    }

    public void Bind(TextureUnit unit = TextureUnit.Texture0)
    {
        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.Texture2D, Handle);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            GL.DeleteTexture(Handle);
            _disposed = true;
        }
    }

    ~Texture()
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