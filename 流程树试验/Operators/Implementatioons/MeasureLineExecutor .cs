using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class MeasureLineExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "MeasureLine"; } }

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
            HTuple rowBegin = new HTuple(), colBegin = new HTuple(), rowEnd = new HTuple(), colEnd = new HTuple(), nr = new HTuple(), nc = new HTuple(), dist = new HTuple();

            try
            {
                HOperatorSet.ReduceDomain(img, searchRegion, out reducedImg);
                HOperatorSet.EdgesSubPix(reducedImg, out edges, "canny", alpha, low, high);

                // 【修复】去掉了多余的 GenContourPolygonXld
                HOperatorSet.SegmentContoursXld(edges, out contours, "lines", 5, 4, 2);
                HOperatorSet.SelectContoursXld(contours, out selectedContours, "contour_length", minLen, 999999, -0.5, 0.5);

                HTuple count;
                HOperatorSet.CountObj(selectedContours, out count);
                if (count.I == 0) throw new InvalidOperationException("未找到符合条件的直线边缘");

                HOperatorSet.FitLineContourXld(selectedContours, "tukey", -1, 0, 5, 2,
                    out rowBegin, out colBegin, out rowEnd, out colEnd, out nr, out nc, out dist);

                double angle = Math.Atan2(rowEnd[0].D - rowBegin[0].D, colEnd[0].D - colBegin[0].D) * 180.0 / Math.PI;

                HObject lineXLD;
                HOperatorSet.GenContourPolygonXld(out lineXLD,
                    new HTuple(rowBegin[0].D, rowEnd[0].D),
                    new HTuple(colBegin[0].D, colEnd[0].D));

                SetOutput(node, ctx, "LineXLD", lineXLD);
                SetOutput(node, ctx, "StartRow", rowBegin[0].D);
                SetOutput(node, ctx, "StartCol", colBegin[0].D);
                SetOutput(node, ctx, "EndRow", rowEnd[0].D);
                SetOutput(node, ctx, "EndCol", colEnd[0].D);
                SetOutput(node, ctx, "Angle", angle);

                Debug.Write(string.Format("拟合直线: 角度 {0:F2}度", angle));
            }
            catch(HalconException ex)
            {
                Debug.WriteLine(string.Format("拟合直线时发生异常: {0}", ex.Message));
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

