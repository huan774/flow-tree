using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class MathCalculateExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "MathCalculate"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string v1Var = GetInputVar(node, "Value1");
            string v2Var = GetInputVar(node, "Value2");
            if (string.IsNullOrEmpty(v1Var)) throw new InvalidOperationException("Value1 未绑定");

            double v1 = Convert.ToDouble(ctx.GetVariable(v1Var));
            double v2 = 0;
            if (!string.IsNullOrEmpty(v2Var) && ctx.HasVariable(v2Var))
                v2 = Convert.ToDouble(ctx.GetVariable(v2Var));

            string op = GetParamString(node, "Operator", "Distance");
            double result = 0;

            switch (op)
            {
                case "+": result = v1 + v2; break;
                case "-": result = v1 - v2; break;
                case "*": result = v1 * v2; break;
                case "/": result = v2 != 0 ? v1 / v2 : 0; break;
                case "Distance":
                    // 默认情况下，Value1 和 Value2 是两点的 X 坐标或直接是差值
                    result = Math.Abs(v1 - v2);
                    break;
            }

            SetOutput(node, ctx, "Result", result);
         
        }
    }
}
