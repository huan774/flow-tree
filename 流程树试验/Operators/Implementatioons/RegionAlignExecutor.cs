using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class RegionAlignExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "RegionAlign"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string regVar = GetInputVar(node, "BaseRegion"); // roi2
            string rVar = GetInputVar(node, "ActualRow");
            string cVar = GetInputVar(node, "ActualCol");
            string aVar = GetInputVar(node, "ActualAngle");

            if (string.IsNullOrEmpty(regVar)) throw new InvalidOperationException("目标区域(BaseRegion)未绑定");
            if (!ctx.HasVariable(regVar)) throw new InvalidOperationException("找不到目标区域: " + regVar);

            HObject baseRegion = ctx.GetRegion(regVar);

            double refRow = GetParamDouble(node, "RefRow", 200);
            double refCol = GetParamDouble(node, "RefCol", 200);
            double refAngle = GetParamDouble(node, "RefAngle", 0) * Math.PI / 180.0;

            double actRow = 0, actCol = 0, actAngle = 0;
            if (!string.IsNullOrEmpty(rVar) && ctx.HasVariable(rVar)) actRow = Convert.ToDouble(ctx.GetVariable(rVar));
            if (!string.IsNullOrEmpty(cVar) && ctx.HasVariable(cVar)) actCol = Convert.ToDouble(ctx.GetVariable(cVar));
            if (!string.IsNullOrEmpty(aVar) && ctx.HasVariable(aVar)) actAngle = Convert.ToDouble(ctx.GetVariable(aVar));

            // 【关键修复 3】去除原本的 (actRow==0) 校验，改用极值校验
            // 【核心修复】上游未匹配到时，直接输出空区域，不抛异常
            if (Math.Abs(actRow) < 0.001 && Math.Abs(actCol) < 0.001)
            {
                HObject emptyReg;
                HOperatorSet.GenEmptyObj(out emptyReg);
                SetOutput(node, ctx, "AlignedRegion", emptyReg);
                return;
            }
                // 计算刚性变换矩阵
                HTuple homMat2D;
            HOperatorSet.VectorAngleToRigid(refRow, refCol, refAngle, actRow, actCol, actAngle, out homMat2D);

            // 平移和旋转 roi2
            HObject alignedRegion;
            HOperatorSet.AffineTransRegion(baseRegion, out alignedRegion, homMat2D, "false");

            SetOutput(node, ctx, "AlignedRegion", alignedRegion);
        }
    }
}
