using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;

namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    { // ============================================================
        // 初始化基础属性
        // ============================================================
        private void InitializeComponents()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = SystemColors.Control;
            this.DoubleBuffered = true;

            _autoRunTimer = new Timer { Interval = 220 };
        }

        // ============================================================
        // 布局总入口
        // ============================================================
        private void BuildLayout()
        {
            BuildToolbar();
            BuildStatusBar();
            BuildSplitters();
            BuildToolbox();
            BuildFlowTree();
            BuildCenterTabs();
            BuildPropertyPanel();
            BuildContextMenus();

            Compose();
        }

        // ============================================================
        // 组装到 Controls
        // 顺序：_splitRoot -> _statusStrip -> _toolStrip
        // ============================================================
        private void Compose()
        {
            // 左半区：上工具箱、下流程树
            _splitLeft.Panel1.Controls.Add(CreateHeaderPanel("算法工具箱", _treeToolbox));
            _splitLeft.Panel2.Controls.Add(CreateHeaderPanel("流程树", _treeFlow));

            // 右半区：左 Tab、右参数
            _splitCenterRight.Panel1.Controls.Add(_tabCenter);
            /* _splitCenterRight.Panel2.Controls.Add(CreateHeaderPanel("参数", _propertyGrid));*/
            _splitCenterRight.Panel2.Controls.Add(CreateHeaderPanel("参数", _paramHostPanel));
            // 外层：左 = _splitLeft，右 = _splitCenterRight
            _splitRoot.Panel1.Controls.Add(_splitLeft);
            _splitRoot.Panel2.Controls.Add(_splitCenterRight);

            // 顺序：Fill 先加，Top/Bottom 后加
            this.Controls.Add(_splitRoot);
            this.Controls.Add(_statusStrip);
            this.Controls.Add(_toolStrip);
        }
        private void ApplyInitialSplitterRatio()
        {
            try
            {
                // 左列 : 右列 ≈ 4 : 6
                if (_splitRoot.Width > 400)
                    _splitRoot.SplitterDistance = _splitRoot.Width * 40 / 100;

                // 工具箱 : 流程树 ≈ 4 : 6
                if (_splitLeft.Width > 200)
                    _splitLeft.SplitterDistance = _splitLeft.Width * 40 / 100;

                // 图像 : 参数 ≈ 7 : 3
                if (_splitRight.Height > 200)
                    _splitRight.SplitterDistance = _splitRight.Height * 70 / 100;
            }
            catch
            {
                // SplitterDistance 越界时忽略
            }
        }

        // ============================================================
        // 工具栏
        // ============================================================
        private void BuildToolbar()
        {
            _toolStrip = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden
            };
            _toolStrip = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden
            };

            _btnNew = CreateToolBtn("新建");
            _btnOpen = CreateToolBtn("打开");
            _btnSave = CreateToolBtn("保存");
            _btnRun = CreateToolBtn("运行");
            _btnStop = CreateToolBtn("停止");
            _btnReset = CreateToolBtn("重置");             // 重置按钮
            _btnStep = CreateToolBtn("单步");
            _btnContinue = CreateToolBtn("继续");
            _btnRunTo = CreateToolBtn("执行到选中");
            _btnRunFrom = CreateToolBtn("从选中开始");
            _btnDisplaySettings = CreateToolBtn("显示设置");

            _toolStrip.Items.Add(_btnNew);
            _toolStrip.Items.Add(_btnOpen);
            _toolStrip.Items.Add(_btnSave);
            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(_btnRun);
            _toolStrip.Items.Add(_btnStop);
            _toolStrip.Items.Add(_btnReset);               // 插入重置
            _toolStrip.Items.Add(_btnStep);
            _toolStrip.Items.Add(_btnContinue);
            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(_btnRunTo);
            _toolStrip.Items.Add(_btnRunFrom);

            // 自动预览开关
            _toolStrip.Items.Add(new ToolStripSeparator());
            _chkAutoPreview = new CheckBox
            {
                Text = "自动预览",
                AutoSize = true,
                Checked = false,
                BackColor = Color.Transparent
            };
            var previewHost = new ToolStripControlHost(_chkAutoPreview) { AutoSize = true, Margin = new Padding(4, 0, 4, 0) };
            _toolStrip.Items.Add(previewHost);

            // 循环开关
            _toolStrip.Items.Add(new ToolStripSeparator());
            _chkLoop = new CheckBox
            {
                Text = "循环",
                AutoSize = true,
                Checked = false,
                BackColor = Color.Transparent
            };
            var loopHost = new ToolStripControlHost(_chkLoop) { AutoSize = true, Margin = new Padding(4, 0, 4, 0) };
            _toolStrip.Items.Add(loopHost);

            var btnGlobalRes = CreateToolBtn("全局资源");
            btnGlobalRes.Click += (s, e) => ShowGlobalResourceManager();

            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(btnGlobalRes);
        }

        // ============================================================
        // 状态栏
        // ============================================================
        private void BuildStatusBar()
        {
            _statusStrip = new StatusStrip { Dock = DockStyle.Bottom };

            _lblStatus = new ToolStripStatusLabel("就绪");
            _lblCurrentNode = new ToolStripStatusLabel("当前: -");
            _lblElapsed = new ToolStripStatusLabel("耗时: 0ms");
            _lblPath = new ToolStripStatusLabel("路径: -")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _statusStrip.Items.Add(_lblStatus);
            _statusStrip.Items.Add(new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Left });
            _statusStrip.Items.Add(_lblCurrentNode);
            _statusStrip.Items.Add(new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Left });
            _statusStrip.Items.Add(_lblElapsed);
            _statusStrip.Items.Add(new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Left });
            _lblScope = new ToolStripStatusLabel("范围: -");
            _statusStrip.Items.Add(_lblScope);
            _statusStrip.Items.Add(new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Left });
            _statusStrip.Items.Add(_lblPath);
        }

        // ============================================================
        // 分割容器
        // ============================================================
        private void BuildSplitters()
        {
            // 外层：左右
            _splitRoot = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };

            // 左半区：工具箱(上) + 流程树(下)
            _splitLeft = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };

            // 右半区：中间(Tab) + 右侧(参数)
            _splitCenterRight = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        }

        // ============================================================
        // 工具箱
        // Phase2 改动：从 OperatorRegistry 动态生成
        // ============================================================
        private void BuildToolbox()
        {
            _treeToolbox = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                ItemHeight = 22,
                BorderStyle = BorderStyle.None,
                Scrollable = true,           // ← 显式开滚动
                ShowNodeToolTips = true,     // ← 长文本悬浮提示
                FullRowSelect = false,
                // 中文友好字体，避免因字体渲染高度不足导致的“缺字”
                Font = new System.Drawing.Font("Microsoft YaHei UI", 9F)
            };

            LoadToolboxFromRegistry();
        }

        /// <summary>
        /// Phase2 新增：从 OperatorRegistry 动态填充工具箱。
        /// 分组节点 Tag = Category 字符串；算子节点 Tag = OperatorMetadata。
        /// </summary>
        private void LoadToolboxFromRegistry()
        {
            _treeToolbox.BeginUpdate();
            try
            {
                _treeToolbox.Nodes.Clear();

                foreach (var group in OperatorRegistry.GetGroups())
                {
                    var groupNode = new TreeNode(group.Key) { Tag = group.Key };
                    foreach (var meta in group)
                    {
                        var opNode = new TreeNode(meta.DisplayName) { Tag = meta };
                        groupNode.Nodes.Add(opNode);
                    }
                    _treeToolbox.Nodes.Add(groupNode);
                }

                _treeToolbox.ExpandAll();
            }
            finally
            {
                _treeToolbox.EndUpdate();
            }
        }

        // ============================================================
        // 流程树
        // ============================================================
        private void BuildFlowTree()
        {
            _treeFlow = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                ItemHeight = 22,
                BorderStyle = BorderStyle.None,
                DrawMode = TreeViewDrawMode.OwnerDrawText,
                CheckBoxes = true,
                AllowDrop = true,
                ShowNodeToolTips = true,   // 悬停显示完整文本
                Scrollable = true
            };
        }

        // ============================================================
        // 中间 TabControl
        // ============================================================
        private void BuildCenterTabs()
        {
            _tabCenter = new TabControl { Dock = DockStyle.Fill };

            // 图像页
            _tabImage = new TabPage("图像");
            _imageHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
       
            _tabImage.Controls.Add(_imageHost);

            // 变量页
            _tabVariables = new TabPage("变量");
            _gridVariables = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _gridVariables.Columns.Add("Name", "变量名");
            _gridVariables.Columns.Add("Type", "类型");
            _gridVariables.Columns.Add("Value", "值");
            _gridVariables.Columns.Add("Source", "来源");
            _tabVariables.Controls.Add(_gridVariables);

            // 日志页
            _tabLog = new TabPage("日志");
            _listLog = new ListBox { Dock = DockStyle.Fill };
            _tabLog.Controls.Add(_listLog);

            _tabCenter.TabPages.Add(_tabImage);
            _tabCenter.TabPages.Add(_tabVariables);
            _tabCenter.TabPages.Add(_tabLog);
        }

        // ============================================================
        // 参数面板
        // ============================================================
        private void BuildPropertyPanel()
        {
            /*  _propertyGrid = new PropertyGrid
              {
                  Dock = DockStyle.Fill,
                  PropertySort = PropertySort.Categorized
              };*/

            _paramHostPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = SystemColors.Control
            };
        }

        // ============================================================
        // 右键菜单
        // ============================================================
        private void BuildContextMenus()
        {
            _ctxFlow = new ContextMenuStrip();
            _ctxFlow.Items.Add("重命名", null, (s, e) => DoRenameNode());
            _ctxFlow.Items.Add("启用/禁用", null, (s, e) => DoToggleChecked());
            _ctxFlow.Items.Add("设置/取消断点", null, (s, e) => DoToggleBreakpoint());
            _ctxFlow.Items.Add(new ToolStripSeparator());
            _ctxFlow.Items.Add("执行到此处", null, (s, e) => Log("执行到此处（未实现）"));
            _ctxFlow.Items.Add("从此处开始执行", null, (s, e) => Log("从此处开始（未实现）"));
            _ctxFlow.Items.Add(new ToolStripSeparator());
            _ctxFlow.Items.Add("删除节点", null, (s, e) => DoDeleteNode());
            _ctxFlow.Items.Add("展开全部", null, (s, e) => _treeFlow.ExpandAll());
            _ctxFlow.Items.Add("折叠全部", null, (s, e) => _treeFlow.CollapseAll());

            _ctxToolbox = new ContextMenuStrip();
            _ctxToolbox.Items.Add("添加到流程末尾", null, (s, e) => DoAddToolToFlowEnd());
            _ctxToolbox.Items.Add("查看说明", null, (s, e) =>
                MessageBox.Show((_treeToolbox.SelectedNode?.Tag as OperatorMetadata)?.Description ?? "无说明"));
        }

        // ============================================================
        // 工厂：工具栏按钮
        // ============================================================
        private ToolStripButton CreateToolBtn(string text)
        {
            return new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text };
        }

        // ============================================================
        // 工厂：带标题的 Panel
        // ============================================================
        private Panel CreateHeaderPanel(string title, Control content)
        {
            var panel = new Panel { Dock = DockStyle.Fill };

            var header = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = SystemColors.ControlLight,
                Padding = new Padding(6, 0, 0, 0),
                Font = new Font(this.Font, FontStyle.Bold)
            };

            content.Dock = DockStyle.Fill;

            // 顺序：content 先加，header 后加（Dock 处理从 Z 顺序最高开始）
            panel.Controls.Add(content);
            panel.Controls.Add(header);
            return panel;
        }

        // ============================================================
        // 图像面板模拟绘制（Phase7 接 Halcon 后废弃）
        // ============================================================
       
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            try
            {
                // 左:中:右 = 3:5:3
                if (_splitRoot.Width > 100)
                {
                    _splitRoot.SplitterDistance = (int)(_splitRoot.Width * 0.30);
                }
                if (_splitLeft.Height > 100)
                {
                    _splitLeft.SplitterDistance = (int)(_splitLeft.Height * 0.45);
                }
                if (_splitCenterRight.Width > 100)
                {
                    _splitCenterRight.SplitterDistance = (int)(_splitCenterRight.Width * 0.65);
                }
            }
            catch { /* 窗体太小忽略 */ }
        }
    }
    
}

