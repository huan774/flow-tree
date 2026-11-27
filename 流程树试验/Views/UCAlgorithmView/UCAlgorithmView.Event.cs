using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Forms;
using 流程树试验;
using 流程树试验.Operators;
using 流程树试验.Operators.Implementatioons;
using MessageBox = System.Windows.Forms.MessageBox;


namespace 流程树试验.Views.UCAlgorithmView
{
    public partial class UCAlgorithmView
    {
        // ============================================================
        // 事件挂接
        // ============================================================
        private void WireEvents()
        {
            // --- 工具栏按钮 ---
            _btnNew.Click += (s, e) =>
            {
                if (MessageBox.Show("确定要清空当前流程吗？", "新建", MessageBoxButtons.OKCancel) == DialogResult.OK)
                {
                    BuildDemoFlowTree();
                    _executionContext.Clear();
                    Log("已新建流程");
                }
            };

       
         
            _btnOpen.Click += (s, e) => OpenRecipe();
            _btnSave.Click += (s, e) => SaveRecipe();

            // 运行：如果报错卡住，就继续；否则清空重头跑
            _btnRun.Click += (s, e) =>
            {
                StartRun(_chkLoop != null && _chkLoop.Checked);
                RunRequested?.Invoke(this, EventArgs.Empty);
            };
            _btnStop.Click += (s, e) =>
            {
                StopRun();
                StopRequested?.Invoke(this, EventArgs.Empty);
            };
            _btnReset.Click += (s, e) => ResetFlow();
            _btnStep.Click += (s, e) =>
            {
                DoManualStep();
                StepRequested?.Invoke(this, EventArgs.Empty);
            };

            if (_chkLoop != null)
            {
                _chkLoop.CheckedChanged += (s, e) =>
                    Log(_chkLoop.Checked ? "循环模式：开（下次运行生效）" : "循环模式：关");
            }

            // 显示设置事件保留
          
            // --- 工具箱 ---
            _treeToolbox.ItemDrag += TreeToolbox_ItemDrag;
            _treeToolbox.MouseUp += TreeToolbox_MouseUp;

            // --- 流程树 ---
            _treeFlow.AfterSelect += TreeFlow_AfterSelect;// 新增：选中节点时，显示参数面板
            _treeFlow.AfterCheck += TreeFlow_AfterCheck;// 新增：勾选状态改变时，更新模型 Enabled
            _treeFlow.DrawNode += TreeFlow_DrawNode;// 新增：自定义绘制节点，显示断点/启用状态
            _treeFlow.KeyDown += TreeFlow_KeyDown;        // 新增：快捷键
            _treeFlow.DragEnter += TreeFlow_DragEnter;// 新增：拖入流程树
            _treeFlow.DragOver += TreeFlow_DragOver;// 新增：拖动过程中
            _treeFlow.DragLeave += TreeFlow_DragLeave;// 新增：拖动离开
            _treeFlow.DragDrop += TreeFlow_DragDrop;// 新增：拖动释放
            _treeFlow.MouseUp += TreeFlow_MouseUp;// 新增：右键菜单

            // --- Timer ---
            _autoRunTimer.Tick += (s, e) => OnAutoRunTick();
        }

        private void TreeToolbox_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            var node = _treeToolbox.GetNodeAt(e.X, e.Y);
            if (node == null) return;
            _treeToolbox.SelectedNode = node;
            _ctxToolbox.Show(_treeToolbox, e.Location);
        }

