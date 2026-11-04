using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class LogicGateExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "LogicGate"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar1 = GetInputVar(node, "Condition1");
            string inVar2 = GetInputVar(node, "Condition2");
            if (string.IsNullOrEmpty(inVar1) || string.IsNullOrEmpty(inVar2))
                throw new InvalidOperationException("两个 Condition 均需绑定");

            bool c1 = Convert.ToBoolean(ctx.GetVariable(inVar1));
            bool c2 = Convert.ToBoolean(ctx.GetVariable(inVar2));
            string mode = GetParamString(node, "Mode", "AND");

            bool result = mode == "AND" ? (c1 && c2) : (c1 || c2);
            SetOutput(node, ctx, "Result", result);

            // 【透明化】日志打印
           /* Log(string.Format("  [逻辑] {0} {1} {2} => 结果: {3}", c1, mode, c2, result ? "True" : "False"));*/
        }
    }
}
