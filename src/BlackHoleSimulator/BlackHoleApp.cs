using System.Numerics;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using ImGuiNET;

namespace BlackHoleSimulator;

public class BlackHoleApp : GameWindow
{
    private int _displayWidth;  // Actual display resolution
    private int _displayHeight;

    private ImGuiController _imGuiController;
    private RenderEngine _renderEngine;
    private BlackHoleParameters _parameters;
    private Vector2 _mousePosition;
    private ResolutionManager _resolutionManager;

    public BlackHoleApp() : base(GameWindowSettings.Default, 
        new NativeWindowSettings()
        {
            Title = "Black Hole Simulator",
            WindowBorder = WindowBorder.Hidden,
            StartVisible = true,
            StartFocused = true,
            API = ContextAPI.OpenGL,
            Profile = ContextProfile.Core,
            APIVersion = new Version(3, 3),
            WindowState = WindowState.Fullscreen
        })
    {
        _parameters = new BlackHoleParameters();
        Location = new OpenTK.Mathematics.Vector2i(0, 0);
    }

    protected override void OnLoad()
    {
        base.OnLoad();

        // Get actual display resolution
        _displayWidth = ClientSize.X;
        _displayHeight = ClientSize.Y;

        // Initialize resolution manager
        _resolutionManager = new ResolutionManager(_displayWidth, _displayHeight);

        GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);
        GL.Enable(EnableCap.DepthTest);

        _imGuiController = new ImGuiController(_displayWidth, _displayHeight);
        _renderEngine = new RenderEngine(_resolutionManager.CurrentWidth, _resolutionManager.CurrentHeight, _displayWidth, _displayHeight);

