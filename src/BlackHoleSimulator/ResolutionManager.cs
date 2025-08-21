namespace BlackHoleSimulator;

public class ResolutionManager
{
    private readonly List<(int width, int height)> _resolutions;
    private int _currentIndex;

    public int CurrentWidth => _resolutions[_currentIndex].width;
    public int CurrentHeight => _resolutions[_currentIndex].height;
    public int ResolutionCount => _resolutions.Count;
    public int CurrentIndex => _currentIndex;

    public ResolutionManager(int displayWidth, int displayHeight)
    {
        _resolutions = GenerateResolutions(displayWidth, displayHeight);
        _currentIndex = FindStartingResolution();
    }

    private List<(int width, int height)> GenerateResolutions(int displayWidth, int displayHeight)
    {
        float aspectRatio = (float)displayWidth / displayHeight;
        var resolutions = new List<(int width, int height)>();

        // Determine aspect ratio category (with tolerance for floating point)
        if (Math.Abs(aspectRatio - 16f/9f) < 0.1f) // 16:9
        {
            resolutions.AddRange(new[]
            {
                (640, 360),
                (854, 480), 
                (960, 540),
                (1280, 720),
                (1366, 768),
                (1600, 900),
                (1920, 1080),
                (2560, 1440)
            });
        }
        else if (Math.Abs(aspectRatio - 16f/10f) < 0.1f) // 16:10
        {
            resolutions.AddRange(new[]
            {
                (640, 400),
                (1024, 640),
                (1280, 800),
                (1440, 900),
                (1680, 1050),
                (1920, 1200),
                (2560, 1600)
            });
        }
        else if (Math.Abs(aspectRatio - 4f/3f) < 0.1f) // 4:3
        {
            resolutions.AddRange(new[]
            {
                (640, 480),
                (800, 600),
                (1024, 768),
                (1280, 960),
                (1600, 1200)
            });
        }
        else if (Math.Abs(aspectRatio - 21f/9f) < 0.1f) // 21:9
        {
            resolutions.AddRange(new[]
            {
                (1080, 460),
                (1440, 616),
                (2560, 1080),
                (3440, 1440)
            });
        }
        else // Generic fallback - scale the display resolution
        {
            for (float scale = 0.25f; scale <= 1.5f; scale += 0.25f)
            {
                int width = (int)(displayWidth * scale);
                int height = (int)(displayHeight * scale);
                // Ensure even numbers for better GPU compatibility
                width = (width / 2) * 2;
                height = (height / 2) * 2;
                resolutions.Add((width, height));
            }
        }

        // Filter out resolutions larger than display
        resolutions = resolutions.Where(r => r.width <= displayWidth * 1.5f && r.height <= displayHeight * 1.5f).ToList();
        
        // Sort by total pixel count
        resolutions.Sort((a, b) => (a.width * a.height).CompareTo(b.width * b.height));
        
        return resolutions;
    }

    private int FindStartingResolution()
    {
        // Start at a reasonable middle resolution (around 960x540 equivalent pixel count)
        int targetPixels = 960 * 540;
        int bestIndex = 0;
        int bestDifference = int.MaxValue;

        for (int i = 0; i < _resolutions.Count; i++)
        {
            int pixels = _resolutions[i].width * _resolutions[i].height;
            int difference = Math.Abs(pixels - targetPixels);
            if (difference < bestDifference)
            {
                bestDifference = difference;
                bestIndex = i;
            }
        }

        return Math.Max(0, Math.Min(bestIndex, _resolutions.Count - 1));
    }

    public bool ScrollUp()
    {
        if (_currentIndex < _resolutions.Count - 1)
        {
            _currentIndex++;
            return true;
        }
        return false;
    }

    public bool ScrollDown() 
    {
        if (_currentIndex > 0)
        {
            _currentIndex--;
            return true;
        }
        return false;
    }

    public string GetCurrentResolutionString()
    {
        return $"{CurrentWidth}x{CurrentHeight} ({_currentIndex + 1}/{_resolutions.Count})";
    }

    public float GetRelativeQuality()
    {
        return (float)_currentIndex / (_resolutions.Count - 1);
    }
}