using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class MedianBlurExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "MedianBlur"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            int kSize = GetParamInt(node, "KernelSize", 3);
            string type = "circle";

            HObject res;
            HOperatorSet.MedianImage(img, out res, type, kSize, "mirrored");
            SetOutput(node, ctx, "ImageOut", res);
        }
    }
}
