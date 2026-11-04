using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;
using 流程树试验.Operators;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;


namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    {
        // ============================================================
        // 状态缓存（Phase2：节点运行态/校验态存缓存，模型保持纯数据）
        // ============================================================
        private readonly Dictionary<string, NodeRunState> _runStateCache
            = new Dictionary<string, NodeRunState>();

        private readonly Dictionary<string, double> _runElapsedCache
            = new Dictionary<string, double>();

        private readonly Dictionary<string, ValidationLevel> _validationCache
            = new Dictionary<string, ValidationLevel>();

        // ============================================================
        // 自绘入口
        // ============================================================
        private void TreeFlow_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null) return;

            var tn = e.Node;
            var m = tn.Tag as FlowNodeModel;
            var g = e.Graphics;

            // ============================================================
            // 关键修复：不用 e.Bounds（它是 TreeView 按 TreeNode.Text 精确测量
            // 出来的文本区域，宽度刚好贴合文本，右侧没有余量；且不含复选框）
            // 改用 tn.Bounds（含复选框），右侧扩到控件边缘，作为绘制矩形
            // ============================================================
            var nodeB = tn.Bounds;
            int drawRight = _treeFlow.ClientSize.Width - 4;
            var b = new Rectangle(
                nodeB.Left,
                nodeB.Top,
                Math.Max(40, drawRight - nodeB.Left),
                nodeB.Height);

            // --- 背景 ---
            bool selected = (e.State & TreeNodeStates.Selected) != 0;
            using (var bg = new SolidBrush(selected ? SystemColors.Highlight : _treeFlow.BackColor))
                g.FillRectangle(bg, b);
            // 新增：AsChild 高亮背景（拖拽中，未出错时）
            if (_dragPreviewNode == tn && _dragPreviewIsChild && !_dragPreviewHasError)
            {
                using (var childBg = new SolidBrush(Color.FromArgb(60, 100, 149, 237)))
                    g.FillRectangle(childBg, b);
            }

            // --- 取状态 ---
            NodeRunState state = NodeRunState.NotRun;
            double elapsed = 0;
            ValidationLevel vlevel = ValidationLevel.None;

            if (m != null && !string.IsNullOrEmpty(m.NodeId))
            {
                _runStateCache.TryGetValue(m.NodeId, out state);
                _runElapsedCache.TryGetValue(m.NodeId, out elapsed);
                _validationCache.TryGetValue(m.NodeId, out vlevel);
            }
            // --- 文字颜色 ---
            Color textColor;
            if (m != null && m.OperatorType == "Root")
            {
                textColor = Color.DarkSlateBlue;
            }
            else
            {
                switch (state)
                {
                    case NodeRunState.Running: textColor = Color.DodgerBlue; break;
                    case NodeRunState.Success: textColor = Color.Green; break;
                    case NodeRunState.Failed: textColor = Color.Red; break;
                    case NodeRunState.Skipped: textColor = Color.DarkOrange; break;
                    default: textColor = Color.Black; break;
                }
            }

            if (vlevel == ValidationLevel.Error) textColor = Color.Red;
            if (m != null && !m.Enabled) textColor = Color.Gray;
            if (selected) textColor = SystemColors.HighlightText; // 鼠标选中强制白色
            // ============================================================
            // 文本起始位置：跳过复选框宽度（若启用）
            // ============================================================
            int textLeft = b.Left + (_treeFlow.CheckBoxes ? 20 : 2);

            // --- 断点红点：文本左侧 8x8，然后文本再右移 12 ---
            if (m != null && m.IsBreakpoint)
            {
                using (var br = new SolidBrush(Color.Red))
                    g.FillEllipse(br, textLeft, b.Top + b.Height / 2 - 4, 8, 8);
                textLeft += 12;
            }

            // --- 校验图标预留右侧宽度 ---
            int rightPad = vlevel == ValidationLevel.None ? 6 : 22;

            // --- 文本：给足宽度，不要 EndEllipsis ---
            string text = BuildNodeText(m, state, elapsed);
            var textRect = new Rectangle(
                textLeft,
                b.Top,
                Math.Max(10, b.Right - textLeft - rightPad),
                b.Height);
            // 【新增】执行指针：在文字前面画一个 ▶ 箭头
            bool isCursor = (m != null && m.NodeId == _currentCursorNodeId);
            if (isCursor)
            {
                text = "▶ " + text;
                if (!selected) textColor = Color.DodgerBlue; // 如果在运行，且未被选中，显示蓝色箭头指示
            }
            TextRenderer.DrawText(
                g, text, tn.TreeView.Font, textRect, textColor,
                TextFormatFlags.Left
                | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding);  
            // 去掉 padding 边距，避免最后一字被吞
           
            // --- 校验图标：右对齐 ---
            if (vlevel != ValidationLevel.None)
            {
                string mark = vlevel == ValidationLevel.Error ? "!" : "?";
                Color markColor = vlevel == ValidationLevel.Error ? Color.Red : Color.DarkOrange;
                var markRect = new Rectangle(b.Right - 18, b.Top, 16, b.Height);
                TextRenderer.DrawText(
                    g, mark, tn.TreeView.Font, markRect, markColor,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }

            // --- 拖拽预览 ---
            if (_dragPreviewNode == tn)
            {
                if (_dragPreviewHasError)
                {
                    // 非法落点：红框
                    using (var pen = new Pen(Color.Red, 2))
                        g.DrawRectangle(pen, b.Left, b.Top, b.Width - 1, b.Height - 1);
                }
                else if (_dragPreviewIsChild)
                {
                    // AsChild：蓝框（背景已在上方高亮）
                    using (var pen = new Pen(Color.DodgerBlue, 2))
                        g.DrawRectangle(pen, b.Left, b.Top, b.Width - 1, b.Height - 1);
                }
                else
                {
                    // Before / After：横线
                    using (var pen = new Pen(Color.Blue, 2))
                    {
                        if (_dragPreviewIsLineBefore)
                            g.DrawLine(pen, b.Left, b.Top, b.Right, b.Top);
                        else
                            g.DrawLine(pen, b.Left, b.Bottom - 1, b.Right, b.Bottom - 1);
                    }
                }
            }
        }

        // ============================================================
        // 节点文本合成
        // 格式：{DisplayName}[状态]{耗时}ms
        // ============================================================
        private string BuildNodeText(FlowNodeModel m, NodeRunState state, double elapsed)
        {
            if (m == null) return "(null)";

            string suffix;
            switch (state)
            {
                case NodeRunState.Running: suffix = "[运行中]"; break;
                case NodeRunState.Success: suffix = string.Format("[OK]{0:F1}ms", elapsed); break;
                case NodeRunState.Failed: suffix = string.Format("[NG]{0:F1}ms", elapsed); break;
                case NodeRunState.Skipped: suffix = "[跳过]"; break;
                default: suffix = ""; break;
            }

            string name = string.IsNullOrEmpty(m.DisplayName) ? m.OperatorType : m.DisplayName;
            return string.IsNullOrEmpty(suffix) ? name : $"{name} {suffix}";
        }

        /// <summary>
        /// 根据缓存刷新 TreeNode.Text。
        /// </summary>
        private void RefreshNodeText(TreeNode tn)
        {
            var m = tn?.Tag as FlowNodeModel;
            if (m == null) return;

            NodeRunState state = NodeRunState.NotRun;
            double elapsed = 0;
            if (!string.IsNullOrEmpty(m.NodeId))
            {
                _runStateCache.TryGetValue(m.NodeId, out state);
                _runElapsedCache.TryGetValue(m.NodeId, out elapsed);
            }

            // 保持“占位长文本”，让 TreeView 始终按最长宽度测
            string display = !string.IsNullOrEmpty(m.DisplayName) ? m.DisplayName : m.OperatorType;
            tn.Text = display + " [运行中]0000ms";

            // 悬停 tooltip 显示实际状态文本
            tn.ToolTipText = BuildNodeText(m, state, elapsed);

            var tv = tn.TreeView;
            if (tv != null)
            {
                tv.BeginUpdate();
                tv.EndUpdate();
            }
        }

        // ============================================================
        // 对外接口：设置节点运行状态
        // ============================================================
        public void SetNodeState(string nodeId, NodeRunState state, double elapsedMs)
        {
            if (string.IsNullOrEmpty(nodeId)) return;

            _runStateCache[nodeId] = state;
            _runElapsedCache[nodeId] = elapsedMs;

            if (_nodeIndex.TryGetValue(nodeId, out var tn))
            {
                RefreshNodeText(tn);
                _treeFlow.Invalidate();
            }
        }

        // ============================================================
        // 对外接口：设置节点校验级别
        // ============================================================
        public void SetNodeValidation(string nodeId, ValidationLevel level, string message)
        {
            if (string.IsNullOrEmpty(nodeId)) return;

            _validationCache[nodeId] = level;

            if (_nodeIndex.TryGetValue(nodeId, out var tn))
            {
                RefreshNodeText(tn);
                _treeFlow.Invalidate();
            }
        }
        // ============================================================
        // P2：全量流程校验
        // ============================================================
        public void ValidateFlow()
        {
            if (_rootFlow == null) return;
            _validationCache.Clear();
            var reachableVars = new List<string>();
            ValidateNodeRecursive(_rootFlow, reachableVars);

            if (_treeFlow != null && !_treeFlow.IsDisposed)
                _treeFlow.Invalidate();
        }

        private void ValidateNodeRecursive(FlowNodeModel node, List<string> reachableVars)
        {
            if (node == null) return;

            if (node.OperatorType != "Root")
            {
                var meta = OperatorRegistry.GetOperator(node.OperatorType);

                if (meta == null)
                {
                    EscalateValidation(node.NodeId, ValidationLevel.Error);
                }
                else
                {
                    // 输入端口绑定检查
                    foreach (var port in meta.Inputs)
                    {
                        string boundVar = null;
                        if (node.InputBindings != null)
                            node.InputBindings.TryGetValue(port.Name, out boundVar);

                        if (string.IsNullOrEmpty(boundVar))
                        {
                            if (port.Required)
                                EscalateValidation(node.NodeId, ValidationLevel.Error);
                        }
                        else if (!reachableVars.Contains(boundVar))
                        {
                            EscalateValidation(node.NodeId, ValidationLevel.Warning);
                        }
                    }

                    // 执行器检查
                    if (!OperatorExecutorRegistry.IsSupported(node.OperatorType))
                        EscalateValidation(node.NodeId, ValidationLevel.Warning);
                }
            }

            // 当前节点输出加入可达集合
            if (node.OutputBindings != null)
            {
                foreach (var v in node.OutputBindings.Values)
                    if (!string.IsNullOrEmpty(v) && !reachableVars.Contains(v))
                        reachableVars.Add(v);
            }

            if (node.Children != null)
                foreach (var c in node.Children)
                    ValidateNodeRecursive(c, reachableVars);
        }

        private void EscalateValidation(string nodeId, ValidationLevel level)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            ValidationLevel cur;
            if (_validationCache.TryGetValue(nodeId, out cur))
            {
                if ((int)level > (int)cur) _validationCache[nodeId] = level;
            }
            else
            {
                _validationCache[nodeId] = level;
            }
        }

        public bool HasValidationError()
        {
            foreach (var kv in _validationCache)
                if (kv.Value == ValidationLevel.Error) return true;
            return false;
        }

        private void ValidateFlowAndLog()
        {
            ValidateFlow();
            int errors = 0, warnings = 0;
            foreach (var kv in _validationCache)
            {
                if (kv.Value == ValidationLevel.Error) errors++;
                else if (kv.Value == ValidationLevel.Warning) warnings++;
            }
            if (errors > 0 || warnings > 0)
                Log("校验: " + errors + " 个错误, " + warnings + " 个警告");
            else
                Log("校验: 通过");
        }

        // ============================================================
        // P1：变量表刷新（执行期 → DataGridView）
        // ============================================================
        private void RefreshVariableGrid()
        {
            if (_gridVariables == null) return;
            _gridVariables.Rows.Clear();
            if (_executionContext == null) return;

            foreach (var name in _executionContext.GetVariableNames())
            {
                var v = _executionContext.GetVariable(name);
                string type = v == null ? "-" : v.GetType().Name;
                string val;
                if (v == null) val = "-";
                else if (v is HObject) val = "<HObject>";
                else val = v.ToString();
                _gridVariables.Rows.Add(name, type, val, "-");
            }
        }
    }
}

