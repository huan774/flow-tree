using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class EndExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "End"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            // 流程结束标记，空操作
        }
    }
}
