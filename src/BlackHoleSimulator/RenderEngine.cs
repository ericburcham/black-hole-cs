using System.Numerics;
using OpenTK.Graphics.OpenGL4;

namespace BlackHoleSimulator;

public class RenderEngine : IDisposable
{
    private int _renderWidth;   // Internal render resolution (dynamic)
    private int _renderHeight;
    private int _displayWidth;          // Display resolution (dynamic)
    private int _displayHeight;
    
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
    
    // Uniform caches
    private UniformCache _blackholeCache;
    private UniformCache _brightnessCache;
    private UniformCache _downsampleCache;
    private UniformCache _upsampleCache;
    private UniformCache _compositeCache;
    private UniformCache _tonemappingCache;
    private UniformCache _passthroughCache;
    
    // Textures
    private Cubemap _galaxyTexture;
    private Texture _colorMapTexture;
    
    private bool _disposed = false;

    public RenderEngine(int renderWidth, int renderHeight, int displayWidth, int displayHeight)
    {
        _renderWidth = renderWidth;
        _renderHeight = renderHeight;
        _displayWidth = displayWidth;
        _displayHeight = displayHeight;
        
        Initialize();
    }

    private void Initialize()
    {
        _quadRenderer = new QuadRenderer();
        
        // Create framebuffers using render resolution
        _blackholeFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _brightnessFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _bloomCompositeFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _tonemappedFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        
        // Create bloom pyramid using render resolution
        for (int i = 0; i < 8; i++)
        {
            int width = _renderWidth >> (i + 1);
            int height = _renderHeight >> (i + 1);
            _downsampledFramebuffers[i] = new Framebuffer(width, height, hdr: true);
            _upsampledFramebuffers[i] = new Framebuffer(_renderWidth >> i, _renderHeight >> i, hdr: true);
        }
        
        // Load shaders
        _blackholeShader = new Shader("shaders/simple.vert", "shaders/blackhole_main.frag");
        _brightnessShader = new Shader("shaders/simple.vert", "shaders/bloom_brightness_pass.frag");
        _downsampleShader = new Shader("shaders/simple.vert", "shaders/bloom_downsample.frag");
        _upsampleShader = new Shader("shaders/simple.vert", "shaders/bloom_upsample.frag");
        _compositeShader = new Shader("shaders/simple.vert", "shaders/bloom_composite.frag");
        _tonemappingShader = new Shader("shaders/simple.vert", "shaders/tonemapping.frag");
        _passthroughShader = new Shader("shaders/simple.vert", "shaders/passthrough.frag");
        
        // Initialize uniform caches
        _blackholeCache = new UniformCache(_blackholeShader);
        _brightnessCache = new UniformCache(_brightnessShader);
        _downsampleCache = new UniformCache(_downsampleShader);
        _upsampleCache = new UniformCache(_upsampleShader);
        _compositeCache = new UniformCache(_compositeShader);
        _tonemappingCache = new UniformCache(_tonemappingShader);
        _passthroughCache = new UniformCache(_passthroughShader);
        
        // Set texture uniform locations once during initialization
        InitializeTextureUniforms();
        
        // Load textures
        _galaxyTexture = new Cubemap("assets/skybox_nebula_dark");
        _colorMapTexture = Texture.LoadFromFile("assets/color_map.png");
        
        Console.WriteLine("RenderEngine initialized successfully");
    }

    public void UpdateDisplaySize(int displayWidth, int displayHeight)
    {
        _displayWidth = displayWidth;
        _displayHeight = displayHeight;
    }

    public void UpdateRenderResolution(int newRenderWidth, int newRenderHeight)
    {
        // Dispose old framebuffers
        DisposeFramebuffers();

        // Update render resolution
        _renderWidth = newRenderWidth;
        _renderHeight = newRenderHeight;

        // Recreate framebuffers with new resolution
        RecreateFramebuffers();
    }

    private void DisposeFramebuffers()
    {
        _blackholeFramebuffer?.Dispose();
        _brightnessFramebuffer?.Dispose();
        _bloomCompositeFramebuffer?.Dispose();
        _tonemappedFramebuffer?.Dispose();

        for (int i = 0; i < 8; i++)
        {
            _downsampledFramebuffers[i]?.Dispose();
            _upsampledFramebuffers[i]?.Dispose();
        }
    }

    private void RecreateFramebuffers()
    {
        // Create framebuffers using new render resolution
        _blackholeFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _brightnessFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _bloomCompositeFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);
        _tonemappedFramebuffer = new Framebuffer(_renderWidth, _renderHeight, hdr: true);

