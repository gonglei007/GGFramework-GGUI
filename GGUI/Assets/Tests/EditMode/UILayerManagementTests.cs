using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GGUI.Tests.EditMode
{
    // GGUI currently lives in Assembly-CSharp. Reflection keeps the test asmdef from
    // introducing a reverse dependency on that predefined assembly.
    public class UILayerManagementTests
    {
        readonly List<GameObject> owned = new List<GameObject>();
        readonly List<Component> modalScopes = new List<Component>();
        Component system;
        GameObject uiRoot;
        bool wasQuitting;
        object previousImplementation;
        bool initialized;
        int previousHandledFrame;

        static Type RuntimeType(string name) =>
            Type.GetType("GGFramework.GGUI." + name + ", Assembly-CSharp", throwOnError: true);

        static object Call(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Single(info => info.Name == name && info.GetParameters().Length == args.Length);
            try { return method.Invoke(target, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }

        GameObject Root(string name)
        {
            var go = new GameObject(name);
            owned.Add(go);
            return go;
        }

        object Layer(string name) => Enum.Parse(RuntimeType("UISystem").GetNestedType("UILayer"), name);

        Component View(string type, string name, string layer)
        {
            var source = Root(name + " prefab");
            source.AddComponent(RuntimeType(type));
            var view = (Component)Call(system, "Create", Layer(layer), name, source);
            Call(system, "SetUIBase", Layer(layer), name, view);
            return view;
        }

        void Present(string name, bool hide = true, Action callback = null) => Call(system, "PresentPage", name, hide, callback);
        void Window(string name, bool global = false) => Call(system, "ShowWindow", name, global);
        static bool Visible(Component view) => (bool)Call(view, "IsShowing");
        ICollection PageStack => (ICollection)system.GetType().GetField("mPageStack", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);

        [SetUp]
        public void Setup()
        {
            // Never interfere with a developer's open scene or existing singleton instances.
            Assert.That(Object.FindFirstObjectByType(RuntimeType("UISystem")), Is.Null, "Run these tests in an empty scene.");
            Assert.That(Object.FindFirstObjectByType<ResourceSystem>(), Is.Null, "Run these tests in an empty scene.");
            Assert.That(GameObject.FindWithTag("UIRoot"), Is.Null, "Run these tests in an empty scene.");
            wasQuitting = SingletonLifetime.IsQuitting;
            previousHandledFrame = (int)RuntimeType("UGUI.ModalFocusScope").GetField("handledFrame", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            initialized = true;
            SingletonLifetime.IsQuitting = false;
            var field = RuntimeType("UISystem").GetField("sImplementation", BindingFlags.Static | BindingFlags.NonPublic);
            previousImplementation = field.GetValue(null);
            field.SetValue(null, Activator.CreateInstance(RuntimeType("NGUI.NGUIImplementation")));
            uiRoot = Root("Layer test UI root"); uiRoot.tag = "UIRoot";
            Root("Layer test resources").AddComponent<ResourceSystem>();
            system = Root("Layer test system").AddComponent(RuntimeType("UISystem"));
            if (system.GetType().GetProperty("Implementation").GetValue(system) == null)
                system.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(system, null);
            owned.Add(((Component)system.GetType().GetField("mRoot", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system)).gameObject);
        }

        [TearDown]
        public void Cleanup()
        {
            if (!initialized) return;
            initialized = false;
            foreach (var scope in modalScopes)
                if (scope) scope.GetType().GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(scope, null);
            modalScopes.Clear();
            // Destroy UISystem before ResourceSystem, so OnDestroy cannot recreate the latter.
            if (system) Object.DestroyImmediate(system.gameObject);
            foreach (var go in owned) if (go) Object.DestroyImmediate(go);
            owned.Clear();
            RuntimeType("UISystem").GetField("sImplementation", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousImplementation);
            SingletonLifetime.IsQuitting = wasQuitting;
            RuntimeType("UGUI.ModalFocusScope").GetField("handledFrame", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousHandledFrame);
        }

        [Test]
        public void DeferredWindowUsesThePrefabSourceAndReturnsViewLeaseOnDestroy()
        {
            var prefab = Root("Deferred window template");
            prefab.AddComponent(RuntimeType("UIWindow"));
            var resources = Object.FindFirstObjectByType<ResourceSystem>();
            Component view = null;
            Call(system, "CreateWindow", "late-window", new Action<Component, bool>((window, existing) =>
            {
                Assert.That(existing, Is.False);
                view = window;
            }));
            Assert.That(view, Is.Null);

            resources.SetObject(resources.Group, ResourceSystem.Tag.UI,
                new ResourceObject("bundle", "late-window", prefab));
            Assert.That(view, Is.Not.Null);

            int releases = 0;
            var lease = (IDisposable)Activator.CreateInstance(RuntimeType("UIPrefabLease"),
                prefab, new Action(() => releases++), null);
            var own = RuntimeType("UIBase").GetMethod("OwnPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
            own.Invoke(view, new object[] { lease });
            owned.Add(view.gameObject);
            Object.DestroyImmediate(view.gameObject);
            lease.Dispose();
            Assert.That(releases, Is.EqualTo(1));
        }

        [Test]
        public void PrefabPanelsStayWithinTheirLayerAndKeepRelativeDepth()
        {
            var source = Root("Panel prefab"); source.AddComponent(RuntimeType("UIPage"));
            source.AddComponent<UIPanel>().depth = 1000;
            var child = new GameObject("Lower panel"); child.transform.SetParent(source.transform);
            child.AddComponent<UIPanel>().depth = -100;
            var page = (Component)Call(system, "Create", Layer("Page"), "page", source);
            var dialog = View("UIWindow", "dialog", "Dialog");
            var dialogPanel = dialog.gameObject.AddComponent<UIPanel>();
            dialogPanel.depth = -1000; dialogPanel.renderQueue = UIPanel.RenderQueue.Explicit;
            Call(system, "RefreshLayerOrder", Layer("Dialog"));
            var panels = page.GetComponentsInChildren<UIPanel>(true);
            Assert.That(panels[1].depth, Is.LessThan(panels[0].depth));
            Assert.That(panels.Max(panel => panel.depth), Is.LessThan(dialogPanel.depth));
            Assert.That(panels.All(panel => panel.useSortingOrder && panel.sortingOrder < dialogPanel.sortingOrder), Is.True);
            Assert.That(dialogPanel.renderQueue, Is.EqualTo(UIPanel.RenderQueue.Automatic));
            Assert.That(source.GetComponent<UIPanel>().depth, Is.EqualTo(1000), "The source prefab must remain unchanged.");
            Assert.That(child.GetComponent<UIPanel>().depth, Is.EqualTo(-100));
            var before = panels.Select(panel => panel.depth).ToArray();
            Call(system, "RefreshLayerOrder", Layer("Page"));
            CollectionAssert.AreEqual(before, panels.Select(panel => panel.depth).ToArray());
        }

        [Test]
        public void MoreThanOneHundredInactivePanelsDoNotCrossTheNextLayer()
        {
            var page = View("UIPage", "many panels", "Page");
            for (int i = 0; i < 105; i++)
            {
                var child = new GameObject("Panel " + i); child.transform.SetParent(page.transform);
                child.AddComponent<UIPanel>().depth = i * 100;
            }
            Call(system, "RefreshLayerOrder", Layer("Page"));
            Assert.That(page.GetComponentsInChildren<UIPanel>(true).Max(panel => panel.depth),
                Is.LessThan(uiRoot.transform.Find("Window").GetComponent<UIPanel>().depth));
            Assert.That(page.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ExistingLayerGroupsAndNewPanelsAreNormalizedOnCreate()
        {
            var group = uiRoot.transform.Find("Page");
            var existing = new GameObject("Existing panel"); existing.transform.SetParent(group);
            existing.AddComponent<UIPanel>().depth = 50000;
            View("UIPage", "page", "Page");
            Assert.That(existing.GetComponent<UIPanel>().depth,
                Is.LessThan(uiRoot.transform.Find("Dialog").GetComponent<UIPanel>().depth));
        }

        [Test]
        public void LargeWidgetDepthsKeepRaycastOrderAlignedWithPanelOrder()
        {
            var page = View("UIPage", "page", "Page"); page.gameObject.AddComponent<UIPanel>().depth = 1000;
            var pageWidget = new GameObject("Page widget"); pageWidget.transform.SetParent(page.transform);
            var lower = pageWidget.AddComponent<UIWidget>(); lower.depth = 15000;
            var dialog = View("UIWindow", "dialog", "Dialog"); dialog.gameObject.AddComponent<UIPanel>().depth = -1000;
            var dialogWidget = new GameObject("Dialog widget"); dialogWidget.transform.SetParent(dialog.transform);
            var upper = dialogWidget.AddComponent<UIWidget>(); upper.depth = -15000;
            Call(system, "RefreshLayerOrder", Layer("Dialog"));
            // Raycasts only apply to active views. Bind as NGUI's Start/CreatePanel would.
            pageWidget.layer = page.gameObject.layer; dialogWidget.layer = dialog.gameObject.layer;
            Call(page, "Show"); Call(dialog, "Show");
            lower.panel = UIPanel.Find(pageWidget.transform);
            upper.panel = UIPanel.Find(dialogWidget.transform);
            Assert.That(lower.panel, Is.SameAs(page.GetComponent<UIPanel>()));
            Assert.That(upper.panel, Is.SameAs(dialog.GetComponent<UIPanel>()));
            Assert.That(page.GetComponent<UIPanel>().depth, Is.LessThan(dialog.GetComponent<UIPanel>().depth));
            Assert.That(NGUITools.CalculateRaycastDepth(pageWidget), Is.LessThan(NGUITools.CalculateRaycastDepth(dialogWidget)));
            Assert.That(lower.depth, Is.EqualTo(15000)); Assert.That(upper.depth, Is.EqualTo(-15000));
        }

        static Delegate RecordDialogOptions(out IList options)
        {
            Type option = RuntimeType("UIDialog").GetNestedType("Option");
            options = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(option));
            return Delegate.CreateDelegate(typeof(Action<>).MakeGenericType(option), options, "Add");
        }

        [Test]
        public void MissingDialogCancelsEvenWhenOnlyYesWasRequested()
        {
            var callback = RecordDialogOptions(out var options);
            LogAssert.Expect(LogType.Error, "Cannot show a dialog before it has been created.");
            Assert.That(Call(system, "PopDialog", "Confirm", "Continue?", 1, callback), Is.Null);
            Assert.That(options, Has.Count.EqualTo(1));
            Assert.That(options[0].ToString(), Is.EqualTo("Cancel"));
        }

        [Test]
        public void FailedDialogLayoutCancelsOnceAndNextDialogStillAcceptsInput()
        {
            var dialog = View("UIDialog", "dialog", "Dialog");
            system.GetType().GetField("mDialog", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(system, dialog);
            var type = dialog.GetType();
            var layout = type.GetField("buttonGrid", BindingFlags.Instance | BindingFlags.NonPublic);
            var buttons = Root("Destroyed layout");
            layout.SetValue(dialog, Activator.CreateInstance(RuntimeType("UGUI.UGUILayoutGroup"), new object[] { buttons }));
            type.GetField("controlsBound", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dialog, true);
            Object.DestroyImmediate(buttons);
            var callback = RecordDialogOptions(out var options);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Failed to show dialog"));
            Assert.That(Call(system, "PopDialog", "Confirm", "Continue?", 1, callback), Is.Null);
            Assert.That(options, Has.Count.EqualTo(1));
            Assert.That(options[0].ToString(), Is.EqualTo("Cancel"));
            Assert.That(type.GetField("onCallback").GetValue(dialog), Is.Null);
            Assert.That(Visible(dialog), Is.False);

            layout.SetValue(dialog, null);
            var next = RecordDialogOptions(out var nextOptions);
            Assert.That(Call(system, "PopDialog", "Retry", "Continue?", 1, next), Is.SameAs(dialog));
            var complete = type.GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic);
            var yes = Enum.Parse(type.GetNestedType("Option"), "Yes");
            complete.Invoke(dialog, new[] { yes });
            complete.Invoke(dialog, new[] { yes });
            Assert.That(nextOptions, Has.Count.EqualTo(1));
            Assert.That(nextOptions[0], Is.EqualTo(yes));
            Assert.That(options, Has.Count.EqualTo(1));
        }

        [Test]
        public void SwitchingPagesClosesOwnedOverlaysAndKeepsGlobalWindows()
        {
            var a = View("UIPage", "A", "Page"); var b = View("UIPage", "B", "Page");
            var local = View("UIWindow", "local", "Window"); var global = View("UIWindow", "global", "Window");
            var dialog = View("UIDialog", "dialog", "Dialog");
            Present("A"); Window("local"); Window("global", true);
            dialog.GetType().GetProperty("Parent").SetValue(dialog, a);
            Call(dialog, "Show");
            system.GetType().GetField("mDialog", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(system, dialog);
            Present("B");
            Assert.That(Visible(a), Is.False); Assert.That(Visible(b), Is.True);
            Assert.That(Visible(local), Is.False); Assert.That(Visible(dialog), Is.False); Assert.That(Visible(global), Is.True);
            Call(system, "DismissPage", null, true);
            Assert.That(Visible(a), Is.True); Assert.That(Visible(local), Is.False);
        }

        [Test]
        public void KeepingPreviousPageVisibleKeepsItsWindowsUntilDismissed()
        {
            var a = View("UIPage", "A", "Page"); View("UIPage", "B", "Page");
            var window = View("UIWindow", "W", "Window");
            Present("A"); Window("W"); Present("B", false);
            Assert.That(Visible(a), Is.True); Assert.That(Visible(window), Is.True);
            Call(system, "DismissPage", "A", true);
            Assert.That(Visible(a), Is.False); Assert.That(Visible(window), Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PresentingCurrentPageIsIdempotent(bool hideCurrent)
        {
            var a = View("UIPage", "A", "Page"); var window = View("UIWindow", "W", "Window");
            Present("A"); Window("W");
            int callbacks = 0;
            Present("A", hideCurrent, () => callbacks++);
            Assert.That(PageStack.Count, Is.EqualTo(1)); Assert.That(Visible(a), Is.True);
            Assert.That(Visible(window), Is.True); Assert.That(callbacks, Is.EqualTo(1));
        }

        [Test]
        public void PresentingPageAlreadyInStackUnwindsAndCleansIntermediateWindows()
        {
            var a = View("UIPage", "A", "Page"); var b = View("UIPage", "B", "Page"); var c = View("UIPage", "C", "Page");
            var window = View("UIWindow", "W", "Window");
            Present("A"); Present("B"); Present("C"); Window("W");
            int callbacks = 0; Present("A", true, () => callbacks++);
            Assert.That(PageStack.Count, Is.EqualTo(1)); Assert.That(Visible(a), Is.True);
            Assert.That(Visible(b), Is.False); Assert.That(Visible(c), Is.False); Assert.That(Visible(window), Is.False);
            Assert.That(callbacks, Is.EqualTo(1));
            Call(system, "DismissPage", null, true);
            Assert.That(PageStack.Count, Is.EqualTo(0)); Assert.That(Visible(a), Is.False);
        }

        Component Scope(GameObject parent, string name, int order, bool overrideSorting = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas)); go.transform.SetParent(parent.transform, false);
            var canvas = go.GetComponent<Canvas>(); canvas.overrideSorting = overrideSorting; canvas.sortingOrder = order;
            var scope = go.AddComponent(RuntimeType("UGUI.ModalFocusScope"));
            modalScopes.Add(scope);
            // Non-ExecuteAlways components need explicit activation in EditMode tests.
            var scopes = (IList)scope.GetType().GetField("scopes", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            if (!scopes.Contains(scope)) scope.GetType().GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(scope, null);
            return scope;
        }

        static void Escape(Component scope, Action callback) => scope.GetType().GetField("escape").SetValue(scope, callback);
        static void HandleEscape() => RuntimeType("UGUI.ModalFocusScope").GetMethod("Handle").Invoke(null, new object[] { KeyCode.Escape, false });

        [Test]
        public void ModalFocusFollowsCanvasOrderAndReturnsToLowerScopeAfterClose()
        {
            var root = Root("Canvas root"); root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var high = Scope(root, "High", 500); var low = Scope(root, "Low", 100);
            int highCalls = 0, lowCalls = 0;
            Escape(high, () => highCalls++); Escape(low, () => lowCalls++);
            HandleEscape(); Assert.That(highCalls, Is.EqualTo(1)); Assert.That(lowCalls, Is.EqualTo(0));
            high.gameObject.SetActive(false);
            HandleEscape(); Assert.That(lowCalls, Is.EqualTo(1));
        }

        [Test]
        public void NonOverrideCanvasInheritsParentSortingOrder()
        {
            var root = Root("Canvas root"); root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var high = Scope(root, "High", 500); var nested = Scope(high.gameObject, "Inherited", -1000, false);
            var low = Scope(root, "Low", 100);
            int calls = 0; Escape(nested, () => calls++); Escape(low, () => Assert.Fail("Lower canvas received Escape."));
            HandleEscape(); Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void EqualCanvasOrderUsesSiblingOrderAndRespondsToReordering()
        {
            var root = Root("Canvas root"); root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var first = Scope(root, "First", 100); var last = Scope(root, "Last", 100);
            int firstCalls = 0, lastCalls = 0;
            Escape(first, () => firstCalls++); Escape(last, () => lastCalls++);
            HandleEscape(); Assert.That(lastCalls, Is.EqualTo(1));
            first.transform.SetAsLastSibling();
            HandleEscape(); Assert.That(firstCalls, Is.EqualTo(1));
        }

        [Test]
        public void TabCyclesOnlyInsideTheVisuallyTopCanvas()
        {
            var events = Root("Test EventSystem").AddComponent<EventSystem>();
            // EventSystem is not ExecuteAlways, so EditMode does not register it automatically.
            if (EventSystem.current != events)
                typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
            EventSystem.current = events;
            try
            {
                var root = Root("Canvas root"); root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var high = Scope(root, "High", 500); var low = Scope(root, "Low", 100);
                var first = new GameObject("First", typeof(RectTransform), typeof(Button)); first.transform.SetParent(high.transform, false);
                var second = new GameObject("Second", typeof(RectTransform), typeof(Button)); second.transform.SetParent(high.transform, false);
                var other = new GameObject("Other", typeof(RectTransform), typeof(Button)); other.transform.SetParent(low.transform, false);
                events.SetSelectedGameObject(first);
                RuntimeType("UGUI.ModalFocusScope").GetMethod("Handle").Invoke(null, new object[] { KeyCode.Tab, false });
                Assert.That(events.currentSelectedGameObject, Is.SameAs(second));
                RuntimeType("UGUI.ModalFocusScope").GetMethod("Handle").Invoke(null, new object[] { KeyCode.Tab, true });
                Assert.That(events.currentSelectedGameObject, Is.SameAs(first));
            }
            finally
            {
                typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SeparateRootCanvasesRespectCameraDepthOrOverlayPriority(bool overlay)
        {
            var highRoot = Root("Front root"); highRoot.AddComponent<Canvas>().renderMode = overlay ? RenderMode.ScreenSpaceOverlay : RenderMode.ScreenSpaceCamera;
            var lowRoot = Root("Back root"); lowRoot.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceCamera;
            var highCamera = Root("Front camera").AddComponent<Camera>(); highCamera.depth = 10;
            var lowCamera = Root("Back camera").AddComponent<Camera>(); lowCamera.depth = 0;
            highRoot.GetComponent<Canvas>().worldCamera = highCamera;
            lowRoot.GetComponent<Canvas>().worldCamera = lowCamera;
            var high = Scope(highRoot, "High", 100); var low = Scope(lowRoot, "Low", 500);
            int calls = 0; Escape(high, () => calls++); Escape(low, () => Assert.Fail("Back canvas received Escape."));
            HandleEscape(); Assert.That(calls, Is.EqualTo(1));
        }
    }
}
