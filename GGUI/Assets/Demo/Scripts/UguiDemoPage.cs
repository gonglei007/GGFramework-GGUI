using System;
using System.Collections;
using GGFramework.GGUI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class UguiDemoPage : UIPage
{
    public enum Motion { Slide, Fade, Instant }

    public Motion Mode { get; set; }

    private const float Duration = .32f;
    private CanvasGroup group;
    private RectTransform rect;
    private Coroutine transition;
    private Button lastSelection;

    protected override void Awake()
    {
        base.Awake();
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
    }

    public override void OnShowed(Action onFinished)
    {
        transform.SetAsLastSibling();
        Play(true, onFinished);
    }

    public override void OnPreHide(Action onFinished)
    {
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (selected && selected.transform.IsChildOf(transform))
            lastSelection = selected.GetComponent<Button>();
        Play(false, onFinished);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (transition != null) StopCoroutine(transition);
        transition = null;
    }

    private void Play(bool entering, Action onFinished)
    {
        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }

        if (!group)
        {
            onFinished?.Invoke();
            return;
        }

        group.interactable = group.blocksRaycasts = entering && Mode == Motion.Instant;
        if (Mode == Motion.Instant || !isActiveAndEnabled)
        {
            rect.anchoredPosition = Vector2.zero;
            group.alpha = entering ? 1 : 0;
            if (entering) RestoreSelection();
            onFinished?.Invoke();
            return;
        }

        transition = StartCoroutine(Animate(entering, Mode == Motion.Slide, onFinished));
    }

    private IEnumerator Animate(bool entering, bool slide, Action onFinished)
    {
        float distance = slide ? (entering ? 80 : -48) : 0;
        float elapsed = 0;
        while (elapsed < Duration)
        {
            float progress = UguiDemoEasing.SmoothProgress(elapsed, Duration);
            float visibility = entering ? progress : 1 - progress;
            group.alpha = visibility;
            rect.anchoredPosition = new Vector2(distance * (1 - visibility), 0);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        rect.anchoredPosition = Vector2.zero;
        group.alpha = entering ? 1 : 0;
        group.interactable = group.blocksRaycasts = entering;
        if (entering) RestoreSelection();
        transition = null;
        onFinished?.Invoke();
    }

    private void RestoreSelection()
    {
        var events = EventSystem.current;
        if (!events) return;

        var current = events.currentSelectedGameObject;
        var currentButton = current ? current.GetComponent<Button>() : null;
        if (currentButton && currentButton.IsActive() && currentButton.IsInteractable())
        {
            var selectedPage = currentButton.GetComponentInParent<UguiDemoPage>();
            if (!selectedPage || selectedPage == this) return;
        }

        var target = lastSelection ? lastSelection : GetComponentInChildren<Button>();
        if (target && target.IsActive() && target.IsInteractable())
            events.SetSelectedGameObject(target.gameObject);
    }
}
