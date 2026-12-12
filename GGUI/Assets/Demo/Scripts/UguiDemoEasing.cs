using UnityEngine;

internal static class UguiDemoEasing
{
    internal static float SmoothProgress(float elapsed, float duration) =>
        Mathf.SmoothStep(0, 1, elapsed / duration);
}
