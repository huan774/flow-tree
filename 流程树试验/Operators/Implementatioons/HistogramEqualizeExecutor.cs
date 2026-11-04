using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class HistogramEqualizeExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "HistogramEqualize"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            // 确保单通道
            HTuple channels;
            HOperatorSet.CountChannels(img, out channels);
            HObject gray = img;
            bool needDispose = false;
            if (channels.I > 1)
            {
                HOperatorSet.Rgb1ToGray(img, out gray);
                needDispose = true;
            }

            HObject res;
            try
            {
                HOperatorSet.EquHistoImage(gray, out res);
            }
            finally
            {
                if (needDispose) gray.Dispose();
            }

            SetOutput(node, ctx, "ImageOut", res);
        }
    }
}
