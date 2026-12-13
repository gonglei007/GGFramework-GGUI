# Layer 管理与导航规则

## UISystem 的层级

从后向前为 `Root < Page < Window < UIFX < Loading < Dialog < Message < Waiting`。
`UILayerDepth` 中的 1、100、200 等值是逻辑层序，不应作为预制体内部 Panel 的绝对深度。

NGUI 的 `UIPanel` 参与全局排序，不会自动继承父 Panel 的深度。因此，NGUI 后端在创建分组、
复用已有分组和实例化预制体后，会统一排序同一 UI 根节点下所有已注册分组的 Panel：

- 包含未激活的 Panel，防止激活后越层。
- 每个分组先绘制分组自身，再按预制体 Panel 的原始 `depth` 排序；相同深度按层级遍历顺序排序。
- 为所有 Panel 分配连续的 `sortingOrder`，不同逻辑层之间不会交错；实际 `depth` 按 Widget 深度范围留出间隔，确保 NGUI 的点击命中排序与显示排序一致。
- 统一使用最低逻辑层分组的 `sortingLayerName` 和 `Automatic` 渲染队列，避免预制体的自定义队列或 Sorting Layer 绕过层序。
- 修改实例，不修改预制体资源；不改变 Transform、裁剪配置或 Widget 在 Panel 内的深度。

该规则覆盖由 `UISystem` 管理的层。框架外部的 Panel、相机和其它渲染系统仍需由项目协调。
实际排序值由框架持有，业务代码不应再写入这些 Panel 的 `depth/sortingOrder/renderQueue/sortingLayerName`。
受 Renderer 排序范围限制，同一根下最多管理 32767 个 Panel，超过时会抛出异常。
若 Widget 深度导致 NGUI 的 32 位命中排序值溢出，也会明确抛出异常。

运行时在已有界面中增加、移除或移动 Panel，或改变 Widget 深度范围后，显式刷新相关层：

```csharp
UISystem.Instance.RefreshLayerOrder(UISystem.UILayer.Page);
```

刷新会收集新 Panel 并保留此前记录的相对深度。新后端可实现可选的 `IUILayerOrdering`；
已有 `IUIImplementation` 实现无需增加方法。UGUI 的 hosted `UIHost` 继续复用项目提供的 Canvas，
不会套用上述 NGUI 归一化规则或修改已有 Canvas 排序。

## 页面与窗口

```csharp
ui.PresentPage("Home");
ui.ShowWindow("Inventory");             // 归属当前 Home 页面
ui.ShowWindow("DownloadStatus", true);  // 全局窗口
ui.PresentPage("Battle");               // 隐藏 Home、Inventory 及 Home 所属对话框
```

默认 `PresentPage` 通过统一的页面隐藏入口清理附属窗口和对话框，全局窗口保持显示。
`hideCurrentPage: false` 会保留前页及其附属窗口；显式退出该页时仍会清理。
返回旧页不会自动重新打开此前已关闭的窗口。

下图只展开示例用到的 `Window`、`Page` 和 `Root` 三层，每列从前向后排列。

```mermaid
flowchart LR
    subgraph Before["切页前"]
        direction TB
        BeforeWindow["Window 层<br/>Inventory 属于 Home<br/>DownloadStatus 为全局窗口"]
        BeforePage["Page 层<br/>Home 显示"]
        BeforeRoot["Root 层"]
        BeforeWindow ~~~ BeforePage
        BeforePage ~~~ BeforeRoot
    end
    subgraph After["切页后"]
        direction TB
        AfterWindow["Window 层<br/>Inventory 已关闭<br/>DownloadStatus 仍显示"]
        AfterPage["Page 层<br/>Battle 显示，Home 隐藏"]
        AfterRoot["Root 层"]
        AfterWindow ~~~ AfterPage
        AfterPage ~~~ AfterRoot
    end
    Before -->|"PresentPage(Battle)"| After
```

- 重复打开当前页：不压栈、不重复显示或隐藏，仍调用本次 `onShow`。
- 打开栈中已有页：回退到该页，退出并清理其上方页面，不产生同一实例的重复栈项。
- 打开新页：压栈，并按 `hideCurrentPage` 决定是否隐藏旧页。

## UGUI 体验与接入

在 Unity 打开 `GGUI/Assets/Demo/UguiDemo.unity` 并进入 Play Mode。

1. 在 **Flight control** 打开 **Open local window**，再点 **Switch to details**。装备窗口随离开的页面关闭。
2. 从 **Mission details** 打开 **Flight log**。依次返回详情和首页，观察页面栈恢复顺序。
3. 在首页用 **Motion** 比较 **Slide**（位移与淡入淡出）、**Fade**（仅淡入淡出）和 **Instant**。离场时页面停止接收输入，退场动画结束后隐藏。
4. **Open dialog** 提供 Send、Hold 和关闭按钮。Tab／Shift+Tab 循环移动焦点，Escape 取消，金色描边跟随焦点。**Open info dialog** 展示单按钮布局。回到首页可体验加载进度和延时等待遮罩。

