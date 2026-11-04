using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class ImageSaveExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ImageSave"; } }

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            string path = GetParamString(node, "SavePath", "");
            string format = GetParamString(node, "Format", "bmp");
            bool overwrite = GetParamBool(node, "Overwrite", false);

            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("未配置保存路径");
            if (!overwrite && File.Exists(path)) throw new IOException("文件已存在且未开启覆盖: " + path);

            HOperatorSet.WriteImage(img, format, 0, path);
        }
    }
}
