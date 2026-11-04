using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class GaussianBlurExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "GaussianBlur"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            int kSize = GetParamInt(node, "KernelSize", 3);
         /*   double sigma = GetParamDouble(node, "Sigma", 1.5);*/

            HObject res;
            HOperatorSet.GaussFilter(img, out res, kSize/*, sigma*/);
            SetOutput(node, ctx, "ImageOut", res);
        }
    }
}
