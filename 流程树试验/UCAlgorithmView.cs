
using HalconDotNet;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;
using 流程树试验.Operators;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    [DesignerCategory("Code")]

    public partial class UCAlgorithmView : UserControl
    {
        // ============================================================
        // 对外事件（Phase3 起由 Presenter 订阅）
        // ============================================================
        public event EventHandler<string> NodeSelected;
        public event EventHandler RunRequested;
        public event EventHandler StopRequested;
        public event EventHandler StepRequested;

        // ============================================================
        // 对外属性
        // ============================================================
        public string SelectedNodeId
        {
            get
            {
                // Phase2：改为读 FlowNodeModel
                var m = _treeFlow?.SelectedNode?.Tag as FlowNodeModel;
                return m?.NodeId;
            }
        }
      
        public bool IsRunning => _isRunning;
        // ============================================================
        // ROI绘制重填
        // ============================================================
        private System.Windows.Forms.Timer _roiSyncTimer;
        private bool _isRoiDragging = false;
        // ============================================================
        // 控件字段（Layout.cs 中实例化）
        // ============================================================
        private ToolStrip _toolStrip;
        private ToolStripButton _btnNew;
        private ToolStripButton _btnOpen;
        private ToolStripButton _btnSave;
        private ToolStripButton _btnRun;
        private ToolStripButton _btnStop;
        private ToolStripButton _btnStep;
        private ToolStripButton _btnContinue;
        private ToolStripButton _btnRunTo;
        private ToolStripButton _btnRunFrom;
        private ToolStripButton _btnReset;          // 新增：重置按钮

        private ToolStripButton _btnDisplaySettings;
        // ========== 运行相关新增字段 ==========
        private CheckBox _chkLoop;                       // 循环开关
        private ToolStripStatusLabel _lblScope;          // 状态栏：范围
        // =====================================



        private SplitContainer _splitRoot;
        private SplitContainer _splitLeft;
        private SplitContainer _splitRight;
        // ========== 本轮新增：Halcon 图像控件引用 ==========
        private HSmartWindowControl _halconWindow;

        private System.Windows.Forms.TreeView _treeToolbox;
        private System.Windows.Forms.TreeView _treeFlow;

        private TabControl _tabCenter;
        private TabPage _tabImage;
        private TabPage _tabVariables;
        private TabPage _tabLog;
        private Panel _imageHost;
        private DataGridView _gridVariables;
        private ListBox _listLog;

        /* private PropertyGrid _propertyGrid;*/
        // 新增（参数面板）
        private Panel _paramHostPanel;        // 滚动宿主
        private string _paramEditingNodeId;   // 当前编辑节点，防事件回写错节点
        private CheckBox _chkAutoPreview;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _lblStatus;
        private ToolStripStatusLabel _lblCurrentNode;
        private ToolStripStatusLabel _lblElapsed;
        private ToolStripStatusLabel _lblPath;

        private ContextMenuStrip _ctxFlow;
        private ContextMenuStrip _ctxToolbox;
        private HObject _lastPreviewImage = null;

        // ========== 执行指针（不与鼠标选中态绑定） ==========
        private string _currentCursorNodeId = null;
        // ========== 交互绘制 ==========
        private HDrawingObject _activeDrawingObject; // 当前交互的绘图对象

        // 将回调方法存储在类级别的字段中，防止被GC回收
        private HDrawingObject.HDrawingObjectCallback _drawingCallback;
        // ========== 缩放与平移状态 ==========
        private bool _isPanning = false;
        private Point _lastPanPoint;
        // ========== 防抖标志 ==========
        private bool _isUpdatingCheckState = false;
        // ============================================================
        // 演示状态字段
        // ============================================================
        private List<TreeNode> _flatNodes = new List<TreeNode>();
        private int _stepCursor = -1;
        private Timer _autoRunTimer;
        private Timer _previewDebounceTimer;
        private bool _isRunning = false;
        private TreeNode _dragPreviewNode;
        private bool _dragPreviewHasError = false;
        private bool _dragPreviewIsLineBefore = true;
        private bool _dragPreviewIsChild = false;   // 新增：AsChild 预览标志
        private SplitContainer _splitCenterRight;
        // ============================================================
        // Phase2 新增：流程模型根节点 + nodeId 索引
        // ============================================================
        private FlowNodeModel _rootFlow;
        private readonly Dictionary<string, TreeNode> _nodeIndex = new Dictionary<string, TreeNode>();
        /*    // ========== 全局显示配置 ==========
            public int DisplayLineWidth = 3;
            public string DisplayColor = "green";
            public bool DisplayOkNgText = true;

    */
        // ========== P3 新增：系统显示设置 ==========

        public int DisplayLineWidth = 3;
        public Color DisplayLineColor = Color.LimeGreen;
        public bool DisplayShowResultText = true;
        public string DisplayOkText = "OK";
        public string DisplayNgText = "NG";
        public Color DisplayOkColor = Color.LimeGreen;
        public Color DisplayNgColor = Color.Red;
        public int DisplayFontSize = 40;
        public string DisplayTextPosition = "TopLeft";
        // ========== 当前绘制节点 ==========
        private FlowNodeModel _currentDrawingNode = null;

        // ========== P1 新增：执行上下文 ==========
        private IExecutionContext _executionContext = new FlowExecutionContext();
        // ============================================================
        // 构造函数
        // ============================================================
        public UCAlgorithmView()
        {
            InitializeComponents();    // Layout.cs
            BuildLayout();             // Layout.cs
            WireEvents();              // Event.cs
            InitDemoData();            // Event.cs

            InitRoiSyncTimer();

        }

        // ============================================================
        // 对外方法：外部注入 Halcon 图像控件
        // ============================================================
        public void AttachImageView(Control viewer)
        {

            if (viewer == null || _imageHost == null) return;

            viewer.Dock = DockStyle.Fill;
            _imageHost.Controls.Clear();
            _imageHost.Controls.Add(viewer);

            _halconWindow = viewer as HSmartWindowControl;
            if (_halconWindow == null)
            {
                Log("[图像] 已挂载外部控件，但不是 HSmartWindowControl，无法调用 Halcon 显示");
                return;
            }

            Log("[图像] HSmartWindowControl 已挂载");

           

            // 绑定鼠标事件
            _halconWindow.MouseWheel += HalconWindow_MouseWheel;
            _halconWindow.MouseDown -= HalconWindow_MouseDown;
            _halconWindow.MouseDown += HalconWindow_MouseDown1;
            _halconWindow.MouseMove += HalconWindow_MouseMove;
            _halconWindow.MouseUp += HalconWindow_MouseUp;
            // 说明：
            // - GetPayload / GetSelectedPayload 已迁至 UCAIgorithmView.Event.cs
            // - NodePayload 内嵌类已删除，统一使用 FlowNodeModel
        }
        private void HalconWindow_MouseWheel(object sender, MouseEventArgs e)
        {
            if (_halconWindow == null || _halconWindow.HalconWindow == null) return;
            try
            {
                // 滚轮向上放大，向下缩小
                double factor = e.Delta > 0 ? 1.2 : 0.8;

                HTuple r1, c1, r2, c2;
                _halconWindow.HalconWindow.GetPart(out r1, out c1, out r2, out c2);

                double _r1 = r1.D, _c1 = c1.D, _r2 = r2.D, _c2 = c2.D;
                double centerR = (_r1 + _r2) / 2.0;
                double centerC = (_c1 + _c2) / 2.0;

                double newHeight = (_r2 - _r1) / factor;
                double newWidth = (_c2 - _c1) / factor;

                double newR1 = centerR - newHeight / 2.0;
                double newR2 = centerR + newHeight / 2.0;
                double newC1 = centerC - newWidth / 2.0;
                double newC2 = centerC + newWidth / 2.0;

                  _halconWindow.HalconWindow.SetPart(newR1, newC1, newR2, newC2);

  /*              Action refreshImage = () =>
                {
                    var img = GetCurrentBaseImage();
                    if (img != null && img.IsInitialized())
                    {
                        FitImageToWindow(_halconWindow, img); // 【替换】
                    }
                };*/
            }
            catch { }
        }

        private void HalconWindow_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isPanning = true;
                _lastPanPoint = e.Location;
                _halconWindow.Cursor = Cursors.Hand;
            }
        }

        private void HalconWindow_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isPanning && _halconWindow != null)
            {
                try
                {
                    int dx = e.X - _lastPanPoint.X;
                    int dy = e.Y - _lastPanPoint.Y;

                    HTuple r1, c1, r2, c2;
                    _halconWindow.HalconWindow.GetPart(out r1, out c1, out r2, out c2);

                    double _r1 = r1.D, _c1 = c1.D, _r2 = r2.D, _c2 = c2.D;
                    double width = _c2 - _c1;
                    double height = _r2 - _r1;

                    // 像素转化为 Part 的偏移量
                    double dxPart = dx * (width / _halconWindow.Width);
                    double dyPart = dy * (height / _halconWindow.Height);

                    // 平移时向反方向移动
                    _halconWindow.HalconWindow.SetPart(_r1 - dyPart, _c1 - dxPart, _r2 - dyPart, _c2 - dxPart);
                    _lastPanPoint = e.Location;
                }
                catch { }
            }
        }

        private void HalconWindow_MouseDown1(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isPanning = true;
                _lastPanPoint = e.Location;
                _halconWindow.Cursor = Cursors.Hand;
            }
        }

        private void HalconWindow_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isPanning = false;
                _halconWindow.Cursor = Cursors.Default;

                if (_activeDrawingObject != null && _currentDrawingNode != null)
                {
                    // 强制保存一次
                    OnDrawingObjectDrag(IntPtr.Zero, IntPtr.Zero, "");

                    // 延迟刷新面板
                    if (_paramEditingNodeId == _currentDrawingNode.NodeId)
                    {
                        var targetNode = _currentDrawingNode;
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            BuildParameterPanel(targetNode);
                        });
                    }
                }
            }
        }
        /// <summary>
        /// 开始在 Halcon 窗口画 ROI
        /// </summary>
        public void StartDrawROI(FlowNodeModel node)
        {
            if (_halconWindow == null) return;

            // 如果之前有，先彻底销毁
            if (_activeDrawingObject != null)
            {
                try { _activeDrawingObject.Dispose(); } catch { }
                _activeDrawingObject = null;
            }

            _currentDrawingNode = node;
            node.ParameterValues["IsDrawn"] = true;

            // 铺底图
            if (_executionContext.HasVariable("Image1"))
            {
                var bgObj = _executionContext.GetVariable("Image1") as HObject;
                if (bgObj != null)
                {
                    _halconWindow.HalconWindow.ClearWindow();
                    _halconWindow.HalconWindow.DispObj(bgObj);
                }
            }

            // 读取参数（用安全转换）
            string shape = node.ParameterValues.ContainsKey("Shape") ? node.ParameterValues["Shape"].ToString() : "Rectangle";

            double row = 300, col = 300, phi = 0, len1 = 100, len2 = 50;
            if (node.ParameterValues.ContainsKey("Row")) double.TryParse(node.ParameterValues["Row"].ToString(), out row);
            if (node.ParameterValues.ContainsKey("Col")) double.TryParse(node.ParameterValues["Col"].ToString(), out col);
            if (node.ParameterValues.ContainsKey("Phi")) double.TryParse(node.ParameterValues["Phi"].ToString(), out phi);
            if (node.ParameterValues.ContainsKey("Length1")) double.TryParse(node.ParameterValues["Length1"].ToString(), out len1);
            if (node.ParameterValues.ContainsKey("Length2")) double.TryParse(node.ParameterValues["Length2"].ToString(), out len2);

            phi = phi * Math.PI / 180.0;
            if (len1 < 5) len1 = 100;
            if (len2 < 5) len2 = 50;

            HTuple drawObjHandle;
            if (shape == "Circle")
            {
                HOperatorSet.CreateDrawingObjectCircle(row, col, len1, out drawObjHandle);
            }
            else
            {
                HOperatorSet.CreateDrawingObjectRectangle2(row, col, phi, len1, len2, out drawObjHandle);
            }

            HOperatorSet.SetDrawingObjectParams(drawObjHandle, "color", "green");
            HOperatorSet.SetDrawingObjectParams(drawObjHandle, "line_width", 3);
           /* HOperatorSet.SetDrawingObjectParams(drawObjHandle, "visible", "true");*/

            HOperatorSet.AttachDrawingObjectToWindow(_halconWindow.HalconWindow, drawObjHandle);

            _activeDrawingObject = new HDrawingObject(drawObjHandle.H.Handle);
            _drawingCallback = new HDrawingObject.HDrawingObjectCallback(OnDrawingObjectDrag);
            // 【关键修复】同时绑定拖拽和缩放事件
            _activeDrawingObject.OnDrag(_drawingCallback);
            _activeDrawingObject.OnResize(_drawingCallback);

            Log("ROI 已生成，请在图像上拖拽绿色框进行调整。");
        }

        private void OnDrawingObjectDrag(IntPtr drawid, IntPtr windowHandle, string type)
        {
            try
            {
                if (_currentDrawingNode == null || _activeDrawingObject == null) return;

                // 强制把所有最新参数（包括大小、坐标、角度）全部提取并写入节点
                HTuple row = _activeDrawingObject.GetDrawingObjectParams("row");
                HTuple col = _activeDrawingObject.GetDrawingObjectParams("column");
                _currentDrawingNode.ParameterValues["Row"] = row.D;
                _currentDrawingNode.ParameterValues["Col"] = col.D;

                if (_currentDrawingNode.ParameterValues["Shape"].ToString() == "Circle")
                {
                    HTuple radius = _activeDrawingObject.GetDrawingObjectParams("radius");
                    _currentDrawingNode.ParameterValues["Length1"] = radius.D;
                }
                else
                {
                    HTuple phi = _activeDrawingObject.GetDrawingObjectParams("phi");
                    HTuple len1 = _activeDrawingObject.GetDrawingObjectParams("length1");
                    HTuple len2 = _activeDrawingObject.GetDrawingObjectParams("length2");

                    _currentDrawingNode.ParameterValues["Phi"] = phi.D * 180.0 / Math.PI;
                    _currentDrawingNode.ParameterValues["Length1"] = len1.D;
                    _currentDrawingNode.ParameterValues["Length2"] = len2.D;
                }

                // 触发防抖，停止动作后自动刷新 UI 和 预览
                _roiSyncTimer.Stop();
                _roiSyncTimer.Start();
            }
            catch { }
        }
        private void InitRoiSyncTimer()
        {
            _roiSyncTimer = new System.Windows.Forms.Timer { Interval = 300 };
            _roiSyncTimer.Tick += (s, e) =>
            {
                _roiSyncTimer.Stop();
                if (_activeDrawingObject != null && _currentDrawingNode != null)
                {
                    if (_paramEditingNodeId == _currentDrawingNode.NodeId)
                    {
                        var targetNode = _currentDrawingNode;
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            // 1. 刷新右侧数字
                            BuildParameterPanel(targetNode);

                            // 2. 如果开了自动预览，立刻触发重算，让 Region 跟上大小变化
                            if (_chkAutoPreview != null && _chkAutoPreview.Checked)
                            {
                                /*RunPreviewToSelected();*/
                            }
                        });
                    }
                }
            };
        }
        /// <summary>
        /// 停止绘制，清理对象
        /// </summary>
        public void StopDrawROI()
        {
            if (_halconWindow != null && _activeDrawingObject != null)
            {
                try
                {
                    // 离开前最后同步一次参数
                    OnDrawingObjectDrag(IntPtr.Zero, IntPtr.Zero, "");
                    _activeDrawingObject.Dispose();
                }
                catch { }
                _activeDrawingObject = null;
                _drawingCallback = null;
                _currentDrawingNode = null;

                // 退出交互后，强制重绘当前结果
                var sel = _treeFlow.SelectedNode;
                if (sel != null && sel.Tag is FlowNodeModel m)
                {
                    ShowNodeOutput(m);
                }
            }
        }
    }
}

