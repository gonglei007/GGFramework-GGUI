# GGUI hosted UGUI package

Local preview exported directly from the canonical GGUI source files. UIHost manages
instance-owned windows in existing layer transforms; UIBase/UIWindow provide their
lifecycle. UGUIImplementation supports UGUI/TMP text, buttons, pointer masks,
normalized progress, layout and unscaled fades. ModalFocusScope owns keyboard
focus and restores the previous selection.

## Install the local preview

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

The export does not compile the old UISystem, NGUI, AssetBundle resource backend,
Lua or third-party bundles. Those APIs remain in the original project and are not
claimed as migrated. Hosting existing layers does not change their sibling order,
canvas sorting, positions, scales, styles or resource ownership.

Initialize UIHost with an explicit IUIImplementation, register child transforms,
and Present a window already parented to its layer. Dispose its lease to close it.
Replacing a window retires its old lease before callbacks; stale leases cannot close
a replacement. CloseAll rejects new presentation during teardown, releases every
window and aggregates callback errors. Window objects belong to the host after
Present and are destroyed on close.

The legacy project installs a fallback resolver in Bridge/LegacyUIImplementation.
The hosted package has no hidden singleton fallback. Existing game components
that retain serialized GUIDs may derive from ModalFocusScope.

This preview is unpublished. Record the base commit, exact export manifest and
archive hash; a base commit alone does not contain uncommitted candidate changes.
