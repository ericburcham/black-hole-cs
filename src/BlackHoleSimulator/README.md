# Black Hole Simulator - C# Version

A real-time black hole renderer built in C# using OpenTK, featuring gravitational lensing simulation and HDR rendering pipeline.

## Features

- **Real-time Ray Tracing**: Schwarzschild spacetime physics simulation
- **Gravitational Lensing**: Accurate light ray bending around black holes
- **HDR Bloom Pipeline**: Multi-pass post-processing with customizable bloom
- **Interactive Controls**: Real-time parameter adjustment via ImGui interface
- **Accretion Disk**: Procedural particle effects with noise-based animation
- **Tone Mapping**: ACES filmic tone mapping with gamma correction

## Build Requirements

- .NET 8.0 or later
- Windows (OpenTK/OpenGL support)

## Building and Running

```bash
cd black-hole-cs
dotnet restore
dotnet build
dotnet run
```

## Controls

### ImGui Panel Controls:
- **Gravitational Lensing**: Toggle physics simulation on/off
- **Mouse Control**: Enable/disable mouse camera control
- **Camera Roll**: Adjust camera rotation (-180° to +180°)
- **View Modes**: Front view, top view, or animated orbit
- **Accretion Disk Parameters**:
  - Density (Vertical/Horizontal)
  - Height and lighting intensity
  - Noise scale and animation speed
- **Post-Processing**:
  - Bloom iterations (1-8)
  - Bloom strength
  - Tone mapping and gamma correction

### Keyboard:
- **ESC**: Exit application

## Technical Implementation

### Architecture
- **BlackHoleApp**: Main application window and event handling
- **RenderEngine**: Multi-pass rendering pipeline orchestration
- **Shader System**: GLSL shader compilation and uniform management
- **Resource Management**: Textures, framebuffers, and GPU resource lifecycle

### Rendering Pipeline
1. **Black Hole Ray Tracing**: Physics simulation in fragment shader
2. **Brightness Extraction**: HDR bright pass filtering
3. **Bloom Downsampling**: Iterative mip-map generation (8 levels)
4. **Bloom Upsampling**: Progressive accumulation with bilinear filtering
5. **Composition**: Bloom overlay with original scene
6. **Tone Mapping**: ACES curve with gamma correction
7. **Final Output**: Direct rendering to screen

### Physics Simulation
The core black hole rendering implements:
- **Schwarzschild Metric**: Spacetime curvature calculations
- **Geodesic Integration**: Light ray path computation
- **Event Horizon**: Ray termination at r = 2M
- **Angular Momentum Conservation**: Stable orbital mechanics
- **Doppler/Gravitational Redshift**: Color temperature effects

## Assets

The simulator uses shared assets from the C++ version:
- `skybox_nebula_dark/`: Space background cubemap
- `color_map.png`: Accretion disk temperature gradient
- GLSL shaders adapted for OpenTK compatibility

## Performance Notes

- Optimized for 1920x1080 fullscreen rendering
- HDR pipeline uses 16-bit floating point textures
- Ray marching limited to 300 iterations per pixel
- Bloom pyramid cached for optimal performance

This C# implementation maintains visual parity with the reference C++ version while providing a managed runtime environment and simplified deployment.