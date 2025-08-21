using System.Numerics;

namespace BlackHoleSimulator;

public class UniformCache
{
    private readonly Dictionary<string, object> _cachedValues = new();
    private readonly Shader _shader;
    
    public UniformCache(Shader shader)
    {
        _shader = shader;
    }

    public void SetFloat(string name, float value)
    {
        if (!_cachedValues.TryGetValue(name, out var cached) || !cached.Equals(value))
        {
            _shader.SetFloat(name, value);
            _cachedValues[name] = value;
        }
    }

    public void SetBool(string name, bool value)
    {
        if (!_cachedValues.TryGetValue(name, out var cached) || !cached.Equals(value))
        {
            _shader.SetBool(name, value);
            _cachedValues[name] = value;
        }
    }

    public void SetInt(string name, int value)
    {
        if (!_cachedValues.TryGetValue(name, out var cached) || !cached.Equals(value))
        {
            _shader.SetInt(name, value);
            _cachedValues[name] = value;
        }
    }

    public void SetVector2(string name, Vector2 value)
    {
        if (!_cachedValues.TryGetValue(name, out var cached) || !cached.Equals(value))
        {
            _shader.SetVector2(name, value);
            _cachedValues[name] = value;
        }
    }

    public void ForceUpdate(string name, object value)
    {
        _cachedValues[name] = value;
    }

    public void ClearCache()
    {
        _cachedValues.Clear();
    }
}