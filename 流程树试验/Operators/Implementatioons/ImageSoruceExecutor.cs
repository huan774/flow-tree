using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验.Operators.Implementatioons
{
    public class ImageSourceExecutor : BaseOperatorExecutor
    {
        public override string OperatorType { get { return "ImageSource"; } }

        // 按路径隔离的状态缓存
        private class DirState
        {
            public List<string> Files = new List<string>();
            public int CurrentIndex = 0;
        }
        private static Dictionary<string, DirState> _dirStates = new Dictionary<string, DirState>(StringComparer.OrdinalIgnoreCase);

        // 暂存等待 Commit 的路径（只有整轮跑通才会 Commit）
        private static string _pendingCommitPath = null;

        public override void Execute(FlowNodeModel node, IExecutionContext ctx)
        {
            string source = GetParamString(node, "Source", "File");
            string path = GetParamString(node, "FilePath", "").Trim();

            if (source == "Camera") throw new NotSupportedException("相机采集未接入");
            if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("未配置路径");

            HObject img = null;

            if (source == "Directory")
            {
                if (!Directory.Exists(path)) throw new DirectoryNotFoundException("目录不存在: " + path);

                if (!_dirStates.ContainsKey(path))
                {
                    var state = new DirState();
                    var files = Directory.GetFiles(path, "*.*", SearchOption.TopDirectoryOnly);
                    foreach (var f in files)
                    {
                        string ext = Path.GetExtension(f).ToLower();
                        if (ext == ".bmp" || ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".tif")
                            state.Files.Add(f);
                    }
                    _dirStates[path] = state;
                }

                var dirState = _dirStates[path];
                if (dirState.Files.Count == 0) throw new FileNotFoundException("目录下没有支持的图片");

                if (dirState.CurrentIndex >= dirState.Files.Count)
                {
                    throw new EndOfStreamException("文件夹读取完毕");
                }

                // 读取当前索引的图，但不递增！
                string curFile = dirState.Files[dirState.CurrentIndex];
                HOperatorSet.ReadImage(out img, curFile);

                // 记录待提交的路径，等 Runner 跑完通知
                _pendingCommitPath = path;
            }
            else // File 模式
            {
                if (!File.Exists(path)) throw new FileNotFoundException("文件不存在: " + path);
                HOperatorSet.ReadImage(out img, path);
            }

            string outVar = GetOutputVar(node, "Image");
            if (string.IsNullOrEmpty(outVar))
            {
                img.Dispose();
                throw new InvalidOperationException("输出端口 Image 未绑定变量");
            }
            ctx.SetVariable(outVar, img);
        }

        /// <summary>
        /// 整轮流程成功跑完后，由 Runner 调用，真正推进游标
        /// </summary>
        public void Commit()
        {
            if (!string.IsNullOrEmpty(_pendingCommitPath) && _dirStates.ContainsKey(_pendingCommitPath))
            {
                _dirStates[_pendingCommitPath].CurrentIndex++;
                _pendingCommitPath = null;
            }
        }

        public void ResetState(string path = null)
        {
            _pendingCommitPath = null;
            if (string.IsNullOrEmpty(path))
            {
                foreach (var state in _dirStates.Values) state.CurrentIndex = 0;
            }
            else if (_dirStates.ContainsKey(path))
            {
                _dirStates[path].CurrentIndex = 0;
            }
        }
    }
}

