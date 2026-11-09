using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;

namespace 流程树试验
{
    /// <summary>
    /// 静态只读的操作元数据注册表，提供对可用 OperatorMetadata 的检索与分组访问。
    /// </summary>
    /// <remarks>初始化为 BuildDemo() 返回的示例元数据集合。提供获取所有操作、按类型检索以及按分类分组的便捷方法。内部以只读 List
    /// 存储，应将其视为只读视图以避免并发修改。</remarks>
    public static class OperatorRegistry
    {
        private static readonly List<OperatorMetadata> _all = BuildDemo();

        public static IEnumerable<OperatorMetadata> GetAllOperators() => _all;

        public static OperatorMetadata GetOperator(string type)
            => _all.FirstOrDefault(o => o.Type == type);

        public static IEnumerable<IGrouping<string, OperatorMetadata>> GetGroups()
            => _all.GroupBy(o => o.Category);

        // ============================================================
        // 形态学 4 个算子共用参数：形状 / 宽 / 高
        // ============================================================
        private static List<ParameterDefinition> ShapeParams()
        {
            return new List<ParameterDefinition>
            {
                new ParameterDefinition
                {
                    Name = "Shape", DisplayName = "形状", DataType = "enum",
                    DefaultValue = "Rectangle", EnumValues = new[] { "Rectangle", "Circle" }
                },
                new ParameterDefinition
                {
                    Name = "Width", DisplayName = "宽", DataType = "int",
                    DefaultValue = 3, Min = 1, Max = 99
                },
                new ParameterDefinition
                {
                    Name = "Height", DisplayName = "高", DataType = "int",
                    DefaultValue = 3, Min = 1, Max = 99
                }
            };
        }

        private static List<OperatorMetadata> BuildDemo()
        {
            return new List<OperatorMetadata>
            {
                // ==================== 输入 ====================
                new OperatorMetadata
                {
                    Type = "ImageSource",
                    DisplayName = "图像源",
                    Category = "输入",
                    Description = "从文件或相机读取图像",
                    Inputs = new List<PortDefinition>(),
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = false, DefaultVariable = "Image1" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "Source", DisplayName = "来源", DataType = "enum",
                            DefaultValue = "File", EnumValues = new[] { "File", "Directory","Camera" }
                        },
                        new ParameterDefinition
                        {
                            Name = "FilePath", DisplayName = "文件路径", DataType = "string",
                            DefaultValue = "", DialogMode = FileDialogMode.Open
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "Roi",
                    DisplayName = "ROI 绘制",
                    Category = "输入",
                    Description = "交互式绘制 ROI",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = false, DefaultVariable = "ROI1" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "Shape", DisplayName = "形状", DataType = "enum",
                            DefaultValue = "Rectangle", EnumValues = new[] { "Rectangle", "Circle" }
                        },
                        new ParameterDefinition { Name = "Row", DisplayName = "中心Y(Row)", DataType = "double", DefaultValue = 200.0 },
                        new ParameterDefinition { Name = "Col", DisplayName = "中心X(Col)", DataType = "double", DefaultValue = 200.0 },
                        new ParameterDefinition { Name = "Phi", DisplayName = "角度(度)", DataType = "double", DefaultValue = 0.0 },
                        new ParameterDefinition { Name = "Length1", DisplayName = "半宽/半径", DataType = "double", DefaultValue = 100.0 },
                        new ParameterDefinition { Name = "Length2", DisplayName = "半高", DataType = "double", DefaultValue = 50.0 },
                        new ParameterDefinition { Name = "IsArray", DisplayName = "阵列多区域", DataType = "bool", DefaultValue = false },
                        new ParameterDefinition { Name = "ArrayRows", DisplayName = "阵列行数", DataType = "int", DefaultValue = 2, Min = 1, Max = 50 },
                        new ParameterDefinition { Name = "ArrayCols", DisplayName = "阵列列数", DataType = "int", DefaultValue = 2, Min = 1, Max = 50 },
                        new ParameterDefinition { Name = "RowSpacing", DisplayName = "行间距", DataType = "double", DefaultValue = 150.0 },
                        new ParameterDefinition { Name = "ColSpacing", DisplayName = "列间距", DataType = "double", DefaultValue = 150.0 }
                    }
                },

