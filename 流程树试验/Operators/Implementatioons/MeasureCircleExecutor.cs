using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class MeasureCircleExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "MeasureCircle"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string imgVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(imgVar)) throw new InvalidOperationException("Image 输入未绑定");
            HObject img = ctx.GetImage(imgVar);

            HObject searchRegion = null;
            string regVar = GetInputVar(node, "SearchRegion");
            if (!string.IsNullOrEmpty(regVar) && ctx.HasVariable(regVar))
                searchRegion = ctx.GetRegion(regVar);
            else
                HOperatorSet.GenRectangle1(out searchRegion, 0, 0, 10000, 10000);

            double alpha = GetParamDouble(node, "Alpha", 1.0);
            int low = GetParamInt(node, "Low", 20);
            int high = GetParamInt(node, "High", 40);
            int minLen = GetParamInt(node, "MinLength", 30);

            HObject reducedImg = null, edges = null, contours = null, selectedContours = null;
            HTuple row = new HTuple(), col = new HTuple(), radius = new HTuple(), startPhi = new HTuple(), endPhi = new HTuple(), pointOrder = new HTuple();

            try
            {
                HOperatorSet.ReduceDomain(img, searchRegion, out reducedImg);
                HOperatorSet.EdgesSubPix(reducedImg, out edges, "canny", alpha, low, high);

                // 【修复】去掉了多余的 GenContourPolygonXld
                HOperatorSet.SegmentContoursXld(edges, out contours, "lines_circles", 5, 4, 2);
                HOperatorSet.SelectContoursXld(contours, out selectedContours, "contour_length", minLen, 999999, -0.5, 0.5);

                HTuple count;
                HOperatorSet.CountObj(selectedContours, out count);
                if (count.I == 0) throw new InvalidOperationException("未找到符合条件的圆弧边缘");

                HOperatorSet.FitCircleContourXld(selectedContours, "algebraic", -1, 0, 0, 3, 2,
                    out row, out col, out radius, out startPhi, out endPhi, out pointOrder);

                HObject circleXLD;
                HOperatorSet.GenCircleContourXld(out circleXLD, row[0].D, col[0].D, radius[0].D, 0, 6.28318, "positive", 1);

                SetOutput(node, ctx, "CircleXLD", circleXLD);
                SetOutput(node, ctx, "CenterRow", row[0].D);
                SetOutput(node, ctx, "CenterCol", col[0].D);
                SetOutput(node, ctx, "Radius", radius[0].D);

               Debug.Write(string.Format("拟合圆: 圆心({0:F1}, {1:F1}), 半径 {2:F1}", row[0].D, col[0].D, radius[0].D));
            }catch (HalconException ex)
            {
                Debug.WriteLine(string.Format("拟合圆时发生异常: {0}", ex.Message));
            }
            finally
            {
                if (searchRegion != null) searchRegion.Dispose();
                if (reducedImg != null) reducedImg.Dispose();
                if (edges != null) edges.Dispose();
                if (contours != null) contours.Dispose();
                if (selectedContours != null) selectedContours.Dispose();
            }
        }
    }
}
