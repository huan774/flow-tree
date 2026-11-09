using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class ReadCodeExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ReadCode"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string imgVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(imgVar)) throw new InvalidOperationException("Image 输入未绑定");
            HObject img = ctx.GetImage(imgVar);
            string codeType = GetParamString(node, "CodeType", "QR Code");

            HObject codeRegion = null;
            HTuple codeText = new HTuple();

            try
            {
                if (codeType == "QR Code")
                {
                    HTuple dataCodeHandle;
                    HOperatorSet.CreateDataCode2dModel("QR Code", new HTuple(), new HTuple(), out dataCodeHandle);
                    try
                    {
                        // 修正：根据 HALCON 20.11 签名，参数顺序为 (Image, out SymbolXLDs, DataCodeHandle, GenParamName, GenParamValue, out ResultHandles, out DecodedDataStrings)
                        HTuple resultHandles;
                        HOperatorSet.FindDataCode2d(img, out codeRegion, dataCodeHandle, new HTuple(), new HTuple(), out resultHandles, out codeText);
                    }
                    finally
                    {
                        HOperatorSet.ClearDataCode2dModel(dataCodeHandle);
                    }
                }
                else
                {
                    HTuple barCodeHandle;
                    HOperatorSet.CreateBarCodeModel(new HTuple(), new HTuple(), out barCodeHandle);
                    try
                    {
                        HOperatorSet.FindBarCode(img, out codeRegion, barCodeHandle, "auto", out codeText);
                    }
                    finally
                    {
                        HOperatorSet.ClearBarCodeModel(barCodeHandle);
                    }
                }

                bool success = codeText.Length > 0 && !string.IsNullOrEmpty(codeText.S);
                string resultStr = success ? codeText.S : "";

                if (codeRegion == null)
                {
                    HOperatorSet.GenEmptyObj(out codeRegion);
                }

                SetOutput(node, ctx, "CodeRegion", codeRegion);
                SetOutput(node, ctx, "CodeText", resultStr);
                SetOutput(node, ctx, "IsSuccess", success);

                
            }
            finally
            {
                if (codeRegion != null) codeRegion.Dispose();
            }
        }
    }
}
