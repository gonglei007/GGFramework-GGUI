# GGUI UGUI package

UGUI preview exported directly from the canonical GGUI source files. UIHost manages
instance-owned windows in existing layer transforms; UIBase/UIWindow provide their
lifecycle. UGUIImplementation supports UGUI/TMP text, buttons, pointer masks,
normalized progress, layout and unscaled fades. ModalFocusScope owns keyboard
focus and restores the previous selection.

## Install

In Unity 6000.3, select **Install package from git URL** and enter:

```text
https://github.com/gonglei007/GGFramework-GGUI.git?path=/UGUI#ugui-v0.1.0-preview.6
```

If your code uses an assembly definition, reference `GGFramework.GGUI.Runtime`.

### Export a local archive

From the GGUI repository root, use Node.js and a `tar` executable on PATH. Pass an
output directory that does not exist:

```powershell
node ./Packaging/export-hosted.mjs ../ggui-hosted-export
```

In Unity 6000.3, select **Add package from tarball** in Package Manager and open
the `.tgz` printed by the exporter. Keep `source-receipt.json` with the archive to
identify the exported files and SHA-256.

## Mount and close a window

In Play Mode, put `UIHost` on an existing Canvas (or its UI root) and create a
child transform for the window layer. Let the scene provide its EventSystem.
Given that host, the child layer, and a Unity window prefab:

```csharp
using GGFramework.GGUI;
using GGFramework.GGUI.UGUI;
using UnityEngine;

public sealed class HostedWindowExample : MonoBehaviour
{
    [SerializeField] private UIHost host;
    [SerializeField] private Transform windowLayer;
    [SerializeField] private GameObject windowPrefab;
    private UIHost.Lease window;

    private void Awake()
    {
        host.Initialize(new UGUIImplementation(), owns: true);
        host.RegisterLayer("windows", windowLayer);
    }

    public void Open()
    {
        window = host.Present("windows", Instantiate(windowPrefab, windowLayer));
    }

    public void Close()
    {
        window?.Dispose();
        window = null;
    }
}
```

Bind buttons to `Open` and `Close`. Opening again replaces the window on the same
layer. Closing the lease hides the current window and destroys its instance.

## Scope and ownership

For a package-owned page stack, create an inactive GameObject, add `UISystem`,
and call `Init(new UGUIImplementation(), canvas.gameObject)` before activating
it. Register a page or window with `Create` and `SetUIBase`. Supply the
framework overlays with `CreateFrameworkUIs(dialog, loading, waiting)`.
Use `PresentPage` and `DismissPage` for navigation. The UISystem instance owns
the injected implementation after initialization. The application supplies
prefabs and any optional loading effects.

If the dialog is missing or presentation throws, `PopDialog` logs the error,
returns `null` and reports `UIDialog.Option.Cancel` once, even for a Yes-only
prompt. Check the returned view before customizing it. Only proceed with the
confirmed action on an explicit `UIDialog.Option.Yes`.

The full GGUI project provides NGUI, Lua integration and the legacy resource
loader. Package-based pages can use a host loader and register ready prefabs.

Initialize UIHost with an explicit IUIImplementation, register child transforms,
and Present a window already parented to its layer. Dispose its lease to close it.
Replacing a window retires its old lease before callbacks; stale leases cannot close
a replacement. CloseAll rejects new presentation during teardown, releases every
window and aggregates callback errors. Window objects belong to the host after
Present and are destroyed on close.

The legacy project installs a fallback resolver in Bridge/LegacyUIImplementation.
The hosted package has no hidden singleton fallback. Existing game components
that retain serialized GUIDs may derive from ModalFocusScope.

Published tags point to an export committed under `UGUI/`. The parent of the
tagged commit identifies the canonical source. When testing a local archive,
keep the source receipt and archive hash with the build.

### preview.6 初始化所有权

UIHost.Initialize 接受调用后才接管 owns=true 的实现。Init 返回且宿主仍存活时发布 Implementation。失败时释放该次接管的 IDisposable，宿主仍存活时可使用新实现重试。借用实现由调用方负责回收，包括 Init 产生的外部监听。空参数、重复或重入调用在接管前拒绝。Init 期间不可注册层或挂载窗口，销毁宿主不会重复释放。

## Prefab migration and rollback

Keep the original component scripts and references when opening preview.4 Prefabs.
Replace `UIImplementationResolver.LegacyDefault` with an explicit parent UIHost.
Test each window lease and dialog focus restoration before switching builds.
Back up the scene, Prefabs, manifest and lock together and restore the matching
host code on rollback. Provide your own TMP fonts and Prefabs. Unity supplies
UGUI, TMP and Animation separately. This archive excludes the legacy project,
NGUI and Lua. Release licensing and supported platforms await confirmation.
