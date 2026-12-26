using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//using LuaInterface;

namespace GGFramework.GGUI
{
    /**
     * UI系统。分层管理，不同层的内容有不同的表现和从属关系。
     * TODO: GL - 预定义各个层次的数值。
     * TODO: GL - 各层次挂在不同的gameobject上面（pages, windows, dialogs...）
     * 游戏进入一个状态后，先加载一个初始化的Page。然后后台根据配置，自动加载其它Page。
     */
#if GGUI_UGUI_PACKAGE
    public class UISystem : MonoBehaviour
#else
    public class UISystem : Singleton<UISystem>
#endif
    {
        public enum UILayer
        {
            Root = 0,
            Page,
            Window,
            UIFX,
            Loading,
            Dialog,
            Message,
            Waiting,
            Count,
        };

#if !GGUI_UGUI_PACKAGE
        // UI 实现层。核心逻辑通过它调用具体引擎（NGUI/UGUI），实现解耦与运行期切换。
        private static IUIImplementation sImplementation;
        private readonly HashSet<IDisposable> pendingPrefabs = new HashSet<IDisposable>();
        private int prefabSourceGeneration;
        private IUIPrefabSource prefabSource = new LegacyUIPrefabSource();
        private Action<Action<Exception>> preloadFramework = LegacyUIPrefabSource.PreloadFramework;
        private Action<string> prioritizePrefab = LegacyUIPrefabSource.Prioritize;

        public void ConfigurePrefabSource(IUIPrefabSource source,
            Action<Action<Exception>> preload = null, Action<string> prioritize = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            CancelPendingPrefabs();
            uiActionTable.Clear();
            prefabSource = source;
            preloadFramework = preload;
            prioritizePrefab = prioritize;
        }

        private void CancelPendingPrefabs()
        {
            prefabSourceGeneration++;
            foreach (var request in pendingPrefabs) request.Dispose();
            pendingPrefabs.Clear();
        }

        private void AwaitPrefab(string name, Action<UIPrefabLease> ready)
        {
            IDisposable request = null;
            bool delivered = false;
            int generation = prefabSourceGeneration;
            request = prefabSource.WhenAvailable(name, lease =>
            {
                if (delivered || !this || generation != prefabSourceGeneration)
                {
                    lease?.Dispose();
                    return;
                }
                delivered = true;
                if (request != null)
                {
                    pendingPrefabs.Remove(request);
                    request.Dispose();
                }
                ready(lease);
            });
            if (request != null)
            {
                if (delivered || generation != prefabSourceGeneration) request.Dispose();
                else pendingPrefabs.Add(request);
            }
        }

        private T CreateFromPrefab<T>(UILayer layer, string name, UIPrefabLease lease) where T : UIBase
        {
            if (lease == null) return null;
            try
            {
                if (!lease.Prefab || !lease.Prefab.GetComponent<T>())
                    throw new ArgumentException("Prefab does not contain the expected UI component: " + name);
                var view = (T)Create(layer, name, lease.Prefab);
                view.OwnPrefab(lease);
                return view;
            }
            catch
            {
                lease.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 在 UISystem 实例创建（Awake）之前调用，用于注入 UI 实现（例如切换到 UGUI）。
        /// 一旦实例初始化后不再中途切换，避免运行期控件类型错乱。
        /// </summary>
        public static void SetImplementation(IUIImplementation implementation)
        {
            sImplementation = implementation;
        }

#endif
        public GameObject uiAnimationRoot = null;
        //public GameObject popTweener;

        private static readonly Dictionary<UILayer, int> UILayerDepth = new Dictionary<UILayer, int>{
        { UILayer.Root, 1},
        { UILayer.Page, 100},
        { UILayer.Window, 200},
        { UILayer.UIFX, 300},
        { UILayer.Loading, 400},
        { UILayer.Dialog, 500},
        { UILayer.Message, 600},
        { UILayer.Waiting, 700},
    };

        private Dictionary<UILayer, Dictionary<string, UIBase>> mUITable = new Dictionary<UILayer, Dictionary<string, UIBase>>((int)UILayer.Count); // 存储所有的UI对象。

        private UIBase mRoot = null;// new UIBase();        // UI的根
        private GameObject layerRoot;
        private GameObject inactiveStaging;
                                    //private Dictionary<string, UIPage> mPages = new Dictionary<string, UIPage>(10);         // 记录系统中的所有Page
        private Stack<UIPage> mPageStack = new Stack<UIPage>(10);                               // 记录当前的页面堆栈。
        private Dictionary<string, UIWindow> mWindows = new Dictionary<string, UIWindow>();     // 记录打开的Window。
        private UIDialog mDialog = null;
        private UILoading mLoading = null;
        private UIWaiting mWaiting = null;
#if !GGUI_UGUI_PACKAGE
        private Dictionary<string, Action> uiActionTable = new Dictionary<string, Action>();    // ui异步操作表。

#endif
        private TextAdaptor textAdaptor = new TextAdaptor();
        public TextAdaptor TextAdaptor
        {
            get
            {
                return textAdaptor;
            }
        }

        /// <summary>
        /// 当前生效的 UI 实现层。
        /// </summary>
        public IUIImplementation Implementation { get; private set; }

#if !GGUI_UGUI_PACKAGE
        /// <summary>
        /// 实例级注入 UI 实现（仅在 Awake 之前、Implementation 尚未初始化时生效）。
        /// </summary>
        public void Init(IUIImplementation implementation)
        {
            if (implementation != null && Implementation == null)
            {
                Implementation = implementation;
            }
        }

        protected UISystem()
        {
        }

        private void Awake()
        {
            // 未注入实现时默认使用 NGUI，保证既有行为不回归。
            if (Implementation == null)
            {
                Implementation = sImplementation ?? new NGUI.NGUIImplementation();
            }

            GameObject root = new GameObject();
            mRoot = root.AddComponent<UIBase>();
            root.name = "uiRoot";
            layerRoot = GameObject.FindWithTag("UIRoot");
            if (!layerRoot) throw new InvalidOperationException("没有找到Tag为UIRoot的对象！");
            InitializeLayers();
            //TODO: GL - 构建存储UI对象的分组GameObject
        }

        private void OnDestroy()
        {
            CancelPendingPrefabs();
            uiActionTable.Clear();
        }

        // Start is called before the first frame update
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {

        }

        private void CompletePendingPresentation(string name)
        {
            if (!uiActionTable.TryGetValue(name, out var present)) return;
            uiActionTable.Remove(name);
            present();
        }

#endif
#if GGUI_UGUI_PACKAGE
        public Func<string, GameObject> ResolveLoadingEffect { get; set; }

        // Configure the instance before activating its host GameObject.
        public void Init(IUIImplementation implementation, GameObject root)
        {
            Implementation = implementation ?? throw new ArgumentNullException(nameof(implementation));
            layerRoot = root ? root : throw new ArgumentNullException(nameof(root));
        }

        private void Awake()
        {
            if (Implementation == null || !layerRoot)
                throw new InvalidOperationException("Configure UISystem before activating its host.");
            var root = new GameObject("uiRoot");
            root.transform.SetParent(transform, false);
            mRoot = root.AddComponent<UIBase>();
            InitializeLayers();
        }

        private void OnDestroy() => (Implementation as IDisposable)?.Dispose();
#endif

        private void InitializeLayers()
        {
            Implementation.Init(layerRoot, uiAnimationRoot);
            for (int i = (int)UILayer.Root; i < (int)UILayer.Count; ++i)
            {
                var layer = (UILayer)i;
                mUITable[layer] = new Dictionary<string, UIBase>();
                GetCreateGroup(layer);
            }
            mUITable[UILayer.Root]["Root"] = mRoot;
        }

        /**
         * 获取分层组。如果不存在，则创建。
         */
        private GameObject GetCreateGroup(UILayer layer)
        {
            GameObject uiRoot = layerRoot;
            if (uiRoot == null)
            {
                throw new Exception("没有找到Tag为UIRoot的对象！");
                return null;
            }
            string layerName = layer.ToString();
            Transform transform = uiRoot.transform.Find(layerName);
            int depth = UILayerDepth.ContainsKey(layer) ? UILayerDepth[layer] : 0;
            if (transform != null)
            {
                (Implementation as IUILayerOrdering)?.RefreshLayerGroup(transform.gameObject, depth);
                return transform.gameObject;
            }
            return Implementation.CreateLayerGroup(layerName, depth, uiRoot.transform);
        }

        /// <summary>Refresh backend ordering after adding or moving panels inside a managed layer.</summary>
        public void RefreshLayerOrder(UILayer layer)
        {
            GetCreateGroup(layer);
        }

        public void SetUIBase(UISystem.UILayer layer, string name, UIBase uiBase)
        {
            if (!mUITable.ContainsKey(layer))
            {
                throw new Exception("UISystem尚未初始化-" + layer.ToString());
                return;
            }
            if (mUITable[layer].ContainsKey(name))
            {
                throw new Exception(string.Format("{0}资源被重复加载！-{1}", layer.ToString(), name));
                return;
            }
            mUITable[layer][name] = uiBase;
        }

        public UIBase GetUIBase(UISystem.UILayer layer, string name)
        {
            if (!mUITable.ContainsKey(layer))
            {
                //throw new Exception("UISystem尚未初始化-"+layer.ToString());
                Debug.LogWarning("UISystem尚未初始化-" + layer.ToString());
                return null;
            }
            if (!mUITable[layer].ContainsKey(name))
            {
                //throw new Exception(string.Format("没有找到此UI-{0} | {1}", layer.ToString(), name));
                Debug.LogWarningFormat("没有找到此UI-{0} | {1}。请确认好此UI是没有参与加载还是尚未完成加载！", layer.ToString(), name);
                return null;
            }
            return mUITable[layer][name];
        }

        public void RemoveUIBase(UISystem.UILayer layer, string name)
        {
            if (!mUITable.ContainsKey(layer))
            {
                return;
            }
            if (!mUITable[layer].ContainsKey(name))
            {
                return;
            }
            mUITable[layer].Remove(name);
        }

        public UIPage GetPage(string name)
        {
            return GetUIBase(UILayer.Page, name) as UIPage;
        }

        public UIWindow GetWindow(string name)
        {
            return GetUIBase(UILayer.Window, name) as UIWindow;
        }

        /**
         * 获取当前（栈顶的）页面。
         */
        public UIPage GetCurrentPage()
        {
            if (mPageStack.Count == 0)
            {
                return null;
            }
            UIPage currentPage = mPageStack.Peek();
            return currentPage;
        }

#if !GGUI_UGUI_PACKAGE
        public bool LoadFrameworkUIs(Action<Exception> callback)
        {
            if (preloadFramework == null) callback?.Invoke(null);
            else preloadFramework(callback);

            return true;
        }

        public bool CreateFrameworkUIs()
        {
            Debug.Log("Create Framework UIs");
            CreateDialog("UIDialog");
            CreateLoading("UILoading");
            CreateWaiting("UIWaiting");
            return true;
        }

#endif
        /// <summary>Register the framework overlays from prefabs supplied by the caller.</summary>
        public void CreateFrameworkUIs(UIDialog dialog, UILoading loading, UIWaiting waiting)
        {
            if (!dialog) throw new ArgumentNullException(nameof(dialog));
            if (!loading) throw new ArgumentNullException(nameof(loading));
            if (!waiting || !waiting.view) throw new ArgumentException("Waiting requires a view.", nameof(waiting));
            if (mDialog || mLoading || mWaiting) throw new InvalidOperationException("Framework overlays already exist.");
            if (mUITable[UILayer.Dialog].ContainsKey("UIDialog") || mUITable[UILayer.Loading].ContainsKey("UILoading") ||
                mUITable[UILayer.Waiting].ContainsKey("UIWaiting"))
                throw new InvalidOperationException("A framework overlay name is already registered.");
            try
            {
                mDialog = (UIDialog)Create(UILayer.Dialog, "UIDialog", dialog.gameObject);
                mLoading = (UILoading)Create(UILayer.Loading, "UILoading", loading.gameObject);
                mWaiting = (UIWaiting)Create(UILayer.Waiting, "UIWaiting", waiting.gameObject);
                mDialog.LoadOnce();
                mLoading.LoadOnce();
                mWaiting.LoadOnce();
                SetUIBase(UILayer.Dialog, "UIDialog", mDialog);
                SetUIBase(UILayer.Loading, "UILoading", mLoading);
                SetUIBase(UILayer.Waiting, "UIWaiting", mWaiting);
            }
            catch
            {
                DestroyFrameworkUIs();
                throw;
            }
        }

        public void DestroyFrameworkUIs()
        {
            DestroyDialog("UIDialog");
            DestroyLoading("UILoading");
            DestroyWaiting("UIWaiting");
        }

#if !GGUI_UGUI_PACKAGE
        /**
         * （通过加载的Object）创建通用UI。供整个游戏使用。
         */
        public UIBase CreateCommonUI(UILayer layer, string name)
        {
            var lease = prefabSource.Acquire(name);
            if (lease == null) throw new InvalidOperationException("UI prefab is unavailable: " + name);
            return CreateFromPrefab<UIBase>(layer, name, lease);
        }

#endif
        public UIBase Create(UILayer layer, string name, UnityEngine.Object uiObject)
        {
            if (uiObject == null)
            {
                throw new Exception("prefab不能为null！" + name);
                return null;
            }
            GameObject uiRoot = GetCreateGroup(layer);
            if (!(uiObject is GameObject prefab) || !prefab.GetComponent<UIBase>())
                throw new ArgumentException("需要挂载UI脚本，例如：UIPage, UIWindow！-" + name, nameof(uiObject));
            bool preserveRect = Implementation is UGUI.UGUIImplementation;
            GameObject uiObjectInstance;
            if (preserveRect)
            {
                // Bind before Awake and preserve the prefab RectTransform's local layout.
                if (!inactiveStaging)
                {
                    inactiveStaging = new GameObject("GGUI prefab staging");
                    inactiveStaging.SetActive(false);
                    inactiveStaging.transform.SetParent(transform, false);
                }
                uiObjectInstance = Instantiate(prefab, inactiveStaging.transform, false);
            }
            else
            {
                uiObjectInstance = Instantiate(prefab);
            }
            UIBase baseUI = uiObjectInstance.GetComponent<UIBase>();
            baseUI.Name = name;
            baseUI.BindImplementation(Implementation);
            if (baseUI is UILoading loading)
            {
#if GGUI_UGUI_PACKAGE
                loading.Text = TextAdaptor;
                loading.ResolveEffect = ResolveLoadingEffect;
#else
                loading.ResolveEffect = name => prefabSource.FindEffect(name);
#endif
            }
            uiObjectInstance.layer = LayerMask.NameToLayer("UI");
            if (preserveRect)
            {
                uiObjectInstance.SetActive(false);
                uiObjectInstance.transform.SetParent(uiRoot.transform, false);
            }
            else
            {
                uiObjectInstance.transform.SetParent(uiRoot.transform);
                uiObjectInstance.transform.localPosition = Vector3.zero;
                uiObjectInstance.transform.localScale = Vector3.one;
                uiObjectInstance.SetActive(false);
            }
            try
            {
                (Implementation as IUILayerOrdering)?.RefreshLayerGroup(uiRoot, UILayerDepth[layer]);
            }
            catch
            {
                uiObjectInstance.transform.SetParent(inactiveStaging ? inactiveStaging.transform : null, false);
                Destroy(uiObjectInstance);
                throw;
            }

            //baseUI.Path = path;
            //if (popTweener != null && baseUI.tweenObject != null)
            //{
            //    UITweener[] tweeners = popTweener.GetComponentsInChildren<UITweener>(true);
            //    ComponentUtil.CopyComponent<UITweener>(tweeners, baseUI.tweenObject);
            //}
            return baseUI;
        }

#if !GGUI_UGUI_PACKAGE
        public UIDialog CreateDialog(string name)
        {
            UIBase uiBase = GetUIBase(UILayer.Dialog, name);
            if (uiBase != null)
            {
                Debug.LogWarningFormat("Dialog {0} already exist!", name);
                return uiBase as UIDialog;
            }
            UIDialog dialog = CreateCommonUI(UILayer.Dialog, name) as UIDialog;
            this.mDialog = dialog;
            SetUIBase(UILayer.Dialog, name, dialog as UIBase);
            this.mDialog.OnLoad();
            return dialog;
        }

#endif
        public void DestroyDialog(string name)
        {
            RemoveUIBase(UILayer.Dialog, name);
            if (this.mDialog != null)
            {
                Destroy(this.mDialog.gameObject);
                //this.mDialog.transform.parent = null;
                this.mDialog = null;
            }
        }

#if !GGUI_UGUI_PACKAGE
        public UILoading CreateLoading(string name)
        {
            UIBase uiBase = GetUIBase(UILayer.Loading, name);
            if (uiBase != null)
            {
                Debug.LogWarningFormat("Loading {0} already exist!", name);
                return uiBase as UILoading;
            }
            UILoading loading = CreateCommonUI(UILayer.Loading, name) as UILoading;
            this.mLoading = loading;
            SetUIBase(UILayer.Loading, name, loading as UIBase);
            this.mLoading.OnLoad();
            return loading;
        }

#endif
        public void DestroyLoading(string name)
        {
            RemoveUIBase(UILayer.Loading, name);
            if (this.mLoading != null)
            {
                Destroy(this.mLoading.gameObject);
                //this.mLoading.transform.parent = null;
                this.mLoading = null;
            }
        }

#if !GGUI_UGUI_PACKAGE
        public UIWaiting CreateWaiting(string name)
        {
            UIBase uiBase = GetUIBase(UILayer.Waiting, name);
            if (uiBase != null)
            {
                Debug.LogWarningFormat("Waiting {0} already exist!", name);
                return uiBase as UIWaiting;
            }
            UIWaiting waiting = CreateCommonUI(UILayer.Waiting, name) as UIWaiting;
            this.mWaiting = waiting;
            SetUIBase(UILayer.Waiting, name, waiting as UIBase);
            this.mWaiting.OnLoad();
            return waiting;
        }

#endif
        public void DestroyWaiting(string name)
        {
            RemoveUIBase(UILayer.Waiting, name);
            if (this.mWaiting != null)
            {
                Destroy(this.mWaiting.gameObject);
                //this.mLoading.transform.parent = null;
                this.mWaiting = null;
            }
        }

#if !GGUI_UGUI_PACKAGE
        public void CreatePage(string name, Action<UIPage, bool> callback)
        {
            UIPage page = null;
            try
            {
                UIBase uiBase = GetUIBase(UILayer.Page, name);
                if (uiBase != null)
                {
                    Debug.LogWarningFormat("Page {0} already exist!", name);
                    if (callback != null)
                    {
                        callback(uiBase as UIPage, true);
                    }
                    return;
                }
                AwaitPrefab(name, lease =>
                {
                    if (lease == null) { callback?.Invoke(null, false); return; }
                    if (mUITable[UILayer.Page].TryGetValue(name, out var existing))
                    {
                        lease.Dispose();
                        callback?.Invoke((UIPage)existing, true);
                        return;
                    }
                    page = CreateFromPrefab<UIPage>(UILayer.Page, name, lease);
                    page.Parent = mRoot;
                    SetUIBase(UILayer.Page, name, page);
                    foreach (var component in lease.Components)
                        page.SetComponent(component.Key, component.Value);

                    page.OnLoad();
                    callback?.Invoke(page, false);
                    CompletePendingPresentation(name);
                });
            }
            catch (Exception e)
            {
                Debug.LogError("CreatePage failed!-" + e.ToString());
                throw e;
            }
            //return page;
        }

        //public void CreatePageX(string name, LuaFunction callback)
        //{
        //    CreatePage(name, (UIPage page, bool exist) => {
        //        if (callback != null)
        //        {
        //            callback.Call(page, exist);
        //        }
        //    });
        //}

        public void CreateWindow(string name, Action<UIWindow, bool> callback)
        {
            try
            {
                UIBase uiBase = GetUIBase(UILayer.Window, name);
                if (uiBase != null)
                {
                    Debug.LogWarningFormat("Window {0} already exist!", name);
                    if (callback != null)
                    {
                        callback(uiBase as UIWindow, true);
                    }
                    return;
                }
                AwaitPrefab(name, lease =>
                {
                    if (lease == null) { callback?.Invoke(null, false); return; }
                    if (mUITable[UILayer.Window].TryGetValue(name, out var existing))
                    {
                        lease.Dispose();
                        callback?.Invoke((UIWindow)existing, true);
                        return;
                    }
                    var window = CreateFromPrefab<UIWindow>(UILayer.Window, name, lease);
                    SetUIBase(UILayer.Window, name, window);
                    window.OnLoad();
                    callback?.Invoke(window, false);
                });
            }
            catch (Exception e)
            {
                Debug.LogError("CreateWindow failed!-" + e.ToString());
                throw e;
            }
            //return window;
        }

        //public void CreateWindowX(string name, LuaFunction callback)
        //{
        //    CreateWindow(name, (UIWindow window, bool exist) => {
        //        if (callback != null)
        //        {
        //            callback.Call(window, exist);
        //        }
        //    });
        //}

#endif
        /**
         * 显示指定页面
         */
        public bool PresentPage(string name, bool hideCurrentPage = true, Action onShow = null)
        {
            Debug.Log("CS PresentPage->" + name);
            Action doPresent = () => {
                UIPage newPage = GetPage(name);
                if (newPage == null) return;
                UIPage currentPage = mPageStack.Count > 0 ? mPageStack.Peek() : null;
                if (currentPage == newPage)
                {
                    // Repeated navigation (including double clicks) must not hide or push itself.
                    onShow?.Invoke();
                    return;
                }
                if (mPageStack.Contains(newPage))
                {
                    // A page has one instance: navigating back to it unwinds instead of duplicating it.
                    DismissPage(name, false);
                    onShow?.Invoke();
                    return;
                }
                mPageStack.Push(newPage);
                newPage.Show();
                if (hideCurrentPage && currentPage != null)
                {
                    HidePage(currentPage);
                }
                if (onShow != null)
                {
                    onShow();
                }
            };
            if (GetUIBase(UILayer.Page, name) == null)
            {
#if !GGUI_UGUI_PACKAGE
                if (!uiActionTable.ContainsKey(name))
                {
                    uiActionTable[name] = doPresent;
                }
                prioritizePrefab?.Invoke(name);
#endif
                return false;
            }
            doPresent();
            //newPage.gameObject.SetActive(true);
            return true;
        }

        //public bool PresentPageX(string name, bool hideCurrentPage = true, LuaFunction onShow = null)
        //{
        //    return PresentPage(name, hideCurrentPage, () =>
        //    {
        //        if (onShow != null)
        //        {
        //            onShow.Call();
        //        }
        //    });
        //}

        private void HidePage(UIPage page)
        {
            if (page != null)
            {
                // 如果当前对话框的父是此Page，则隐藏对话框。
                //TODO: GL - 如果对话框是必须要响应的，则要阻止页面弹出。对话框也要做一下遮挡。
                if (mDialog != null && mDialog.Parent == page)
                {
                    if (mDialog.IsShowing())
                    {
                        mDialog.Hide();
                    }
                }
                HideWindowsByPage(page);
                page.Hide();
            }
        }

        /// <summary>
        /// 弹出页面到指定Page（此Page不弹）。
        /// </summary>
        /// <param name="name"></param>
        public void DimissToPage(string name)
        {
            DismissPage(name, false);
        }

        /// <summary>
        /// 弹出页面。
        /// 如果没有指定名字，则隐藏当前最顶层页面。
        /// </summary>
        /// <param name="dismissSelf">true-弹出自身。false-不弹自身。</param>
        public void DismissPage(string name = null, bool dismissSelf = true)
        {
            if (mPageStack.Count == 0)
            {
                return;
            }
            UIPage page = null;
            if (name != null)
            {
                page = GetPage(name);
                if (page != null && mPageStack.Contains(page))
                {
                    UIPage hidePage = null;
                    do
                    {
                        hidePage = mPageStack.Peek();
                        if (hidePage == null)
                        {
                            break;
                        }
                        // 当找到指定Page时，把它显示出来，结束。
                        if (!dismissSelf && hidePage.Name == name)
                        {
                            hidePage.Show();
                            break;
                        }
                        hidePage = mPageStack.Pop();
                        HidePage(hidePage);
                        if (dismissSelf && hidePage.Name == name)
                        {
                            if (mPageStack.Count != 0)
                            {
                                hidePage = mPageStack.Peek();
                                if (hidePage != null)
                                {
                                    hidePage.Show();
                                }
                            }
                            break;
                        }
                    } while (mPageStack.Count > 0);
                }
                else
                {
                    return;
                }
            }
            else
            {
                page = mPageStack.Pop();
                HidePage(page);
                if (mPageStack.Count != 0)
                {
                    page = mPageStack.Peek();
                    page.Show();
                }
            }
        }

        public void DismissAllPage()
        {
            while (mPageStack.Count > 0)
            {
                DismissPage();
            }
        }

        public bool IsPageInStack(string name)
        {
            UIPage page = GetPage(name);
            if (page == null)
            {
                return false;
            }
            if (!mPageStack.Contains(page))
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// 显示窗体。
        /// </summary>
        /// <param name="name"></param>
        /// <param name="global">是否为全局窗体，如果不是全局窗体，则附属于当前Page，当Page关闭的时候，附属的Windows都会被关闭。</param>
        public void ShowWindow(string name, bool global = false)
        {
            UIWindow window = GetWindow(name);
            if (window == null || window.IsShowing())
            {
                return;
            }
            if (global)
            {
                window.Parent = null;
            }
            else
            {
                window.Parent = this.GetCurrentPage();
            }
            window.Show();
            if (!mWindows.ContainsKey(name))
            {
                mWindows[name] = window;
            }
        }

        public void HideWindow(string name)
        {
            UIWindow window = GetWindow(name);
            if (window == null || !window.IsShowing())
            {
                return;
            }
            window.Parent = null;
            window.Hide();
            if (mWindows.ContainsKey(name))
            {
                mWindows.Remove(name);
            }
        }

        public void HideAllWindows()
        {
            // 先复制键集合，避免遍历 Dictionary 时 HideWindow 内部 Remove 导致 InvalidOperationException。
            List<string> keys = new List<string>(mWindows.Keys);
            foreach (string key in keys)
            {
                HideWindow(key);
            }
        }

        public void HideWindowsByPage(UIPage page)
        {
            foreach (UIWindow window in mUITable[UILayer.Window].Values)
            {
                if (window != null && window.Parent == page && window.IsShowing())
                {
                    window.Hide();
                }
            }
        }

        public UIDialog PopDialog(string title, string message, int options = (int)UIDialog.Option.Yes, Action<UIDialog.Option> onCallback = null)
        {
            var dialog = mDialog;
            if (!dialog)
            {
                Debug.LogError("Cannot show a dialog before it has been created.");
                onCallback?.Invoke(UIDialog.Option.Cancel);
                return null;
            }

            bool completed = false;
            void CompleteOnce(UIDialog.Option option)
            {
                if (completed) return;
                completed = true;
                onCallback?.Invoke(option);
            }

            try
            {
                if (dialog.IsShowing()) dialog.Hide();
                dialog.Parent = GetCurrentPage();
                dialog.Show(title, message, options, CompleteOnce);
                return dialog;
            }
            catch (Exception e)
            {
                // A synchronous completion may already have opened another dialog.
                if (completed) throw;
                if (dialog)
                {
                    dialog.onCallback = null;
                    dialog.Parent = null;
                    // Skip the transition that may have thrown while showing or hiding.
                    dialog.gameObject.SetActive(false);
                }
                Debug.LogError("Failed to show dialog: " + e);
                CompleteOnce(UIDialog.Option.Cancel);
                return null;
            }
        }

        //public UIDialog PopDialogX(string title, string message, int options = (int)UIDialog.Option.Yes, LuaFunction onLuaCallback = null)
        //{
        //    Debug.Assert(this.mDialog != null);
        //    try
        //    {
        //        if (this.mDialog.IsShowing())
        //        {
        //            this.mDialog.Hide();
        //        }
        //        this.mDialog.ShowX(title, message, options, onLuaCallback);
        //        mDialog.Parent = this.GetCurrentPage();
        //    }
        //    catch (Exception e)
        //    {
        //        Debug.LogError(e);
        //    }
        //    return mDialog;
        //}

        //public void PopDialogX(string message, int options = (int)UIDialog.Option.Yes, LuaFunction onLuaCallback = null)
        //{
        //    PopDialogX("", message, options, onLuaCallback);
        //}

        //public void HideDialog()
        //{
        //    Debug.Assert(this.mDialog != null);
        //    if (this.mDialog.IsShowing())
        //    {
        //        this.mDialog.Hide();
        //        mDialog.Parent = null;
        //    }
        //}

        public UILoading GetLoadingUI(string name = null)
        {
            if (string.IsNullOrEmpty(name))
            {
                return mLoading;
            }
            else
            {
                UILoading loading = GetUIBase(UILayer.Loading, name) as UILoading;
                return loading;
            }
        }

        /// <summary>
        /// 展示转场动画
        /// </summary>
        /// <param name="name">Loading页面名字，有疑问找公雷</param>
        /// <param name="fxName">动画名</param>
        /// <param name="onFinished">动画播放结束的回调</param>
        public void ShowLoadingSwitch(string name, string fxName, Action onFinished = null)
        {
            //if (this.mLoading != null)
            //{
            //    HideLoading();
            //}
            UILoading loading = GetUIBase(UILayer.Loading, name) as UILoading;

            if (loading != null)
            {
                if (!loading.IsShowing())
                {
                    loading.Show();
                    loading.PlayCompleteFX(fxName, onFinished);
                }
                this.mLoading = loading;
            }
        }

        /// <summary>
        /// 显示加载页面
        /// </summary>
        /// <param name="name">加载页面的名称</param>
        /// <param name="fxName">特效名称</param>
        /// <param name="hint">提示文本。如果是null，则定时滚动随机播放hint_text_文本。如果不是null，则显示hint参数内容</param>
        /// <returns></returns>
        public UILoading ShowLoading(string name, string fxName = null, string hint = null)
        {
            //if (this.mLoading != null) {
            //    HideLoading();
            //}
            UILoading loading = GetUIBase(UILayer.Loading, name) as UILoading;
            if (loading != null)
            {
                loading.SetTips(hint);
                if (!loading.IsShowing())
                {
                    loading.Show(fxName);
                }
                this.mLoading = loading;
            }
            return loading;
        }

        /// <summary>
        /// 延迟显示加载页面
        /// </summary>
        /// <param name="name"></param>
        /// <param name="delay"></param>
        public void ShowLoading(string name, float delay)
        {
            IEnumerator DelayShowLoading(string iName, float iDelay)
            {
                yield return new WaitForSeconds(iDelay);
                ShowLoading(iName);
            }

#if GGUI_UGUI_PACKAGE
            StartCoroutine(DelayShowLoading(name, delay));
#else
            CoroutineUtil.DoCoroutine(DelayShowLoading(name, delay));
#endif
        }

        public void HideLoading(string hideFXName, Action onFinish = null)
        {
            if (this.mLoading != null && this.mLoading.IsShowing())
            {
                this.mLoading.Hide(hideFXName, onFinish);
            }
            this.mLoading = null;
        }

        public void HideLoading()
        {
            if (this.mLoading != null && this.mLoading.IsShowing())
            {
                this.mLoading.Hide();
            }
            this.mLoading = null;
        }

        public void ShowWaiting(bool show)
        {
            if (this.mWaiting == null)
            {
                return;
            }
            if (show)
            {
                this.mWaiting.Show();
            }
            else
            {
                this.mWaiting.Hide();
            }
        }
    }
}
