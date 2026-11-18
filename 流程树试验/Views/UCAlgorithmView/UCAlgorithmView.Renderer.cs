using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using 流程树试验;
using 流程树试验.Operators;

namespace MultiSerVIsion.Solution.Presentation.UserControls
{
   public partial class UCAlgorithmView
    {
        // ============================================================
        // 执行期：将节点输出显示到 Halcon 控件
        // ============================================================
        private void ShowNodeOutput(FlowNodeModel node)
        {
            if (_halconWindow == null || _executionContext == null || node == null) return;

            // 1. 防重影拦截（去掉了阵列判断）
            if (_activeDrawingObject != null && _currentDrawingNode != null && _currentDrawingNode.NodeId == node.NodeId)
            {
                return;
            }

            var meta = OperatorRegistry.GetOperator(node.OperatorType);
            if (meta == null) return;

            string outVar = null;
            string outType = null;

            foreach (var port in meta.Outputs)
            {
                if (port.DataType != "HObject" && port.DataType != "Region") continue;
                string varName = null;
                if (node.OutputBindings != null) node.OutputBindings.TryGetValue(port.Name, out varName);
                if (!string.IsNullOrEmpty(varName) && _executionContext.HasVariable(varName))
                {
                    outVar = varName;
                    outType = port.DataType;
                    break;
                }
            }

            HObject mainGraphic = null;
            if (!string.IsNullOrEmpty(outVar))
                mainGraphic = _executionContext.GetVariable(outVar) as HObject;

            try
            {
                _halconWindow.HalconWindow.ClearWindow();

                // ================= 1. 智能寻找底图 =================
                string bgVarName = FindBestBackgroundImage(node, outVar);
                HObject bgObj = null;

                if (!string.IsNullOrEmpty(bgVarName) && _executionContext.HasVariable(bgVarName))
                    bgObj = _executionContext.GetVariable(bgVarName) as HObject;

                if (outType == "HObject" && mainGraphic != null && mainGraphic.IsInitialized())
                    bgObj = mainGraphic;

                if (bgObj != null && bgObj.IsInitialized())
                    FitImageToWindow(_halconWindow, bgObj);

                // ================= 2. 智能寻找要叠加的图形 =================
                HObject graphicToDraw = mainGraphic;
                if (graphicToDraw == null && outType != "HObject")
                {
                    string prevRegVar = FindLatestRegionVariable(node);
                    if (!string.IsNullOrEmpty(prevRegVar) && _executionContext.HasVariable(prevRegVar))
                        graphicToDraw = _executionContext.GetVariable(prevRegVar) as HObject;
                }

                if (graphicToDraw != null && outType != "HObject" && graphicToDraw.IsInitialized())
                {
                    string regionColor = "green";
                    if (_executionContext.HasVariable("ResultBool") && !Convert.ToBoolean(_executionContext.GetVariable("ResultBool")))
                        regionColor = "red";

                    HOperatorSet.SetColor(_halconWindow.HalconWindow, regionColor);
                    HOperatorSet.SetDraw(_halconWindow.HalconWindow, "margin");
                    HOperatorSet.SetLineWidth(_halconWindow.HalconWindow, 3);
                    HOperatorSet.DispObj(graphicToDraw, _halconWindow.HalconWindow);
                }

                // ================= 3. 渲染黑板队列里的所有文本 =================
                var flowCtx = _executionContext as FlowExecutionContext;
                if (flowCtx != null && flowCtx.Overlays.Count > 0)
                {
                    foreach (var ov in flowCtx.Overlays)
                        HalconDrawHelper.DrawText(_halconWindow.HalconWindow, ov.Text, ov.X, ov.Y, ov.Color, ov.FontSize);
                }

                // ================= 4. 渲染全局 OK / NG =================
                if (DisplayShowResultText && _executionContext.HasVariable("ResultBool"))
                {
                    bool isOk = Convert.ToBoolean(_executionContext.GetVariable("ResultBool"));
                    string txt = isOk ? DisplayOkText : DisplayNgText;
                    string color = isOk ? "green" : "red";
                    double top = 20, left = 20, imgW = 1000, imgH = 1000;
                    if (bgObj != null)
                    {
                        HTuple w, h;
                        HOperatorSet.GetImageSize(bgObj, out w, out h);
                        imgW = w.D; imgH = h.D;
                    }

                    if (isOk) { top = 20; left = 20; }
                    else { top = 20; left = imgW - 200; }

                    HalconDrawHelper.DrawText(_halconWindow.HalconWindow, txt, left, top, color, DisplayFontSize);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("渲染异常: " + ex.Message);
            }
        }

        private string FindBestBackgroundImage(FlowNodeModel targetNode, string currentOutVar)
        {
            if (_rootFlow == null) return "Image1";
            var allNodes = new List<FlowNodeModel>();
            CollectModelDfs(_rootFlow, allNodes);
            int targetIdx = allNodes.FindIndex(n => n.NodeId == targetNode.NodeId);
            if (targetIdx < 0) return "Image1";

            for (int i = targetIdx; i >= 0; i--)
            {
                var n = allNodes[i];
                var meta = OperatorRegistry.GetOperator(n.OperatorType);
                if (meta != null)
                {
                    foreach (var p in meta.Outputs)
                    {
                        if (p.DataType == "HObject" && n.OutputBindings.ContainsKey(p.Name))
                        {
                            string var = n.OutputBindings[p.Name];
                            if (!string.IsNullOrEmpty(var) && _executionContext.HasVariable(var))
                                return var;
                        }
                    }
                }
            }
            return "Image1";
        }

        private string FindLatestRegionVariable(FlowNodeModel targetNode)
        {
            if (_rootFlow == null) return null;
            var allNodes = new List<FlowNodeModel>();
            CollectModelDfs(_rootFlow, allNodes);
            int targetIdx = allNodes.FindIndex(n => n.NodeId == targetNode.NodeId);
            if (targetIdx < 0) return null;

            for (int i = targetIdx - 1; i >= 0; i--)
            {
                var n = allNodes[i];
                var meta = OperatorRegistry.GetOperator(n.OperatorType);
                if (meta != null)
                {
                    foreach (var p in meta.Outputs)
                    {
                        if (p.DataType == "Region" && n.OutputBindings.ContainsKey(p.Name))
                        {
                            string var = n.OutputBindings[p.Name];
                            if (!string.IsNullOrEmpty(var) && _executionContext.HasVariable(var))
                                return var;
                        }
                    }
                }
            }
            return null;
        }
    }
}

