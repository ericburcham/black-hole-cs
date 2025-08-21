namespace BlackHoleSimulator;

public class BlackHoleParameters
{
    public float MouseX { get; set; } = 0.0f;
    public float MouseY { get; set; } = 0.0f;
    public float Time { get; set; } = 0.0f;
    
    // Camera controls
    public bool GravitationalLensing { get; set; } = true;
    public bool RenderBlackHole { get; set; } = true;
    public bool MouseControl { get; set; } = true;
    public float CameraRoll { get; set; } = 0.0f;
    public bool FrontView { get; set; } = false;
    public bool TopView { get; set; } = false;
    
    // Accretion disk parameters
    public bool AdiskEnabled { get; set; } = true;
    public bool AdiskParticle { get; set; } = true;
    public float AdiskDensityV { get; set; } = 2.0f;
    public float AdiskDensityH { get; set; } = 4.0f;
    public float AdiskHeight { get; set; } = 0.55f;
    public float AdiskLit { get; set; } = 0.25f;
    public float AdiskNoiseLOD { get; set; } = 5.0f;
    public float AdiskNoiseScale { get; set; } = 0.8f;
    public float AdiskSpeed { get; set; } = 0.5f;
    
    // Post-processing parameters
    public int BloomIterations { get; set; } = 8;
    public float BloomStrength { get; set; } = 0.1f;
    public bool TonemappingEnabled { get; set; } = true;
    public float Gamma { get; set; } = 2.5f;
}