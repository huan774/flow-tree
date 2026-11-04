using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class LogicAndExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "LogicAnd"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar1 = GetInputVar(node, "Condition1");
            string inVar2 = GetInputVar(node, "Condition2");
            if (string.IsNullOrEmpty(inVar1) || string.IsNullOrEmpty(inVar2))
                throw new InvalidOperationException("输入端口未完整绑定");

            var obj1 = ctx.GetVariable(inVar1);
            var obj2 = ctx.GetVariable(inVar2);
            if (obj1 == null || obj2 == null)
                throw new InvalidOperationException("输入条件变量不存在");

            bool c1 = Convert.ToBoolean(obj1);
            bool c2 = Convert.ToBoolean(obj2);

            SetOutput(node, ctx, "Result", c1 && c2);
        }
    }
}
