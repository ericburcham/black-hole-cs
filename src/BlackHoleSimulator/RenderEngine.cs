using System.Numerics;
using OpenTK.Graphics.OpenGL4;

namespace BlackHoleSimulator;

public class RenderEngine : IDisposable
{
    private readonly int _screenWidth;
    private readonly int _screenHeight;
    
    private QuadRenderer _quadRenderer;
    
    // Main render targets
    private Framebuffer _blackholeFramebuffer;
    private Framebuffer _brightnessFramebuffer;
    private Framebuffer _bloomCompositeFramebuffer;
    private Framebuffer _tonemappedFramebuffer;
    
    // Bloom framebuffers
    private readonly Framebuffer[] _downsampledFramebuffers = new Framebuffer[8];
    private readonly Framebuffer[] _upsampledFramebuffers = new Framebuffer[8];
    
    // Shaders
    private Shader _blackholeShader;
    private Shader _brightnessShader;
    private Shader _downsampleShader;
    private Shader _upsampleShader;
    private Shader _compositeShader;
    private Shader _tonemappingShader;
    private Shader _passthroughShader;
    
    // Textures
    private Cubemap _galaxyTexture;
    private Texture _colorMapTexture;
    
    private bool _disposed = false;

    public RenderEngine(int screenWidth, int screenHeight)
    {
        _screenWidth = screenWidth;
        _screenHeight = screenHeight;
        
        Initialize();
    }

    private void Initialize()
    {
        _quadRenderer = new QuadRenderer();
        
        // Create framebuffers
        _blackholeFramebuffer = new Framebuffer(_screenWidth, _screenHeight, hdr: true);
        _brightnessFramebuffer = new Framebuffer(_screenWidth, _screenHeight, hdr: true);
        _bloomCompositeFramebuffer = new Framebuffer(_screenWidth, _screenHeight, hdr: true);
        _tonemappedFramebuffer = new Framebuffer(_screenWidth, _screenHeight, hdr: true);
        
        // Create bloom pyramid
        for (int i = 0; i < 8; i++)
        {
            int width = _screenWidth >> (i + 1);
            int height = _screenHeight >> (i + 1);
            _downsampledFramebuffers[i] = new Framebuffer(width, height, hdr: true);
            _upsampledFramebuffers[i] = new Framebuffer(_screenWidth >> i, _screenHeight >> i, hdr: true);
        }
        
        // Load shaders
        _blackholeShader = new Shader("shaders/simple.vert", "shaders/blackhole_main.frag");
        _brightnessShader = new Shader("shaders/simple.vert", "shaders/bloom_brightness_pass.frag");
        _downsampleShader = new Shader("shaders/simple.vert", "shaders/bloom_downsample.frag");
        _upsampleShader = new Shader("shaders/simple.vert", "shaders/bloom_upsample.frag");
        _compositeShader = new Shader("shaders/simple.vert", "shaders/bloom_composite.frag");
        _tonemappingShader = new Shader("shaders/simple.vert", "shaders/tonemapping.frag");
        _passthroughShader = new Shader("shaders/simple.vert", "shaders/passthrough.frag");
        
        // Load textures
        _galaxyTexture = new Cubemap("assets/skybox_nebula_dark");
        _colorMapTexture = Texture.LoadFromFile("assets/color_map.png");
        
        Console.WriteLine("RenderEngine initialized successfully");
    }

    public void Render(BlackHoleParameters parameters)
    {
        // 1. Render black hole to HDR texture
        RenderBlackhole(parameters);
        
        // 2. Extract bright areas
        RenderBrightnessPass();
        
        // 3. Bloom pipeline
        RenderBloomPipeline(parameters.BloomIterations);
        
        // 4. Composite bloom with original
        RenderBloomComposite(parameters);
        
        // 5. Tone mapping
        RenderTonemap(parameters);
        
        // 6. Final pass to screen
        RenderToScreen();
    }

    private void RenderBlackhole(BlackHoleParameters parameters)
    {
        _blackholeFramebuffer.Bind();
        GL.Clear(ClearBufferMask.ColorBufferBit);
        GL.Disable(EnableCap.DepthTest);
        
        _blackholeShader.Use();
        
        // Set uniforms
        _blackholeShader.SetVector2("resolution", new Vector2(_screenWidth, _screenHeight));
        _blackholeShader.SetFloat("mouseX", parameters.MouseX);
        _blackholeShader.SetFloat("mouseY", parameters.MouseY);
        _blackholeShader.SetFloat("time", parameters.Time);
        
        _blackholeShader.SetBool("gravatationalLensing", parameters.GravitationalLensing);
        _blackholeShader.SetBool("renderBlackHole", parameters.RenderBlackHole);
        _blackholeShader.SetBool("mouseControl", parameters.MouseControl);
        _blackholeShader.SetFloat("cameraRoll", parameters.CameraRoll);
        _blackholeShader.SetBool("frontView", parameters.FrontView);
        _blackholeShader.SetBool("topView", parameters.TopView);
        
        _blackholeShader.SetBool("adiskEnabled", parameters.AdiskEnabled);
        _blackholeShader.SetBool("adiskParticle", parameters.AdiskParticle);
        _blackholeShader.SetFloat("adiskDensityV", parameters.AdiskDensityV);
        _blackholeShader.SetFloat("adiskDensityH", parameters.AdiskDensityH);
        _blackholeShader.SetFloat("adiskHeight", parameters.AdiskHeight);
        _blackholeShader.SetFloat("adiskLit", parameters.AdiskLit);
        _blackholeShader.SetFloat("adiskNoiseLOD", parameters.AdiskNoiseLOD);
        _blackholeShader.SetFloat("adiskNoiseScale", parameters.AdiskNoiseScale);
        _blackholeShader.SetFloat("adiskSpeed", parameters.AdiskSpeed);
        
        // Bind textures
        _galaxyTexture.Bind(TextureUnit.Texture0);
        _blackholeShader.SetInt("galaxy", 0);
        
        _colorMapTexture.Bind(TextureUnit.Texture1);
        _blackholeShader.SetInt("colorMap", 1);
        
        _quadRenderer.Render();
        _blackholeFramebuffer.Unbind();
    }

