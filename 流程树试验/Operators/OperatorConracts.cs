using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators
{
    /// <summary>执行期变量黑板。按变量名存取 HObject / HTuple，不感知流程结构。</summary>
    public interface IExecutionContext
    {
        object GetVariable(string name);
        void SetVariable(string name, object value);
        bool HasVariable(string name);
        HObject GetImage(string name);
        HObject GetRegion(string name);
        HTuple GetTuple(string name);
        IEnumerable<string> GetVariableNames();
        void Clear();
        void ClearExcept(HashSet<string> keepVars);
    }

    /// <summary>算子执行器契约。一个 OperatorType 对应一个执行器。</summary>
    public interface IOperatorExecutor
    {
        string OperatorType { get; }
        void Execute(FlowNodeModel node, IExecutionContext ctx);
    }

    /// <summary>IExecutionContext 默认实现：内部字典 + HObject 资源释放。</summary>
    public class FlowExecutionContext : IExecutionContext
    {
        private readonly Dictionary<string, object> _vars = new Dictionary<string, object>();
        public List<OverlayDrawCommand> Overlays { get; private set; } = new List<OverlayDrawCommand>();
        public object GetVariable(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            // 【新增】如果是全局变量，去全局仓库拿
            if (name.StartsWith("[全局] "))
            {
                return GlobalVariableStore.Get(name);
            }

            object v;
            return _vars.TryGetValue(name, out v) ? v : null;
        }

        public void SetVariable(string name, object value)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (value == null)
            {
                object old;
                if (_vars.TryGetValue(name, out old))
                {
                    var oldH = old as HObject;
                    if (oldH != null) { try { oldH.Dispose(); } catch { } }
                    _vars.Remove(name);
                }
                return;
            }

            object oldVal;
            if (_vars.TryGetValue(name, out oldVal))
            {
                var oldH = oldVal as HObject;
                if (oldH != null) { try { oldH.Dispose(); } catch { } }
            }

            _vars[name] = value;
        }

        
        public bool HasVariable(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.StartsWith("[全局] ")) return GlobalVariableStore.Get(name) != null;
            return _vars.ContainsKey(name);
        }

        public HObject GetImage(string name)
        {
            var v = GetVariable(name);
            var h = v as HObject;
            if (h == null) throw new InvalidOperationException("变量 " + name + " 不存在或不是图像");
            return h;
        }

        public HObject GetRegion(string name)
        {
            var v = GetVariable(name);
            var h = v as HObject;
            if (h == null) throw new InvalidOperationException("变量 " + name + " 不存在或不是区域");
            return h;
        }

        public HTuple GetTuple(string name)
        {
            var v = GetVariable(name);
            if (v == null) throw new InvalidOperationException("变量 " + name + " 不存在");
            var t = v as HTuple;
            if (t != null) return t;
            if (v is int) return new HTuple((int)v);
            if (v is long) return new HTuple((double)((long)v));
            if (v is double) return new HTuple((double)v);
            if (v is float) return new HTuple((double)((float)v));
            if (v is bool) return new HTuple(((bool)v) ? 1 : 0);
            if (v is string) return new HTuple((string)v);
            throw new InvalidOperationException("变量 " + name + " 类型不能转 HTuple: " + v.GetType().Name);
        }

        public IEnumerable<string> GetVariableNames()
        {
            var list = new List<string>();
            list.AddRange(_vars.Keys);
            // 注意：这里不加入全局，避免变量表被污染，只看当前的。
            return list;
        }

        public void Clear()
        {
            foreach (var v in _vars.Values)
            {
                var h = v as HObject;
                if (h != null) { try { h.Dispose(); } catch { } }
            }
            _vars.Clear();
        }
        public void ClearExcept(HashSet<string> keepVars)
        {
            if (keepVars == null || keepVars.Count == 0)
            {
                Clear();
                return;
            }

            var toRemove = new List<string>();
            foreach (var kv in _vars)
            {
                if (!keepVars.Contains(kv.Key))
                    toRemove.Add(kv.Key);
            }

            foreach (var key in toRemove)
            {
                var oldH = _vars[key] as HObject;
                if (oldH != null) { try { oldH.Dispose(); } catch { } }
                _vars.Remove(key);
            }
        }

    }
    /// <summary>
    /// 全局黑板：独立于运行上下文，不随 Runner 的清空而消失
    /// </summary>
    public class GlobalContext
    {
        private static GlobalContext _instance;
        public static GlobalContext Instance
        {
            get
            {
                if (_instance == null) _instance = new GlobalContext();
                return _instance;
            }
        }

        private readonly Dictionary<string, object> _vars = new Dictionary<string, object>();

        public void SetVariable(string name, object value)
        {
            if (string.IsNullOrEmpty(name)) return;
            // 替换前释放旧的 HObject
            if (_vars.ContainsKey(name))
            {
                var oldH = _vars[name] as HObject;
                if (oldH != null) { try { oldH.Dispose(); } catch { } }
            }
            _vars[name] = value;
        }

        public object GetVariable(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            object v;
            return _vars.TryGetValue(name, out v) ? v : null;
        }

        public bool HasVariable(string name)
        {
            return !string.IsNullOrEmpty(name) && _vars.ContainsKey(name);
        }

        public IEnumerable<string> GetVariableNames()
        {
            return new List<string>(_vars.Keys);
        }

        public void Clear()
        {
            foreach (var v in _vars.Values)
            {
                var h = v as HObject;
                if (h != null) { try { h.Dispose(); } catch { } }
            }
            _vars.Clear();
        }
    }
    
    public class OverlayDrawCommand
    {
        public string Text { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public string Color { get; set; }
        public int FontSize { get; set; }
        public bool IsGlobal { get; set; } // 标记是否是最终的 OK/NG 大字
    }
}
