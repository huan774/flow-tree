using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class GrayScaleExecutor : IOperatorExecutor
    {
        public string OperatorType { get { return "GrayScale"; } }

        public void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = node.InputBindings != null && node.InputBindings.ContainsKey("Image")
                ? node.InputBindings["Image"] : null;
            if (string.IsNullOrEmpty(inVar))
                throw new InvalidOperationException("输入端口 Image 未绑定变量");

            HObject img = ctx.GetImage(inVar);

            HTuple channels;
            HOperatorSet.CountChannels(img, out channels);
            HObject gray;
            if (channels.I == 1)
                HOperatorSet.CopyImage(img, out gray);
            else
                HOperatorSet.Rgb1ToGray(img, out gray);

            string outVar = node.OutputBindings != null && node.OutputBindings.ContainsKey("ImageOut")
                ? node.OutputBindings["ImageOut"] : null;
            if (string.IsNullOrEmpty(outVar))
            {
                gray.Dispose();
                throw new InvalidOperationException("输出端口 ImageOut 未绑定变量");
            }
            ctx.SetVariable(outVar, gray);
        }
    }
}