    private void RenderBrightnessPass()
    {
        _brightnessFramebuffer.Bind();
        GL.Clear(ClearBufferMask.ColorBufferBit);
        
        _brightnessShader.Use();
        _brightnessShader.SetVector2("resolution", new Vector2(_screenWidth, _screenHeight));
        
        _blackholeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        _brightnessShader.SetInt("texture0", 0);
        
        _quadRenderer.Render();
        _brightnessFramebuffer.Unbind();
    }

    private void RenderBloomPipeline(int iterations)
    {
        // Downsample pass
        for (int i = 0; i < iterations; i++)
        {
            var framebuffer = _downsampledFramebuffers[i];
            framebuffer.Bind();
            GL.Clear(ClearBufferMask.ColorBufferBit);
            
            _downsampleShader.Use();
            _downsampleShader.SetVector2("resolution", new Vector2(framebuffer.Width, framebuffer.Height));
            
            if (i == 0)
            {
                _brightnessFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
            }
            else
            {
                _downsampledFramebuffers[i - 1].ColorTexture.Bind(TextureUnit.Texture0);
            }
            _downsampleShader.SetInt("texture0", 0);
            
            _quadRenderer.Render();
            framebuffer.Unbind();
        }
        
        // Upsample pass
        for (int i = iterations - 1; i >= 0; i--)
        {
            var framebuffer = _upsampledFramebuffers[i];
            framebuffer.Bind();
            GL.Clear(ClearBufferMask.ColorBufferBit);
            
            _upsampleShader.Use();
            _upsampleShader.SetVector2("resolution", new Vector2(framebuffer.Width, framebuffer.Height));
            
            if (i == iterations - 1)
            {
                _downsampledFramebuffers[i].ColorTexture.Bind(TextureUnit.Texture0);
            }
            else
            {
                _upsampledFramebuffers[i + 1].ColorTexture.Bind(TextureUnit.Texture0);
            }
            _upsampleShader.SetInt("texture0", 0);
            
            if (i == 0)
            {
                _brightnessFramebuffer.ColorTexture.Bind(TextureUnit.Texture1);
            }
            else
            {
                _downsampledFramebuffers[i - 1].ColorTexture.Bind(TextureUnit.Texture1);
            }
            _upsampleShader.SetInt("texture1", 1);
            
            _quadRenderer.Render();
            framebuffer.Unbind();
        }
    }

    private void RenderBloomComposite(BlackHoleParameters parameters)
    {
        _bloomCompositeFramebuffer.Bind();
        GL.Clear(ClearBufferMask.ColorBufferBit);
        
        _compositeShader.Use();
        _compositeShader.SetVector2("resolution", new Vector2(_screenWidth, _screenHeight));
        _compositeShader.SetFloat("bloomStrength", parameters.BloomStrength);
        
        _blackholeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        _compositeShader.SetInt("texture0", 0);
        
        _upsampledFramebuffers[0].ColorTexture.Bind(TextureUnit.Texture1);
        _compositeShader.SetInt("texture1", 1);
        
        _quadRenderer.Render();
        _bloomCompositeFramebuffer.Unbind();
    }

    private void RenderTonemap(BlackHoleParameters parameters)
    {
        _tonemappedFramebuffer.Bind();
        GL.Clear(ClearBufferMask.ColorBufferBit);
        
        _tonemappingShader.Use();
        _tonemappingShader.SetVector2("resolution", new Vector2(_screenWidth, _screenHeight));
        _tonemappingShader.SetBool("tonemappingEnabled", parameters.TonemappingEnabled);
        _tonemappingShader.SetFloat("gamma", parameters.Gamma);
        
        _bloomCompositeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        _tonemappingShader.SetInt("texture0", 0);
        
        _quadRenderer.Render();
        _tonemappedFramebuffer.Unbind();
    }

    private void RenderToScreen()
    {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.Viewport(0, 0, _screenWidth, _screenHeight);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        
        _passthroughShader.Use();
        
        _tonemappedFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        _passthroughShader.SetInt("texture0", 0);
        
        _quadRenderer.Render();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _quadRenderer?.Dispose();
            
            _blackholeFramebuffer?.Dispose();
            _brightnessFramebuffer?.Dispose();
            _bloomCompositeFramebuffer?.Dispose();
            _tonemappedFramebuffer?.Dispose();
            
            for (int i = 0; i < 8; i++)
            {
                _downsampledFramebuffers[i]?.Dispose();
                _upsampledFramebuffers[i]?.Dispose();
            }
            
            _blackholeShader?.Dispose();
            _brightnessShader?.Dispose();
            _downsampleShader?.Dispose();
            _upsampleShader?.Dispose();
            _compositeShader?.Dispose();
            _tonemappingShader?.Dispose();
            _passthroughShader?.Dispose();
            
            _galaxyTexture?.Dispose();
            _colorMapTexture?.Dispose();
            
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}