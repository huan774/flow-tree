using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;

namespace 流程树试验
{
    /// <summary>
    /// 流程树节点模型，包含算子类型、参数、输入输出绑定、子节点等信息。
    /// </summary>
    public class FlowNodeModel
    {
        //唯一标识
        public string NodeId { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        //工具箱显示名称
        public string DisplayName { get; set; }
        //算子类型（HImage/Region）
        public string OperatorType { get; set; }
        //是否启用
        public bool Enabled { get; set; } = true;
        //断点
        public bool IsBreakpoint { get; set; }
        public Dictionary<string, string> InputBindings { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> OutputBindings { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, object> ParameterValues { get; set; } = new Dictionary<string, object>();
        public List<FlowNodeModel> Children { get; set; } = new List<FlowNodeModel>();
    }

    /// <summary>
    /// 算子端口定义，包括名称、数据类型、是否必需、默认绑定变量等信息。
    /// </summary>
    public class PortDefinition
    {
        public string Name { get; set; }
        public string DataType { get; set; }   // HObject / Region / double / int / bool / string
        public bool Required { get; set; }
        public string DefaultVariable { get; set; }
    }

    /// <summary>
    /// 算子参数定义，包括名称、显示名、数据类型、默认值、范围、枚举值等信息。
    /// </summary>
    public class ParameterDefinition
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string DataType { get; set; }   // int / double / bool / string / enum
        public object DefaultValue { get; set; }
        public double? Min { get; set; }
        public double? Max { get; set; }
        public string[] EnumValues { get; set; }   // DataType == "enum" 时使用
        public FileDialogMode DialogMode { get; set; } = FileDialogMode.None;   // 新增：路径弹窗模式
    }

    /// <summary>
    /// 算子元数据，包括类型、显示名、分类、描述、输入输出端口定义、参数定义等信息。
    /// </summary>
    public class OperatorMetadata
    {
        public string Type { get; set; }
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public List<PortDefinition> Inputs { get; set; } = new List<PortDefinition>();
        public List<PortDefinition> Outputs { get; set; } = new List<PortDefinition>();
        public List<ParameterDefinition> Parameters { get; set; } = new List<ParameterDefinition>();
    }
}
