#if UNITY_EDITOR
using System;
using GGFramework.GGUI;
using GGFramework.GGUI.UGUI;
using UnityEngine;
using UnityEngine.UI;

// The legacy host compiles UIHost into Assembly-CSharp. Exercise it here without
// making the runtime depend on the editor test assembly.
public sealed class UIHostProbe : UGUIImplementation, IUIImplementation, IDisposable
{
    public Action<GameObject> DuringInit;
    public int Disposals, Clicks;
    public Button Button;

    void IUIImplementation.Init(GameObject root, GameObject animationRoot)
    {
        AddClickHandler(Button.gameObject, _ => Clicks++);
        DuringInit?.Invoke(root);
    }

    void IDisposable.Dispose()
    {
        Disposals++;
        base.Dispose();
    }

    public static bool Run(bool owned, bool destroy)
    {
        var a = new GameObject("Host A", typeof(Canvas));
        var b = new GameObject("Host B", typeof(Canvas));
        var button = new GameObject("probe", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
        var probe = new UIHostProbe { Button = button };
        var other = new UIHostProbe { Button = button };
        try
        {
            var host = a.AddComponent<UIHost>();
            var sibling = b.AddComponent<UIHost>();
            sibling.Initialize(other, true);
            bool nested = false, failed = false;
            probe.DuringInit = root =>
            {
                if (host.Implementation != null) throw new Exception("Published too early");
                try { host.Initialize(other, true); }
                catch (InvalidOperationException) { nested = true; }
                if (destroy) UnityEngine.Object.DestroyImmediate(host);
                else throw new FormatException("injected failure");
            };
            try { host.Initialize(probe, owned); }
            catch (FormatException) when (!destroy) { failed = true; }
            catch (ObjectDisposedException) when (destroy) { failed = true; }
            if (!failed || !nested || probe.Disposals != (owned ? 1 : 0)) return false;
            if (!owned) ((IDisposable)probe).Dispose();
            button.onClick.Invoke();
            if (probe.Clicks != 0 || other.Clicks != 1 || sibling.Implementation != other) return false;
            if (destroy) return !host && probe.Disposals == 1;
            if (host.Implementation != null) return false;
            var retry = new UIHostProbe { Button = button };
            host.Initialize(retry, true);
            if (host.Implementation != retry) return false;
            UnityEngine.Object.DestroyImmediate(host);
            button.onClick.Invoke();
            if (retry.Disposals != 1 || retry.Clicks != 0 || probe.Disposals != 1 || other.Clicks != 2)
                throw new Exception($"disposals={retry.Disposals}, clicks={retry.Clicks}, prior={probe.Disposals}, sibling={other.Clicks}");
            return true;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(a);
            UnityEngine.Object.DestroyImmediate(b);
            UnityEngine.Object.DestroyImmediate(button.gameObject);
        }
    }
}
#endif
