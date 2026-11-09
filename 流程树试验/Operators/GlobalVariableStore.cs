using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators
{
    
    public static class GlobalVariableStore
    {
        private static readonly Dictionary<string, object> _vars = new Dictionary<string, object>();

        public static void Set(string name, object value)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (value == null) { _vars.Remove(name); return; }

            // 如果覆盖了旧的 HObject，要释放它
            if (_vars.ContainsKey(name))
            {
                var oldH = _vars[name] as HObject;
                if (oldH != null) { try { oldH.Dispose(); } catch { } }
            }
            _vars[name] = value;
        }

        public static object Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            object v;
            return _vars.TryGetValue(name, out v) ? v : null;
        }

        public static IEnumerable<string> GetKeys()
        {
            return _vars.Keys;
        }
        public static void Remove(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (_vars.ContainsKey(name))
            {
                var oldH = _vars[name] as HObject;
                if (oldH != null) { try { oldH.Dispose(); } catch { } }
                _vars.Remove(name);
            }
        }

        public static void Clear()
        {
            foreach (var v in _vars.Values)
            {
                var h = v as HObject;
                if (h != null) { try { h.Dispose(); } catch { } }
            }
            _vars.Clear();
        }
    }
}
