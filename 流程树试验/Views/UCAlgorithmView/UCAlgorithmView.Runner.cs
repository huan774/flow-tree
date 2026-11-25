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

namespace 流程树试验.Views.UCAlgorithmView
{
    public partial class UCAlgorithmView
    {
        private List<FlowNodeModel> _runScope;
        private int _runScopeIndex = 0;
        private bool _runLoop = false;
        private int _errorNodeIndex = -1; // 记录报错的节点索引

        private void StartRun(bool loop)
        {
          
            ShapeMatchExecutor.ResetDynamicModel = true;

            if (_isRunning)
            {
                Log("正在运行中，请先停止");
                return;
            }

            // 1. 计算执行集合（永远是全量）
            var scope = ComputeExecSet(_rootFlow);
            if (scope == null || scope.Count == 0)
            {
                UpdateStatus("无可执行节点");
                return;
            }

            // 2. 判断起点
            if (_errorNodeIndex >= 0 && _errorNodeIndex < scope.Count)
            {
                // 之前报错了，从报错处继续跑
                _runScopeIndex = _errorNodeIndex;
                _errorNodeIndex = -1; // 清空报错标记
                Log("从报错节点继续运行...");
            }
            else
            {
                // 全新运行，彻底重置
                _runScopeIndex = 0;

                // 【核心修复】彻底清空黑板，包括叠加文字和所有旧图
                _executionContext.Clear();
                var flowCtx = _executionContext as FlowExecutionContext;
                if (flowCtx != null) flowCtx.Overlays.Clear();

                _runStateCache.Clear();
                _runElapsedCache.Clear();
                _validationCache.Clear();
                _currentCursorNodeId = null;

                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.ResetState();
            }

            _runScope = scope;
            _runLoop = loop;
            _isRunning = true;

            UpdateStatus(loop ? "循环运行中" : "运行中");
            _autoRunTimer.Start();
        }

        private void StopRun()
        {
            _isRunning = false;
            _autoRunTimer.Stop();
            UpdateStatus("已停止");
            Log("已停止");
        }

        private void OnAutoRunTick()
        {
            if (!_isRunning) return;

            // 判断是否跑完
            if (_runScope == null || _runScopeIndex >= _runScope.Count)
            {
                // 跑完一轮，提交图源游标（循环读图专用）
                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.Commit();

                if (_runLoop)
                {
                    // 循环模式：清空状态，指针归 0
                    _runScopeIndex = 0;
                    _currentCursorNodeId = null;
                    foreach (var n in _runScope)
                    {
                        _runStateCache[n.NodeId] = NodeRunState.NotRun;
                        TreeNode tn;
                        if (_nodeIndex.TryGetValue(n.NodeId, out tn)) RefreshNodeText(tn);
                    }
                    _treeFlow.Invalidate();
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
            if (_isRunning)
            {
                _isRunning = false;
                _autoRunTimer.Stop();
            }

            // 如果从头开始，或者已经跑到了结尾，重置状态
            if (_runScope == null || _errorNodeIndex >= 0 || _runScopeIndex >= _runScope.Count)
            {
                var scope = ComputeExecSet(_rootFlow);
                if (scope == null || scope.Count == 0) return;

                _runScope = scope;
                _runScopeIndex = 0;
                _errorNodeIndex = -1;
                _executionContext.Clear();
                _runStateCache.Clear();
                _currentCursorNodeId = null;

                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.ResetState();
            }

            ExecuteOneStepCore();

            // 单步走完后，如果发现已经走到头了，清空指针，方便下次重新单步
            if (_runScopeIndex >= _runScope.Count)
            {
                _currentCursorNodeId = null;
                UpdateStatus("单步执行完毕");
                _treeFlow.Invalidate();
            }
            else
            {
                UpdateStatus("暂停（单步）");
            }
        }
        private void ExecuteOneStepCore()
        {
            if (_runScope == null || _runScopeIndex >= _runScope.Count) return;

            var cur = _runScope[_runScopeIndex];

            if (!cur.Enabled)
            {
                SetNodeState(cur.NodeId, NodeRunState.Skipped, 0);
                Log("[跳过] " + cur.DisplayName);
                _runScopeIndex++;
                return;
            }

            _currentCursorNodeId = cur.NodeId;
            SetNodeState(cur.NodeId, NodeRunState.Running, 0);
            Log("[运行] " + cur.DisplayName);

            double elapsed = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool ok = true;
            string errMsg = null;

            try
            {
                var executor = OperatorExecutorRegistry.Get(cur.OperatorType);
                if (executor == null) throw new NotSupportedException("未实现执行器: " + cur.OperatorType);
                executor.Execute(cur, _executionContext);
            }
            catch (Exception ex)
            {
                if (ex is System.IO.EndOfStreamException)
                {
                    SetNodeState(cur.NodeId, NodeRunState.Success, 0);
                    _isRunning = false;
                    _autoRunTimer.Stop();
                    UpdateStatus("图像读取完毕，运行结束");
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
                ShowNodeOutput(cur);
                RefreshVariableGrid();
                _runScopeIndex++;
            }
            else
            {
                SetNodeState(cur.NodeId, NodeRunState.Failed, elapsed);
                Log("[失败] " + cur.DisplayName + ": " + errMsg);

                // 【报错阻断机制】记录报错位置，停止引擎，弹窗
                _isRunning = false;
                _isPanning = false;
                _autoRunTimer.Stop();
                _errorNodeIndex = _runScopeIndex; // 下一次从这里跑
                UpdateStatus("运行中断（节点失败）");
                MessageBox.Show("节点 [" + cur.DisplayName + "] 执行失败：\n" + errMsg + "\n\n请调整参数后再次点击【运行】。", "运行报错", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FinishRun()
        {
            _isRunning = false;
            _autoRunTimer.Stop();
            _currentCursorNodeId = null;
            _errorNodeIndex = -1; // 正常跑完，清空报错点
            _treeFlow.Invalidate();
            UpdateStatus("运行结束");
            Log("运行结束");
        }

        // 简化版 DFS：扒平流程树
        private List<FlowNodeModel> ComputeExecSet(FlowNodeModel root)
        {
            var result = new List<FlowNodeModel>();
            if (root == null) return result;
            CollectModelDfs(root, result);
            result.Remove(root); // 不要 Root
            return result;
        }

        private void CollectModelDfs(FlowNodeModel node, List<FlowNodeModel> list)
        {
            if (node == null) return;
            list.Add(node);
            if (node.Children != null)
                foreach (var c in node.Children) CollectModelDfs(c, list);
        }
    }
}