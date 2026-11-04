using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 流程树试验.Operators.Implementatioons
{
    public class ResultOutputExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ResultOutput"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Value");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Value 未绑定");

            var val = ctx.GetVariable(inVar);
            if (val == null) throw new InvalidOperationException("变量 " + inVar + " 不存在");

            string valStr = val.ToString();
            string mode = GetParamString(node, "Mode", "Log");

            if (mode == "MessageBox")
            {
                MessageBox.Show(valStr, "结果输出");
            }
            else if (mode == "File")
            {
                string path = GetParamString(node, "Variable", "output.txt");
                File.AppendAllText(path, string.Format("[{0}] {1}\r\n", DateTime.Now.ToString("HH:mm:ss"), valStr));
            }
            else // Log 模式通过抛异常拦截或由上层 UI 捕获（这里简化，作为日志记录）
            {
                // 执行器没有直接的 UI 日志权限，默认放变量表供查看
            }
        }
    }
}
