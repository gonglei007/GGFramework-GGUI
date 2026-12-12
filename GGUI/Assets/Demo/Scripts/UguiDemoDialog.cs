using System;
using System.Collections;
using GGFramework.GGUI;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public sealed class UguiDemoDialog : UIDialog
{
    private const float Duration = .24f;
    private Coroutine entrance;
    public RectTransform animatedContent;

    public override void OnShowed(Action onFinished)
    {
        entrance = StartCoroutine(AnimateEntrance());
        base.OnShowed(onFinished);
    }

    protected override void OnDisable()
    {
        if (entrance != null) StopCoroutine(entrance);
        entrance = null;
        base.OnDisable();
    }

    private IEnumerator AnimateEntrance()
    {
        var group = GetComponent<CanvasGroup>();
        for (float elapsed = 0; elapsed < Duration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = UguiDemoEasing.SmoothProgress(elapsed, Duration);
            group.alpha = Mathf.Lerp(.15f, 1, progress);
            animatedContent.localScale = Vector3.one * Mathf.Lerp(.9f, 1, progress);
            yield return null;
        }

        group.alpha = 1;
        animatedContent.localScale = Vector3.one;
        entrance = null;
    }
}