示例在场景内构建 UGUI 预制体和轨道图形。样例脚本 `UguiDemoPage` 在 `UIPage.OnShowed` 驱动进场动画，在 `OnPreHide` 完成退场后回调框架。动画使用不受 `timeScale` 影响的时间。

使用 `UISystem` 时，将 `UIRoot` 标签放在 Canvas 节点或其子节点上，
并在 `UISystem.Awake` 前注入 `UGUIImplementation`。后端初始化和 Layer 挂载使用同一个根。
可通过 `CreateFrameworkUIs(dialogPrefab, loadingPrefab, waitingPrefab)` 注册项目提供的通用界面。
各预制体分别需要 `UIDialog`、`UILoading` 和 `UIWaiting`，UIWaiting 需绑定等待提示节点。
`UguiDemo.cs` 包含对话框控件路径、Slider 和等待提示的接入示例。

在 `UISystem` 管理的 UGUI 层中，框架会为分组 Canvas 和启用了 `overrideSorting` 的子
Canvas 分配连续排序。子 Canvas 按其初始 `sortingOrder` 保留层内相对顺序。
运行中添加或移动 Canvas 后，调用 `RefreshLayerOrder`。Hosted `UIHost` 仍由调用方提供层级及排序。
UGUI 动画模板使用 `uiAnimationRoot` 下的 Legacy Animation Clip，按 Clip 注册名查找，
优先使用控件自身已有的 Clip，未配置时使用淡入淡出。

## UGUI 模态焦点

`ModalFocusScope` 的 Escape/Tab 归属优先遵循有效 Canvas 的排序：
Overlay 根 Canvas、相机深度、Sorting Layer、`sortingOrder`，再以渲染顺序和 Transform 层序处理相同排序。
没有开启 `overrideSorting` 的子 Canvas 继承上级有效排序。禁用的模态不会继续获得键盘输入。
同一排序下调整 sibling 顺序会同步影响键盘归属。
UGUI 对话框会注册模态焦点，Escape 会返回 `UIDialog.Option.Cancel`。

在 `main` 的 NGUI 和 UGUI 实现中，`PopDialog` 遇到弹窗未创建或同步显示异常时会记录错误、返回 `null`，并向调用方回调一次 `UIDialog.Option.Cancel`。即使只配置了确认按钮，显示失败也会取消操作。只有收到用户明确选择的 `Yes` 才应继续执行确认操作。调用 `SetButtonText` 前先检查返回的弹窗实例。已发布的 `ugui-v0.1.0-preview.4` 不含此修复。
Demo 使用 Unity 的旧输入管理器。仅使用新 Input System 的项目可将输入动作接到
`ModalFocusScope.Handle`，并在场景中配置相应的 EventSystem 输入模块。

具有独立相机、RenderTexture 或多显示器的 UI 应由项目分开管理输入上下文；这些界面不存在一个通用的屏幕前后顺序。

## 回归验证

`GGUI/Assets/Tests/EditMode/UILayerManagementTests.cs` 覆盖跨层 Panel 排序、原始相对深度、
超过 100 个未激活 Panel、大 Widget 深度的命中顺序、刷新与已有分组、页面附属窗口清理、全局窗口保留、重复导航、
回退到已有页面，以及 Canvas 排序、继承和 sibling 调整下的模态输入。
在空场景中运行 Test Runner 的 EditMode 测试。`UguiDemoTests` 会进入 Play Mode，
运行实际 Demo 场景并验证三层导航、三种过渡、对话框焦点和按钮布局、Canvas 越层、进度及等待遮罩。
这些用例不加载 AssetBundle 或访问网络。

### 2026-12-12 · Sample 缓动提炼

GGUI `main` 的缓动提交 [`9991382`](https://github.com/gonglei007/GGFramework-GGUI/commit/99913824f695a1759948b2f023a28afedfe38bb6) 在一次性 Windows runner 上使用 Unity `6000.7.0f1` 完成实际 Unity 作业，**31 / 31 项通过**。其中 `UguiDemoTests.DemoSceneRunsTheFrameworkFlowInPlayMode` 从 Edit Mode 测试入口进入 Play Mode，并运行实际 Sample 场景。[GitHub Actions 运行与验收产物](https://github.com/gonglei007/GGFramework-GGUI/actions/runs/48955297301) · [Unity 作业](https://github.com/gonglei007/GGFramework-GGUI/actions/runs/48955297301/job/150571849374)

| 验证项 | 结果 |
| --- | --- |
| 页面切换 | 滑动模式验证入场位移、旧页退场期间仍可见但关闭输入、所属窗口和弹窗随切页关闭。淡入淡出模式验证无位移且入场透明度低于 1。即时模式验证切页后立即恢复交互和焦点。三层页面可逐级返回。 |
| 弹窗入场 | 打开时透明度和内容缩放均小于 1，遮罩可拦截输入。重新打开时入场重播，结束后透明度和缩放均恢复为 1。 |
