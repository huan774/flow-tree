using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;


namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    {
        // ============================================================
        // 拖拽数据格式（区分工具箱拖入 / 树内移动）
        // ============================================================
        private const string DRAG_FORMAT_OP = "UCAlgorithmView.OperatorType";
        private const string DRAG_FORMAT_NODE = "UCAlgorithmView.NodeId";

        private bool _invalidatePending = false;

        // ============================================================
        // 落点信息
        // ============================================================
        private sealed class DropTargetInfo
        {
            public TreeNode Target;
            public DropPosition Position;
            public bool HasError;
            public bool IsAppendToRoot;
        }

        // ============================================================
        // 合法落点判断
        // ============================================================
        /// <summary>该节点能否作为"父"接受子节点：Root 或逻辑类（Condition/Loop/Parallel/TryCatch）。</summary>
        private bool CanAcceptChildren(FlowNodeModel model)
        {
            if (model == null) return false;
            if (model.OperatorType == "Root") return true;

            var meta = OperatorRegistry.GetOperator(model.OperatorType);
            if (meta != null && meta.Category == "逻辑") return true;

            if (model.OperatorType == "Condition" ||
                model.OperatorType == "Loop" ||
                model.OperatorType == "Parallel" ||
                model.OperatorType == "TryCatch")
                return true;

            return false;
        }

        /// <summary>node 是否为 ancestor 的后代。</summary>
        private bool IsDescendantOf(FlowNodeModel node, FlowNodeModel ancestor)
        {
            if (node == null || ancestor == null) return false;
            if (ancestor.Children == null) return false;
            foreach (var c in ancestor.Children)
            {
                if (c == null) continue;
                if (c.NodeId == node.NodeId) return true;
                if (IsDescendantOf(node, c)) return true;
            }
            return false;
        }

        // ============================================================
        // 工具箱：拖动源
        // ============================================================
        private void TreeToolbox_ItemDrag(object sender, ItemDragEventArgs e)
        {
            var tn = e.Item as TreeNode;
            var meta = tn == null ? null : tn.Tag as OperatorMetadata;
            if (meta == null) return;

            var data = new DataObject();
            data.SetData(DRAG_FORMAT_OP, meta.Type);
            _treeToolbox.DoDragDrop(data, DragDropEffects.Copy);
        }

        // ============================================================
        // 流程树：树内拖动源
        // ============================================================
        private void TreeFlow_ItemDrag(object sender, ItemDragEventArgs e)
        {
            if (_isRunning && _runLoop)
            {
                Log("运行中禁止拖动，请先停止");
                return;
            }

            var tn = e.Item as TreeNode;
            if (tn == null) return;
            var model = tn.Tag as FlowNodeModel;
            if (model == null) return;
            if (model.OperatorType == "Root" || tn.Parent == null) return;  // 根不可拖

            var data = new DataObject();
            data.SetData(DRAG_FORMAT_NODE, model.NodeId);
            _treeFlow.DoDragDrop(data, DragDropEffects.Move);
        }

        // ============================================================
        // 拖入
        // ============================================================
        private void TreeFlow_DragEnter(object sender, DragEventArgs e)
        {
            if (_isRunning && _runLoop)
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            bool hasOp = e.Data.GetDataPresent(DRAG_FORMAT_OP);
            bool hasNode = e.Data.GetDataPresent(DRAG_FORMAT_NODE);
            if (!hasOp && !hasNode)
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            e.Effect = hasOp ? DragDropEffects.Copy : DragDropEffects.Move;
        }

        // ============================================================
        // 拖过：变化检测 + 合并刷新（节流）
        // ============================================================
        private void TreeFlow_DragOver(object sender, DragEventArgs e)
        {
            bool hasOp = e.Data.GetDataPresent(DRAG_FORMAT_OP);
            bool hasNode = e.Data.GetDataPresent(DRAG_FORMAT_NODE);

            if ((!hasOp && !hasNode) || (_isRunning && _runLoop))
            {
                e.Effect = DragDropEffects.None;
                if (_dragPreviewNode != null || _dragPreviewHasError || _dragPreviewIsChild)
                    ClearDragPreview();
                return;
            }

            var pt = _treeFlow.PointToClient(new Point(e.X, e.Y));
            string nodeId = null;
            if (hasNode)
            {
                object raw = e.Data.GetData(DRAG_FORMAT_NODE);
                nodeId = raw as string;
            }

            var info = ComputeDropTarget(pt, hasNode, nodeId);

            if (info.HasError)
                e.Effect = DragDropEffects.None;
            else
                e.Effect = hasOp ? DragDropEffects.Copy : DragDropEffects.Move;

            bool changed =
                info.Target != _dragPreviewNode ||
                (info.Position == DropPosition.Before) != _dragPreviewIsLineBefore ||
                (info.Position == DropPosition.AsChild) != _dragPreviewIsChild ||
                info.HasError != _dragPreviewHasError;

            if (!changed) return;

            _dragPreviewNode = info.Target;
            _dragPreviewIsLineBefore = (info.Position == DropPosition.Before);
            _dragPreviewIsChild = (info.Position == DropPosition.AsChild);
            _dragPreviewHasError = info.HasError;

            RequestInvalidate();
        }

        /// <summary>合并刷新：多次请求只触发一次 Invalidate，避免高频重绘闪屏。</summary>
        private void RequestInvalidate()
        {
            if (_treeFlow == null) return;
            if (_invalidatePending) return;
            _invalidatePending = true;

            if (_treeFlow.IsHandleCreated && !_treeFlow.IsDisposed)
            {
                _treeFlow.BeginInvoke((MethodInvoker)delegate
                {
                    _invalidatePending = false;
                    if (_treeFlow != null && !_treeFlow.IsDisposed)
                        _treeFlow.Invalidate();
                });
            }
            else
            {
                _invalidatePending = false;
                if (!_treeFlow.IsDisposed) _treeFlow.Invalidate();
            }
        }

        private void TreeFlow_DragLeave(object sender, EventArgs e)
        {
            ClearDragPreview();
        }

        private void ClearDragPreview()
        {
            bool had = _dragPreviewNode != null || _dragPreviewHasError || _dragPreviewIsChild;
            _dragPreviewNode = null;
            _dragPreviewHasError = false;
            _dragPreviewIsChild = false;
            if (had && _treeFlow != null)
                RequestInvalidate();
        }

        // ============================================================
        // 计算落点
        // ============================================================
        private DropTargetInfo ComputeDropTarget(Point pt, bool isNodeDrag, string nodeId)
        {
            var info = new DropTargetInfo();
            var target = _treeFlow.GetNodeAt(pt);

            if (target == null)
            {
                info.Target = null;
                info.Position = DropPosition.After;
                info.IsAppendToRoot = true;
                return info;
            }

            info.Target = target;
            var b = target.Bounds;

            if (pt.Y < b.Top + b.Height / 3)
            {
                info.Position = DropPosition.Before;
            }
            else if (pt.Y > b.Bottom - b.Height / 3)
            {
                info.Position = DropPosition.After;
            }
            else
            {
                // 中 1/3：能作容器才 AsChild，否则降级为 After
                var targetModel = target.Tag as FlowNodeModel;
                if (targetModel != null && CanAcceptChildren(targetModel))
                    info.Position = DropPosition.AsChild;
                else
                    info.Position = DropPosition.After;
            }

            // 树内拖动合法性：不能拖到自己/自己后代
            if (isNodeDrag && !string.IsNullOrEmpty(nodeId))
            {
                var sourceTn = FindNode(nodeId);
                var source = sourceTn == null ? null : sourceTn.Tag as FlowNodeModel;
                var targetModel = target.Tag as FlowNodeModel;
                if (source != null && targetModel != null)
                {
                    if (source.NodeId == targetModel.NodeId)
                        info.HasError = true;
                    else if (IsDescendantOf(targetModel, source))
                        info.HasError = true;
                }
            }

            return info;
        }

        // ============================================================
        // 拖放
        // ============================================================
        private void TreeFlow_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                if (_isRunning && _runLoop)
                {
                    Log("运行中禁止拖放");
                    return;
                }

                bool hasOp = e.Data.GetDataPresent(DRAG_FORMAT_OP);
                bool hasNode = e.Data.GetDataPresent(DRAG_FORMAT_NODE);
                if (!hasOp && !hasNode) return;

                var pt = _treeFlow.PointToClient(new Point(e.X, e.Y));

                if (hasOp)
                {
                    string opType = e.Data.GetData(DRAG_FORMAT_OP) as string;
                    if (!string.IsNullOrEmpty(opType))
                        HandleOperatorDrop(pt, opType);
                }
                else
                {
                    string nodeId = e.Data.GetData(DRAG_FORMAT_NODE) as string;
                    if (!string.IsNullOrEmpty(nodeId))
                        HandleNodeMove(pt, nodeId);
                }
            }
            finally
            {
                ClearDragPreview();
                if (_treeFlow != null && !_treeFlow.IsDisposed)
                    _treeFlow.Focus();
            }
        }

        // ============================================================
        // 工具箱拖入：插入新节点
        // ============================================================
        private void HandleOperatorDrop(Point pt, string opType)
        {
            var meta = OperatorRegistry.GetOperator(opType);
            if (meta == null || _rootFlow == null) return;

            var info = ComputeDropTarget(pt, false, null);

            var newNode = TreeViewHelper.BuildFlowNode(meta);
            if (newNode == null) return;
            // 【关键修复】自动去重变量名
            TreeViewHelper.MakeBindingsUnique(newNode, _rootFlow);


            if (info.IsAppendToRoot || info.Target == null)
            {
                _rootFlow.Children.Add(newNode);
                if (_treeFlow.Nodes.Count == 0)
                {
                    RefreshFlowTree();
                }
                else
                {
                    var newTn = TreeViewHelper.BuildTreeNode(newNode);
                    _treeFlow.Nodes[0].Nodes.Add(newTn);
                    _treeFlow.Nodes[0].Expand();
                    RebuildIndex();
                    RefreshFlatNodes();
                }
            }
            else
            {
                switch (info.Position)
                {
                    case DropPosition.AsChild:
                        InsertAsChild(info.Target, newNode);
                        break;
                    case DropPosition.Before:
                        InsertSibling(info.Target, newNode, true);
                        break;
                    case DropPosition.After:
                    default:
                        InsertSibling(info.Target, newNode, false);
                        break;
                }
                RebuildIndex();
                RefreshFlatNodes();
            }

            if (_nodeIndex.ContainsKey(newNode.NodeId))
                _treeFlow.SelectedNode = _nodeIndex[newNode.NodeId];

            Log("插入节点: " + meta.DisplayName + " (" + info.Position + ")");
        }

        // ============================================================
        // 树内移动
        // ============================================================
        private void HandleNodeMove(Point pt, string sourceId)
        {
            var sourceTn = FindNode(sourceId);
            if (sourceTn == null) return;
            var sourceModel = sourceTn.Tag as FlowNodeModel;
            if (sourceModel == null) return;
            if (sourceModel.OperatorType == "Root" || sourceTn.Parent == null) return;

            var info = ComputeDropTarget(pt, true, sourceId);
            if (info.HasError)
            {
                Log("无法移动：目标不合法");
                return;
            }

            // 空白区：追加到根末尾
            if (info.IsAppendToRoot || info.Target == null)
            {
                var sourceParentTn = sourceTn.Parent;
                if (sourceParentTn == null) return;
                var sourceParentModel = sourceParentTn.Tag as FlowNodeModel;
                if (sourceParentModel == null || _rootFlow == null) return;

                sourceParentModel.Children.RemoveAll(x => x.NodeId == sourceId);
                _rootFlow.Children.Add(sourceModel);

                sourceTn.Remove();
                if (_treeFlow.Nodes.Count > 0)
                {
                    _treeFlow.Nodes[0].Nodes.Add(sourceTn);
                    _treeFlow.Nodes[0].Expand();
                }

                RebuildIndex();
                RefreshFlatNodes();
                _treeFlow.SelectedNode = sourceTn;
                sourceTn.EnsureVisible();
                Log("移动节点到根末尾");
                return;
            }

            bool moved = MoveNode(sourceTn, sourceModel, info.Target,
                                  info.Target.Tag as FlowNodeModel, info.Position);
            if (moved)
            {
                RebuildIndex();
                RefreshFlatNodes();
                _treeFlow.SelectedNode = sourceTn;
                sourceTn.EnsureVisible();
                Log("移动节点 (" + info.Position + ")");
            }
        }

        // ============================================================
        // 移动实现：先模型、后 TreeNode；TreeNode 不重建，保住 Checked/展开
        // ============================================================
        private bool MoveNode(TreeNode sourceTn, FlowNodeModel sourceModel,
                              TreeNode targetTn, FlowNodeModel targetModel, DropPosition position)
        {
            if (sourceTn == null || sourceModel == null || targetTn == null || targetModel == null) return false;
            if (sourceTn == targetTn) return false;
            if (IsDescendantOf(targetModel, sourceModel)) return false;
            if (sourceTn.Parent == null) return false;

            var sourceParentTn = sourceTn.Parent;
            var sourceParentModel = sourceParentTn.Tag as FlowNodeModel;
            if (sourceParentModel == null) return false;

            // 同父同位置：无操作
            if (position == DropPosition.Before || position == DropPosition.After)
            {
                if (sourceTn.Parent == targetTn.Parent)
                {
                    int sIdx = sourceTn.Index;
                    int tIdx = targetTn.Index;
                    if (sIdx == tIdx) return false;
                    if (position == DropPosition.Before && sIdx == tIdx - 1) return false;
                    if (position == DropPosition.After && sIdx == tIdx + 1) return false;
                }
            }

            if (position == DropPosition.AsChild && !CanAcceptChildren(targetModel))
                return false;

            // ---- 模型侧：先移除 source ----
            sourceParentModel.Children.RemoveAll(x => x.NodeId == sourceModel.NodeId);

            // ---- 模型侧：插入目标位置 ----
            if (position == DropPosition.AsChild)
            {
                targetModel.Children.Add(sourceModel);
            }
            else
            {
                var parentTn = targetTn.Parent;
                if (parentTn == null)
                {
                    sourceParentModel.Children.Add(sourceModel);  // 回滚
                    return false;
                }
                var parentModel = parentTn.Tag as FlowNodeModel;
                if (parentModel == null)
                {
                    sourceParentModel.Children.Add(sourceModel);
                    return false;
                }

                int targetIdx = parentModel.Children.FindIndex(x => x.NodeId == targetModel.NodeId);
                if (targetIdx < 0)
                {
                    sourceParentModel.Children.Add(sourceModel);
                    return false;
                }
                int insertIdx = position == DropPosition.Before ? targetIdx : targetIdx + 1;
                if (insertIdx < 0) insertIdx = 0;
                if (insertIdx > parentModel.Children.Count) insertIdx = parentModel.Children.Count;
                parentModel.Children.Insert(insertIdx, sourceModel);
            }

            // ---- TreeNode 侧：Remove 后按新 Index 插回 ----
            sourceTn.Remove();

            if (position == DropPosition.AsChild)
            {
                targetTn.Nodes.Add(sourceTn);
                targetTn.Expand();
            }
            else
            {
                var parentTn = targetTn.Parent;
                if (parentTn == null) return false;

                int targetTnIdx = targetTn.Index;
                int insertTnIdx = position == DropPosition.Before ? targetTnIdx : targetTnIdx + 1;
                if (insertTnIdx < 0) insertTnIdx = 0;
                if (insertTnIdx > parentTn.Nodes.Count) insertTnIdx = parentTn.Nodes.Count;
                parentTn.Nodes.Insert(insertTnIdx, sourceTn);
            }

            return true;
        }

        // ============================================================
        // 保留：原有插入辅助（HandleOperatorDrop 内使用）
        // ============================================================
        private void AppendToRoot(OperatorMetadata meta)
        {
            var newNode = TreeViewHelper.BuildFlowNode(meta);
            if (newNode == null || _rootFlow == null) return;

            _rootFlow.Children.Add(newNode);

            if (_treeFlow.Nodes.Count == 0)
            {
                RefreshFlowTree();
            }
            else
            {
                var newTn = TreeViewHelper.BuildTreeNode(newNode);
                _treeFlow.Nodes[0].Nodes.Add(newTn);
                _treeFlow.Nodes[0].Expand();
            }
        }

        private void InsertAsChild(TreeNode targetTn, FlowNodeModel newNode)
        {
            var parentModel = targetTn.Tag as FlowNodeModel;
            if (parentModel == null) return;

            parentModel.Children.Add(newNode);

            var newTn = TreeViewHelper.BuildTreeNode(newNode);
            targetTn.Nodes.Add(newTn);
            targetTn.Expand();
        }

        private void InsertSibling(TreeNode targetTn, FlowNodeModel newNode, bool before)
        {
            if (targetTn.Parent == null)
            {
                InsertAsChild(targetTn, newNode);
                return;
            }

            var parentModel = targetTn.Parent.Tag as FlowNodeModel;
            var refModel = targetTn.Tag as FlowNodeModel;
            if (parentModel == null || refModel == null) return;

            int idx = parentModel.Children.FindIndex(x => x.NodeId == refModel.NodeId);
            if (idx < 0) idx = parentModel.Children.Count;

            int insertIdx = before ? idx : idx + 1;
            if (insertIdx < 0) insertIdx = 0;
            if (insertIdx > parentModel.Children.Count) insertIdx = parentModel.Children.Count;

            parentModel.Children.Insert(insertIdx, newNode);

            var newTn = TreeViewHelper.BuildTreeNode(newNode);
            int tnIdx = targetTn.Index;
            targetTn.Parent.Nodes.Insert(before ? tnIdx : tnIdx + 1, newTn);
        }
    }
}

