using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class AutoThresholdExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "AutoThreshold"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            string polarity = GetParamString(node, "Polarity", "Dark");
            string method = "max_separability"; // Otsu算法

            // binary_threshold 要求单通道
            HTuple channels;
            HOperatorSet.CountChannels(img, out channels);
            if (channels.I > 1)
                throw new InvalidOperationException("自动阈值需要单通道灰度图，请先接灰度化算子");

            HObject res;
            /*HOperatorSet.BinaryThreshold(img, out res, method, polarity.ToLower());

            SetOutput(node, ctx, "Region", res);*/
        }
    }
}
