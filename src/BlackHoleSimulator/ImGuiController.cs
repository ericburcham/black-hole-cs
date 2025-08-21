using System.Numerics;
using System.Runtime.CompilerServices;
using ImGuiNET;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace BlackHoleSimulator;

public class ImGuiController : IDisposable
{
    private bool _disposed = false;
    private int _vertexArray;
    private int _vertexBuffer;
    private int _indexBuffer;
    private Texture _fontTexture;
    private ImGuiShader _shader;
    private int _windowWidth;
    private int _windowHeight;
    private Vector2 _scaleFactor = Vector2.One;

    public ImGuiController(int width, int height)
    {
        _windowWidth = width;
        _windowHeight = height;

        IntPtr context = ImGui.CreateContext();
        ImGui.SetCurrentContext(context);

        var io = ImGui.GetIO();
        io.Fonts.AddFontDefault();
        io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
        io.ConfigFlags |= ImGuiConfigFlags.NavEnableKeyboard;

        CreateDeviceResources();
        SetKeyMappings();
        SetPerFrameImGuiData(1f / 60f);

        ImGui.NewFrame();
    }

    public void WindowResized(int width, int height)
    {
        _windowWidth = width;
        _windowHeight = height;
    }

    public void DestroyDeviceObjects()
    {
        Dispose();
    }

    public void CreateDeviceResources()
    {
        _vertexArray = GL.GenVertexArray();
        GL.BindVertexArray(_vertexArray);

        _vertexBuffer = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);