        // Create bloom pyramid using new render resolution
        for (int i = 0; i < 8; i++)
        {
            int width = _renderWidth >> (i + 1);
            int height = _renderHeight >> (i + 1);
            _downsampledFramebuffers[i] = new Framebuffer(width, height, hdr: true);
            _upsampledFramebuffers[i] = new Framebuffer(_renderWidth >> i, _renderHeight >> i, hdr: true);
        }
    }

    private void InitializeTextureUniforms()
    {
        // Set texture binding locations once - these never change
        _blackholeShader.Use();
        _blackholeShader.SetInt("galaxy", 0);
        _blackholeShader.SetInt("colorMap", 1);
        
        _brightnessShader.Use();
        _brightnessShader.SetInt("texture0", 0);
        
        _downsampleShader.Use();
        _downsampleShader.SetInt("texture0", 0);
        
        _upsampleShader.Use();
        _upsampleShader.SetInt("texture0", 0);
        _upsampleShader.SetInt("texture1", 1);
        
        _compositeShader.Use();
        _compositeShader.SetInt("texture0", 0);
        _compositeShader.SetInt("texture1", 1);
        
        _tonemappingShader.Use();
        _tonemappingShader.SetInt("texture0", 0);
        
        _passthroughShader.Use();
        _passthroughShader.SetInt("texture0", 0);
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
        // Skip clear - fullscreen quad overwrites entire buffer
        GL.Disable(EnableCap.DepthTest);
        
        _blackholeShader.Use();
        
        // Set uniforms using cache (only updates changed values)
        _blackholeCache.SetVector2("resolution", new Vector2(_renderWidth, _renderHeight));
        _blackholeCache.SetFloat("mouseX", parameters.MouseX);
        _blackholeCache.SetFloat("mouseY", parameters.MouseY);
        _blackholeCache.SetFloat("time", parameters.Time);
        
        _blackholeCache.SetBool("gravatationalLensing", parameters.GravitationalLensing);
        _blackholeCache.SetBool("renderBlackHole", parameters.RenderBlackHole);
        _blackholeCache.SetBool("mouseControl", parameters.MouseControl);
        _blackholeCache.SetFloat("cameraRoll", parameters.CameraRoll);
        _blackholeCache.SetBool("frontView", parameters.FrontView);
        _blackholeCache.SetBool("topView", parameters.TopView);
        
        _blackholeCache.SetBool("adiskEnabled", parameters.AdiskEnabled);
        _blackholeCache.SetBool("adiskParticle", parameters.AdiskParticle);
        _blackholeCache.SetFloat("adiskDensityV", parameters.AdiskDensityV);
        _blackholeCache.SetFloat("adiskDensityH", parameters.AdiskDensityH);
        _blackholeCache.SetFloat("adiskHeight", parameters.AdiskHeight);
        _blackholeCache.SetFloat("adiskLit", parameters.AdiskLit);
        _blackholeCache.SetFloat("adiskNoiseLOD", parameters.AdiskNoiseLOD);
        _blackholeCache.SetFloat("adiskNoiseScale", parameters.AdiskNoiseScale);
        _blackholeCache.SetFloat("adiskSpeed", parameters.AdiskSpeed);
        
        // Bind textures (uniform locations set once during initialization)
        _galaxyTexture.Bind(TextureUnit.Texture0);
        _colorMapTexture.Bind(TextureUnit.Texture1);
        
        _quadRenderer.Render();
        _blackholeFramebuffer.Unbind();
    }

    private void RenderBrightnessPass()
    {
        _brightnessFramebuffer.Bind();
        // Skip clear - fullscreen quad overwrites entire buffer
        
        _brightnessShader.Use();
        _brightnessCache.SetVector2("resolution", new Vector2(_renderWidth, _renderHeight));
        
        _blackholeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        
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
            // Skip clear - fullscreen quad overwrites entire buffer
            
            _downsampleShader.Use();
            _downsampleCache.SetVector2("resolution", new Vector2(framebuffer.Width, framebuffer.Height));
            
            if (i == 0)
            {
                _brightnessFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
            }
            else
            {
                _downsampledFramebuffers[i - 1].ColorTexture.Bind(TextureUnit.Texture0);
            }
            
            _quadRenderer.Render();
            framebuffer.Unbind();
        }
        
        // Upsample pass
        for (int i = iterations - 1; i >= 0; i--)
        {
            var framebuffer = _upsampledFramebuffers[i];
            framebuffer.Bind();
            // Skip clear - fullscreen quad overwrites entire buffer
            
            _upsampleShader.Use();
            _upsampleCache.SetVector2("resolution", new Vector2(framebuffer.Width, framebuffer.Height));
            
            if (i == iterations - 1)
            {
                _downsampledFramebuffers[i].ColorTexture.Bind(TextureUnit.Texture0);
            }
            else
            {
                _upsampledFramebuffers[i + 1].ColorTexture.Bind(TextureUnit.Texture0);
            }
            
            if (i == 0)
            {
                _brightnessFramebuffer.ColorTexture.Bind(TextureUnit.Texture1);
            }
            else
            {
                _downsampledFramebuffers[i - 1].ColorTexture.Bind(TextureUnit.Texture1);
            }
            
            _quadRenderer.Render();
            framebuffer.Unbind();
        }
    }

    private void RenderBloomComposite(BlackHoleParameters parameters)
    {
        _bloomCompositeFramebuffer.Bind();
        // Skip clear - fullscreen quad overwrites entire buffer
        
        _compositeShader.Use();
        _compositeCache.SetVector2("resolution", new Vector2(_renderWidth, _renderHeight));
        _compositeCache.SetFloat("bloomStrength", parameters.BloomStrength);
        
        _blackholeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        _upsampledFramebuffers[0].ColorTexture.Bind(TextureUnit.Texture1);
        
        _quadRenderer.Render();
        _bloomCompositeFramebuffer.Unbind();
    }

    private void RenderTonemap(BlackHoleParameters parameters)
    {
        _tonemappedFramebuffer.Bind();
        // Skip clear - fullscreen quad overwrites entire buffer
        
        _tonemappingShader.Use();
        _tonemappingCache.SetVector2("resolution", new Vector2(_renderWidth, _renderHeight));
        _tonemappingCache.SetBool("tonemappingEnabled", parameters.TonemappingEnabled);
        _tonemappingCache.SetFloat("gamma", parameters.Gamma);
        
        _bloomCompositeFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        
        _quadRenderer.Render();
        _tonemappedFramebuffer.Unbind();
    }

    private void RenderToScreen()
    {
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        // Set viewport to display size (will upscale our render resolution)
        GL.Viewport(0, 0, _displayWidth, _displayHeight);
        GL.Clear(ClearBufferMask.ColorBufferBit);
        
        _passthroughShader.Use();
        
        _tonemappedFramebuffer.ColorTexture.Bind(TextureUnit.Texture0);
        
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