using OpenTK.Graphics.OpenGL4;
using StbImageSharp;

namespace BlackHoleSimulator;

public class Cubemap : IDisposable
{
    public int Handle { get; private set; }
    private bool _disposed = false;

    private readonly string[] _faces = { "right.png", "left.png", "top.png", "bottom.png", "front.png", "back.png" };

    public Cubemap(string directory)
    {
        Handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.TextureCubeMap, Handle);

        for (int i = 0; i < _faces.Length; i++)
        {
            string facePath = Path.Combine(directory, _faces[i]);
            if (!File.Exists(facePath))
            {
                throw new FileNotFoundException($"Cubemap face not found: {facePath}");
            }

            using var stream = File.OpenRead(facePath);
            ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlue);

            unsafe
            {
                fixed (byte* ptr = image.Data)
                {
                    GL.TexImage2D(TextureTarget.TextureCubeMapPositiveX + i, 0, PixelInternalFormat.Rgb,
                        image.Width, image.Height, 0, PixelFormat.Rgb, PixelType.UnsignedByte, (IntPtr)ptr);
                }
            }
        }

        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapR, (int)TextureWrapMode.ClampToEdge);

        GL.BindTexture(TextureTarget.TextureCubeMap, 0);
    }

    public void Bind(TextureUnit unit = TextureUnit.Texture0)
    {
        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.TextureCubeMap, Handle);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            GL.DeleteTexture(Handle);
            _disposed = true;
        }
    }

    ~Cubemap()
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