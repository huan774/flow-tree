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
        private const string DRAG_FORMAT_OP = "UCAlgorithmView.OperatorType";

        // ============================================================
        // 工具箱：拖动源（只允许从工具箱往外拖）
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
        // 流程树：拖入校验
        // ============================================================
        private void TreeFlow_DragEnter(object sender, DragEventArgs e)
        {
            if (_isRunning)
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            if (e.Data.GetDataPresent(DRAG_FORMAT_OP))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        // ============================================================
        // 流程树：拖过（计算插入线）
        // ============================================================
        private void TreeFlow_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DRAG_FORMAT_OP) || _isRunning)
            {
                e.Effect = DragDropEffects.None;
                ClearDragPreview();
                return;
            }

            var pt = _treeFlow.PointToClient(new Point(e.X, e.Y));
            var target = _treeFlow.GetNodeAt(pt);

            _dragPreviewNode = target;
            _dragPreviewHasError = false;
            _dragPreviewIsChild = false; // 强制禁用嵌套

            if (target == null)
            {
                _dragPreviewIsLineBefore = false;
            }
            else
            {
                // 上下二分，只要不在最上面，就插在下面
                var b = target.Bounds;
                _dragPreviewIsLineBefore = (pt.Y < b.Top + b.Height / 2);
            }

            e.Effect = DragDropEffects.Copy;
            RequestInvalidate();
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

        private bool _invalidatePending = false;
        private void RequestInvalidate()
        {
            if (_treeFlow == null || _invalidatePending) return;
            _invalidatePending = true;
            if (_treeFlow.IsHandleCreated && !_treeFlow.IsDisposed)
            {
                _treeFlow.BeginInvoke((MethodInvoker)delegate
                {
                    _invalidatePending = false;
                    if (_treeFlow != null && !_treeFlow.IsDisposed) _treeFlow.Invalidate();
                });
            }
            else
            {
                _invalidatePending = false;
                if (!_treeFlow.IsDisposed) _treeFlow.Invalidate();
            }
        }

        // ============================================================
        // 流程树：放下（只做平铺插入）
        // ============================================================
        private void TreeFlow_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                if (!e.Data.GetDataPresent(DRAG_FORMAT_OP) || _isRunning) return;

                string opType = e.Data.GetData(DRAG_FORMAT_OP) as string;
                var meta = OperatorRegistry.GetOperator(opType);
                if (meta == null) return;

                var pt = _treeFlow.PointToClient(new Point(e.X, e.Y));
                var target = _treeFlow.GetNodeAt(pt);

                var newNode = TreeViewHelper.BuildFlowNode(meta);
                if (newNode == null) return;
                TreeViewHelper.MakeBindingsUnique(newNode, _rootFlow);

                // 如果拖到空白处，或者拖到了根节点上
                if (target == null || target.Parent == null)
                {
                    _rootFlow.Children.Add(newNode);
                    if (_treeFlow.Nodes.Count == 0) RefreshFlowTree();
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
                    // 插入兄弟节点
                    bool isBefore = _dragPreviewIsLineBefore;
                    var parentModel = target.Parent.Tag as FlowNodeModel;
                    var refModel = target.Tag as FlowNodeModel;

                    if (parentModel != null && refModel != null)
                    {
                        int idx = parentModel.Children.FindIndex(x => x.NodeId == refModel.NodeId);
                        if (idx < 0) idx = parentModel.Children.Count;
                        int insertIdx = isBefore ? idx : idx + 1;

                        parentModel.Children.Insert(insertIdx, newNode);

                        var newTn = TreeViewHelper.BuildTreeNode(newNode);
                        int tnIdx = target.Index;
                        target.Parent.Nodes.Insert(isBefore ? tnIdx : tnIdx + 1, newTn);
                        RebuildIndex();
                        RefreshFlatNodes();
                    }
                }

                if (_nodeIndex.ContainsKey(newNode.NodeId))
                    _treeFlow.SelectedNode = _nodeIndex[newNode.NodeId];

                Log("插入节点: " + meta.DisplayName);
            }
            finally
            {
                ClearDragPreview();
                if (_treeFlow != null && !_treeFlow.IsDisposed) _treeFlow.Focus();
            }
        }
    }
}

