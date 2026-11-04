namespace MultiSerVIsion.Solution.Domain.Models
{
    /// <summary>
    /// 节点种类标识。这是判断"节点属于哪一类"的唯一依据；
    /// 任何判别逻辑都必须使用本枚举，禁止使用 OperatorType 等字符串比较。
    /// </summary>
    public enum NodeKind
    {
        /// <summary>
        /// 根节点：容器，不参与运行（契约 A1）。
        /// 仅作为整棵流程树的入口，执行引擎应跳过它本身。
        /// </summary>
        Root = 0,

        /// <summary>
        /// 分支类虚拟节点（契约 A2、A6）：虚拟节点而非真实算子。
        /// 只能由 Condition 节点创建/删除，不可拖入、不可编辑参数；
        /// 是唯一允许拥有子节点的种类。
        /// </summary>
        Branch = 1,

        /// <summary>
        /// 普通算子节点：实际参与运行的业务节点。
        /// </summary>
        Operator = 2
    }
}