                // ==================== 预处理 ====================
                new OperatorMetadata
                {
                    Type = "GrayScale",
                    DisplayName = "灰度化",
                    Category = "预处理",
                    Description = "RGB 转灰度",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "ImageGray" }
                    },
                    Parameters = new List<ParameterDefinition>()
                },
                new OperatorMetadata
                {
                    Type = "GaussianBlur",
                    DisplayName = "高斯滤波",
                    Category = "预处理",
                    Description = "高斯平滑",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "ImageBlur" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "KernelSize", DisplayName = "核大小", DataType = "int",
                            DefaultValue = 3, Min = 1, Max = 99
                        },
                        new ParameterDefinition
                        {
                            Name = "Sigma", DisplayName = "Sigma", DataType = "double",
                            DefaultValue = 1.5, Min = 0.1, Max = 20.0
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "MedianBlur",
                    DisplayName = "中值滤波",
                    Category = "预处理",
                    Description = "中值平滑，去椒盐噪声",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "ImageMedian" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "KernelSize", DisplayName = "核大小", DataType = "int",
                            DefaultValue = 3, Min = 1, Max = 99
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "HistogramEqualize",
                    DisplayName = "直方图均衡",
                    Category = "预处理",
                    Description = "增强图像对比度",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "ImageEq" }
                    },
                    Parameters = new List<ParameterDefinition>()
                },

                // ==================== 分割 ====================
                new OperatorMetadata
                {
                    Type = "Threshold",
                    DisplayName = "阈值分割",
                    Category = "分割",
                    Description = "灰度阈值分割",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = false, DefaultVariable = "RegionBin" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "MinGray", DisplayName = "最小灰度", DataType = "int",
                            DefaultValue = 0, Min = 0, Max = 255
                        },
                        new ParameterDefinition
                        {
                            Name = "MaxGray", DisplayName = "最大灰度", DataType = "int",
                            DefaultValue = 128, Min = 0, Max = 255
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "AutoThreshold",
                    DisplayName = "自动阈值",
                    Category = "分割",
                    Description = "Otsu 自动阈值分割",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "ImageGray" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = false, DefaultVariable = "RegionAuto" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "Polarity", DisplayName = "极性", DataType = "enum",
                            DefaultValue = "Dark", EnumValues = new[] { "Dark", "Light" }
                        }
                    }
                },

                // ==================== 形态学 ====================
                new OperatorMetadata
                {
                    Type = "Erosion",
                    DisplayName = "腐蚀",
                    Category = "形态学",
                    Description = "区域腐蚀",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "RegionOut", DataType = "Region", Required = false, DefaultVariable = "RegionErode" }
                    },
                    Parameters = ShapeParams()
                },
                new OperatorMetadata
                {
                    Type = "Dilation",
                    DisplayName = "膨胀",
                    Category = "形态学",
                    Description = "区域膨胀",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "RegionOut", DataType = "Region", Required = false, DefaultVariable = "RegionDilate" }
                    },
                    Parameters = ShapeParams()
                },
                new OperatorMetadata
                {
                    Type = "Opening",
                    DisplayName = "开运算",
                    Category = "形态学",
                    Description = "先腐蚀后膨胀",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "RegionOut", DataType = "Region", Required = false, DefaultVariable = "RegionOpen" }
                    },
                    Parameters = ShapeParams()
                },
                new OperatorMetadata
                {
                    Type = "Closing",
                    DisplayName = "闭运算",
                    Category = "形态学",
                    Description = "先膨胀后腐蚀",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "RegionOut", DataType = "Region", Required = false, DefaultVariable = "RegionClose" }
                    },
                    Parameters = ShapeParams()
                },

                // ==================== 分析 ====================
                new OperatorMetadata
                {
                    Type = "Blob",
                    DisplayName = "Blob 分析",
                    Category = "分析",
                    Description = "连通域分析",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "RegionOut", DataType = "Region", Required = false, DefaultVariable = "BlobRegion" },
                        new PortDefinition { Name = "BlobCount", DataType = "int", Required = false, DefaultVariable = "BlobCount" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "Feature", DisplayName = "过滤特征", DataType = "enum",
                            DefaultValue = "area", EnumValues = new[] { "area", "circularity", "rectangularity" }
                        },
                        new ParameterDefinition
                        {
                            Name = "Min", DisplayName = "最小值", DataType = "double",
                            DefaultValue = 100.0, Min = 0, Max = 1000000
                        },
                        new ParameterDefinition
                        {
                            Name = "Max", DisplayName = "最大值", DataType = "double",
                            DefaultValue = 1000000.0, Min = 0, Max = 1000000
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "ContourExtract",
                    DisplayName = "轮廓提取",
                    Category = "分析",
                    Description = "提取区域轮廓",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Contour", DataType = "Region", Required = false, DefaultVariable = "Contour1" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "Mode", DisplayName = "模式", DataType = "enum",
                            DefaultValue = "Border", EnumValues = new[] { "Border", "Center" }
                        }
                    }
                },
                new OperatorMetadata
                {
                    Type = "GrayStatistics",
                    DisplayName = "灰度统计",
                    Category = "分析",
                    Description = "区域灰度统计（均值、最小、最大）",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "ImageGray" },
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "RegionBin" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Mean", DataType = "double", Required = false, DefaultVariable = "GrayMean" },
                        new PortDefinition { Name = "Min", DataType = "double", Required = false, DefaultVariable = "GrayMin" },
                        new PortDefinition { Name = "Max", DataType = "double", Required = false, DefaultVariable = "GrayMax" },
                          new PortDefinition { Name = "Deviation", DataType = "double", Required = false, DefaultVariable = "GrayDev" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "MinGray", DisplayName = "最小灰度", DataType = "double",
                            DefaultValue = 0.0, Min = 0, Max = 255
                        },
                        new ParameterDefinition
                        {
                            Name = "MaxGray", DisplayName = "最大灰度", DataType = "double",
                            DefaultValue = 255.0, Min = 0, Max = 255
                        },
                        new ParameterDefinition
                        {
                            Name = "Percent", DisplayName = "排除比例", DataType = "double",
                            DefaultValue = 0.0, Min = 0.0, Max = 0.49
                        }
                    }
                },

                // ==================== 定位 ====================
                new OperatorMetadata
                {
                    Type = "TemplateMatch",
                    DisplayName = "模板匹配",
                    Category = "定位",
                    Description = "NCC 模板匹配",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "ImageGray" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "X", DataType = "double", Required = false, DefaultVariable = "MatchX" },
                        new PortDefinition { Name = "Y", DataType = "double", Required = false, DefaultVariable = "MatchY" },
                        new PortDefinition { Name = "Score", DataType = "double", Required = false, DefaultVariable = "MatchScore" },
                        new PortDefinition { Name = "Angle", DataType = "double", DefaultVariable = "MatchAngle" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "TemplatePath", DisplayName = "模板路径", DataType = "string",
                            DefaultValue = "", DialogMode = FileDialogMode.Open
                        },
                        new ParameterDefinition
                        {
                            Name = "MinScore", DisplayName = "最低分数", DataType = "double",
                            DefaultValue = 0.7, Min = 0.0, Max = 1.0
                        },
                        new ParameterDefinition
                        {
                            Name = "AngleRange", DisplayName = "角度范围", DataType = "double",
                            DefaultValue = 30.0, Min = 0.0, Max = 180.0
                        } ,
                        new ParameterDefinition
                        {
                            Name = "NumLevels", DisplayName = "金字塔层级", DataType = "enum",
                            DefaultValue = "auto", EnumValues = new[] { "auto", "1", "2", "3", "4", "5" }
                        },
                        new ParameterDefinition
                        {
                            Name = "AngleStep", DisplayName = "角度步长", DataType = "double",
                            DefaultValue = 0.0174, Min = 0.001, Max = 0.5
                        }
                    }
                },   new OperatorMetadata
                {
                    Type = "RegionAlign",
                    DisplayName = "区域对齐/位置补正",
                    Category = "定位",
                    Description = "根据参考中心坐标和实际匹配坐标，平移旋转目标区域",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "BaseRegion", DataType = "Region", Required = true, DefaultVariable = "ROI1" }, // 要搬动的框
                        new PortDefinition { Name = "RefRegion", DataType = "Region", Required = false, DefaultVariable = "RefRegion" },     // 参考基准区域(可选，用于一键提取)
                        new PortDefinition { Name = "ActualRow", DataType = "double", Required = true, DefaultVariable = "MatchY" },
                        new PortDefinition { Name = "ActualCol", DataType = "double", Required = true, DefaultVariable = "MatchX" },
                        new PortDefinition { Name = "ActualAngle", DataType = "double", Required = true, DefaultVariable = "MatchAngle" },
                        
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "AlignedRegion", DataType = "Region", Required = false, DefaultVariable = "AlignedROI" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "RefRow", DisplayName = "模板基准Row", DataType = "double", DefaultValue = 200.0 },
                        new ParameterDefinition { Name = "RefCol", DisplayName = "模板基准Col", DataType = "double", DefaultValue = 200.0 },
                        new ParameterDefinition { Name = "RefAngle", DisplayName = "模板基准Angle(度)", DataType = "double", DefaultValue = 0.0 }
                    }
                },
                new OperatorMetadata
                {
                    Type = "CropImage",
                    DisplayName = "图像裁剪",
                    Category = "预处理",
                    Description = "根据区域裁剪出局部图像",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" },
                        new PortDefinition { Name = "Region", DataType = "Region", Required = true, DefaultVariable = "AlignedROI" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "CroppedImg" }
                    },
                    Parameters = new List<ParameterDefinition>()
                },
                 new OperatorMetadata
                {
                    Type = "ShapeMatch",
                    DisplayName = "形状匹配",
                    Category = "定位",
                    Description = "基于边缘的模板匹配，支持动态模板输入或文件导入",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" },
                        new PortDefinition { Name = "TemplateImage", DataType = "HObject", Required = false, DefaultVariable = "CroppedImg" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "MatchRegion", DataType = "Region", Required = false, DefaultVariable = "MatchRegion" }, // 【新增】
                        new PortDefinition { Name = "X", DataType = "double", Required = false, DefaultVariable = "MatchX" },
                        new PortDefinition { Name = "Y", DataType = "double", Required = false, DefaultVariable = "MatchY" },
                        new PortDefinition { Name = "Angle", DataType = "double", Required = false, DefaultVariable = "MatchAngle" },
                        new PortDefinition { Name = "Scale", DataType = "double", Required = false, DefaultVariable = "MatchScale" },
                        new PortDefinition { Name = "Score", DataType = "double", Required = false, DefaultVariable = "MatchScore" }
                    },
                     Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "TemplatePath", DisplayName = "模板路径(备选)", DataType = "string", DefaultValue = "", DialogMode = FileDialogMode.Open },
                        new ParameterDefinition { Name = "MinScore", DisplayName = "最低分数", DataType = "double", DefaultValue = 0.5, Min = 0.1, Max = 1.0 }, // 【优化】降低到0.5
                        new ParameterDefinition { Name = "Contrast", DisplayName = "边缘对比度", DataType = "int", DefaultValue = 10, Min = 1, Max = 255 }, // 【新增】控制边缘提取
                        new ParameterDefinition { Name = "MinSize", DisplayName = "最小边缘", DataType = "int", DefaultValue = 3, Min = 1, Max = 50 },    // 【新增】过滤噪点
                        new ParameterDefinition { Name = "AngleStart", DisplayName = "起始角度", DataType = "double", DefaultValue = -30.0 },
                        new ParameterDefinition { Name = "AngleExtent", DisplayName = "角度范围", DataType = "double", DefaultValue = 60.0 },
                        new ParameterDefinition { Name = "MinScale", DisplayName = "最小缩放", DataType = "double", DefaultValue = 0.9, Min = 0.1, Max = 5.0 },
                        new ParameterDefinition { Name = "MaxScale", DisplayName = "最大缩放", DataType = "double", DefaultValue = 1.1, Min = 0.1, Max = 5.0 },
                        new ParameterDefinition { Name = "NumMatches", DisplayName = "匹配个数", DataType = "int", DefaultValue = 1, Min = 1, Max = 50 },
                        new ParameterDefinition { Name = "Greediness", DisplayName = "搜索贪婪度(0-1)", DataType = "double", DefaultValue = 0.7, Min = 0.0, Max = 1.0 },
                        new ParameterDefinition { Name = "Metric", DisplayName = "极性", DataType = "enum", DefaultValue = "use_polarity", EnumValues = new[] { "use_polarity", "ignore_local_polarity", "ignore_global_polarity" } },
                        new ParameterDefinition { Name = "NumLevels", DisplayName = "金字塔层数", DataType = "enum", DefaultValue = "auto", EnumValues = new[] { "auto", "1", "2", "3", "4", "5" } },
                    }
                },
                // ==================== 逻辑 ====================
                    new OperatorMetadata
                {
                    Type = "Compare",
                    DisplayName = "数值比较",
                    Category = "逻辑",
                    Description = "比较数值并输出布尔结果",
                    Inputs = new List<PortDefinition> { new PortDefinition { Name = "Value", DataType = "double", Required = true, DefaultVariable = "" } },
                    Outputs = new List<PortDefinition> { new PortDefinition { Name = "Result", DataType = "bool", Required = false, DefaultVariable = "CompareResult" } },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "Operator", DisplayName = "比较符", DataType = "enum", DefaultValue = ">", EnumValues = new[] { ">", ">=", "==", "!=", "<", "<=" } },
                        new ParameterDefinition { Name = "Threshold", DisplayName = "阈值", DataType = "double", DefaultValue = 10000.0 }
                    }
                },
                new OperatorMetadata
                {
                    Type = "LogicGate",
                    DisplayName = "逻辑组合",
                    Category = "逻辑",
                    Description = "AND / OR 组合两个布尔值",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Condition1", DataType = "bool", Required = true, DefaultVariable = "CompareResult" },
                        new PortDefinition { Name = "Condition2", DataType = "bool", Required = true, DefaultVariable = "" }
                    },
                    Outputs = new List<PortDefinition> { new PortDefinition { Name = "Result", DataType = "bool", Required = false, DefaultVariable = "LogicResult" } },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "Mode", DisplayName = "模式", DataType = "enum", DefaultValue = "AND", EnumValues = new[] { "AND", "OR" } }
                    }
                },
                new OperatorMetadata
                {
                    Type = "Judge",
                    DisplayName = "最终判定",
                    Category = "逻辑",
                    Description = "接收最终Bool值，决定整个流程是否OK",
                    Inputs = new List<PortDefinition> { new PortDefinition { Name = "Condition", DataType = "bool", Required = true, DefaultVariable = "LogicResult" } },
                    Outputs = new List<PortDefinition>(),
                    Parameters = new List<ParameterDefinition>()
                },

                // ==================== 输出 ====================
                new OperatorMetadata
                {
                    Type = "ImageSave",
                    DisplayName = "图像保存",
                    Category = "输出",
                    Description = "将图像保存到文件",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>(),
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition
                        {
                            Name = "SavePath", DisplayName = "保存路径", DataType = "string",
                            DefaultValue = "", DialogMode = FileDialogMode.Save
                        },
                        new ParameterDefinition
                        {
                            Name = "Format", DisplayName = "格式", DataType = "enum",
                            DefaultValue = "bmp", EnumValues = new[] { "bmp", "jpg", "png" }
                        },
                        new ParameterDefinition
                        {
                            Name = "Overwrite", DisplayName = "覆盖", DataType = "bool", DefaultValue = false
                        }
                    }
                },

                  new OperatorMetadata
                {
                    Type = "DisplayText",
                    DisplayName = "图像文本叠加",
                    Category = "输出",
                    Description = "在图像指定位置绘制文本",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" },
                        new PortDefinition { Name = "Text", DataType = "string", Required = true, DefaultVariable = "TextResult" },
                        new PortDefinition { Name = "X", DataType = "double", Required = false, DefaultVariable = "" },
                        new PortDefinition { Name = "Y", DataType = "double", Required = false, DefaultVariable = "" }
                    },
                    Outputs = new List<PortDefinition> { new PortDefinition { Name = "ImageOut", DataType = "HObject", Required = false, DefaultVariable = "ImageWithText" } },
                   Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "PositionMode", DisplayName = "位置模式", DataType = "enum", DefaultValue = "TopLeft", EnumValues = new[] { "TopLeft", "TopRight", "BottomLeft", "BottomRight", "Custom" } },
                        new ParameterDefinition { Name = "Prefix", DisplayName = "文本前缀", DataType = "string", DefaultValue = "值: " },
                        new ParameterDefinition { Name = "Color", DisplayName = "颜色", DataType = "enum", DefaultValue = "green", EnumValues = new[] { "green", "red", "yellow", "blue", "white" } },
                        new ParameterDefinition { Name = "FontSize", DisplayName = "字体大小", DataType = "int", DefaultValue = 30, Min = 10, Max = 100 },
                        new ParameterDefinition { Name = "OffsetX", DisplayName = "X轴微调", DataType = "double", DefaultValue = 0.0 },
                        new ParameterDefinition { Name = "OffsetY", DisplayName = "Y轴微调", DataType = "double", DefaultValue = 0.0 }
                    }
                },
                new OperatorMetadata
                {
                    Type = "End",
                    DisplayName = "结束",
                    Category = "输出",
                    Description = "流程结束",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Value", DataType = "string", Required = false, DefaultVariable = "" }
                    },
                    Outputs = new List<PortDefinition>(),
                    Parameters = new List<ParameterDefinition>()
                },
                   // ==================== 测量与识别 ====================
                new OperatorMetadata
                {
                    Type = "MeasureLine",
                    DisplayName = "直线测量(亚像素)",
                    Category = "测量",
                    Description = "提取亚像素边缘并拟合直线",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" },
                        new PortDefinition { Name = "SearchRegion", DataType = "Region", Required = false, DefaultVariable = "ROI1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "LineXLD", DataType = "Region", Required = false, DefaultVariable = "FittedLine" },
                        new PortDefinition { Name = "StartRow", DataType = "double", Required = false, DefaultVariable = "LineStartY" },
                        new PortDefinition { Name = "StartCol", DataType = "double", Required = false, DefaultVariable = "LineStartX" },
                        new PortDefinition { Name = "EndRow", DataType = "double", Required = false, DefaultVariable = "LineEndY" },
                        new PortDefinition { Name = "EndCol", DataType = "double", Required = false, DefaultVariable = "LineEndX" },
                        new PortDefinition { Name = "Angle", DataType = "double", Required = false, DefaultVariable = "LineAngle" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "Alpha", DisplayName = "边缘平滑(Alpha)", DataType = "double", DefaultValue = 1.0, Min = 0.1, Max = 10.0 },
                        new ParameterDefinition { Name = "Low", DisplayName = "低阈值", DataType = "int", DefaultValue = 20, Min = 1, Max = 255 },
                        new ParameterDefinition { Name = "High", DisplayName = "高阈值", DataType = "int", DefaultValue = 40, Min = 1, Max = 255 },
                        new ParameterDefinition { Name = "MinLength", DisplayName = "最小轮廓长度", DataType = "int", DefaultValue = 30, Min = 1, Max = 9999 }
                    }
                },
                new OperatorMetadata
                {
                    Type = "MeasureCircle",
                    DisplayName = "圆测量(亚像素)",
                    Category = "测量",
                    Description = "提取亚像素边缘并拟合圆",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" },
                        new PortDefinition { Name = "SearchRegion", DataType = "Region", Required = false, DefaultVariable = "ROI1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "CircleXLD", DataType = "Region", Required = false, DefaultVariable = "FittedCircle" },
                        new PortDefinition { Name = "CenterRow", DataType = "double", Required = false, DefaultVariable = "CircleCenterY" },
                        new PortDefinition { Name = "CenterCol", DataType = "double", Required = false, DefaultVariable = "CircleCenterX" },
                        new PortDefinition { Name = "Radius", DataType = "double", Required = false, DefaultVariable = "CircleRadius" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "Alpha", DisplayName = "边缘平滑(Alpha)", DataType = "double", DefaultValue = 1.0, Min = 0.1, Max = 10.0 },
                        new ParameterDefinition { Name = "Low", DisplayName = "低阈值", DataType = "int", DefaultValue = 20, Min = 1, Max = 255 },
                        new ParameterDefinition { Name = "High", DisplayName = "高阈值", DataType = "int", DefaultValue = 40, Min = 1, Max = 255 },
                        new ParameterDefinition { Name = "MinLength", DisplayName = "最小轮廓长度", DataType = "int", DefaultValue = 30, Min = 1, Max = 9999 }
                    }
                },
                new OperatorMetadata
                {
                    Type = "ReadCode",
                    DisplayName = "二维码/条码识别",
                    Category = "识别",
                    Description = "识别图像中的 DataCode 或 BarCode",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Image", DataType = "HObject", Required = true, DefaultVariable = "Image1" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "CodeRegion", DataType = "Region", Required = false, DefaultVariable = "CodeXLD" },
                        new PortDefinition { Name = "CodeText", DataType = "string", Required = false, DefaultVariable = "CodeText" },
                        new PortDefinition { Name = "IsSuccess", DataType = "bool", Required = false, DefaultVariable = "CodeSuccess" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "CodeType", DisplayName = "码类型", DataType = "enum", DefaultValue = "QR Code", EnumValues = new[] { "QR Code", "Bar Code" } }
                    }
                },
                new OperatorMetadata
                {
                    Type = "MathCalculate",
                    DisplayName = "数学计算",
                    Category = "逻辑",
                    Description = "两个数值的计算",
                    Inputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Value1", DataType = "double", Required = true, DefaultVariable = "LineAngle" },
                        new PortDefinition { Name = "Value2", DataType = "double", Required = false, DefaultVariable = "" }
                    },
                    Outputs = new List<PortDefinition>
                    {
                        new PortDefinition { Name = "Result", DataType = "double", Required = false, DefaultVariable = "MathResult" }
                    },
                    Parameters = new List<ParameterDefinition>
                    {
                        new ParameterDefinition { Name = "Operator", DisplayName = "运算符", DataType = "enum", DefaultValue = "Distance", EnumValues = new[] { "+", "-", "*", "/", "Distance" } }
                    }
                },

            };
        }
    }
}
