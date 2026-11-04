using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
 
    
        public class MorphologyExecutor : BaseOperatorExecutor
        {
            private readonly string _type;
            public MorphologyExecutor(string type) { _type = type; }
            public override string OperatorType { get { return _type; } }

            public override void Execute(FlowNodeModel node, IExecutionContext ctx)
            {
                string inVar = GetInputVar(node, "Region");
                if (string.IsNullOrEmpty(inVar)) throw new InvalidOperationException("输入端口 Region 未绑定");
                HObject region = ctx.GetRegion(inVar);

                string shape = GetParamString(node, "Shape", "Rectangle");
                int w = GetParamInt(node, "Width", 3);
                int h = GetParamInt(node, "Height", 3);

                HObject res = null;
                try
                {
                    // 根据形状选择对应的专用算子
                    if (shape == "Circle")
                    {
                        // 圆形结构元素，使用半径（取宽高中较大的值的一半，或直接用宽度）
                        // 这里为了简化，使用 Width 作为半径参数
                        double radius = w / 2.0;
                        if (radius < 0.5) radius = 0.5; // 最小半径

                        if (_type == "Erosion")
                            HOperatorSet.ErosionCircle(region, out res, radius);
                        else if (_type == "Dilation")
                            HOperatorSet.DilationCircle(region, out res, radius);
                        else if (_type == "Opening")
                            HOperatorSet.OpeningCircle(region, out res, radius);
                        else // Closing
                            HOperatorSet.ClosingCircle(region, out res, radius);
                    }
                    else // Rectangle
                    {
                        // 矩形结构元素，使用 Width 和 Height
                        if (_type == "Erosion")
                            HOperatorSet.ErosionRectangle1(region, out res, w, h);
                        else if (_type == "Dilation")
                            HOperatorSet.DilationRectangle1(region, out res, w, h);
                        else if (_type == "Opening")
                            HOperatorSet.OpeningRectangle1(region, out res, w, h);
                        else // Closing
                            HOperatorSet.ClosingRectangle1(region, out res, w, h);
                    }
                }
                catch (Exception ex)
                {
                    if (res != null) res.Dispose();
                    throw new InvalidOperationException("形态学操作失败: " + ex.Message, ex);
                }

                SetOutput(node, ctx, "RegionOut", res);
            }
        }
    }
