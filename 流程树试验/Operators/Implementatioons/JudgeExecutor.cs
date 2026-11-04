using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class JudgeExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "Judge"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Condition");

            // 【防呆拦截】
            if (string.IsNullOrEmpty(inVar))
                throw new InvalidOperationException("最终判定未绑定条件变量，请在右侧绑定一个Bool变量！");

            if (!ctx.HasVariable(inVar))
                throw new InvalidOperationException("黑板中找不到绑定的条件变量: " + inVar);

            bool result = Convert.ToBoolean(ctx.GetVariable(inVar));

            ctx.SetVariable("ResultBool", result);
           /* Log(string.Format("  [最终判定] 流程结果: {0}", result ? "OK" : "NG"));*/
        }
    }
}
