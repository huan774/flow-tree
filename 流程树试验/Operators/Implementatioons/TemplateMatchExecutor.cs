using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class TemplateMatchExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "TemplateMatch"; } }

        // 全局缓存：路径 -> 模型句柄
        private static Dictionary<string, HTuple> _modelCache = new Dictionary<string, HTuple>();

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            string tPath = GetParamString(node, "TemplatePath", "");
            double minScore = GetParamDouble(node, "MinScore", 0.7);
            double angleRange = GetParamDouble(node, "AngleRange", 30.0);
            string numLevels = GetParamString(node, "NumLevels", "auto");
            double angleStep = GetParamDouble(node, "AngleStep", 0.0174);
            int numMatches = GetParamInt(node, "NumMatches", 1);

            HTuple useModel = null;
            bool needDisposeLocal = false;

            try
            {
                if (!string.IsNullOrEmpty(tPath))
                {
                    // 检查缓存
                    if (!_modelCache.ContainsKey(tPath))
                    {
                        if (!File.Exists(tPath)) throw new FileNotFoundException("模板文件不存在: " + tPath);

                        if (tPath.EndsWith(".ncm", StringComparison.OrdinalIgnoreCase))
                        {
                            HTuple mid;
                            HOperatorSet.ReadNccModel(tPath, out mid);
                            _modelCache[tPath] = mid;
                        }
                        else
                        {
                            // 从图片创建（非常耗时，只创建一次并缓存）
                            HObject tImg;
                            HOperatorSet.ReadImage(out tImg, tPath);
                            HTuple tc;
                            HOperatorSet.CountChannels(tImg, out tc);
                            if (tc.I > 1) { HObject tG; HOperatorSet.Rgb1ToGray(tImg, out tG); tImg.Dispose(); tImg = tG; }

                            // 【关键修复】：限制模板尺寸，防止 CreateNccModel 卡死
                            HTuple tW, tH;
                            HOperatorSet.GetImageSize(tImg, out tW, out tH);
                            if (tW.D > 512 || tH.D > 512)
                            {
                                double factor = 512.0 / Math.Max(tW.D, tH.D);
                                HObject tZoom;
                                HOperatorSet.ZoomImageFactor(tImg, out tZoom, factor, factor, "constant");
                                tImg.Dispose();
                                tImg = tZoom;
                            }

                            double aStart = -angleRange / 2.0 * Math.PI / 180.0;
                            double aExt = angleRange * Math.PI / 180.0;

                            HTuple mid;
                            // 强制金字塔层级不要太高，防止大图卡死
                            HOperatorSet.CreateNccModel(tImg, numLevels, aStart, aExt, angleStep, "use_polarity", out mid);
                            tImg.Dispose();
                            _modelCache[tPath] = mid;
                        }
                    }
                    useModel = _modelCache[tPath];
                }
                else
                {
                    throw new InvalidOperationException("未配置模板路径");
                }

                HTuple channels;
                HOperatorSet.CountChannels(img, out channels);
                HObject gray = img;
                bool needDisposeGray = false;
                if (channels.I > 1) { HOperatorSet.Rgb1ToGray(img, out gray); needDisposeGray = true; }

                try
                {
                    double matchStart = -angleRange / 2.0 * Math.PI / 180.0;
                    double matchExt = angleRange * Math.PI / 180.0;

                    HTuple row, col, angle, score;
                    HOperatorSet.FindNccModel(gray, useModel, matchStart, matchExt, minScore, numMatches, 0.5, "true", 0,
                        out row, out col, out angle, out score);

                    if (score != null && score.Length > 0 && score.D > 0)
                    {
                        SetOutput(node, ctx, "X", col.D);
                        SetOutput(node, ctx, "Y", row.D);
                        SetOutput(node, ctx, "Score", score.D);
                        SetOutput(node, ctx, "Angle", angle.D);


                        
                    }
                    else
                    {
                        SetOutput(node, ctx, "X", 0.0);
                        SetOutput(node, ctx, "Y", 0.0);
                        SetOutput(node, ctx, "Score", 0.0);
                        SetOutput(node, ctx, "Angle", 0.0);
                    }
                }
                finally
                {
                    if (needDisposeGray) gray.Dispose();
                }
            }
            finally
            {
                if (needDisposeLocal && useModel != null)
                {
                    try { HOperatorSet.ClearNccModel(useModel); } catch { }
                }
            }
        }
    }
}

