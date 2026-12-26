using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GGUI.Tests.EditMode
{
    public class UguiDemoTests
    {
        const string DemoScene = "Assets/Demo/UguiDemo.unity";
        private Scene demo;
        private Scene previous;

        [UnityTest]
        public IEnumerator DemoSceneRunsTheFrameworkFlowInPlayMode()
        {
            Assert.That(GameObject.FindWithTag("UIRoot"), Is.Null, "Run this test in an empty scene.");
            Assert.That(SceneManager.GetSceneByPath(DemoScene).isLoaded, Is.False, "Close the Demo scene before running this test.");
            previous = SceneManager.GetActiveScene();
            demo = EditorSceneManager.OpenScene(DemoScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(demo);
            yield return new EnterPlayMode();
            yield return null;

            var root = GameObject.FindWithTag("UIRoot").transform;
            var page = root.Find("Page");
            var home = page.Find("Home(Clone)");
            var details = page.Find("Details(Clone)");
            var log = page.Find("Log(Clone)");
            var window = root.Find("Window/Inventory(Clone)");
            var dialog = root.Find("Dialog/UIDialog(Clone)");
            var loading = root.Find("Loading/UILoading(Clone)");
            var waiting = root.Find("Waiting/UIWaiting(Clone)");
            Assert.That(root.GetComponent<Canvas>(), Is.Not.Null);
            Assert.That(home.gameObject.activeInHierarchy, Is.True);
            yield return WaitForPage(home);
            Assert.That(home.Find("Telemetry card/Orbit chart").GetComponent<Graphic>(), Is.Not.Null);
            var atlas = CheckArtwork(home, "Telemetry card/Telemetry artwork", "OrbitalSurvey").texture;
            Assert.That(CheckArtwork(details, "Telemetry card/Telemetry artwork", "SurveyBeacon").texture, Is.SameAs(atlas));
            Assert.That(CheckArtwork(log, "Telemetry card/Telemetry artwork", "FlightSignal").texture, Is.SameAs(atlas));
            Assert.That(CheckArtwork(window, "Equipment artwork", "EquipmentCase").texture, Is.SameAs(atlas));
            Assert.That(CheckArtwork(dialog, "Content/ContainerTitle/Beacon artwork", "SurveyBeacon").texture, Is.SameAs(atlas));
            var theme = CheckSkin(home.Find("Telemetry card"), "PanelFrame").texture;
            Assert.That(CheckSkin(window, "PanelFrame").texture, Is.SameAs(theme));
            Assert.That(CheckSkin(dialog.Find("Content"), "DialogFrame").texture, Is.SameAs(theme));
            Assert.That(CheckSkin(waiting.Find("Status"), "DialogFrame").texture, Is.SameAs(theme));
            Assert.That(CheckArtwork(dialog, "Content/ContainerTitle/ButtonCancel/Close glyph", "CloseGlyph").texture,
                Is.SameAs(theme));
            var action = home.Find("Open dialog").GetComponent<Button>();
            Assert.That(CheckSkin(action.transform, "ButtonNormal").texture, Is.SameAs(theme));
            Assert.That(action.transition, Is.EqualTo(Selectable.Transition.SpriteSwap));
            Assert.That(action.spriteState.highlightedSprite.name, Is.EqualTo("ButtonHighlight"));
            Assert.That(action.spriteState.selectedSprite, Is.SameAs(action.spriteState.highlightedSprite));
            Assert.That(action.spriteState.pressedSprite.name, Is.EqualTo("ButtonPressed"));
            action.interactable = false;
            Assert.That(action.image.overrideSprite.name, Is.EqualTo("ButtonDisabled"));
            action.interactable = true;
            var progress = loading.GetComponentInChildren<Slider>(true);
            Assert.That(CheckSkin(progress.transform, "ProgressTrack").texture, Is.SameAs(theme));
            Assert.That(CheckSkin(progress.fillRect, "ProgressFill").texture, Is.SameAs(theme));
            Assert.That(window.GetComponent<RectTransform>().anchorMin.x, Is.EqualTo(.57f).Within(.001f));

            // Give a Page child a sorting override higher than any framework layer.
            var nested = new GameObject("Page override", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            nested.transform.SetParent(home, false);
            nested.overrideSorting = true;
            nested.sortingOrder = 30000;
            var systemType = home.GetComponent("UguiDemoPage").GetType().BaseType.Assembly.GetType("GGFramework.GGUI.UISystem");
            var system = Object.FindFirstObjectByType(systemType);
            var pageLayer = System.Enum.Parse(systemType.GetNestedType("UILayer"), "Page");
            systemType.GetMethod("RefreshLayerOrder").Invoke(system, new[] { pageLayer });
            Assert.That(nested.sortingOrder, Is.LessThan(dialog.GetComponentInParent<Canvas>().sortingOrder));

            Press(home, "Open local window");
            Assert.That(window.gameObject.activeInHierarchy, Is.True);
            Press(home, "Open dialog");
            Assert.That(dialog.gameObject.activeInHierarchy, Is.True);
            var dialogGroup = dialog.GetComponent<CanvasGroup>();
            var dialogContent = dialog.Find("Content");
            Assert.That(dialogGroup.alpha, Is.LessThan(1));
            Assert.That(dialogGroup.blocksRaycasts, Is.True);
            Assert.That(dialogContent.localScale.x, Is.LessThan(1));
            var scope = dialog.GetComponent("ModalFocusScope");
            Assert.That(scope, Is.Not.Null);
            yield return null;
            var selected = EventSystem.current.currentSelectedGameObject;
            var focus = selected.transform.Find("Keyboard focus");
            Assert.That(focus, Is.Not.Null);
            Assert.That(focus.GetComponent<Graphic>().raycastTarget, Is.False);
            var handle = scope.GetType().GetMethod("Handle", BindingFlags.Public | BindingFlags.Static);
            Assert.That((bool)handle.Invoke(null, new object[] { KeyCode.Tab, false }), Is.True);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.EqualTo(selected));
            Assert.That((bool)handle.Invoke(null, new object[] { KeyCode.Escape, false }), Is.True);
            Assert.That(dialog.gameObject.activeInHierarchy, Is.False);
            Assert.That(home.Find("Status").GetComponent<Text>().text, Does.EndWith("Cancel"));

            Press(home, "Open dialog");
            Press(dialog, "Content/ContainerButtons/ButtonYes");
            Assert.That(home.Find("Status").GetComponent<Text>().text, Does.EndWith("Yes"));
            Press(home, "Open info dialog");
            Assert.That(dialogGroup.alpha, Is.LessThan(1), "Opening again starts a new entrance.");
            Assert.That(dialog.Find("Content/ContainerButtons/ButtonNo").gameObject.activeSelf, Is.False);
            Assert.That(dialog.Find("Content/ContainerButtons/ButtonYes/Label").GetComponent<Text>().text, Is.EqualTo("Got it"));
            float deadline = Time.realtimeSinceStartup + 3;
            while (dialogGroup.alpha < 1 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(dialogGroup.alpha, Is.EqualTo(1));
            Assert.That(dialogContent.localScale, Is.EqualTo(Vector3.one));
            Press(dialog, "Content/ContainerButtons/ButtonYes");
            Assert.That(home.Find("Status").GetComponent<Text>().text, Is.EqualTo("Notice result: Yes"));
            Press(home, "Open dialog");
            systemType.GetMethod("PresentPage").Invoke(system, new object[] { "Details", true, null });
            Assert.That(home.gameObject.activeInHierarchy, Is.True, "The source stays visible through its exit.");
            Assert.That(home.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(window.gameObject.activeInHierarchy, Is.False);
            Assert.That(dialog.gameObject.activeInHierarchy, Is.False);
            Assert.That(details.gameObject.activeInHierarchy, Is.True);
            Assert.That(details.GetComponent<RectTransform>().anchoredPosition.x, Is.GreaterThan(0));
            Assert.That(details.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            yield return WaitForPage(details);
            Assert.That(home.gameObject.activeInHierarchy, Is.False);

            Press(details, "Open flight log");
            yield return WaitForPage(log);
            Press(log, "Back to details");
            yield return WaitForPage(details);
            Press(details, "Back to home");
            yield return WaitForPage(home);

            Press(home, "Cycle transition");
            Press(home, "Switch to details");
            Assert.That(details.GetComponent<RectTransform>().anchoredPosition.x, Is.EqualTo(0));
            Assert.That(details.GetComponent<CanvasGroup>().alpha, Is.LessThan(1));
            yield return WaitForPage(details);
            Press(details, "Back to home");
            yield return WaitForPage(home);
            Press(home, "Cycle transition");
            EventSystem.current.SetSelectedGameObject(home.Find("Switch to details").gameObject);
            Press(home, "Switch to details");
            Assert.That(home.gameObject.activeInHierarchy, Is.False);
            Assert.That(details.GetComponent<CanvasGroup>().blocksRaycasts, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject.transform.IsChildOf(details), Is.True);
            Press(details, "Back to home");
            Assert.That(home.GetComponent<CanvasGroup>().blocksRaycasts, Is.True);

            Press(home, "Show loading");
            Assert.That(loading.gameObject.activeInHierarchy, Is.True);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(loading.GetComponentInChildren<Slider>().normalizedValue, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(loading.gameObject.activeInHierarchy, Is.False);

            Press(home, "Show waiting");
            Assert.That(waiting.gameObject.activeInHierarchy, Is.True);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(waiting.Find("Status").gameObject.activeInHierarchy, Is.True);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(waiting.gameObject.activeInHierarchy, Is.False);
            yield return new ExitPlayMode();
        }

        [UnityTearDown]
        public IEnumerator RestoreScene()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
            if (demo.IsValid())
            {
                demo = SceneManager.GetSceneByPath(DemoScene);
                if (demo.IsValid() && demo.isLoaded) EditorSceneManager.CloseScene(demo, true);
            }
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }

        private static IEnumerator WaitForPage(Transform page)
        {
            var group = page.GetComponent<CanvasGroup>();
            float deadline = Time.realtimeSinceStartup + 3;
            while (!group.blocksRaycasts && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(group.blocksRaycasts, Is.True);
            Assert.That(group.interactable, Is.True);
            Assert.That(group.alpha, Is.EqualTo(1));
        }

        private static void Press(Transform owner, string path) =>
            owner.Find(path).GetComponent<Button>().onClick.Invoke();

        private static Sprite CheckArtwork(Transform owner, string path, string spriteName)
        {
            var image = owner.Find(path).GetComponent<Image>();
            Assert.That(image.enabled, Is.True, path);
            Assert.That(image.sprite, Is.Not.Null, path);
            Assert.That(image.sprite.name, Is.EqualTo(spriteName));
            Assert.That(image.raycastTarget, Is.False, path);
            return image.sprite;
        }

        private static Sprite CheckSkin(Transform owner, string spriteName)
        {
            var image = owner.GetComponent<Image>();
            Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(image.sprite, Is.Not.Null);
            Assert.That(image.sprite.name, Is.EqualTo(spriteName));
            Assert.That(image.sprite.border, Is.Not.EqualTo(Vector4.zero));
            return image.sprite;
        }

        [Test]
        public void NamedAnimationTemplateIsCopiedToTheTarget()
        {
            var backend = System.Activator.CreateInstance(RuntimeType("UGUIImplementation"));
            var root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var template = new GameObject("Animation template", typeof(Animation));
            var target = new GameObject("Animation target");
            var events = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            var clip = new AnimationClip { legacy = true };
            clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0, 0, .5f, 20));
            try
            {
                template.GetComponent<Animation>().AddClip(clip, "Enter");
                backend.GetType().GetMethod("Init").Invoke(backend, new object[] { root, template });
                backend.GetType().GetMethod("CreateTweener").Invoke(backend, new object[] { target, "Enter" });
                var copied = target.GetComponent<Animation>().GetClip("Enter");
                Assert.That(copied, Is.Not.Null);
                Assert.That(copied.length, Is.EqualTo(.5f).Within(.01f));
                Assert.That(target.GetComponent<Animation>().playAutomatically, Is.False);
            }
            finally
            {
                ((System.IDisposable)backend).Dispose();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(template);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(events);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void SingleDialogButtonCentersWithoutLosingItsWidth()
        {
            var root = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            try
            {
                var grid = root.GetComponent<GridLayoutGroup>();
                grid.childAlignment = TextAnchor.MiddleLeft;
                grid.cellSize = new Vector2(120, 42);
                var layout = System.Activator.CreateInstance(RuntimeType("UGUILayoutGroup"), new object[] { root });
                var width = layout.GetType().GetProperty("cellWidth");
                width.SetValue(layout, 0f);
                Assert.That(grid.childAlignment, Is.EqualTo(TextAnchor.MiddleCenter));
                Assert.That(grid.cellSize.x, Is.EqualTo(120));
                width.SetValue(layout, 120f);
                Assert.That(grid.childAlignment, Is.EqualTo(TextAnchor.MiddleLeft));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void InitializationFailureIsLocalAndUnwindsOwnership(bool owned, bool destroy)
        {
            var probe = System.Type.GetType("UIHostProbe, Assembly-CSharp", true);
            Assert.IsTrue((bool)probe.GetMethod("Run").Invoke(null, new object[] {owned, destroy}));
        }

        private static System.Type RuntimeType(string name) =>
            System.Type.GetType("GGFramework.GGUI.UGUI." + name + ", Assembly-CSharp", true);
    }
}