        _indexBuffer = GL.GenBuffer();
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, _indexBuffer);

        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, Unsafe.SizeOf<ImDrawVert>(), 0);

        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, Unsafe.SizeOf<ImDrawVert>(), 8);

        GL.EnableVertexAttribArray(2);
        GL.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, Unsafe.SizeOf<ImDrawVert>(), 16);

        GL.BindVertexArray(0);

        CreateFontsTexture();
        CreateShader();
    }

    private void CreateFontsTexture()
    {
        var io = ImGui.GetIO();
        io.Fonts.GetTexDataAsRGBA32(out IntPtr pixels, out int width, out int height, out int bytesPerPixel);

        int handle = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, handle);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, width, height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);

        // Create a texture wrapper
        _fontTexture = new Texture(width, height, hdr: false);
        
        // Use reflection to set the handle (not ideal but works)
        var handleField = typeof(Texture).GetField("Handle");
        if (handleField != null)
        {
            handleField.SetValue(_fontTexture, handle);
        }

        io.Fonts.SetTexID((IntPtr)handle);
        io.Fonts.ClearTexData();
    }

    private void CreateShader()
    {
        const string vertexSource = @"#version 330 core
uniform mat4 projection_matrix;
layout(location = 0) in vec2 in_position;
layout(location = 1) in vec2 in_texCoord;
layout(location = 2) in vec4 in_color;
out vec4 color;
out vec2 texCoord;
void main()
{
    gl_Position = projection_matrix * vec4(in_position, 0, 1);
    color = in_color;
    texCoord = in_texCoord;
}";

        const string fragmentSource = @"#version 330 core
uniform sampler2D in_fontTexture;
in vec4 color;
in vec2 texCoord;
out vec4 outputColor;
void main()
{
    outputColor = color * texture(in_fontTexture, texCoord);
}";

        int vertexShader = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(vertexShader, vertexSource);
        GL.CompileShader(vertexShader);

        int fragmentShader = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(fragmentShader, fragmentSource);
        GL.CompileShader(fragmentShader);

        int program = GL.CreateProgram();
        GL.AttachShader(program, vertexShader);
        GL.AttachShader(program, fragmentShader);
        GL.LinkProgram(program);

        GL.DetachShader(program, vertexShader);
        GL.DetachShader(program, fragmentShader);
        GL.DeleteShader(vertexShader);
        GL.DeleteShader(fragmentShader);

        // Create a simple shader wrapper by setting the handle directly
        _shader = new ImGuiShader(program);

        GL.UseProgram(_shader.Handle);
        GL.Uniform1(GL.GetUniformLocation(_shader.Handle, "in_fontTexture"), 0);
        GL.UseProgram(0);
    }

    public void Render()
    {
        if (_disposed) return;

        ImGui.Render();
        RenderImDrawData(ImGui.GetDrawData());
    }

    public void Update(GameWindow wnd, float deltaSeconds)
    {
        if (_disposed) return;

        SetPerFrameImGuiData(deltaSeconds);
        UpdateImGuiInput(wnd);

        ImGui.NewFrame();
    }

    private void SetPerFrameImGuiData(float deltaSeconds)
    {
        var io = ImGui.GetIO();
        io.DisplaySize = new Vector2(_windowWidth / _scaleFactor.X, _windowHeight / _scaleFactor.Y);
        io.DisplayFramebufferScale = _scaleFactor;
        io.DeltaTime = deltaSeconds;
    }

    private void UpdateImGuiInput(GameWindow wnd)
    {
        var io = ImGui.GetIO();
        var mouseState = wnd.MouseState;
        var keyboardState = wnd.KeyboardState;

        io.MouseDown[0] = mouseState[MouseButton.Left];
        io.MouseDown[1] = mouseState[MouseButton.Right];
        io.MouseDown[2] = mouseState[MouseButton.Middle];

        var screenPoint = new Vector2((int)mouseState.Position.X, (int)mouseState.Position.Y);
        io.MousePos = new Vector2(screenPoint.X, screenPoint.Y);

        foreach (Keys key in Enum.GetValues<Keys>())
        {
            if (TryMapKey(key, out ImGuiKey imguikey))
            {
                io.AddKeyEvent(imguikey, keyboardState.IsKeyDown(key));
            }
        }

        // Skip problematic character input for now
        // This would need proper character handling

        io.KeyCtrl = keyboardState.IsKeyDown(Keys.LeftControl) || keyboardState.IsKeyDown(Keys.RightControl);
        io.KeyAlt = keyboardState.IsKeyDown(Keys.LeftAlt) || keyboardState.IsKeyDown(Keys.RightAlt);
        io.KeyShift = keyboardState.IsKeyDown(Keys.LeftShift) || keyboardState.IsKeyDown(Keys.RightShift);
        io.KeySuper = keyboardState.IsKeyDown(Keys.LeftSuper) || keyboardState.IsKeyDown(Keys.RightSuper);
    }

    internal void PressChar(char keyChar)
    {
        ImGui.GetIO().AddInputCharacter(keyChar);
    }

    internal void MouseScroll(Vector2 offset)
    {
        ImGui.GetIO().MouseWheel = offset.Y;
        ImGui.GetIO().MouseWheelH = offset.X;
    }

    private static readonly Keys[] _keyEnumArr = (Keys[])Enum.GetValues(typeof(Keys));
    
    private void SetKeyMappings()
    {
        var io = ImGui.GetIO();
        io.KeyMap[(int)ImGuiKey.Tab] = (int)Keys.Tab;
        io.KeyMap[(int)ImGuiKey.LeftArrow] = (int)Keys.Left;
        io.KeyMap[(int)ImGuiKey.RightArrow] = (int)Keys.Right;
        io.KeyMap[(int)ImGuiKey.UpArrow] = (int)Keys.Up;
        io.KeyMap[(int)ImGuiKey.DownArrow] = (int)Keys.Down;
        io.KeyMap[(int)ImGuiKey.PageUp] = (int)Keys.PageUp;
        io.KeyMap[(int)ImGuiKey.PageDown] = (int)Keys.PageDown;
        io.KeyMap[(int)ImGuiKey.Home] = (int)Keys.Home;
        io.KeyMap[(int)ImGuiKey.End] = (int)Keys.End;
        io.KeyMap[(int)ImGuiKey.Delete] = (int)Keys.Delete;
        io.KeyMap[(int)ImGuiKey.Backspace] = (int)Keys.Backspace;
        io.KeyMap[(int)ImGuiKey.Space] = (int)Keys.Space;
        io.KeyMap[(int)ImGuiKey.Enter] = (int)Keys.Enter;
        io.KeyMap[(int)ImGuiKey.Escape] = (int)Keys.Escape;
        io.KeyMap[(int)ImGuiKey.A] = (int)Keys.A;
        io.KeyMap[(int)ImGuiKey.C] = (int)Keys.C;
        io.KeyMap[(int)ImGuiKey.V] = (int)Keys.V;
        io.KeyMap[(int)ImGuiKey.X] = (int)Keys.X;
        io.KeyMap[(int)ImGuiKey.Y] = (int)Keys.Y;
        io.KeyMap[(int)ImGuiKey.Z] = (int)Keys.Z;
    }

    private bool TryMapKey(Keys key, out ImGuiKey result)
    {
        ImGuiKey KeyToImGuiKeyShortcut(Keys keyToConvert, ImGuiKey target)
        {
            return keyToConvert == key ? target : ImGuiKey.None;
        }

        var mapped = KeyToImGuiKeyShortcut(Keys.Tab, ImGuiKey.Tab);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Left, ImGuiKey.LeftArrow);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Right, ImGuiKey.RightArrow);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Up, ImGuiKey.UpArrow);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Down, ImGuiKey.DownArrow);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Enter, ImGuiKey.Enter);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        mapped = KeyToImGuiKeyShortcut(Keys.Escape, ImGuiKey.Escape);
        if (mapped != ImGuiKey.None) { result = mapped; return result != ImGuiKey.None; }
        
        result = ImGuiKey.None;

        return result != ImGuiKey.None;
    }

    private void RenderImDrawData(ImDrawDataPtr drawData)
    {
        if (drawData.CmdListsCount == 0) return;

        for (int i = 0; i < drawData.CmdListsCount; i++)
        {
            ImDrawListPtr cmdList = drawData.CmdListsRange[i];

            int vertexSize = cmdList.VtxBuffer.Size * Unsafe.SizeOf<ImDrawVert>();
            if (vertexSize > 0)
            {
                GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
                GL.BufferData(BufferTarget.ArrayBuffer, vertexSize, cmdList.VtxBuffer.Data, BufferUsageHint.StreamDraw);
            }

            int indexSize = cmdList.IdxBuffer.Size * sizeof(ushort);
            if (indexSize > 0)
            {
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, _indexBuffer);
                GL.BufferData(BufferTarget.ElementArrayBuffer, indexSize, cmdList.IdxBuffer.Data, BufferUsageHint.StreamDraw);
            }

            GL.BindVertexArray(_vertexArray);

            for (int cmdI = 0; cmdI < cmdList.CmdBuffer.Size; cmdI++)
            {
                ImDrawCmdPtr pcmd = cmdList.CmdBuffer[cmdI];

                if (pcmd.UserCallback != IntPtr.Zero)
                {
                    throw new NotImplementedException();
                }
                else
                {
                    GL.ActiveTexture(TextureUnit.Texture0);
                    GL.BindTexture(TextureTarget.Texture2D, (int)pcmd.TextureId);

                    var clip = pcmd.ClipRect;
                    GL.Scissor((int)clip.X, _windowHeight - (int)clip.W, (int)(clip.Z - clip.X), (int)(clip.W - clip.Y));

                    if ((pcmd.ElemCount % 3) != 0)
                    {
                        throw new InvalidOperationException();
                    }

                    GL.DrawElementsBaseVertex(PrimitiveType.Triangles, (int)pcmd.ElemCount, DrawElementsType.UnsignedShort, (IntPtr)(pcmd.IdxOffset * sizeof(ushort)), unchecked((int)pcmd.VtxOffset));
                }
            }
        }

        GL.Disable(EnableCap.Blend);
        GL.Disable(EnableCap.ScissorTest);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _fontTexture?.Dispose();
            _shader?.Dispose();

            GL.DeleteBuffer(_vertexBuffer);
            GL.DeleteBuffer(_indexBuffer);
            GL.DeleteVertexArray(_vertexArray);

            _disposed = true;
        }
    }
}