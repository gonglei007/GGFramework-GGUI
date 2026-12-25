# GGUI

Unity 游戏客户端 UI 框架，提供可插拔控件接口、分层管理、栈式页面导航以及窗口、对话框、加载和等待组件，默认使用 NGUI。

[![Unity 工程 6000.7.0f1](https://img.shields.io/badge/Unity_project-6000.7.0f1-222222?logo=unity)](https://github.com/gonglei007/GGFramework-GGUI/blob/main/GGUI/ProjectSettings/ProjectVersion.txt) [![UGUI / TMP v0.1.0-preview.5](https://img.shields.io/badge/UGUI%20TMP-v0.1.0--preview.5-2563eb)](https://github.com/gonglei007/GGFramework-GGUI/tree/ugui-v0.1.0-preview.5)

**[发布状态](https://github.com/gonglei007/GGFramework-Docs/blob/main/roadmap/package-status.md#ggui)**　UGUI/TMP 已提供公开预览，`1.0.0` 候选待复验与放行。NGUI 随完整工程维护。

## 项目导航

[Demo 体验](https://github.com/gonglei007/GGFramework-Demo) · [架构文档](https://github.com/gonglei007/GGFramework-Docs) · [Core](https://github.com/gonglei007/GGFramework-Core) · [GGResource](https://github.com/gonglei007/GGFramework-GGResource) · [GGNetwork](https://github.com/gonglei007/GGFramework-GGNetwork) · **GGUI** · [GGUser](https://github.com/gonglei007/GGFramework-GGUser)

> **先体验整体框架**：[打开独立 Demo](https://github.com/gonglei007/GGFramework-Demo#快速开始)，体验资源、HTTP、UI、用户 SDK 与 Lua 的集成流程。[操作指南](https://github.com/gonglei007/GGFramework-Demo/blob/main/documents/showcase-guide.md) · [验收记录](https://github.com/gonglei007/GGFramework-Demo/blob/main/documents/showcase-verification.md)。

## 模块关系

本工程通过 UPM 固定使用 **Core v0.4.0-preview.3**，`Dependency` 中包含资源实现副本。独立 **GGUI UGUI 0.1.0-preview.5** 包不依赖 Core，提供 UGUI/TMP 控件、窗口托管、页面栈和 Canvas 分层。现有 NGUI 与资源加载由完整工程提供。[UGUI 包安装与快速开始](Packaging/README-hosted.md)

完整依赖图、工程锁定版本和源码副本边界由[架构文档中心](https://github.com/gonglei007/GGFramework-Docs#模块关系)统一维护。 [框架迭代计划与当前任务](https://github.com/gonglei007/GGFramework-Docs/blob/main/roadmap/project-milestone-backlog.md)

## 快速开始

在准备存放代码的目录运行：

```powershell
git clone https://github.com/gonglei007/GGFramework-GGUI.git
# 在 Unity Hub 中打开 GGFramework-GGUI/GGUI
```

用 Unity **6000.7.0f1** 打开 `GGUI` 工程，默认维护分支为 **main**。按宿主已有的 UI 和资源体系选择：

```mermaid
flowchart TD
    Backend{"项目使用哪套 UI？"}
    Backend -->|NGUI| Ngui["NGUI + UISystem"]
    Backend -->|UGUI| Owner{"谁管理页面栈和分层？"}
    Owner -->|由 UISystem 管理| Ugui["独立 UGUI 包 · UISystem 页面栈"]
    Owner -->|由宿主管理| Hosted["独立 UGUI 包 · UIHost 窗口租约"]
```

| 接入方式 | 适用场景 | 第一步与预期结果 |
| --- | --- | --- |
| NGUI + `UISystem` | 已有 NGUI、资源加载和页面栈 | 按[接入指南](documents/quickstart.md)准备 `UIRoot` 与框架 UI，播放 [NGUI 场景](GGUI/Assets/Demo/Demo.unity)观察页面与窗口。 |
| UGUI + `UISystem` | 使用 Canvas，希望由 `UISystem` 管理页面栈和分层 | [安装已发布 UGUI 包](Packaging/README-hosted.md#install)，也可播放 [UGUI 场景](GGUI/Assets/Demo/UguiDemo.unity)，体验三层页面导航、不同过渡和模态焦点。[接入步骤](docs/ui-layer-management.md#ugui-体验与接入) |
| Hosted `UIHost` | Canvas、层级与窗口实例由项目创建，希望托管窗口替换、释放和焦点 | [安装已发布 UGUI 包](Packaging/README-hosted.md#install)并注册已有层，打开窗口，再关闭租约，观察窗口实例被释放。 |

### UGUI Sample 截图

首页、飞行日志、装备窗口和确认弹窗截自 GGUI `main` 的 Windows x64 Player（`a23574d`），展示 Flight Control 的主题与装饰插画。进度条沿用 `a283063` 的 Player 截图。

![Flight Control 首页，右侧遥测面板展示轨道测绘卫星](docs/images/ggui-flight-control.png)

![飞行日志，右侧信号历史面板展示遥测波形](docs/images/ggui-flight-log.png)

![装备窗口，展示测绘装备箱和 Close 按钮](docs/images/ggui-equipment-window.png)

![确认弹窗，展示通信信标插画与 Send 和 Hold 按钮](docs/images/ggui-confirmation.png)

![加载界面，展示九宫格进度条的轨道和填充](docs/images/ggui-loading-progress.png)

以下短录屏来自 Unity `6000.7.0f1` 的 Windows x64 Player，使用 GGUI `main` 上缓动改动的源码 `9991382`。[动效验收](docs/ui-layer-management.md#回归验证)

![页面在滑动和淡入淡出模式下进入与退出](docs/images/ggui-page-transitions.gif)

![确认弹窗入场时淡入并缩放至正常大小](docs/images/ggui-dialog-entrance.gif)

## 简介

GGUI 是一个面向游戏客户端的 UI 框架。它把控件能力抽象为 **UI 接口层**（`Abstraction/`：`IUIImplementation` / `IUIButton` / `IUIText` / `IUITweener` / `IUIProgressBar` / `IUILayoutGroup`），底层实现可插拔——当前**默认提供 NGUI 实现**（`Implementation/NGUI/`），并预置 **UGUI/TMP 实现**（`Implementation/UGUI/`），并以 `Hosting/UIHost` 托管已有层级中的窗口。它提供分层的 UI 管理、栈式页面导航、通用窗口/对话框/加载组件，以及丰富的控件扩展库，帮助团队快速、稳定地搭建游戏界面层，并可与 GGResource（资源）、GGNetwork（网络）等 GG 框架模块组合使用。

### 架构示意

```mermaid
flowchart TB
    subgraph UIRoot
        L1[Page 层<br/>全屏页面栈 Present / Dismiss]
        L2[Window 层<br/>弹出窗口, 支持附属/全局]
        L3[Loading 层<br/>加载页 + 进度 + 特效]
        L4[Dialog 层<br/>模态对话框 Yes/No/Cancel]
        L5[Waiting 层<br/>等待遮罩]
        L6[FX / Message 层]
    end
    UISystem[UISystem 单例<br/>分层管理 + 页面栈 + 生命周期] --> UIRoot
    UISystem --> Impl[IUIImplementation<br/>UI 实现层 · NGUI 默认 / UGUI 托管]
    UISystem --> Text[TextAdaptor<br/>本地化适配]
    UIBase[UIBase 基类<br/>OnLoad/OnPreShow/OnShowed/OnPreHide] --> UISystem
    UIPage & UIWindow & UIDialog & UILoading & UIWaiting --> UIBase
```

> **8 层 UI**：Root / Page / Window / UIFX / Loading / Dialog / Message / Waiting，按此顺序从后向前显示；`UIBase` 统一生命周期，`ResourceSystem` 异步加载页面 Prefab。NGUI 会统一排序各层的实际 Panel，页面切换会清理页面所属的窗口和对话框。详见 [Layer 管理与导航规则](docs/ui-layer-management.md)。

### UI 接口层类图

`UISystem` 通过 `IUIImplementation` 创建层级和查找控件，`UIBase` 通过 `IUITweener` 播放显隐动画。页面和窗口 API 可在两套后端中复用，场景根节点、控件预制体和动画资源需为所选后端配置。

```mermaid
classDiagram
    class UISystem {
        <<Singleton>>
        +IUIImplementation Implementation
        +SetImplementation(impl)
        +PresentPage(name)
        +DismissPage(name)
        +ShowWindow(name)
        +PopDialog(title, msg, options)
    }
    class UIBase {
        <<MonoBehaviour>>
        +Show()
        +Hide()
        +OnLoad()
        +OnPreShow()
        +OnShowed()
        +OnPreHide()
    }
    class IUIImplementation {
        <<interface>>
        +string Name
        +Init(uiRoot, animRoot)
        +CreateLayerGroup(layer, depth, parent) GameObject
        +CreateTweener(target, anim) IUITweener
        +FindText(root, path) IUIText
        +FindButton(root, path) IUIButton
        +FindProgressBar(root, path) IUIProgressBar
        +FindLayoutGroup(root, path) IUILayoutGroup
        +AddClickHandler(target, handler)
    }
    class IUIButton {
        <<interface>>
        +GameObject gameObject
        +SetActive(active)
        +AddClickListener(handler)
        +RemoveClickListener(handler)
    }
    class IUIText {
        <<interface>>
        +string text
        +GameObject gameObject
    }
    class IUITweener {
        <<interface>>
        +Play(forward)
    }
    class IUIProgressBar {
        <<interface>>
        +float value
        +GameObject gameObject
    }
    class IUILayoutGroup {
        <<interface>>
        +float cellWidth
        +Reposition()
        +GameObject gameObject
    }

    UISystem o-- IUIImplementation : Implementation
    UISystem ..> UIBase : 管理页面栈/窗口/对话框
    UIBase ..> IUITweener : 持有显隐动画

    UIBase <|-- UIPage
    UIBase <|-- UIWindow
    UIBase <|-- UIDialog
    UIBase <|-- UILoading
    UIBase <|-- UIWaiting

    IUIImplementation ..> IUITweener : 创建
    IUIImplementation ..> IUIText : 查找/包装
    IUIImplementation ..> IUIButton : 查找
    IUIImplementation ..> IUIProgressBar : 查找/包装
    IUIImplementation ..> IUILayoutGroup : 查找

    IUIImplementation <|.. NGUIImplementation : 默认实现
    IUIButton <|.. NGUIButton
    IUIText <|.. NGUIText
    IUITweener <|.. NGUITweener
    IUIProgressBar <|.. NGUIProgressBar
    IUILayoutGroup <|.. NGUIGrid

    IUIImplementation <|.. UGUIImplementation : UGUI/TMP 实现
    IUIButton <|.. UGUIButton
    IUIText <|.. UGUIText
    IUITweener <|.. UGUITweener
    IUIProgressBar <|.. UGUIProgressBar
    IUILayoutGroup <|.. UGUILayoutGroup
```

> 图以 **mermaid** 内嵌维护（GitHub 原生渲染，改图即改文本）。图表格式约定见 GGFramework-Docs `architecture/architecture-diagram.md` §5。

## 功能与特性

**分层 UI 管理**

- 内置 **8 层 UI**（Page / Window / FX / Loading / Dialog / Message / Waiting），每层独立排序深度，运行时在 UIRoot 下自动按层建组并挂载 `UIPanel`
- 通过 `UILayer` 枚举 + `UIPanel.depth` / `sortingOrder` 控制界面层级

**栈式页面导航**

- 全屏页面堆栈管理：支持 `PresentPage`（入栈显示）/ `DismissPage`（出栈）/ 弹出到指定页 / 清空
- 页面切换时自动隐藏当前页、回收附属窗口与对话框

**窗口与通用组件**

- **窗口系统**：支持全局窗口与页面附属窗口，页面切换自动回收
- **模态对话框**：可配置 Yes / No / Cancel 按钮位掩码、遮罩点击、按钮自动布局
- **加载页**：进度条、提示文本定时轮播、进场 / 退场 / 完整转场特效
- **等待 UI**：短时延迟遮罩（默认 2 秒）

**UI 生命周期与动画**

- 生命周期钩子：`OnLoad` / `OnPreShow` / `OnShowed` / `OnPreHide`，支持注入式显隐动画与特效
- 基于 NGUI `UITweener` 的动画工厂：按名复用 / 拷贝补间动画组件到任意 UI

**资源异步联动**

- 基于 Loxodon AssetBundle 的 `ResourceSystem`：异步加载页面，资源就绪后自动执行待加载动作（如 `PresentPage`）
- 支持下载优先级调整与编辑器模拟模式（不打 Bundle 即可调试）

**控件扩展库（NGUIExtend）**

- 窗口 Show / Close 动画（淡入淡出 / 缩放 / 飞入飞出）、抖动 / 旋转 / 闪烁 / 缩放特效
- 按钮多状态贴图、置灰 Sprite、焦点导航（键盘 / 手柄）、表情图集管理、渲染队列控制

**本地化与工具**

- `TextAdaptor` 解耦文本系统，`UILabelLocalization` 组件按 key 绑定本地化文本
- 组件跨对象复制、路径自动绑定、Unity 诊断日志和协程工具

## 工程内容

<table>
    <tr><th>目录</th><th>内容</th><th>说明</th></tr>
    <tr>
        <td>GGUI/Assets/Scripts/GGUI</td>
        <td>框架代码</td>
        <td>可以直接复制到目标工程中使用（需另加 GGFramework.Core UPM 依赖，见「依赖」）。</td>
    </tr>
    <tr>
        <td>GGUI/Assets/Demo</td>
        <td>演示工程</td>
        <td>可以作为框架使用的参考。</td>
    </tr>
</table>

## 依赖

* **GGFramework.Core** — `Singleton` / `CoroutineUtil` 等基础类的单一源，经 UPM git URL 引用（`#v0.4.0-preview.3`）；UI 与资源诊断使用 Unity 日志
* **NGUI** — 默认 UI 底层实现依赖的控件系统（位于 `Assets/LocalPackages`）；经 `Abstraction/` 接口层解耦，可替换为 UGUI 等实现
* **Loxodon Framework** — AssetBundle 资源加载底层（位于 `Assets/LocalPackages`）
* **SimpleJson** — 轻量 JSON 序列化辅助

## 核心类速览

| 类 | 说明 |
| --- | ---- |
| `UISystem` | 核心总控（单例）：分层管理、页面栈、窗口/对话框/加载/等待管理 |
| `UIBase` | 所有 UI 基类，提供生命周期钩子与显隐动画流程 |
| `UIPage` / `UIWindow` / `UIDialog` / `UILoading` / `UIWaiting` | 开箱即用的派生 UI 类型 |
| `IUIImplementation`（`Abstraction/`） | UI 后端接口，由 `NGUIImplementation`（默认）和 `UGUIImplementation` 实现 |
| `IUIButton` / `IUIText` / `IUITweener` / `IUIProgressBar` / `IUILayoutGroup`（`Abstraction/`） | 引擎无关控件接口，提供 NGUI 和 UGUI 两套实现 |

## 文档

* [如何快速接入?](documents/quickstart.md)
* [技术手册](documents/manual.md)

## 进群沟通

| | | |
| --- | -------- | -------- |
| QQ群: | 242500383 | [![GLTOP游戏研发与技术1群](https://pub.idqqimg.com/wpa/images/group.png)](https://qm.qq.com/cgi-bin/qm/qr?k=fy4Z65nE-5Jd1ay8FkJpDc9iPJyW3d38&jump_from=webapi) |

## 更多资料

* [游戏开发图谱](https://github.com/gonglei007/GameDevMind)
  * [UI界面](https://github.com/gonglei007/GameDevMind/blob/main/mds/1.2.2.%E7%95%8C%E9%9D%A2%E4%B8%8EUI.md)

## 自动化 Unity 回归与 CI

本仓契约：[ci/unity-regression.json](ci/unity-regression.json)。现有 EditMode 至少 11 项；不将资源模型测试外推为完整 NGUI/UGUI 或页面栈集成验收。

- 从已审查的 Demo 仓库根目录，按[一次性 Windows runner 使用说明](https://github.com/gonglei007/GGFramework-Demo/blob/main/tools/ci/README.md#ci-触发与-runner-启动)运行 [Start-OneShotRunner.ps1](https://github.com/gonglei007/GGFramework-Demo/blob/main/tools/ci/Start-OneShotRunner.ps1)。先用 `-ShowPaths` 预览 SSD 工作目录和 UPM 缓存，再指定 `-Repository gonglei007/GGFramework-GGUI` 和 `-Commit`（本次运行在目标仓库的完整提交 SHA）。每轮结束后自动注销 runner，不安装服务或上传 Unity 许可证。
- **CI 执行器**固定使用 [Demo `285e4c5`](https://github.com/gonglei007/GGFramework-Demo/tree/285e4c50eb0d8df8690527396999ea7cc7ee8d45/tools/ci)。[本地复现与报告说明](https://github.com/gonglei007/GGFramework-Demo/blob/285e4c50eb0d8df8690527396999ea7cc7ee8d45/tools/ci/README.md)与该版本对应。契约检查通过后，仍需核对目标提交的 Unity 作业及报告。

<a name="hosted-ugui-本地候选"></a>

## 发布的 UGUI 包与本地导出

在 Unity 打开 [UGUI Demo](GGUI/Assets/Demo/UguiDemo.unity) 并进入 Play Mode。Flight control 示例提供三层页面、页面所属窗口，以及加载与等待遮罩。点击 **Motion: Slide** 可比较滑动、淡入淡出和即时页面切换。点击 **Open dialog** 或 **Open info dialog** 可看到遮罩淡入和对话框缩放弹出。接入步骤见 [Layer 管理与导航规则](docs/ui-layer-management.md#ugui-体验与接入)。

首页、任务详情、飞行日志、装备窗口和对话框共用一张透明图集，内含轨道卫星、遥测信号、装备箱和信标四个 Sprite。可在 Unity 的 Sprite Editor 查看切片边界。 [Flight Control 图集](GGUI/Assets/Demo/Art/FlightControlAtlas.png)

**Flight Control UI 主题**提供面板、弹窗、按钮的普通／高亮／按下／禁用状态、进度条轨道和填充，以及关闭图标。边框与底板使用九宫格切片。复用时可在 Unity 的 Sprite Editor 查看 Border，将对应 Sprite 赋给 UGUI Image 并设置为 **Sliced**；按钮状态在 Button 的 **Sprite Swap** 中配置。 [UI 主题图集](GGUI/Assets/Demo/Art/FlightControlThemeAtlas.png)

[托管包说明](Packaging/README-hosted.md)描述窗口租约、当前实例、关闭与重入、焦点、控件适配及明确未导出的旧接口。`Packaging/export-hosted.mjs <新输出目录>` 从规范源码导出固定 tarball 和逐文件来源清单，不复制另一份维护正文。预览版 `ugui-v0.1.0-preview.5` 已提供 Git 安装入口。弹窗展示失败时按取消处理，回调只完成一次。Demo 的主大厅与独立场景均使用包内页面栈。可按 [Demo UGUI 指南](https://github.com/gonglei007/GGFramework-Demo/blob/main/documents/ugui-showcase.md)体验页面导航、页面所属窗口自动关闭、模态框及加载和等待叠层。切页后的异步回调隔离见[代次令牌示例](https://github.com/gonglei007/GGFramework-Demo/blob/main/documents/page-generation-showcase.md)。
