using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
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
        } // ================== 新增：持久化 ==================
        public static void SaveToDirectory(string dirPath)
        {
            if (!Directory.Exists(dirPath)) Directory.CreateDirectory(dirPath);

            // 清理旧文件
            foreach (var f in Directory.GetFiles(dirPath)) File.Delete(f);

            var meta = new Dictionary<string, string>();
            foreach (var kv in _vars)
            {
                string safeName = kv.Key.Replace("[", "").Replace("]", "").Replace(" ", "_");
                if (kv.Value is HObject hObj)
                {
                    string filePath = Path.Combine(dirPath, safeName + ".hobj");
                    HOperatorSet.WriteObject(hObj, filePath);
                    meta[kv.Key] = filePath;
                }
            }

            // 将元数据存为 JSON
            var js = new System.Web.Script.Serialization.JavaScriptSerializer();
            File.WriteAllText(Path.Combine(dirPath, "meta.json"), js.Serialize(meta));
        }

        public static void LoadFromDirectory(string dirPath)
        {
            Clear();
            string metaFile = Path.Combine(dirPath, "meta.json");
            if (!File.Exists(metaFile)) return;

            var js = new System.Web.Script.Serialization.JavaScriptSerializer();
            var meta = js.Deserialize<Dictionary<string, string>>(File.ReadAllText(metaFile));

            foreach (var kv in meta)
            {
                if (File.Exists(kv.Value))
                {
                    HObject hObj;
                    HOperatorSet.ReadObject(out hObj, kv.Value);
                    _vars[kv.Key] = hObj;
                }
            }
        }
    }
}
