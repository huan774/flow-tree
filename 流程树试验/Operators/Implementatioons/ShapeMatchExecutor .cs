using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class ShapeMatchExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ShapeMatch"; } }

        private static Dictionary<string, HTuple> _modelCache = new Dictionary<string, HTuple>();

        // 新增：用于循环时锁定动态模板，防止每帧重算
        public static bool ResetDynamicModel = true;
        private static HTuple _dynamicModel = null;

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string inVar = GetInputVar(node, "Image");
            if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Image 未绑定");
            HObject img = ctx.GetImage(inVar);

            string tplVar = GetInputVar(node, "TemplateImage");
            HObject tplImg = null;
            if (!string.IsNullOrEmpty(tplVar) && ctx.HasVariable(tplVar))
                tplImg = ctx.GetImage(tplVar);

            string tPath = GetParamString(node, "TemplatePath", "");
            double minScore = GetParamDouble(node, "MinScore", 0.5);
            double aStart = GetParamDouble(node, "AngleStart", -30) * Math.PI / 180.0;
            double aExt = GetParamDouble(node, "AngleExtent", 60) * Math.PI / 180.0;
            double minScale = GetParamDouble(node, "MinScale", 0.9);
            double maxScale = GetParamDouble(node, "MaxScale", 1.1);
            int contrast = GetParamInt(node, "Contrast", 10);
            int minSize = GetParamInt(node, "MinSize", 3);
            int numMatches = GetParamInt(node, "NumMatches", 1);
            double greediness = GetParamDouble(node, "Greediness", 0.7);
            string metric = GetParamString(node, "Metric", "use_polarity");
            string numLevels = GetParamString(node, "NumLevels", "auto");

            HTuple useModel = null;

            if (tplImg != null)
            {
                // 动态模板处理
                if (ResetDynamicModel)
                {
                    if (_dynamicModel != null) { HOperatorSet.ClearShapeModel(_dynamicModel); _dynamicModel = null; }
                    ResetDynamicModel = false; // 锁定，本轮循环不再重建
                }

                if (_dynamicModel == null)
                {
                    HTuple tc;
                    HOperatorSet.CountChannels(tplImg, out tc);
                    HObject tGray = tplImg;
                    if (tc.I > 1) { HOperatorSet.Rgb1ToGray(tplImg, out tGray); }

                    /*double aStart = -angleRange / 2.0 * Math.PI / 180.0;
                    double aExt = angleRange * Math.PI / 180.0;*/

                    HOperatorSet.CreateScaledShapeModel(tGray, numLevels, aStart, aExt, "auto", minScale, maxScale, "auto",
                        "none", metric, contrast, minSize, out _dynamicModel);

                    // 【关键修复 1】强制将模型原点设置在图像的正中心
                    HTuple tW, tH;
                    HOperatorSet.GetImageSize(tGray, out tW, out tH);
                    HOperatorSet.SetShapeModelOrigin(_dynamicModel, tH.D / 2.0, tW.D / 2.0);

                    if (tc.I > 1) tGray.Dispose();
                }
                useModel = _dynamicModel;
            }
            else if (!string.IsNullOrEmpty(tPath) && File.Exists(tPath))
            {
                // 文件模板处理保持不变
                if (!_modelCache.ContainsKey(tPath))
                {
                    HObject tImg; HOperatorSet.ReadImage(out tImg, tPath);
                    HTuple tc; HOperatorSet.CountChannels(tImg, out tc);
                    if (tc.I > 1) { HObject tG; HOperatorSet.Rgb1ToGray(tImg, out tG); tImg.Dispose(); tImg = tG; }
                    HTuple mid; HOperatorSet.CreateScaledShapeModel(tImg, "auto", aStart, aExt, "auto", minScale, maxScale, "auto", "auto", "use_polarity", 15, 5, out mid);
                    tImg.Dispose(); _modelCache[tPath] = mid;
                }
                useModel = _modelCache[tPath];
            }
            else
            {
                throw new InvalidOperationException("未接入动态模板图，也未配置模板路径");
            }

            HTuple channels; HOperatorSet.CountChannels(img, out channels);
            HObject gray = img;
            bool needDisposeGray = false;
            if (channels.I > 1) { HOperatorSet.Rgb1ToGray(img, out gray); needDisposeGray = true; }

            try
            {
                HTuple row, col, angle, scale, score;
                HOperatorSet.FindScaledShapeModel(gray, useModel, aStart, aExt, minScale, maxScale, minScore, numMatches, 0.5, "least_squares", 0, greediness, out row, out col, out angle, out scale, out score);

                if (score != null && score.Length > 0 && score.D > 0)
                {
                    SetOutput(node, ctx, "X", col.D);
                    SetOutput(node, ctx, "Y", row.D);
                    SetOutput(node, ctx, "Angle", angle.D);
                    SetOutput(node, ctx, "Scale", scale.D);
                    SetOutput(node, ctx, "Score", score.D);

                    try
                    {
                        // 1. 获取模型轮廓，只为了算出模板的宽高
                        HObject modelContours;
                        HOperatorSet.GetShapeModelContours(out modelContours, useModel, 1);

                        HTuple minR, maxR, minC, maxC;
                        HOperatorSet.SmallestRectangle1Xld(modelContours, out minR, out maxR, out minC, out maxC);

                        // 模板的宽、高、以及中心点（用于修正坐标偏移）
                        double tplWidth = (maxC.D - minC.D);
                        double tplHeight = (maxR.D - minR.D);
                        double tplCenterR = (maxR.D + minR.D) / 2.0;
                        double tplCenterC = (maxC.D + minC.D) / 2.0;
                        modelContours.Dispose();

                        // 2. 准备一个空的输出集
                        HObject finalResult;
                        HOperatorSet.GenEmptyObj(out finalResult);

                        try
                        {
                            if (score != null && score.Length > 0 && score.D > 0)
                            {
                                // 1. 提取模型轮廓
                            /*    HObject modelContours;*/
                                HOperatorSet.GetShapeModelContours(out modelContours, useModel, 1);

                                for (int i = 0; i < row.Length; i++)
                                {
                                    // 构造变换矩阵 (略，保持你原来的代码)
                                    HTuple homMat2D, tempMat;
                                    HOperatorSet.HomMat2dIdentity(out homMat2D);
                                    HOperatorSet.HomMat2dScale(homMat2D, scale[i].D, scale[i].D, 0, 0, out tempMat);
                                    HOperatorSet.HomMat2dRotate(tempMat, angle[i].D, 0, 0, out tempMat);
                                    HOperatorSet.HomMat2dTranslate(tempMat, row[i].D, col[i].D, out homMat2D);

                                    HObject transContours;
                                    HOperatorSet.AffineTransContourXld(modelContours, out transContours, homMat2D);

                                    // 【关键修复】为了绝对显眼，加一个十字星标记中心点
                                    HObject cross;
                                    HOperatorSet.GenCrossContourXld(out cross, row[i].D, col[i].D, 50, angle[i].D); // 十字星长度50，非常显眼

                                    HObject tempBox;
                                    HOperatorSet.ConcatObj(transContours, cross, out tempBox);

                                    HObject tempResult;
                                    HOperatorSet.ConcatObj(finalResult, tempBox, out tempResult);

                                    finalResult.Dispose();
                                    finalResult = tempResult;

                                    transContours.Dispose();
                                    cross.Dispose();
                                }
                                modelContours.Dispose();
                            }
                            else
                            {
                                // 如果匹配失败，在左上角画一个红色X，提示失败
                                HObject failCross;
                                HOperatorSet.GenCrossContourXld(out failCross, 100, 100, 50, 0);
                                finalResult.Dispose();
                                finalResult = failCross;
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine("轮廓绘制失败: " + ex.Message);
                        }

                        SetOutput(node, ctx, "MatchRegion", finalResult);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("【ShapeMatch】绘制报错: " + ex.Message);
                    }
                }
                else
                {
                    SetOutput(node, ctx, "X", 0.0);
                    SetOutput(node, ctx, "Y", 0.0);
                    SetOutput(node, ctx, "Angle", 0.0);
                    SetOutput(node, ctx, "Scale", 1.0);
                    SetOutput(node, ctx, "Score", 0.0);
                    HObject emptyRegion;
                    HOperatorSet.GenEmptyObj(out emptyRegion);
                    SetOutput(node, ctx, "MatchRegion", emptyRegion);
                }
            }
            finally
            {
                if (needDisposeGray) gray.Dispose();
            }
        }
    }
}
