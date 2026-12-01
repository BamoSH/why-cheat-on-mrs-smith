using System.Collections;
using UnityEngine;

/// <summary>
/// Keeps every display rendering at its current native resolution.
/// uGUI's multi-display click mapping (MultipleDisplayUtilities / GraphicRaycaster)
/// only works when rendering size == system size; a projector forcing 4K -> 1080p
/// breaks that and makes buttons unclickable. Created automatically, survives
/// scene reloads (Restart / Return to menu).
/// </summary>
public sealed class DisplayResolutionGuard : MonoBehaviour
{
    private const float CheckInterval = 0.5f;

    private static DisplayResolutionGuard instance;

    private int requestedWidth;
    private int requestedHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;

        var go = new GameObject(nameof(DisplayResolutionGuard));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DisplayResolutionGuard>();
    }

    private void OnEnable()
    {
        Display.onDisplaysUpdated += ActivateSecondaryDisplays;
    }

    private void OnDisable()
    {
        Display.onDisplaysUpdated -= ActivateSecondaryDisplays;
    }

    private IEnumerator Start()
    {
        ActivateSecondaryDisplays();

        var wait = new WaitForSecondsRealtime(CheckInterval);
        while (true)
        {
            SyncResolutions();
            yield return wait;
        }
    }

    private static void ActivateSecondaryDisplays()
    {
        for (int i = 1; i < Display.displays.Length; i++)
        {
            if (!Display.displays[i].active)
                Display.displays[i].Activate();
        }
    }

    private void SyncResolutions()
    {
#if !UNITY_EDITOR
        // Main display: render at the monitor's current mode.
        Resolution desktop = Screen.currentResolution;
        bool mainMismatch = Screen.width != desktop.width || Screen.height != desktop.height;
        bool alreadyRequested = requestedWidth == desktop.width && requestedHeight == desktop.height;

        if (mainMismatch && !alreadyRequested)
        {
            requestedWidth = desktop.width;
            requestedHeight = desktop.height;
            Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
        }
        else if (!mainMismatch)
        {
            requestedWidth = 0;
            requestedHeight = 0;
        }

        // Secondary displays: rendering size must equal system size.
        for (int i = 1; i < Display.displays.Length; i++)
        {
            Display d = Display.displays[i];
            if (!d.active) continue;

            if (d.renderingWidth != d.systemWidth || d.renderingHeight != d.systemHeight)
                d.SetRenderingResolution(d.systemWidth, d.systemHeight);
        }
#endif
    }
}
