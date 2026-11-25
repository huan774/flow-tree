using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class DisplayTextExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "DisplayText"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string imgVar = GetInputVar(node, "Image");
            string txtVar = GetInputVar(node, "Text");
            if (string.IsNullOrEmpty(imgVar) || string.IsNullOrEmpty(txtVar)) return;

            HObject img = ctx.GetImage(imgVar);
            string text = ctx.GetVariable(txtVar)?.ToString() ?? "";
            string prefix = GetParamString(node, "Prefix", "值: ");
            string displayText = prefix + text;

            // 确定基准坐标
            double x = 20, y = 50;
            string posMode = GetParamString(node, "PositionMode", "TopLeft");

            // 获取图像尺寸用于四角定位
            HTuple w, h;
            HOperatorSet.GetImageSize(img, out w, out h);
            double imgW = w.D, imgH = h.D;

            if (posMode == "TopRight") { x = imgW - 300; y = 50; }
            else if (posMode == "BottomLeft") { x = 20; y = imgH - 100; }
            else if (posMode == "BottomRight") { x = imgW - 300; y = imgH - 100; }

            // 如果绑定了上游 X/Y 坐标，或者选用了 Custom 模式，则覆盖
            string xVar = GetInputVar(node, "X");
            string yVar = GetInputVar(node, "Y");
            if (!string.IsNullOrEmpty(xVar) && ctx.HasVariable(xVar))
                x = Convert.ToDouble(ctx.GetVariable(xVar));
            if (!string.IsNullOrEmpty(yVar) && ctx.HasVariable(yVar))
                y = Convert.ToDouble(ctx.GetVariable(yVar));

            // 应用微调
            x += GetParamDouble(node, "OffsetX", 0);
            y += GetParamDouble(node, "OffsetY", 0);

            string color = GetParamString(node, "Color", "green");
            int fontSize = GetParamInt(node, "FontSize", 30);

            HObject outImg;
            HOperatorSet.CopyImage(img, out outImg);
            SetOutput(node, ctx, "ImageOut", outImg);

            var flowCtx = ctx as FlowExecutionContext;
            if (flowCtx != null)
            {
                flowCtx.Overlays.Clear();
                flowCtx.Overlays.Add(new OverlayDrawCommand
                {
                    Text = displayText,
                    X = x,
                    Y = y,
                    Color = color,
                    FontSize = fontSize,
                    IsGlobal = false
                });
            }
           /* Log(string.Format("  [准备显示] 文本 '{0}' 位置 ({1:F1}, {2:F1})", displayText, x, y));*/
        }
    }
}
