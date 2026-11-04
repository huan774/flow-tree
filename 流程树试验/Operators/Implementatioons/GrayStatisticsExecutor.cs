using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
   
        public class GrayStatisticsExecutor : BaseOperatorExecutor
        {
            public override string OperatorType { get { return "GrayStatistics"; } }

            public override void Execute(FlowNodeModel node, IExecutionContext ctx)
            {
                string imgVar = GetInputVar(node, "Image");
                string regVar = GetInputVar(node, "Region");
                if (string.IsNullOrEmpty(imgVar) || string.IsNullOrEmpty(regVar))
                    throw new InvalidOperationException("输入端口未完整绑定");

                HObject img = ctx.GetImage(imgVar);
                HTuple channels;
                HOperatorSet.CountChannels(img, out channels);
                if (channels.I > 1)
                    throw new InvalidOperationException("灰度统计需要单通道灰度图，请先接灰度化算子");

                HObject region = ctx.GetRegion(regVar);
                double percent = GetParamDouble(node, "Percent", 0.0);

                HTuple mean, dev, min, max, range;
                HOperatorSet.Intensity(region, img, out mean, out dev);
                HOperatorSet.MinMaxGray(region, img, percent, out min, out max, out range);

                SetOutput(node, ctx, "Mean", mean.D);
                SetOutput(node, ctx, "Min", min.D);
                SetOutput(node, ctx, "Max", max.D);
                SetOutput(node, ctx, "Deviation", dev.D);
            }
        }
    }


