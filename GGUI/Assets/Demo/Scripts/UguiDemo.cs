using System;
using System.Collections;
using System.Collections.Generic;
using GGFramework.GGUI;
using GGFramework.GGUI.UGUI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class UguiDemo : MonoBehaviour
{
    private static readonly Color Background = new Color32(13, 23, 35, 255);
    private static readonly Color Panel = new Color32(23, 39, 54, 255);
    private static readonly Color Accent = new Color32(101, 229, 208, 255);
    private static readonly Color Muted = new Color32(174, 194, 206, 255);
    private static readonly Color Gold = new Color32(255, 200, 117, 255);
    [SerializeField] private Sprite orbitalSurvey;
    [SerializeField] private Sprite flightSignal;
    [SerializeField] private Sprite equipmentCase;
    [SerializeField] private Sprite surveyBeacon;

    [Header("Flight Control theme")]
    [SerializeField] private Sprite panelFrame;
    [SerializeField] private Sprite dialogFrame;
    [SerializeField] private Sprite buttonNormal;
    [SerializeField] private Sprite buttonHighlight;
    [SerializeField] private Sprite buttonPressed;
    [SerializeField] private Sprite buttonDisabled;
    [SerializeField] private Sprite progressTrack;
    [SerializeField] private Sprite progressFill;
    [SerializeField] private Sprite closeGlyph;

    private readonly List<UguiDemoPage> pages = new List<UguiDemoPage>();
    private UISystem ui;
    private Font font;
    private Text status;
    private Text motionLabel;
    private UguiDemoPage.Motion motion;
    private UGUIFocusRing focusRing;

    private void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = new GameObject("UGUI Root", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        root.tag = "UIRoot";
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = .5f;
        Surface("Background", root.transform, Background, Vector2.zero, Vector2.one);
        Surface("Top rule", root.transform, Accent, new Vector2(0, .986f), Vector2.one);

        var system = new GameObject("UGUI System");
        system.SetActive(false);
        system.transform.SetParent(transform, false);
        ui = system.AddComponent<UISystem>();
        ui.Init(new UGUIImplementation());
        system.SetActive(true);

        var templates = new GameObject("Demo templates");
        templates.SetActive(false);
        templates.transform.SetParent(transform, false);
        var home = RegisterPage(templates.transform, "Home", "Flight control", "GGUI / UGUI SAMPLE", Accent,
            "Open the window, then switch pages.", orbitalSurvey, new[] {
                ("Open local window", (Action)(() => ui.ShowWindow("Inventory"))),
                ("Open dialog", (Action)OpenDialog),
                ("Open info dialog", (Action)OpenInfoDialog),
                ("Switch to details", (Action)(() => ui.PresentPage("Details"))),
                ("Show loading", (Action)(() => StartCoroutine(ShowLoading()))),
                ("Show waiting", (Action)(() => StartCoroutine(ShowWaiting())))
            });
        status = Label("Status", home, "Ready. Try a dialog or choose a transition.", 16,
            new Vector2(.07f, .034f), new Vector2(.64f, .123f), TextAnchor.MiddleLeft, Muted);
        var motionButton = Button("Cycle transition", home, "Motion: Slide",
            new Vector2(.67f, .04f), new Vector2(.93f, .12f), Panel);
        motionLabel = motionButton.transform.Find("Label").GetComponent<Text>();
        motionButton.onClick.AddListener(CycleTransition);

        RegisterPage(templates.transform, "Details", "Mission details", "FLIGHT CONTROL / DETAILS", Gold,
            "Open the log to add a third page to the stack.", surveyBeacon, new[] {
                ("Open flight log", (Action)(() => ui.PresentPage("Log"))),
                ("Back to home", (Action)(() => ui.DismissPage()))
            });
        RegisterPage(templates.transform, "Log", "Flight log", "FLIGHT CONTROL / DETAILS / LOG", Accent,
            "Back returns to Details first.", flightSignal, new[] {
                ("Back to details", (Action)(() => ui.DismissPage()))
            });
        RegisterWindow(templates.transform);
        ui.CreateFrameworkUIs(BuildDialog(templates.transform), BuildLoading(templates.transform), BuildWaiting(templates.transform));
        Destroy(templates);
        ui.PresentPage("Home");
    }

    private Transform RegisterPage(Transform parent, string name, string title, string breadcrumb,
        Color tint, string note, Sprite artwork, (string label, Action action)[] actions)
    {
        var source = Rect(name, parent, Vector2.zero, Vector2.one);
        source.gameObject.AddComponent<UguiDemoPage>();
        var view = (UguiDemoPage)ui.Create(UISystem.UILayer.Page, name, source.gameObject);
        ui.SetUIBase(UISystem.UILayer.Page, name, view);
        pages.Add(view);
        view.Mode = motion;

        var page = view.transform;
        Label("Breadcrumb", page, breadcrumb, 14, new Vector2(.07f, .89f), new Vector2(.85f, .96f),
            TextAnchor.MiddleLeft, tint);
        var heading = Label("Title", page, title, 44, new Vector2(.07f, .76f), new Vector2(.92f, .9f),
            TextAnchor.MiddleLeft);
        heading.fontStyle = FontStyle.Bold;

        for (int i = 0; i < actions.Length; i++)
        {
            var item = actions[i];
            float y = .65f - i * .093f;
            var fill = item.label == "Switch to details" || item.label == "Open flight log" ? tint : Panel;
            Button(item.label, page, item.label, new Vector2(.07f, y), new Vector2(.48f, y + .075f), fill)
                .onClick.AddListener(() => item.action());
        }

        var card = Rect("Telemetry card", page, new Vector2(.53f, .15f), new Vector2(.93f, .73f));
        Skin(card, panelFrame, Panel).raycastTarget = false;
        Label("Card title", card, name == "Log" ? "SIGNAL HISTORY" : "ORBITAL TELEMETRY", 14,
            new Vector2(.08f, .83f), new Vector2(.94f, .96f), TextAnchor.MiddleLeft, tint);
        var chart = Rect("Orbit chart", card, new Vector2(.07f, .26f), new Vector2(.6f, .78f))
            .gameObject.AddComponent<UguiDemoChart>();
        chart.color = tint;
        chart.raycastTarget = false;
        Artwork("Telemetry artwork", card, artwork, new Vector2(.61f, .25f), new Vector2(.94f, .81f));
        Label("Card note", card, note, 15, new Vector2(.08f, .06f), new Vector2(.92f, .24f),
            TextAnchor.MiddleLeft, Muted);
        return page;
    }

    private void CycleTransition()
    {
        motion = motion == UguiDemoPage.Motion.Slide ? UguiDemoPage.Motion.Fade :
            motion == UguiDemoPage.Motion.Fade ? UguiDemoPage.Motion.Instant : UguiDemoPage.Motion.Slide;
        foreach (var page in pages) page.Mode = motion;
        motionLabel.text = "Motion: " + motion;
        status.text = motion == UguiDemoPage.Motion.Instant ? "Page transitions are disabled." :
            "Switch pages to compare " + motion.ToString().ToLowerInvariant() + " entry and exit.";
    }

    private void LateUpdate()
    {
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        var button = selected && selected.transform.IsChildOf(transform) ? selected.GetComponent<Button>() : null;
        if (!button || !button.IsActive() || !button.IsInteractable())
        {
            if (focusRing) focusRing.gameObject.SetActive(false);
            return;
        }

        if (!focusRing)
        {
            focusRing = Rect("Keyboard focus", button.transform, Vector2.zero, Vector2.one)
                .gameObject.AddComponent<UGUIFocusRing>();
            focusRing.color = Gold;
            focusRing.WidthPixels = 3;
            focusRing.raycastTarget = false;
        }
        else if (focusRing.transform.parent != button.transform)
        {
            focusRing.transform.SetParent(button.transform, false);
        }

        focusRing.gameObject.SetActive(true);
    }

    private void RegisterWindow(Transform parent)
    {
        var source = Rect("Inventory", parent, new Vector2(.57f, .32f), new Vector2(.93f, .76f));
        source.gameObject.AddComponent<UIWindow>();
        Skin(source, panelFrame, Panel);
        var view = ui.Create(UISystem.UILayer.Window, "Inventory", source.gameObject);
        ui.SetUIBase(UISystem.UILayer.Window, "Inventory", view);
        Label("Title", view.transform, "Equipment manifest", 24, new Vector2(.07f, .68f), new Vector2(.93f, .94f),
            TextAnchor.MiddleLeft);
        Label("Window note", view.transform, "Survey kit ready.\nCloses when you leave this page.",
            16, new Vector2(.07f, .35f), new Vector2(.67f, .67f), TextAnchor.MiddleLeft, Muted);
        Artwork("Equipment artwork", view.transform, equipmentCase, new Vector2(.68f, .32f), new Vector2(.94f, .69f));
        Button("Close window", view.transform, "Close", new Vector2(.20f, .10f), new Vector2(.80f, .31f))
            .onClick.AddListener(() => ui.HideWindow("Inventory"));
    }

    private UIDialog BuildDialog(Transform parent)
    {
        var root = Rect("UIDialog", parent, Vector2.zero, Vector2.one);
        var mask = Rect("Mask", root, Vector2.zero, Vector2.one);
        mask.gameObject.AddComponent<Image>().color = new Color32(0, 0, 0, 185);
        var content = Rect("Content", root, new Vector2(.22f, .24f), new Vector2(.78f, .76f));
        Skin(content, dialogFrame, Panel);
        var title = Rect("ContainerTitle", content, new Vector2(.05f, .71f), new Vector2(.95f, .94f));
        Artwork("Beacon artwork", title, surveyBeacon, new Vector2(0, .08f), new Vector2(.12f, .92f));
        Label("Label", title, "", 25, new Vector2(.14f, 0), new Vector2(.82f, 1), TextAnchor.MiddleLeft);
        var cancel = Button("ButtonCancel", title, "", new Vector2(.85f, 0), Vector2.one, Panel);
        Artwork("Close glyph", cancel.transform, closeGlyph, new Vector2(.2f, .2f), new Vector2(.8f, .8f));
        var body = Rect("ContainerContent", content, new Vector2(.07f, .33f), new Vector2(.93f, .68f));
        Label("Label", body, "", 18, Vector2.zero, Vector2.one, TextAnchor.MiddleLeft, Muted);
        var buttons = Rect("ContainerButtons", content, new Vector2(.12f, .08f), new Vector2(.88f, .29f));
        var layout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.spacing = 12;
        var yes = Button("ButtonYes", buttons, "Yes", Vector2.zero, Vector2.zero);
        var no = Button("ButtonNo", buttons, "No", Vector2.zero, Vector2.zero, Gold);
        foreach (var button in new[] { yes, no })
        {
            ((RectTransform)button.transform).sizeDelta = new Vector2(120, 42);
            button.gameObject.AddComponent<LayoutElement>().preferredWidth = 120;
        }
        var dialog = root.gameObject.AddComponent<UguiDemoDialog>();
        dialog.animatedContent = content;
        dialog.yesButtonLabel = yes.transform.Find("Label").gameObject;
        dialog.noButtonLabel = no.transform.Find("Label").gameObject;
        return dialog;
    }

    private UILoading BuildLoading(Transform parent)
    {
        var root = Rect("UILoading", parent, Vector2.zero, Vector2.one);
        var content = Rect("LoadingContent", root, Vector2.zero, Vector2.one);
        content.gameObject.AddComponent<Image>().color = Background;
        var info = Label("Progress label", content, "Loading", 28, new Vector2(.2f, .52f), new Vector2(.8f, .68f));
        var bar = Rect("Progress", content, new Vector2(.24f, .43f), new Vector2(.76f, .47f));
        Skin(bar, progressTrack, Panel).raycastTarget = false;
        var fill = Rect("Fill", bar, Vector2.zero, Vector2.one);
        fill.offsetMin = new Vector2(3, 3);
        fill.offsetMax = new Vector2(-3, -3);
        Skin(fill, progressFill, Accent).raycastTarget = false;
        var slider = bar.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.interactable = false;
        var loading = root.gameObject.AddComponent<UILoading>();
        loading.baseLoadingRoot = content.gameObject;
        loading.labelInfo = info.gameObject;
        loading.pbLoading = bar.gameObject;
        return loading;
    }

    private UIWaiting BuildWaiting(Transform parent)
    {
        var root = Rect("UIWaiting", parent, Vector2.zero, Vector2.one);
        root.gameObject.AddComponent<Image>().color = new Color32(0, 0, 0, 185);
        var waiting = root.gameObject.AddComponent<UIWaiting>();
        var card = Rect("Status", root, new Vector2(.32f, .4f), new Vector2(.68f, .6f));
        Skin(card, dialogFrame, Panel).raycastTarget = false;
        waiting.view = card.gameObject;
        Label("Label", card, "Waiting…", 28, Vector2.zero, Vector2.one);
        waiting.delay = .15f;
        return waiting;
    }

    private void OpenDialog()
    {
        var dialog = ui.PopDialog("Send survey beacon?", "Tab moves focus. Shift+Tab moves back. Escape cancels the request.",
            (int)(UIDialog.Option.Yes | UIDialog.Option.No | UIDialog.Option.Cancel),
            option => status.text = "Dialog result: " + option);
        if (dialog) dialog.SetButtonText("Send", "Hold");
    }

    private void OpenInfoDialog()
    {
        var dialog = ui.PopDialog("Telemetry ready", "This notice uses one confirmation button.",
            (int)UIDialog.Option.Yes, option => status.text = "Notice result: " + option);
        if (dialog) dialog.SetButtonText("Got it", "");
    }

    private IEnumerator ShowLoading()
    {
        var loading = ui.ShowLoading("UILoading", hint: "Simulated progress");
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 1.5f)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - start) / 1.5f);
            loading.SetPercent(progress);
            loading.SetInfo($"Loading {progress:P0}");
            yield return null;
        }
        loading.SetPercent(1);
        ui.HideLoading();
        status.text = "Loading complete.";
    }

    private IEnumerator ShowWaiting()
    {
        ui.ShowWaiting(true);
        yield return new WaitForSecondsRealtime(1.2f);
        ui.ShowWaiting(false);
        status.text = "Waiting complete.";
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static RectTransform Surface(string name, Transform parent, Color color, Vector2 min, Vector2 max)
    {
        var rect = Rect(name, parent, min, max);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static void Artwork(string name, Transform parent, Sprite sprite, Vector2 min, Vector2 max)
    {
        var image = Rect(name, parent, min, max).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = sprite != null;
    }

    private static Image Skin(RectTransform rect, Sprite sprite, Color fallback)
    {
        var image = rect.gameObject.AddComponent<Image>();
        if (sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }
        else
        {
            image.color = fallback;
        }
        return image;
    }

    private Text Label(string name, Transform parent, string value, int size, Vector2 min, Vector2 max,
        TextAnchor alignment = TextAnchor.MiddleCenter, Color? color = null)
    {
        var text = Rect(name, parent, min, max).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color ?? Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    private Button Button(string name, Transform parent, string caption, Vector2 min, Vector2 max, Color? fill = null)
    {
        var rect = Rect(name, parent, min, max);
        var fillColor = fill ?? Accent;
        var image = Skin(rect, buttonNormal, fillColor);
        image.color = fillColor == Panel && buttonNormal ? new Color32(44, 68, 87, 255) : fillColor;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = buttonHighlight,
            selectedSprite = buttonHighlight,
            pressedSprite = buttonPressed,
            disabledSprite = buttonDisabled
        };
        Label("Label", rect, caption, 18, new Vector2(.06f, 0), new Vector2(.94f, 1),
            TextAnchor.MiddleCenter, fillColor == Panel ? Color.white : Background);
        return button;
    }
}
