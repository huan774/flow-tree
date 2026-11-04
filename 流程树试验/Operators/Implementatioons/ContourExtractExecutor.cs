using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class ContourExtractExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ContourExtract"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Region");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Region 未绑定");
            HObject region = ctx.GetRegion(inVar);

            string mode = GetParamString(node, "Mode", "Border");
            mode = mode.ToLower();

            HObject contour;
            HOperatorSet.GenContourRegionXld(region, out contour, mode);
            SetOutput(node, ctx, "Contour", contour);
        }
    }
}
