using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class RoiExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "Roi"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            // 检查是否画过
            bool isDrawn = false;
            if (node.ParameterValues.ContainsKey("IsDrawn") && node.ParameterValues["IsDrawn"] != null)
                bool.TryParse(node.ParameterValues["IsDrawn"].ToString(), out isDrawn);

            if (!isDrawn)
            {
                throw new InvalidOperationException("ROI 未配置：请先点击右侧『在图像上绘制 ROI』按钮完成绘制。");
            }

            string shape = GetParamString(node, "Shape", "Rectangle");

            // 从隐藏的参数字典中取值
            double row = GetParamDouble(node, "Row", 200);
            double col = GetParamDouble(node, "Col", 200);
            double phi = GetParamDouble(node, "Phi", 0) * Math.PI / 180.0;
            double len1 = GetParamDouble(node, "Length1", 100);
            double len2 = GetParamDouble(node, "Length2", 50);

            HObject region;
            if (shape == "Circle")
            {
                // 圆形只用半径
                HOperatorSet.GenCircle(out region, row, col, len1);
            }
            else
            {
                // 矩形用半宽半高
                HOperatorSet.GenRectangle2(out region, row, col, phi, len1, len2);
            }

            SetOutput(node, ctx, "Region", region);
        }
    }
}


