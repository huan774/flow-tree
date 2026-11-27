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

        /// <summary>
        /// 手动单步：每次点击只推进一个节点。
        /// 上一轮已走完时，仅在【循环】勾选的情况下回绕——一次点击完成「换下一张图 + 执行第 1 个节点」；
        /// 未勾选则停在末尾并提示，不再自动回绕。
        /// </summary>
        private void DoManualStep()
        {
            // 单步等价于「暂停 + 走一步」，先停掉连续运行的 Timer
            if (_isRunning)
            {
                _isRunning = false;
                _autoRunTimer.Stop();
            }

            // 跟随【循环】勾选框：只有勾选了循环，才允许「一轮结束后再来一轮」
            bool loop = _chkLoop != null && _chkLoop.Checked;

            // 情形一：尚未启动 或 上次报错需要重试 —— 必须重建执行集合，索引从 0 开始
            bool needRebuild = _runScope == null || _errorNodeIndex >= 0;

            // 情形二：上一轮已经走到末尾（含目录读图结束）。
            // 必须排除「有报错待重试」：报错停在最后一个节点时索引同样等于 Count，
            // 若不清除会误判为流程已结束，导致无法重试该节点。
            bool roundFinished = _runScope != null && _errorNodeIndex < 0 && _runScopeIndex >= _runScope.Count;

            // 一轮已结束但未勾选循环：停在末尾，不回绕、不执行任何节点
            if (roundFinished && !loop)
            {
                _currentCursorNodeId = null;
                UpdateStatus("已到流程末尾（未勾选循环，不再回绕）");
                Log("单步：已到流程末尾（未勾选循环，不再回绕）");
                _treeFlow.Invalidate();
                return;
            }

            if (needRebuild)
            {
                // 首次执行 / 报错重试：保持原有语义，清黑板并从第 1 个节点开始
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
            else if (roundFinished)
            {
                // 一轮走完且勾选了循环：先推进图源目录游标，否则读到的还是同一张图。
                // ImageSourceExecutor.Execute 只读当前索引、不递增，必须靠 Commit 才能真正换图。
                var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                if (imgSource != null) imgSource.Commit();

                _runScope = ComputeExecSet(_rootFlow);
                _runScopeIndex = 0;
                _errorNodeIndex = -1;
                _currentCursorNodeId = null;

                Log("单步：本轮结束，换下一张图并执行第 1 个节点");
            }
            else
            {
                // 拖入新算子 / 流程中途：按真实树重算集合并保持进度，不再从头开始。
                // 注意此处不能清 _currentCursorNodeId，否则 SyncRunScope 无法定位而回到开头。
                SyncRunScope();
            }

            ExecuteOneStepCore();

            // 单步走完后，如果发现已经走到头了，清空指针，方便下次重新单步
            if (_runScopeIndex >= _runScope.Count)
            {
                // 不清 _currentCursorNodeId：保留 ▶ 停在最后一个已执行节点。
                // 否则之后再拖入新算子时游标为空，SyncRunScope 会定位回 0 而重新从头执行。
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
                    // 目录读完：把本轮标记为结束（游标推到末尾），避免再次单步时重复执行同一个 ImageSource。
                    // ImageSourceExecutor.Execute 只读当前索引、不递增，重复执行会白白多消耗一张图。
                    _runScopeIndex = _runScope.Count;
                    _currentCursorNodeId = null;
                    _errorNodeIndex = -1;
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
                _errorNodeIndex = -1; // 成功即视为错误已恢复，避免陈旧标记让 StartRun 误入续跑分支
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

        /// <summary>
        /// 按当前流程树重算执行集合，并把执行索引重新定位到「下一个待执行」位置。
        /// 只调整 _runScope / _runScopeIndex / _errorNodeIndex 三个字段，
        /// 不重置执行游标（_currentCursorNodeId）、不清空变量黑板，因此已产出的变量与图像继续可用。
        /// 该方法幂等，可在每次执行入口重复调用。
        /// </summary>
        private void SyncRunScope()
        {
            // 必须在重算前取：方法尾部会把 _errorNodeIndex 清零，之后就无法判断「上次是失败中断」了
            bool retrySameNode = _errorNodeIndex >= 0;

            // 增量重算：拖入/删除算子后集合长度会变化，这里每次都按真实树刷新
            var newScope = ComputeExecSet(_rootFlow);
            _runScope = newScope;

            int target = 0;
            if (!string.IsNullOrEmpty(_currentCursorNodeId))
            {
                // 用 NodeId 而非旧索引定位，天然兼容中间插入/删除造成的索引偏移
                int i = newScope.FindIndex(n => n != null && n.NodeId == _currentCursorNodeId);
                if (i >= 0)
                    target = retrySameNode ? i : i + 1; // 上次失败 → 原地重试该节点；正常 → 推进到下一个
                else
                    target = _runScopeIndex;            // 游标节点已被删除：沿用旧索引
            }

            // 幂等自愈：任何越界都夹紧到合法范围，不抛异常打断交互
            if (target < 0) target = 0;
            if (target > newScope.Count) target = newScope.Count;

            _runScopeIndex = target;
            _errorNodeIndex = -1; // 失败标记只生效一次，避免污染后续 StartRun 的恢复分支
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