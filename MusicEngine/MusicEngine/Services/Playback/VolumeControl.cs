namespace MusicEngine.Services.Playback;

/// <summary>A volume from 0 to 1, changed in steps.</summary>
public class VolumeControl
{
    private readonly float _step;

    public float Level { get; private set; }

    public VolumeControl(float level = 0.8f, float step = 0.1f)
    {
        _step = step;
        Level = Clamp(level);
    }

    public float Set(float level)
    {
        Level = Clamp(level);
        return Level;
    }

    public float Up()
    {
        return Set(Level + _step);
    }

    public float Down()
    {
        return Set(Level - _step);
    }

    // Rounded to whole percent
    private static float Clamp(float level)
    {
        return MathF.Round(Math.Clamp(level, 0f, 1f), 2);
    }
}
