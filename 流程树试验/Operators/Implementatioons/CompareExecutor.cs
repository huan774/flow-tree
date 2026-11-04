using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MultiSerVIsion.Solution.Presentation.UserControls;


namespace 流程树试验.Operators.Implementatioons
{
    public class CompareExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "Compare"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Value");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入 Value 未绑定");

            double val = Convert.ToDouble(ctx.GetVariable(inVar));
            string op = GetParamString(node, "Operator", ">");
            double th = GetParamDouble(node, "Threshold", 10000.0);

            bool result = false;
            if (op == ">") result = val > th;
            else if (op == ">=") result = val >= th;
            else if (op == "<") result = val < th;
            else if (op == "<=") result = val <= th;
            else if (op == "==") result = Math.Abs(val - th) < 0.001;
            else if (op == "!=") result = Math.Abs(val - th) >= 0.001;

            SetOutput(node, ctx, "Result", result);

            // 【透明化】日志直接打印结果
           /* Log(string.Format("  [判定] {0} = {1:F2}, 期望 {2} {3} => 结果: {4}", inVar, val, op, th, result ? "True (OK)" : "False (NG)"));*/
        }
    }
}

