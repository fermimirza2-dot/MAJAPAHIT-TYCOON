using UnityEngine;

/// <summary>Global runtime settings applied before the first scene loads (no scene object required).</summary>
public static class GameBootstrap
{
    public const int TARGET_FRAME_RATE = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyRuntimeSettings()
    {
        // Android defaults to 30 FPS; vSync must be off for targetFrameRate to take effect on mobile.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TARGET_FRAME_RATE;
    }
}
