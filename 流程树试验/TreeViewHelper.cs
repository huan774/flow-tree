using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 流程树试验
{
    /// <summary>
    /// FlowNodeModel 与 TreeNode 的转换工具，以及 nodeId -> TreeNode 索引构建。
    /// </summary>
    public static class TreeViewHelper
    {
        // ========== 模型 -> 树节点 ==========

        /// <summary>
        /// 递归把 FlowNodeModel 转成 TreeNode，TreeNode.Tag = FlowNodeModel。
        /// </summary>
        public static TreeNode BuildTreeNode(FlowNodeModel node)
        {
            if (node == null) return null;

            string display = !string.IsNullOrEmpty(node.DisplayName)
                ? node.DisplayName
                : (!string.IsNullOrEmpty(node.OperatorType) ? node.OperatorType : "未命名");

            // 用最长状态后缀作为占位，保证 TreeView 初始测宽足够
            // 实际显示以 DrawNode 输出为准
            string measureText = display + " [运行中]0000ms";

          /*  var tn = new TreeNode(measureText) { Tag = node };*/
            var tn = new TreeNode(measureText) { Tag = node, Checked = node.Enabled };

            if (node.Children != null)
            {
                foreach (var child in node.Children)
                {
                    var childTn = BuildTreeNode(child);
                    if (childTn != null) tn.Nodes.Add(childTn);
                }
            }
            return tn;
        }

        // ========== 索引构建 ==========

        /// <summary>
        /// 从根节点构建 nodeId -> TreeNode 字典。
        /// </summary>
        public static Dictionary<string, TreeNode> BuildIndex(TreeNode root)
        {
            var map = new Dictionary<string, TreeNode>();
            if (root != null)
                Walk(root, map);
            return map;
        }

        /// <summary>
        /// 从 TreeNodeCollection 构建 nodeId -> TreeNode 字典。
        /// </summary>
        public static Dictionary<string, TreeNode> BuildIndex(TreeNodeCollection nodes)
        {
            var map = new Dictionary<string, TreeNode>();
            if (nodes != null)
            {
                foreach (TreeNode tn in nodes)
                    Walk(tn, map);
            }
            return map;
        }

        private static void Walk(TreeNode tn, Dictionary<string, TreeNode> map)
        {
            if (tn == null) return;

            if (tn.Tag is FlowNodeModel model && !string.IsNullOrEmpty(model.NodeId))
            {
                if (!map.ContainsKey(model.NodeId))
                    map[model.NodeId] = tn;
            }

            foreach (TreeNode child in tn.Nodes)
                Walk(child, map);
        }

        // ========== 算子元数据 -> 流程节点 ==========

        /// <summary>
        /// 根据 OperatorMetadata 创建 FlowNodeModel，填充默认参数、默认输入/输出绑定。
        /// </summary>
        public static FlowNodeModel BuildFlowNode(OperatorMetadata meta)
        {
            if (meta == null) return null;

            var node = new FlowNodeModel
            {
                DisplayName = !string.IsNullOrEmpty(meta.DisplayName) ? meta.DisplayName : meta.Type,
                OperatorType = meta.Type,
                Enabled = true,
                IsBreakpoint = false
            };

            // 参数默认值
            if (meta.Parameters != null)
            {
                foreach (var p in meta.Parameters)
                {
                    if (!node.ParameterValues.ContainsKey(p.Name))
                        node.ParameterValues[p.Name] = p.DefaultValue;
                }
            }

            // 输入端口默认绑定变量
            if (meta.Inputs != null)
            {
                foreach (var port in meta.Inputs)
                {
                    if (!node.InputBindings.ContainsKey(port.Name))
                        node.InputBindings[port.Name] = port.DefaultVariable ?? "";
                }
            }

            // 输出端口默认绑定变量
            if (meta.Outputs != null)
            {
                foreach (var port in meta.Outputs)
                {
                    if (!node.OutputBindings.ContainsKey(port.Name))
                        node.OutputBindings[port.Name] = port.DefaultVariable ?? "";
                }
            }

            return node;
        }

        // ========== 辅助 ==========

        /// <summary>
        /// 从 TreeNode 取出 FlowNodeModel（Tag 转换）。
        /// </summary>
        public static FlowNodeModel GetFlowNode(TreeNode tn)
        {
            return tn?.Tag as FlowNodeModel;
        }

        /// <summary>
        /// 从 TreeNode 取出 NodeId。
        /// </summary>
        public static string GetNodeId(TreeNode tn)
        {
            return GetFlowNode(tn)?.NodeId;
        }

        /// <summary>
        /// 根据 nodeId 从索引字典查找 TreeNode。
        /// </summary>
        public static TreeNode FindNodeById(Dictionary<string, TreeNode> index, string nodeId)
        {
            if (index == null || string.IsNullOrEmpty(nodeId)) return null;
            index.TryGetValue(nodeId, out var tn);
            return tn;
        }

        /// <summary>
        /// 获取目标节点的兄弟 Children 列表（用于 Before/After 插入）。
        /// 根节点无父节点，返回 null。
        /// </summary>
        public static List<FlowNodeModel> GetSiblingList(TreeNode root, TreeNode target)
        {
            if (target == null || target.Parent == null) return null;

            if (target.Parent.Tag is FlowNodeModel parentModel)
                return parentModel.Children;

            return null;
        }
        /// <summary>
        /// 生成唯一变量名，避免多节点绑定同一个名字导致数据错乱
        /// </summary>
        public static void MakeBindingsUnique(FlowNodeModel node, FlowNodeModel root)
        {
            if (node == null || root == null) return;

            var usedVars = new HashSet<string>();
            CollectVars(root, usedVars);

            // 【关键修复】处理输入：绝对不重命名。保持原样，如果为空就为空。
            // （用户可以在右侧面板的下拉列表里选上游存在的变量）

            // 处理输出：遇到重名，自动加后缀
            var newOutputs = new Dictionary<string, string>();
            foreach (var kv in node.OutputBindings)
            {
                string name = kv.Value;
                if (!string.IsNullOrEmpty(name) && usedVars.Contains(name))
                    name = GenerateUniqueName(name, usedVars);

                newOutputs[kv.Key] = name;
                if (!string.IsNullOrEmpty(name)) usedVars.Add(name); // 加入占位，防同节点内多输出重名
            }
            node.OutputBindings = newOutputs;
        }

        private static void CollectVars(FlowNodeModel node, HashSet<string> vars)
        {
            if (node == null) return;
            if (node.InputBindings != null) foreach (var v in node.InputBindings.Values) if (!string.IsNullOrEmpty(v)) vars.Add(v);
            if (node.OutputBindings != null) foreach (var v in node.OutputBindings.Values) if (!string.IsNullOrEmpty(v)) vars.Add(v);
            if (node.Children != null) foreach (var c in node.Children) CollectVars(c, vars);
        }

        private static string GenerateUniqueName(string baseName, HashSet<string> usedVars)
        {
            int suffix = 2;
            string newName = baseName;
            while (usedVars.Contains(newName))
            {
                // 如果以 1 结尾，如 ROI1 -> ROI2；否则 Image -> Image_2
                if (baseName.EndsWith("1")) newName = baseName.Substring(0, baseName.Length - 1) + suffix;
                else newName = baseName + "_" + suffix;
                suffix++;
            }
            return newName;
        }
    }
}
