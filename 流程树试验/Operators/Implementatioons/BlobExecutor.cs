using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class BlobExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "Blob"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Region");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Region 未绑定");
            HObject inRegion = ctx.GetRegion(inVar);

            string feature = GetParamString(node, "Feature", "area");
            double min = GetParamDouble(node, "Min", 100);
            double max = GetParamDouble(node, "Max", 1000000);

            HObject connected, selected;
            HOperatorSet.Connection(inRegion, out connected);
            try
            {
                HOperatorSet.SelectShape(connected, out selected, feature, "and", min, max);
            }
            finally
            {
                connected.Dispose();
            }

            HTuple count;
            HOperatorSet.CountObj(selected, out count);

            SetOutput(node, ctx, "RegionOut", selected); // 输出区域
            SetOutput(node, ctx, "BlobCount", count.I);  // 输出计数
        }
    }
}
