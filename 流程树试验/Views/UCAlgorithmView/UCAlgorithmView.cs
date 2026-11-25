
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


namespace 流程树试验.Views.UCAlgorithmView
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

        private bool _isDrawingRoi = false;

        private FlowNodeModel _currentDrawingNode;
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

        // ========== 当前绘制节点 ==========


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
                Log("[图像] 已挂载外部控件，但不是 HSmartWindowControl");
                return;
            }

            Log("[图像] HSmartWindowControl 已挂载");

            // 禁用自带菜单，防干扰
            _halconWindow.ContextMenuStrip = null;
        /*    _halconWindow.HMouseMove = false;*/

            // 【关键修复】先解绑，再绑定，防止多次挂载导致重复触发报错
            _halconWindow.MouseWheel -= HalconWindow_MouseWheel;
            _halconWindow.MouseDown -= HalconWindow_MouseDown;
            _halconWindow.MouseMove -= HalconWindow_MouseMove;
            _halconWindow.MouseUp -= HalconWindow_MouseUp;

            _halconWindow.MouseWheel += HalconWindow_MouseWheel;
            _halconWindow.MouseDown += HalconWindow_MouseDown;
            _halconWindow.MouseMove += HalconWindow_MouseMove;
            _halconWindow.MouseUp += HalconWindow_MouseUp;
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

          
            }
            catch { }
        }

        private void HalconWindow_MouseDown(object sender, MouseEventArgs e)
        {
            // 如果正在画 ROI，直接返回，不许平移
            if (_isDrawingRoi) return;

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
        private void HalconWindow_MouseUp(object sender, MouseEventArgs e)
        {
            // 主界面不再负责绘制 ROI，只负责处理平移结束
            if (e.Button == MouseButtons.Left)
            {
                _isPanning = false;
                if (_halconWindow != null)
                    _halconWindow.Cursor = Cursors.Default;
            }
        }
       

    }
    
   
    
    
}

