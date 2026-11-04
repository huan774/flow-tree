using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class CropImageExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "CropImage"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string imgVar = GetInputVar(node, "Image");
            string regVar = GetInputVar(node, "Region");

            if (string.IsNullOrEmpty(imgVar)) throw new InvalidOperationException("裁剪输入图像未绑定");
            if (string.IsNullOrEmpty(regVar)) throw new InvalidOperationException("裁剪输入区域未绑定");
            if (!ctx.HasVariable(imgVar)) throw new InvalidOperationException("找不到图像变量: " + imgVar);
            if (!ctx.HasVariable(regVar)) throw new InvalidOperationException("找不到区域变量: " + regVar);

            HObject img = ctx.GetImage(imgVar);
            HObject region = ctx.GetRegion(regVar);

            // 1. 将区域限制在图像范围内
            HObject clippedRegion;
            HOperatorSet.Intersection(region, img, out clippedRegion);

            // 2. ReduceDomain
            HObject domainImg;
            HOperatorSet.ReduceDomain(img, clippedRegion, out domainImg);
            clippedRegion.Dispose();

            // 3. CropDomain
            HObject croppedImg;
            HOperatorSet.CropDomain(domainImg, out croppedImg);
            domainImg.Dispose();

            SetOutput(node, ctx, "ImageOut", croppedImg);
        }
    }
}