        VSync = VSyncMode.On;
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);

        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        // Update parameters with mouse position (scale from display to render resolution)
        _parameters.MouseX = _mousePosition.X * _resolutionManager.CurrentWidth / _displayWidth;
        _parameters.MouseY = _mousePosition.Y * _resolutionManager.CurrentHeight / _displayHeight;
        _parameters.Time = (float)GLFW.GetTime();

        // Render black hole
        _renderEngine.Render(_parameters);

        // ImGui controls
        _imGuiController.Update(this, (float)e.Time);
        RenderImGui();
        _imGuiController.Render();

        SwapBuffers();
    }

    private void RenderImGui()
    {
        if (ImGui.Begin("Black Hole Controls"))
        {
            bool gravitationalLensing = _parameters.GravitationalLensing;
            if (ImGui.Checkbox("Gravitational Lensing", ref gravitationalLensing))
                _parameters.GravitationalLensing = gravitationalLensing;
                
            bool renderBlackHole = _parameters.RenderBlackHole;
            if (ImGui.Checkbox("Render Black Hole", ref renderBlackHole))
                _parameters.RenderBlackHole = renderBlackHole;
                
            bool mouseControl = _parameters.MouseControl;
            if (ImGui.Checkbox("Mouse Control", ref mouseControl))
                _parameters.MouseControl = mouseControl;
                
            float cameraRoll = _parameters.CameraRoll;
            if (ImGui.SliderFloat("Camera Roll", ref cameraRoll, -180.0f, 180.0f))
                _parameters.CameraRoll = cameraRoll;
                
            bool frontView = _parameters.FrontView;
            if (ImGui.Checkbox("Front View", ref frontView))
                _parameters.FrontView = frontView;
                
            bool topView = _parameters.TopView;
            if (ImGui.Checkbox("Top View", ref topView))
                _parameters.TopView = topView;
            
            ImGui.Separator();
            ImGui.Text("Accretion Disk");
            
            bool adiskEnabled = _parameters.AdiskEnabled;
            if (ImGui.Checkbox("Disk Enabled", ref adiskEnabled))
                _parameters.AdiskEnabled = adiskEnabled;
                
            bool adiskParticle = _parameters.AdiskParticle;
            if (ImGui.Checkbox("Disk Particles", ref adiskParticle))
                _parameters.AdiskParticle = adiskParticle;
                
            float adiskDensityV = _parameters.AdiskDensityV;
            if (ImGui.SliderFloat("Disk Density V", ref adiskDensityV, 0.0f, 10.0f))
                _parameters.AdiskDensityV = adiskDensityV;
                
            float adiskDensityH = _parameters.AdiskDensityH;
            if (ImGui.SliderFloat("Disk Density H", ref adiskDensityH, 0.0f, 10.0f))
                _parameters.AdiskDensityH = adiskDensityH;
                
            float adiskHeight = _parameters.AdiskHeight;
            if (ImGui.SliderFloat("Disk Height", ref adiskHeight, 0.0f, 1.0f))
                _parameters.AdiskHeight = adiskHeight;
                
            float adiskLit = _parameters.AdiskLit;
            if (ImGui.SliderFloat("Disk Lighting", ref adiskLit, 0.0f, 4.0f))
                _parameters.AdiskLit = adiskLit;
                
            float adiskNoiseLOD = _parameters.AdiskNoiseLOD;
            if (ImGui.SliderFloat("Noise LOD", ref adiskNoiseLOD, 1.0f, 12.0f))
                _parameters.AdiskNoiseLOD = adiskNoiseLOD;
                
            float adiskNoiseScale = _parameters.AdiskNoiseScale;
            if (ImGui.SliderFloat("Noise Scale", ref adiskNoiseScale, 0.0f, 10.0f))
                _parameters.AdiskNoiseScale = adiskNoiseScale;
                
            float adiskSpeed = _parameters.AdiskSpeed;
            if (ImGui.SliderFloat("Disk Speed", ref adiskSpeed, 0.0f, 1.0f))
                _parameters.AdiskSpeed = adiskSpeed;

            ImGui.Separator();
            
            int bloomIterations = _parameters.BloomIterations;
            if (ImGui.SliderInt("Bloom Iterations", ref bloomIterations, 1, 8))
                _parameters.BloomIterations = bloomIterations;
                
            float bloomStrength = _parameters.BloomStrength;
            if (ImGui.SliderFloat("Bloom Strength", ref bloomStrength, 0.0f, 1.0f))
                _parameters.BloomStrength = bloomStrength;
                
            bool tonemappingEnabled = _parameters.TonemappingEnabled;
            if (ImGui.Checkbox("Tone Mapping", ref tonemappingEnabled))
                _parameters.TonemappingEnabled = tonemappingEnabled;
                
            float gamma = _parameters.Gamma;
            if (ImGui.SliderFloat("Gamma", ref gamma, 1.0f, 4.0f))
                _parameters.Gamma = gamma;

            ImGui.Separator();
            ImGui.Text($"Render Resolution: {_resolutionManager.GetCurrentResolutionString()}");
            ImGui.Text("Use mouse wheel to scale quality up/down");
            ImGui.ProgressBar(_resolutionManager.GetRelativeQuality(), new System.Numerics.Vector2(200, 0), $"Quality: {(_resolutionManager.GetRelativeQuality() * 100):F0}%");
        }
        ImGui.End();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);

        if (KeyboardState.IsKeyDown(Keys.Escape))
        {
            Close();
        }
    }

    protected override void OnMouseMove(MouseMoveEventArgs e)
    {
        base.OnMouseMove(e);
        _mousePosition = new Vector2((float)e.X, (float)e.Y);
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        
        // Update display resolution
        _displayWidth = ClientSize.X;
        _displayHeight = ClientSize.Y;
        
        // Update render engine with new display size
        _renderEngine?.UpdateDisplaySize(_displayWidth, _displayHeight);
        
        _imGuiController?.WindowResized(_displayWidth, _displayHeight);
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        _imGuiController.PressChar((char)e.Unicode);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        
        // Handle resolution scaling (scroll up = higher quality, down = lower quality)
        bool resolutionChanged = false;
        if (e.Offset.Y > 0)
        {
            resolutionChanged = _resolutionManager.ScrollUp();
        }
        else if (e.Offset.Y < 0)
        {
            resolutionChanged = _resolutionManager.ScrollDown();
        }
        
        if (resolutionChanged)
        {
            _renderEngine.UpdateRenderResolution(_resolutionManager.CurrentWidth, _resolutionManager.CurrentHeight);
            Console.WriteLine($"Resolution changed to: {_resolutionManager.GetCurrentResolutionString()}");
        }
        
        _imGuiController.MouseScroll(new Vector2(e.Offset.X, e.Offset.Y));
    }

    protected override void OnUnload()
    {
        _imGuiController?.Dispose();
        _renderEngine?.Dispose();
        base.OnUnload();
    }
}