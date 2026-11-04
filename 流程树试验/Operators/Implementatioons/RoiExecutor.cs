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
            bool isDrawn = false;
            if (node.ParameterValues.ContainsKey("IsDrawn") && node.ParameterValues["IsDrawn"] != null)
                bool.TryParse(node.ParameterValues["IsDrawn"].ToString(), out isDrawn);

            // 【关键修复】只要没画过，就直接抛异常拦截，不再去判断坐标是不是200
            if (!isDrawn)
            {
                throw new InvalidOperationException("ROI 未配置：请先点击右侧『在图像上绘制 ROI』按钮完成绘制，或手动修改参数。");
            }

            string shape = GetParamString(node, "Shape", "Rectangle");
            double row = GetParamDouble(node, "Row", 200);
            double col = GetParamDouble(node, "Col", 200);
            double phi = GetParamDouble(node, "Phi", 0) * Math.PI / 180.0; // 转弧度
            double len1 = GetParamDouble(node, "Length1", 100);
            double len2 = GetParamDouble(node, "Length2", 50);

            bool isArray = GetParamBool(node, "IsArray", false);
            int arrRows = GetParamInt(node, "ArrayRows", 2);
            int arrCols = GetParamInt(node, "ArrayCols", 2);
            double rowSpace = GetParamDouble(node, "RowSpacing", 150);
            double colSpace = GetParamDouble(node, "ColSpacing", 150);

            HObject resultRegion = new HObject(); // 空对象
            HOperatorSet.GenEmptyObj(out resultRegion);

            try
            {
                if (!isArray)
                {
                    HObject singleRegion = GenSingleRegion(shape, row, col, phi, len1, len2);
                    HOperatorSet.ConcatObj(resultRegion, singleRegion, out resultRegion);
                    singleRegion.Dispose();
                }
                else
                {
                    for (int r = 0; r < arrRows; r++)
                    {
                        for (int c = 0; c < arrCols; c++)
                        {
                            double curRow = row + r * rowSpace;
                            double curCol = col + c * colSpace;
                            HObject singleRegion = GenSingleRegion(shape, curRow, curCol, phi, len1, len2);
                            HOperatorSet.ConcatObj(resultRegion, singleRegion, out resultRegion);
                            singleRegion.Dispose();
                        }
                    }
                }

                SetOutput(node, ctx, "Region", resultRegion);
            }
            catch (Exception)
            {
                resultRegion.Dispose();
                throw;
            }
        }

        private HObject GenSingleRegion(string shape, double row, double col, double phi, double len1, double len2)
        {
            HObject reg;
            if (shape == "Circle")
            {
                // 圆形用 len1 作为半径
                HOperatorSet.GenCircle(out reg, row, col, len1);
            }
            else
            {
                // 矩形用 len1(半宽) 和 len2(半高)
                HOperatorSet.GenRectangle2(out reg, row, col, phi, len1, len2);
            }
            return reg;
        }
    }
}

