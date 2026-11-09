using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using 流程树试验.Operators.Implementatioons;

namespace 流程树试验.Operators
{
    /// <summary>算子类型 → 执行器 映射。静态构造时注册默认实现。</summary>
    public static class OperatorExecutorRegistry
    {
        private static readonly Dictionary<string, IOperatorExecutor> _map =
            new Dictionary<string, IOperatorExecutor>();

        static OperatorExecutorRegistry()
        {
            Register(new ImageSourceExecutor());// 【新增】注册图像源算子
            Register(new GrayScaleExecutor());// 【新增】注册灰度化算子
            Register(new ThresholdExecutor());// 【新增】注册二值化算子

            // T1
            Register(new GaussianBlurExecutor());// 【新增】注册高斯模糊算子
            Register(new BlobExecutor());// 【新增】注册连通域算子
            Register(new ImageSaveExecutor());// 【新增】注册图像保存算子

            // T2
            Register(new MedianBlurExecutor());// 【新增】注册中值滤波算子
            Register(new HistogramEqualizeExecutor());// 【新增】注册直方图均衡化算子
            Register(new MorphologyExecutor("Erosion"));// 【新增】注册形态学腐蚀算子
            Register(new MorphologyExecutor("Dilation"));// 【新增】注册形态学膨胀算子
            Register(new MorphologyExecutor("Opening"));// 【新增】注册形态学开运算算子
            Register(new MorphologyExecutor("Closing"));// 【新增】注册形态学闭运算算子

            // T3
            Register(new GrayStatisticsExecutor());// 【新增】注册灰度统计算子
            Register(new ResultOutputExecutor());// 【新增】注册结果输出算子

            //T4
            Register(new TemplateMatchExecutor());// 【新增】注册模板匹配算子
            Register(new ContourExtractExecutor());// 【新增】注册轮廓提取算子
            Register(new RoiExecutor());// 【新增】注册 ROI 算子
            Register(new EndExecutor());// 【新增】注册结束算子

            Register(new CompareExecutor());// 【新增】注册判定算子
            Register(new LogicAndExecutor());// 【新增】注册逻辑与算子

            //T5
            Register(new RegionAlignExecutor());// 【新增】注册区域补正算子
            Register(new CropImageExecutor());// 【新增】注册裁剪算子
            Register(new ShapeMatchExecutor());// 【新增】注册形状匹配算子


            Register(new CompareExecutor());// 【新增】注册判定算子
            Register(new LogicGateExecutor());// 【新增】注册逻辑门算子
            Register(new JudgeExecutor());// 【新增】注册最终判定算子
            Register(new DisplayTextExecutor());// 【新增】注册显示文本算子

            Register(new MeasureLineExecutor());// 【新增】注册测量直线算子
            Register(new MeasureCircleExecutor());// 【新增】注册测量圆算子
            Register(new ReadCodeExecutor());// 【新增】注册码识别算子
            Register(new MathCalculateExecutor());// 【新增】注册数学计算算子
        }

        public static void Register(IOperatorExecutor ex)
        {
            if (ex == null || string.IsNullOrEmpty(ex.OperatorType)) return;
            _map[ex.OperatorType] = ex;
        }

        public static IOperatorExecutor Get(string type)
        {
            if (string.IsNullOrEmpty(type)) return null;
            IOperatorExecutor ex;
            return _map.TryGetValue(type, out ex) ? ex : null;
        }

        public static bool IsSupported(string type)
        {
            return Get(type) != null;
        }
    }
}
