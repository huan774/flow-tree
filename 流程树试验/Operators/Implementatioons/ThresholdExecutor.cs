using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{

    public class ThresholdExecutor : IOperatorExecutor
    {
        public string OperatorType { get { return "Threshold"; } }

        public void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = node.InputBindings != null && node.InputBindings.ContainsKey("Image")
                ? node.InputBindings["Image"] : null;
            if (string.IsNullOrEmpty(inVar))
                throw new InvalidOperationException("输入端口 Image 未绑定变量");

            HObject img = ctx.GetImage(inVar);

            int min = ToInt(node, "MinGray", 0);
            int max = ToInt(node, "MaxGray", 128);

            HObject region;
            HOperatorSet.Threshold(img, out region, min, max);

            string outVar = node.OutputBindings != null && node.OutputBindings.ContainsKey("Region")
                ? node.OutputBindings["Region"] : null;
            if (string.IsNullOrEmpty(outVar))
            {
                region.Dispose();
                throw new InvalidOperationException("输出端口 Region 未绑定变量");
            }
            ctx.SetVariable(outVar, region);
        }

        private int ToInt(FlowNodeModel node, string key, int def)
        {
            if (node.ParameterValues == null) return def;
            object v;
            if (!node.ParameterValues.TryGetValue(key, out v) || v == null) return def;
            try { return Convert.ToInt32(v); } catch { return def; }
        }
    }
}