        private void TreeFlow_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right) return;
            var node = _treeFlow.GetNodeAt(e.X, e.Y);
            if (node == null) return;
            _treeFlow.SelectedNode = node;
            _ctxFlow.Show(_treeFlow, e.Location);
        }

        // ============================================================
        // 演示数据初始化
        // Phase2：工具箱由 LoadToolboxFromRegistry 提供，此处只处理流程树/变量/日志
        // ============================================================
        private void InitDemoData()
        {
            BuildDemoFlowTree();
            BuildDemoVariables();
            BuildDemoLog();
        }

        private void BuildDemoVariables()
        {
            if (_gridVariables == null) return;
            _gridVariables.Rows.Clear();
            _gridVariables.Rows.Add("Image1", "HObject", "-", "图像源");
            _gridVariables.Rows.Add("ImageROI", "HObject", "-", "ROI 绘制");
            _gridVariables.Rows.Add("Gray", "HObject", "-", "灰度化");
            _gridVariables.Rows.Add("Region1", "Region", "-", "阈值分割");
            _gridVariables.Rows.Add("Area", "double", "-", "Blob 分析");
            _gridVariables.Rows.Add("IsOK", "bool", "-", "条件分支");
        }

        private void BuildDemoLog()
        {
            if (_listLog == null) return;
            _listLog.Items.Clear();
            Log("演示数据加载完成。");
        }

        // ============================================================
        // 演示流程树（FlowNodeModel）
        // ============================================================
        private void BuildDemoFlowTree()
        {
            // 根
            _rootFlow = new FlowNodeModel
            {
                NodeId = "root",
                DisplayName = "主流程",
                OperatorType = "Root"
            };

            RefreshFlowTree();
        }

        // ============================================================
        // 树刷新 / 索引重建 / 扁平缓存
        // ============================================================
        private void RefreshFlowTree()
        {
            if (_treeFlow == null) return;

            _treeFlow.BeginUpdate();
            try
            {
                _treeFlow.Nodes.Clear();
                var rootTn = TreeViewHelper.BuildTreeNode(_rootFlow);
                if (rootTn != null)
                {
                    _treeFlow.Nodes.Add(rootTn);
                    _treeFlow.ExpandAll();
                }
            }
            finally
            {
                _treeFlow.EndUpdate();
            }

            RebuildIndex();
            RefreshFlatNodes();
        }

        private void RebuildIndex()
        {
            _nodeIndex.Clear();
            if (_treeFlow == null || _treeFlow.Nodes.Count == 0) return;

            var map = TreeViewHelper.BuildIndex(_treeFlow.Nodes);
            foreach (var kv in map)
                _nodeIndex[kv.Key] = kv.Value;
        }

        private void RefreshFlatNodes()
        {
            _flatNodes.Clear();
            if (_treeFlow != null) Collect(_treeFlow.Nodes);
            _stepCursor = -1;
        }

        private void Collect(TreeNodeCollection nodes)
        {
            foreach (TreeNode tn in nodes)
            {
                _flatNodes.Add(tn);
                Collect(tn.Nodes);
            }
        }

        // ============================================================
        // 选中 / 勾选
        // ============================================================
        private void TreeFlow_AfterSelect(object sender, TreeViewEventArgs e)
        {
            
          
            var m = GetModel(e.Node);

            if (m == null)
            {
                BuildParameterPanel(null);
                return;
            }

            BuildParameterPanel(m);

            _lblCurrentNode.Text = "当前: " + m.DisplayName;
            _lblPath.Text = "类型: " + m.OperatorType;

            if (_executionContext != null)
            {
                // ============================================================
                // 【新增】选中节点时的自动更新机制
                // ============================================================
                if (!_isRunning && _executionContext.HasVariable("Image1"))
                {
                    // 1. 如果选中的是形状匹配，自动后台跑一次，更新黑板里的坐标
                    if (m.OperatorType == "ShapeMatch" || m.OperatorType == "TemplateMatch")
                    {
                        var executor = OperatorExecutorRegistry.Get(m.OperatorType);
                        if (executor != null)
                        {
                            try
                            {
                                executor.Execute(m, _executionContext);
                                RefreshVariableGrid();
                                Log("[自动刷新] 已重新计算匹配坐标");
                            }
                            catch { /* 匹配失败就不管，不弹窗打断 */ }
                        }
                    }

                    // 2. 如果选中的是位置补正，自动把黑板里的最新匹配坐标填入基准
                    if (m.OperatorType == "RegionAlign")
                    {
                        string rVar = m.InputBindings.ContainsKey("ActualRow") ? m.InputBindings["ActualRow"] : null;
                        string cVar = m.InputBindings.ContainsKey("ActualCol") ? m.InputBindings["ActualCol"] : null;
                        string aVar = m.InputBindings.ContainsKey("ActualAngle") ? m.InputBindings["ActualAngle"] : null;

                        if (!string.IsNullOrEmpty(rVar) && _executionContext.HasVariable(rVar) &&
                            !string.IsNullOrEmpty(cVar) && _executionContext.HasVariable(cVar))
                        {
                            double actRow = Convert.ToDouble(_executionContext.GetVariable(rVar));
                            double actCol = Convert.ToDouble(_executionContext.GetVariable(cVar));
                            double actAngle = 0;
                            if (!string.IsNullOrEmpty(aVar) && _executionContext.HasVariable(aVar))
                                actAngle = Convert.ToDouble(_executionContext.GetVariable(aVar)) * 180.0 / Math.PI; // 转回角度

                            double refRow = Convert.ToDouble(m.ParameterValues["RefRow"]);
                            double refCol = Convert.ToDouble(m.ParameterValues["RefCol"]);

                            // 如果发现黑板里的实际坐标和当前参数里的基准差异很大（超过 1 像素），自动同步
                            if (Math.Abs(actRow - refRow) > 1.0 || Math.Abs(actCol - refCol) > 1.0)
                            {
                                m.ParameterValues["RefRow"] = actRow;
                                m.ParameterValues["RefCol"] = actCol;
                                m.ParameterValues["RefAngle"] = actAngle;
                                Log("[自动更新] 已同步最新匹配坐标到基准");
                                BuildParameterPanel(m); // 刷新右侧 UI
                            }
                        }
                    }
                }
                // ============================================================

                // 显示该节点的输出（可能会覆盖自动刷新的视觉效果，所以放最后）
                ShowNodeOutput(m);
            }
            NodeSelected?.Invoke(this, m.NodeId);
        }
        /// <summary>
        /// 树节点勾选状态改变事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void TreeFlow_AfterCheck(object sender, TreeViewEventArgs e)
        {
            // 忽略代码赋值触发的联动
            if (e.Action == TreeViewAction.Unknown) return;
            if (_isUpdatingCheckState) return; // 防抖拦截

            var m = GetModel(e.Node);
            if (m == null) return;

            _isUpdatingCheckState = true;
            m.Enabled = e.Node.Checked;
            _isUpdatingCheckState = false;

            Log(string.Format("[{0}] {1}", m.Enabled ? "启用" : "禁用", m.DisplayName));
            _treeFlow.Invalidate();
        }

        // ============================================================
        // 右键动作
        // ============================================================
        private void DoRenameNode()
        {
            var tn = _treeFlow.SelectedNode;
            var m = GetModel(tn);
            if (m == null) return;

            string input = Microsoft.VisualBasic.Interaction.InputBox(
                "请输入新的节点名称：", "重命名", m.DisplayName);
            if (string.IsNullOrWhiteSpace(input)) return;

            m.DisplayName = input.Trim();
            tn.Text = m.DisplayName;
            _treeFlow.Invalidate();
            Log($"重命名 -> {m.DisplayName}");
        }  // ============================================================
           // 重置：停止 + 清状态 + 回到根节点
           // ============================================================
        private void ResetFlow()
        {
            // 1. 停止当前一切运行状态
            _isRunning = false;
            _isPanning = false;
            if (_autoRunTimer != null) _autoRunTimer.Stop();

            // 2. 清除黑板上下文（局部变量、叠加文本）
            if (_executionContext != null)
            {
                _executionContext.Clear();
            }

            // 3. 清空图像窗口
            if (_halconWindow != null && _halconWindow.HalconWindow != null)
            {
                _halconWindow.HalconWindow.ClearWindow();
                // 如果底层有个纯黑底图想垫着，可以在这儿显示一张默认的黑图
            }

            // 4. 重置执行引擎游标与图源游标
            _currentCursorNodeId = null;
            _runScope = null;
            _runScopeIndex = 0;

            var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
            if (imgSource != null) imgSource.ResetState(); // 重置文件夹游标到 0

            // 5. 清空界面缓存状态（运行时间、校验级别）
            _runStateCache.Clear();
            _runElapsedCache.Clear();
            _validationCache.Clear();

            // 6. 刷新树节点文本（清空 [OK] 等后缀），但绝不折叠树！
            if (_nodeIndex != null)
            {
                foreach (var kv in _nodeIndex)
                {
                    if (kv.Value != null)
                    {
                        RefreshNodeText(kv.Value);
                    }
                }
            }

            // 7. 刷新 UI 状态
            if (_treeFlow != null) _treeFlow.Invalidate(); // 重绘树
            if (_gridVariables != null) _gridVariables.Rows.Clear(); // 清空变量表
            UpdateStatus("已重置"); // 状态栏提示
            Log("[重置] 已清空运行上下文、图像与游标。");

            // 如果参数面板当前选中了节点，让参数面板重新加载一次，清空比如 ROI 的“已绘制”状态（可选）
            var selNode = GetSelectedPayload();
            if (selNode != null) BuildParameterPanel(selNode);
        }

        // ============================================================
        // 流程树快捷键：Delete / F2 / Ctrl+↑↓
        // ============================================================
        private void TreeFlow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                DoDeleteNode();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                DoRenameNode();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Up)
            {
                MoveSiblingSelected(true);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Down)
            {
                MoveSiblingSelected(false);
                e.Handled = true;
            }
        }

        // ============================================================
        // 兄弟节点上/下移（不重建 TreeNode）
        // ============================================================
        private void MoveSiblingSelected(bool up)
        {
            var tn = _treeFlow == null ? null : _treeFlow.SelectedNode;
            if (tn == null || tn.Parent == null) return;

            var parentTn = tn.Parent;
            var parentModel = parentTn.Tag as FlowNodeModel;
            var model = tn.Tag as FlowNodeModel;
            if (parentModel == null || model == null) return;

            int curIdx = tn.Index;
            int newIdx = up ? curIdx - 1 : curIdx + 1;
            if (newIdx < 0 || newIdx >= parentTn.Nodes.Count) return;

            int modelIdx = parentModel.Children.FindIndex(x => x.NodeId == model.NodeId);
            if (modelIdx < 0) return;
            int modelNewIdx = up ? modelIdx - 1 : modelIdx + 1;
            if (modelNewIdx < 0 || modelNewIdx >= parentModel.Children.Count) return;

            var temp = parentModel.Children[modelIdx];
            parentModel.Children[modelIdx] = parentModel.Children[modelNewIdx];
            parentModel.Children[modelNewIdx] = temp;

            parentTn.Nodes.Remove(tn);
            parentTn.Nodes.Insert(newIdx, tn);

            _treeFlow.SelectedNode = tn;
            tn.EnsureVisible();
            RebuildIndex();
            RefreshFlatNodes();
            Log(up ? "上移节点" : "下移节点");
        }
        /// <summary>
        /// 切换节点启用/禁用状态
        /// </summary>
        private void DoToggleChecked()
        {
            var tn = _treeFlow.SelectedNode;
            var m = GetModel(tn);
            if (m == null) return;

            m.Enabled = !m.Enabled;
            tn.Checked = m.Enabled;
            Log($"[{(m.Enabled ? "启用" : "禁用")}] {m.DisplayName}");
            _treeFlow.Invalidate();
        }
        /// <summary>
        /// 切换节点断点状态
        /// </summary>
        private void DoToggleBreakpoint()
        {
            var tn = _treeFlow.SelectedNode;
            var m = GetModel(tn);
            if (m == null) return;

            m.IsBreakpoint = !m.IsBreakpoint;
            Log($"[{(m.IsBreakpoint ? "设置" : "取消")}断点] {m.DisplayName}");
            _treeFlow.Invalidate();
        }
        /// <summary>
        /// 删除节点及其子节点
        /// </summary>
        private void DoDeleteNode()
        {
            // 运行中禁止改结构：_runScope 持有节点引用快照，删除后仍会被继续执行（幽灵执行）
            if (_isRunning)
            {
                Log("运行中不允许删除算子，请先停止运行");
                return;
            }

            var tn = _treeFlow.SelectedNode;
            var m = GetModel(tn);
            if (m == null) return;

            if (tn.Parent == null)
            {
                Log("根节点不可删除");
                return;
            }

            var confirm = MessageBox.Show(
                $"确定删除节点「{m.DisplayName}」及其子节点？",
                "删除确认", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (confirm != DialogResult.OK) return;

            // 从父模型的 Children 中移除
            if (tn.Parent.Tag is FlowNodeModel parent)
                parent.Children.RemoveAll(x => x.NodeId == m.NodeId);

            tn.Remove();
            RebuildIndex();
            RefreshFlatNodes();
            Log($"删除节点: {m.DisplayName}");
        }
        /// <summary>
        /// 添加工具到流程末尾
        /// </summary>
        private void DoAddToolToFlowEnd()
        {
            var opNode = _treeToolbox.SelectedNode;
            if (!(opNode?.Tag is OperatorMetadata meta)) return;

            var newNode = TreeViewHelper.BuildFlowNode(meta);
            if (newNode == null) return;
            // 【关键修复】自动去重变量名
            TreeViewHelper.MakeBindingsUnique(newNode, _rootFlow);


            _rootFlow.Children.Add(newNode);

            // 优先增量插入；否则整体重建
            if (_treeFlow.Nodes.Count > 0 &&
                _treeFlow.Nodes[0].Tag is FlowNodeModel rootModel &&
                rootModel.NodeId == _rootFlow.NodeId)
            {
                var newTn = TreeViewHelper.BuildTreeNode(newNode);
                _treeFlow.Nodes[0].Nodes.Add(newTn);
                _treeFlow.Nodes[0].Expand();

                RebuildIndex();
                RefreshFlatNodes();
            }
            else
            {
                RefreshFlowTree();
            }

            Log($"添加到流程末尾: {meta.DisplayName}");
        }

        /// <summary>
        /// 持久化
        /// </summary>
        /// <param name="tn"></param>
        /// <returns></returns>
        /// 
        // 在类中添加方法：
        private void SaveRecipe()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "流程配方 (*.json)|*.json";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // 1. 保存全局资源到同名文件夹
                        string dir = Path.Combine(Path.GetDirectoryName(sfd.FileName), Path.GetFileNameWithoutExtension(sfd.FileName) + "_GlobalRes");
                        GlobalVariableStore.SaveToDirectory(dir);

                        // 2. 保存流程树 JSON
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        string json = js.Serialize(_rootFlow);
                        File.WriteAllText(sfd.FileName, json, Encoding.UTF8);

                        Log("配方及全局资源已保存: " + sfd.FileName);
                    }
                    catch (Exception ex) { MessageBox.Show("保存失败: " + ex.Message); }
                }
            }
        }

        private void OpenRecipe()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "流程配方 (*.json)|*.json";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // 1. 加载流程树
                        string json = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        _rootFlow = js.Deserialize<FlowNodeModel>(json);

                        // 2. 加载全局资源
                        string dir = Path.Combine(Path.GetDirectoryName(ofd.FileName), Path.GetFileNameWithoutExtension(ofd.FileName) + "_GlobalRes");
                        GlobalVariableStore.LoadFromDirectory(dir);

                        RefreshFlowTree();
                        _executionContext.Clear();
                        Log("配方及全局资源已加载: " + ofd.FileName);
                    }
                    catch (Exception ex) { MessageBox.Show("加载失败: " + ex.Message); }
                }
            }
        }

        // ============================================================
        // 辅助
        // ============================================================
        private FlowNodeModel GetModel(TreeNode tn)
        {
            return tn?.Tag as FlowNodeModel;
        }

        private FlowNodeModel GetPayload(TreeNode tn)
        {
            return tn?.Tag as FlowNodeModel;
        }

        private FlowNodeModel GetSelectedPayload()
        {
            return GetPayload(_treeFlow?.SelectedNode);
        }

        private TreeNode FindNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            _nodeIndex.TryGetValue(nodeId, out var tn);
            return tn;
        }

        private void Log(string message)
        {
            if (_listLog == null) return;
            _listLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
            _listLog.TopIndex = _listLog.Items.Count - 1;
        }

        private void UpdateStatus(string text)
        {
            if (_lblStatus != null)
                _lblStatus.Text = text;
        }
    }
}

