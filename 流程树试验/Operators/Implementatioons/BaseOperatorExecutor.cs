using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public abstract class BaseOperatorExecutor : IOperatorExecutor
    {
        public abstract string OperatorType { get; }
        public abstract void Execute(FlowNodeModel node, IExecutionContext ctx);
        // 约定前缀，表示全局资源
       
        // 参数读取辅助
        protected int GetParamInt(FlowNodeModel node, string name, int def)
        {
            object v;
            if (node.ParameterValues != null && node.ParameterValues.TryGetValue(name, out v) && v != null)
            {
                try { return Convert.ToInt32(v); } catch { }
            }
            return def;
        }

        protected double GetParamDouble(FlowNodeModel node, string name, double def)
        {
            object v;
            if (node.ParameterValues != null && node.ParameterValues.TryGetValue(name, out v) && v != null)
            {
                try { return Convert.ToDouble(v); } catch { }
            }
            return def;
        }

        protected string GetParamString(FlowNodeModel node, string name, string def)
        {
            object v;
            if (node.ParameterValues != null && node.ParameterValues.TryGetValue(name, out v) && v != null)
            {
                return v.ToString();
            }
            return def;
        }

        protected bool GetParamBool(FlowNodeModel node, string name, bool def)
        {
            object v;
            if (node.ParameterValues != null && node.ParameterValues.TryGetValue(name, out v) && v != null)
            {
                try { return Convert.ToBoolean(v); } catch { }
            }
            return def;
        }

        // 端口绑定读取辅助
        protected string GetInputVar(FlowNodeModel node, string portName)
        {
            if (node.InputBindings != null && node.InputBindings.ContainsKey(portName))
                return node.InputBindings[portName];
            return null;
        }
        protected string GetOutputVar(FlowNodeModel node, string portName)
        {
            if (node.OutputBindings != null && node.OutputBindings.ContainsKey(portName))
                return node.OutputBindings[portName];
            return null;
        }

        // 输出写入校验
        protected void SetOutput(FlowNodeModel node, IExecutionContext ctx, string portName, object value)
        {
            string varName = GetOutputVar(node, portName);
            if (string.IsNullOrEmpty(varName))
            {
                var h = value as HObject;
                if (h != null) h.Dispose();
                throw new InvalidOperationException("输出端口 " + portName + " 未绑定变量");
            }
            ctx.SetVariable(varName, value);
        }
      
    }
}
