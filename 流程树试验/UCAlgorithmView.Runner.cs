using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;
using 流程树试验.Operators;
using 流程树试验.Operators.Implementatioons;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;

namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    {
        //执行有序列表
        private List<FlowNodeModel> _runScope;
        // 当前执行范围的索引，执行标记
        private int _runScopeIndex = 0;
        // 当前执行的节点游标（仅用于绘制箭头，不改变 SelectedNode）
        private string _runTargetId = null;
        // 是否暂停
        private bool _runPaused = false;
        // 循环开关
        private bool _runLoop = false;

        private void StartRun(string targetId, bool loop)
        {
            // 【新增】重置动态模型缓存，防止中途修改状态残留
            ShapeMatchExecutor.ResetDynamicModel = true;

            StopDrawROI(); // 跑之前把交互框收起来
            // 1. 如果当前处于暂停状态（比如单步或断点），点运行等于继续
            if (_isRunning && _runPaused)
            {
                ContinueRun();
                return;
            }

            if (_isRunning && !_runPaused)
            {
                Log("正在运行中，请先停止");
                return;
            }

            // 2. 计算执行范围
            var scope = ComputeExecSet(_rootFlow, targetId);
            if (scope == null || scope.Count == 0)
            {
                UpdateStatus("无可执行节点");
                return;
            }

            // 3. 判断是否为“重试”或“增量”。如果黑板里有图，且不是全新启动，不清空黑板
            bool isRetry = _executionContext.HasVariable("Image1");
            if (!isRetry)
            {
                _executionContext.Clear();
                // 只有彻底重头跑，才重置所有状态缓存和游标
                _runStateCache.Clear();
                _runElapsedCache.Clear();
                _validationCache.Clear();
                _currentCursorNodeId = null;

                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.ResetState();
            }

            BeginRunWithScope(scope, loop, targetId);
        }

        private void BeginRunWithScope(List<FlowNodeModel> scope, bool loop, string targetId)
        {
            _runScope = scope;
            _runTargetId = targetId;
            _runLoop = loop;
            _runScopeIndex = 0;
            _runPaused = false;
            _isRunning = true;

            UpdateScopeLabel();
            UpdateStatus(loop ? "循环运行中" : "运行中");
            if (_lblElapsed != null) _lblElapsed.Text = "耗时: 0ms";

            _autoRunTimer.Start();
        }

        private void StopRun()
        {
            if (!_isRunning && !_runPaused)
            {
                UpdateStatus("已停止");
                return;
            }

            _isRunning = false;
            _runPaused = false;
            _autoRunTimer.Stop();
            // 停止不清黑板，保留最后状态供查看
            UpdateStatus("已停止");
            Log("已停止");
        }

        private void ContinueRun()
        {
            if (!_isRunning) return;
            if (!_runPaused) return;
            _runPaused = false;
            UpdateStatus(_runLoop ? "循环运行中" : "运行中");
            Log("继续运行");
            _autoRunTimer.Start();
        }

        private void OnAutoRunTick()
        {
            if (!_isRunning || _runPaused) return;

            if (_runScope == null || _runScopeIndex >= _runScope.Count)
            {
                // 一轮全部跑完，提交图源游标
                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.Commit();

                if (_runLoop)
                {
                    ResetScopeState();
                    _runScopeIndex = 0;
                    _currentCursorNodeId = null;
                    UpdateStatus("循环中（下一轮）");
                    Log("--- 进入下一轮 ---");
                    return;
                }
                else
                {
                    FinishRun();
                    return;
                }
            }

            ExecuteOneStepCore();
        }

        private void DoManualStep()
        {
            if (!_isRunning)
            {
                var scope = ComputeExecSet(_rootFlow, null);
                if (scope == null || scope.Count == 0) return;

                _executionContext.Clear();
                _runStateCache.Clear();
                _currentCursorNodeId = null;
                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.ResetState();

                _runScope = scope;
                _runTargetId = null;
                _runLoop = false;
                _runScopeIndex = 0;
                _runPaused = false;
                _isRunning = true;
                UpdateScopeLabel();
                UpdateStatus("单步模式");
                _autoRunTimer.Stop();
            }
            else
            {
                _autoRunTimer.Stop();
            }

            if (_runScope == null || _runScopeIndex >= _runScope.Count)
            {
                FinishRun();
                return;
            }

            ExecuteOneStepCore();
            _runPaused = true;
            UpdateStatus("暂停（单步）");
        }

        private void RunFromSelected()
        {
            var id = SelectedNodeId;
            if (string.IsNullOrEmpty(id))
            {
                Log("请先选中一个节点");
                return;
            }

            var scope = ComputeExecFrom(_rootFlow, id);
            if (scope == null || scope.Count == 0)
            {
                Log("无法从该节点开始执行");
                return;
            }
            BeginRunWithScope(scope, _chkLoop != null && _chkLoop.Checked, id);
        }

        private void ExecuteOneStepCore()
        {
            if (_runScope == null || _runScopeIndex >= _runScope.Count) return;

            var cur = _runScope[_runScopeIndex];

            // 【新增】每轮开始前，清空上一帧的叠加文字
            if (_runScopeIndex == 0)
            {
                var flowCtx = _executionContext as FlowExecutionContext;
                if (flowCtx != null) flowCtx.Overlays.Clear();
            }

            if (!cur.Enabled)
            {
                SetNodeState(cur.NodeId, NodeRunState.Skipped, 0);
                Log("[跳过] " + cur.DisplayName);
                _runScopeIndex++;
                return;
            }

            if (cur.IsBreakpoint && _autoRunTimer.Enabled && !_runPaused)
            {
                _runPaused = true;
                _autoRunTimer.Stop();
                SetNodeState(cur.NodeId, NodeRunState.Running, 0);
                UpdateStatus("暂停（断点）");
                Log("[断点] " + cur.DisplayName);
                return;
            }

            // 【关键修复】设置执行指针（不改变 SelectedNode，只用于绘制）
            _currentCursorNodeId = cur.NodeId;

            SetNodeState(cur.NodeId, NodeRunState.Running, 0);
            if (_lblCurrentNode != null) _lblCurrentNode.Text = "当前: " + cur.DisplayName;
            Log("[运行] " + cur.DisplayName);

            double elapsed = 0;
            bool ok = true;
            string errMsg = null;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var executor = OperatorExecutorRegistry.Get(cur.OperatorType);
                if (executor == null)
                    throw new NotSupportedException("未实现算子执行器: " + cur.OperatorType);
                executor.Execute(cur, _executionContext);
            }
            catch (Exception ex)
            {
                if (ex is System.IO.EndOfStreamException)
                {
                    SetNodeState(cur.NodeId, NodeRunState.Success, 0);
                    _isRunning = false;
                    _runPaused = false;
                    _autoRunTimer.Stop();
                    UpdateStatus("图像读取完毕，运行结束");
                    Log("所有图片处理完成，自动停止");
                    return;
                }
                ok = false;
                errMsg = ex.Message;
            }
            finally
            {
                sw.Stop();
                elapsed = sw.Elapsed.TotalMilliseconds;
            }

            if (ok)
            {
                SetNodeState(cur.NodeId, NodeRunState.Success, elapsed);
                Log(string.Format("[完成] {0} ({1:F1}ms)", cur.DisplayName, sw.Elapsed.TotalMilliseconds));
                ShowNodeOutput(cur);
            }
            else
            {
                SetNodeState(cur.NodeId, NodeRunState.Failed, elapsed);
                Log(string.Format("[失败] {0}: {1}", cur.DisplayName, errMsg));
                _isRunning = false;
                _runPaused = true; // 中断并进入暂停态
                _autoRunTimer.Stop();
                UpdateStatus("运行中断（节点失败）");
                return;
            }

            RefreshVariableGrid();
            _runScopeIndex++;
        }

        private void FinishRun()
        {
            _isRunning = false;
            _runPaused = false;
            _autoRunTimer.Stop();
            _currentCursorNodeId = null; // 跑完清除指针箭头
            if (_treeFlow != null) _treeFlow.Invalidate();
            UpdateStatus("运行结束");
            Log("运行结束");
        }

        private void ResetScopeState()
        {
            if (_runScope == null) return;
            foreach (var n in _runScope)
            {
                if (n == null || string.IsNullOrEmpty(n.NodeId)) continue;
                _runStateCache[n.NodeId] = NodeRunState.NotRun;
                _runElapsedCache[n.NodeId] = 0;
                TreeNode tn;
                if (_nodeIndex.TryGetValue(n.NodeId, out tn) && tn != null)
                    RefreshNodeText(tn);
            }
            if (_treeFlow != null) _treeFlow.Invalidate();
        }

        private void ResetStatesOutsideScope(List<FlowNodeModel> scope)
        {
            var scopeIds = new HashSet<string>();
            if (scope != null)
                foreach (var n in scope)
                    if (n != null && !string.IsNullOrEmpty(n.NodeId)) scopeIds.Add(n.NodeId);

            var toReset = new List<string>();
            foreach (var kv in _runStateCache)
            {
                if (!scopeIds.Contains(kv.Key)) toReset.Add(kv.Key);
            }
            foreach (var id in toReset)
            {
                _runStateCache[id] = NodeRunState.NotRun;
                _runElapsedCache[id] = 0;
                TreeNode tn;
                if (_nodeIndex.TryGetValue(id, out tn) && tn != null)
                    RefreshNodeText(tn);
            }
            if (_treeFlow != null) _treeFlow.Invalidate();
        }

        private List<FlowNodeModel> ComputeExecSet(FlowNodeModel root, string targetId)
        {
            var result = new List<FlowNodeModel>();
            if (root == null) return result;
            if (string.IsNullOrEmpty(targetId))
            {
                CollectModelDfs(root, result);
                result.Remove(root);
                return result;
            }
            var path = new List<FlowNodeModel>();
            if (!FindPath(root, targetId, path)) return result;

            for (int i = 1; i < path.Count; i++)
            {
                var parent = path[i - 1];
                var node = path[i];
                int idx = parent.Children.FindIndex(c => c.NodeId == node.NodeId);
                if (idx < 0) idx = parent.Children.Count;
                for (int j = 0; j < idx; j++)
                    AddSubtree(parent.Children[j], result);
                result.Add(node);
            }
            return result;
        }

        private List<FlowNodeModel> ComputeExecFrom(FlowNodeModel root, string startId)
        {
            var result = new List<FlowNodeModel>();
            if (root == null || string.IsNullOrEmpty(startId)) return result;
            var all = new List<FlowNodeModel>();
            CollectModelDfs(root, all);
            all.Remove(root);
            int start = -1;
            for (int i = 0; i < all.Count; i++) { if (all[i].NodeId == startId) { start = i; break; } }
            if (start < 0) return result;
            for (int i = start; i < all.Count; i++) result.Add(all[i]);
            return result;
        }

        private void CollectModelDfs(FlowNodeModel node, List<FlowNodeModel> list)
        {
            if (node == null || list == null) return;
            list.Add(node);
            if (node.Children != null)
                foreach (var c in node.Children) CollectModelDfs(c, list);
        }

        private void AddSubtree(FlowNodeModel node, List<FlowNodeModel> list)
        {
            if (node == null || list == null) return;
            list.Add(node);
            if (node.Children != null)
                foreach (var c in node.Children) AddSubtree(c, list);
        }

        private bool FindPath(FlowNodeModel node, string targetId, List<FlowNodeModel> path)
        {
            if (node == null) return false;
            path.Add(node);
            if (node.NodeId == targetId) return true;
            if (node.Children != null)
                foreach (var c in node.Children)
                    if (FindPath(c, targetId, path)) return true;
            path.RemoveAt(path.Count - 1);
            return false;
        }

        private void UpdateScopeLabel()
        {
            if (_lblScope == null) return;
            if (_runScope == null || _runScope.Count == 0)
            {
                _lblScope.Text = "范围: -";
                return;
            }
            if (string.IsNullOrEmpty(_runTargetId))
            {
                _lblScope.Text = "范围: 全流程 (" + _runScope.Count + " 节点)";
            }
            else
            {
                var target = _runScope[_runScope.Count - 1];
                string name = !string.IsNullOrEmpty(target.DisplayName) ? target.DisplayName : target.OperatorType;
                _lblScope.Text = "范围: 到「" + name + "」(" + _runScope.Count + " 节点)";
            }
        }

        private void RunPreviewToSelected()
        {
            if (_rootFlow == null || _isRunning) return;
            string targetId = SelectedNodeId;
            if (string.IsNullOrEmpty(targetId)) return;

            var scope = ComputeExecSet(_rootFlow, targetId);
            if (scope == null || scope.Count == 0) return;

            ResetStatesOutsideScope(scope);

            foreach (var node in scope)
            {
                if (!node.Enabled) continue;

                if (node.OperatorType == "ImageSource")
                {
                    string outVar = node.OutputBindings.ContainsKey("Image") ? node.OutputBindings["Image"] : null;
                    if (!string.IsNullOrEmpty(outVar) && _executionContext.HasVariable(outVar))
                    {
                        continue;
                    }
                }

                try
                {
                    var executor = OperatorExecutorRegistry.Get(node.OperatorType);
                    if (executor != null)
                    {
                        executor.Execute(node, _executionContext);
                        SetNodeState(node.NodeId, NodeRunState.Success, 0);
                    }
                }
                catch (Exception ex)
                {
                    SetNodeState(node.NodeId, NodeRunState.Failed, 0);
                    UpdateStatus("预览失败: " + node.DisplayName + " (" + ex.Message + ")");
                    return;
                }
            }

            RefreshVariableGrid();
            var targetNode = scope[scope.Count - 1];
            ShowNodeOutput(targetNode);
            if (_treeFlow != null) _treeFlow.Invalidate();
        }
    }
}

