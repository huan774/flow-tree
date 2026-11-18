using HalconDotNet;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验;
using 流程树试验.Operators;
using 流程树试验.Operators.Implementatioons;
using static MultiSerVIsion.Solution.Domain.Enums.NodeEnums;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Button = System.Windows.Forms.Button;
using ComboBox = System.Windows.Forms.ComboBox;
using TextBox = System.Windows.Forms.TextBox;


namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    {
        private Panel _paramHostPanel;
        private string _paramEditingNodeId;

        // ============================================================
        // 对外入口
        // ============================================================
        private void BuildParameterPanel(FlowNodeModel node)
        {
            if (_paramHostPanel == null) return;

            _paramEditingNodeId = node?.NodeId;

            _paramHostPanel.SuspendLayout();
            try
            {
                foreach (var old in _paramHostPanel.Controls.Cast<Control>().ToArray())
                {
                    _paramHostPanel.Controls.Remove(old);
                    old.Dispose();
                }

                if (node == null)
                {
                    _paramHostPanel.Controls.Add(new Label
                    {
                        Text = "请选择流程树中的节点",
                        Dock = DockStyle.Top,
                        Height = 36,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Padding = new Padding(8, 0, 0, 0),
                        ForeColor = Color.Gray
                    });
                    return;
                }

                var meta = OperatorRegistry.GetOperator(node.OperatorType);

                var bindingSection = BuildBindingSection(node, meta);
                var paramSection = BuildParamSection(node, meta);
                var infoSection = BuildInfoSection(node, meta);

                if (bindingSection != null) _paramHostPanel.Controls.Add(bindingSection);
                if (paramSection != null) _paramHostPanel.Controls.Add(paramSection);
                if (infoSection != null) _paramHostPanel.Controls.Add(infoSection);
            }
            finally
            {
                _paramHostPanel.ResumeLayout();
            }
        }

        // ============================================================
        // 一、基本信息
        // ============================================================
        private Panel BuildInfoSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateSection("基本信息");
            var table = CreateFormTable();
            parts.Content.Controls.Add(table);

            AddReadOnlyRow(table, "节点ID", node.NodeId ?? "-");
            AddReadOnlyRow(table, "显示名", node.DisplayName ?? "-");
            AddReadOnlyRow(table, "算子类型", node.OperatorType ?? "-");
            AddReadOnlyRow(table, "分类", meta?.Category ?? "-");
            AddReadOnlyRow(table, "描述", meta?.Description ?? "-");
            AddReadOnlyRow(table, "启用", node.Enabled ? "是" : "否");
            return parts.Wrapper;
        }

        // ============================================================
        // 二、参数调节
        // ============================================================
        private Panel BuildParamSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateSection("参数调节");

            if (meta == null || meta.Parameters == null || meta.Parameters.Count == 0)
            {
                AddHint(parts.Content, "（该算子无可调参数）");
            }
            else
            {
                var table = CreateFormTable();
                parts.Content.Controls.Add(table);
                foreach (var p in meta.Parameters)
                    AddRow(table, p.DisplayName ?? p.Name, CreateParameterEditor(p, node));
            }

            // 如果是 ROI，加绘制按钮
            if (node.OperatorType == "Roi")
            {
                bool isDrawn = false;
                if (node.ParameterValues.ContainsKey("IsDrawn") && node.ParameterValues["IsDrawn"] != null)
                    bool.TryParse(node.ParameterValues["IsDrawn"].ToString(), out isDrawn);

                var btnDraw = new Button
                {
                    Text = isDrawn ? "✅ 已就绪，点击可重新绘制" : "⚠️ 尚未绘制，请点击绘制 ROI",
                    Dock = DockStyle.Fill,
                    Height = 35,
                    BackColor = isDrawn ? Color.LightGreen : Color.LightYellow,
                    FlatStyle = FlatStyle.Flat
                };
                btnDraw.Click += (s, e) => StartDrawROI(node);
                parts.Content.Controls.Add(btnDraw);
            }

            // 如果是 RegionAlign，加获取基准按钮
            if (node.OperatorType == "RegionAlign")
            {
                var btnGetBase = new Button { Text = "一键读取【当前匹配结果】作为基准", Dock = DockStyle.Fill, Height = 30 };
                btnGetBase.Click += (s, e) =>
                {
                    try
                    {
                        string actualRVar = node.InputBindings.ContainsKey("ActualRow") ? node.InputBindings["ActualRow"] : null;
                        string actualCVar = node.InputBindings.ContainsKey("ActualCol") ? node.InputBindings["ActualCol"] : null;

                        if (string.IsNullOrEmpty(actualRVar) || !_executionContext.HasVariable(actualRVar))
                        {
                            MessageBox.Show("请先运行一次形状匹配，并在输入绑定中绑定实际坐标。", "提示");
                            return;
                        }

                        double actRow = Convert.ToDouble(_executionContext.GetVariable(actualRVar));
                        double actCol = Convert.ToDouble(_executionContext.GetVariable(actualCVar));

                        node.ParameterValues["RefRow"] = actRow;
                        node.ParameterValues["RefCol"] = actCol;
                        Log(string.Format("已提取基准: Row={0:F1}, Col={1:F1}", actRow, actCol));
                        BuildParameterPanel(node);
                    }
                    catch (Exception ex) { MessageBox.Show("读取失败: " + ex.Message); }
                };
                parts.Content.Controls.Add(btnGetBase);
            }

            return parts.Wrapper;
        }

        // ============================================================
        // 三、输入输出绑定
        // ============================================================
        private Panel BuildBindingSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateSection("输入输出绑定");

            if (meta == null || ((meta.Inputs == null || meta.Inputs.Count == 0) && (meta.Outputs == null || meta.Outputs.Count == 0)))
            {
                AddHint(parts.Content, "（该算子无输入输出端口）");
                return parts.Wrapper;
            }

            var table = CreateFormTable();
            parts.Content.Controls.Add(table);

            if (meta.Inputs != null)
                foreach (var port in meta.Inputs)
                    AddRow(table, port.Name + (port.Required ? " *" : ""), CreateBindingEditor(port, node, true));

            if (meta.Outputs != null)
                foreach (var port in meta.Outputs)
                    AddRow(table, port.Name + " (输出)", CreateBindingEditor(port, node, false));

            return parts.Wrapper;
        }

        // ============================================================
        // 控件工厂
        // ============================================================
        private Control CreateParameterEditor(ParameterDefinition p, FlowNodeModel node)
        {
            object curVal = null;
            if (node.ParameterValues != null) node.ParameterValues.TryGetValue(p.Name, out curVal);

            switch (p.DataType)
            {
                case "int":
                    var nud = new NumericUpDown { DecimalPlaces = 0, Minimum = p.Min.HasValue ? (decimal)p.Min.Value : int.MinValue, Maximum = p.Max.HasValue ? (decimal)p.Max.Value : int.MaxValue, Value = ClampDecimal(curVal, p.Min, p.Max, p.DefaultValue, 0m) };
                    nud.ValueChanged += (s, e) => { if (_paramEditingNodeId == node.NodeId) { node.ParameterValues[p.Name] = (int)nud.Value; OnParameterChanged(node, p.Name); } };
                    return nud;
                case "double":
                    var nudD = new NumericUpDown { DecimalPlaces = 2, Increment = 0.1m, Minimum = p.Min.HasValue ? (decimal)p.Min.Value : -1000000m, Maximum = p.Max.HasValue ? (decimal)p.Max.Value : 1000000m, Value = ClampDecimal(curVal, p.Min, p.Max, p.DefaultValue, 0m) };
                    nudD.ValueChanged += (s, e) => { if (_paramEditingNodeId == node.NodeId) { node.ParameterValues[p.Name] = (double)nudD.Value; OnParameterChanged(node, p.Name); } };
                    return nudD;
                case "bool":
                    var chk = new CheckBox { Checked = curVal is bool b ? b : (p.DefaultValue is bool db && db) };
                    chk.CheckedChanged += (s, e) => { if (_paramEditingNodeId == node.NodeId) { node.ParameterValues[p.Name] = chk.Checked; OnParameterChanged(node, p.Name); } };
                    return chk;
                case "enum":
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    if (p.EnumValues != null) combo.Items.AddRange(p.EnumValues);
                    string cur = curVal?.ToString() ?? p.DefaultValue?.ToString();
                    if (!string.IsNullOrEmpty(cur) && combo.Items.Contains(cur)) combo.SelectedItem = cur;
                    else if (combo.Items.Count > 0) combo.SelectedIndex = 0;
                    combo.SelectedIndexChanged += (s, e) => {
                        if (_paramEditingNodeId == node.NodeId)
                        {
                            node.ParameterValues[p.Name] = combo.SelectedItem?.ToString();
                            OnParameterChanged(node, p.Name);
                            if (node.OperatorType == "ImageSource" && p.Name == "Source") BuildParameterPanel(node);
                        }
                    };
                    return combo;
                default: // string
                    var txtPanel = new Panel { Dock = DockStyle.Fill, Height = 24 };
                    var txt = new TextBox { Dock = DockStyle.Fill, Text = curVal?.ToString() ?? p.DefaultValue?.ToString() ?? "" };
                    txt.TextChanged += (s, e) => { if (_paramEditingNodeId == node.NodeId) { node.ParameterValues[p.Name] = txt.Text; OnParameterChanged(node, p.Name); } };
                    txtPanel.Controls.Add(txt);

                    FileDialogMode dialogMode = p.DialogMode;
                    if (p.Name.IndexOf("Path", StringComparison.OrdinalIgnoreCase) >= 0 || p.Name.IndexOf("File", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (node.OperatorType == "ImageSource" && p.Name == "FilePath")
                            dialogMode = (node.ParameterValues.ContainsKey("Source") && node.ParameterValues["Source"].ToString() == "Directory") ? FileDialogMode.Folder : FileDialogMode.Open;
                        else if (dialogMode == FileDialogMode.None)
                            dialogMode = FileDialogMode.Open;
                    }

                    if (dialogMode != FileDialogMode.None)
                    {
                        var btn = new Button { Text = "...", Dock = DockStyle.Right, Width = 30 };
                        btn.Click += (s, e) => {
                            if (dialogMode == FileDialogMode.Save) { using (var dlg = new SaveFileDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.FileName; } }
                            else if (dialogMode == FileDialogMode.Folder) { using (var dlg = new FolderBrowserDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.SelectedPath; } }
                            else { using (var dlg = new OpenFileDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.FileName; } }
                        };
                        txtPanel.Controls.Add(btn);
                    }
                    return txtPanel;
            }
        }

        private Control CreateBindingEditor(PortDefinition port, FlowNodeModel node, bool isInput)
        {
            var combo = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            combo.Items.Add("");
            foreach (var v in GetAvailableVariables(node))
                if (!combo.Items.Contains(v)) combo.Items.Add(v);

            string current = isInput
                ? (node.InputBindings != null && node.InputBindings.TryGetValue(port.Name, out var iv) ? iv : port.DefaultVariable)
                : (node.OutputBindings != null && node.OutputBindings.TryGetValue(port.Name, out var ov) ? ov : port.DefaultVariable);
            combo.Text = current ?? "";

            combo.TextChanged += (s, e) =>
            {
                if (_paramEditingNodeId != node.NodeId) return;
                if (isInput) { if (node.InputBindings == null) node.InputBindings = new Dictionary<string, string>(); node.InputBindings[port.Name] = combo.Text ?? ""; }
                else { if (node.OutputBindings == null) node.OutputBindings = new Dictionary<string, string>(); node.OutputBindings[port.Name] = combo.Text ?? ""; }
                OnBindingChanged(node, port.Name);
            };

            return combo; // 彻底抛弃了弹窗按钮
        }

        // ============================================================
        // 参数变更触发（单节点重跑）
        // ============================================================
        private void OnParameterChanged(FlowNodeModel node, string paramName)
        {
            if (node == null) return;

            if (node.OperatorType == "Roi" && (paramName == "Row" || paramName == "Col" || paramName == "Length1" || paramName == "Length2" || paramName == "Phi"))
                node.ParameterValues["IsDrawn"] = true;

            Log(string.Format("[参数] {0}.{1} 已更新", node.DisplayName, paramName));
            if (!string.IsNullOrEmpty(node.NodeId))
            {
                _validationCache.Remove(node.NodeId);
                _treeFlow?.Invalidate();
            }

            TryRefreshImage(node, paramName);

            // 【核心重构】单节点重跑，去除防抖 Timer
            if (!_isRunning && _executionContext != null && _executionContext.HasVariable("Image1"))
            {
                var executor = OperatorExecutorRegistry.Get(node.OperatorType);
                if (executor != null && node.OperatorType != "ImageSource")
                {
                    try
                    {
                        executor.Execute(node, _executionContext);
                        ShowNodeOutput(node);
                        RefreshVariableGrid();
                        UpdateStatus("实时预览已刷新: " + node.DisplayName);
                    }
                    catch (Exception ex)
                    {
                        Log("[实时预览报错] " + ex.Message);
                    }
                }
            }
        }

        private void TryRefreshImage(FlowNodeModel node, string paramName)
        {
            if (node == null || (paramName != "FilePath" && paramName != "Source")) return;
            if (node.OperatorType != "ImageSource") return;

            string source = node.ParameterValues.ContainsKey("Source") ? node.ParameterValues["Source"] as string : "File";
            string path = node.ParameterValues.ContainsKey("FilePath") ? node.ParameterValues["FilePath"] as string : null;
            if (string.IsNullOrEmpty(path)) return;

            if (source == "Directory")
            {
                if (!Directory.Exists(path)) return;
                string[] files = Directory.GetFiles(path, "*.*", SearchOption.TopDirectoryOnly);
                foreach (var f in files)
                {
                    string ext = Path.GetExtension(f).ToLower();
                    if (ext == ".bmp" || ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".tif")
                    {
                        DisplayImage(f); break;
                    }
                }
            }
            else if (File.Exists(path))
                DisplayImage(path);
        }

        private void DisplayImage(string path)
        {
            if (_halconWindow == null) return;
            HObject img = null;
            try
            {
                HOperatorSet.ReadImage(out img, path);
                _halconWindow.HalconWindow.ClearWindow();
                _halconWindow.HalconWindow.DispObj(img);
                FitImageToWindow(_halconWindow, img);

                if (_lastPreviewImage != null) { try { _lastPreviewImage.Dispose(); } catch { } }
                HOperatorSet.CopyImage(img, out _lastPreviewImage);

                var sel = _treeFlow.SelectedNode;
                if (sel != null && sel.Tag is FlowNodeModel node && node.OperatorType == "ImageSource")
                {
                    string outVar = node.OutputBindings.ContainsKey("Image") ? node.OutputBindings["Image"] : "Image1";
                    HObject ctxImg;
                    HOperatorSet.CopyImage(img, out ctxImg);
                    _executionContext.SetVariable(outVar, ctxImg);
                }
                UpdateStatus("已显示: " + Path.GetFileName(path));
            }
            catch { }
            finally { if (img != null) { try { img.Dispose(); } catch { } } }
        }

        // ============================================================
        // 辅助
        // ============================================================
        private IEnumerable<string> GetAvailableVariables(FlowNodeModel currentNode)
        {
            var result = new List<string>();
            if (_rootFlow == null || currentNode == null) return result;
            var seen = new HashSet<string>();
            foreach (var gVar in GlobalVariableStore.GetKeys()) { if (seen.Add(gVar)) result.Add(gVar); }
            CollectVariablesBefore(_rootFlow, currentNode, result, seen);
            return result;
        }

        private bool CollectVariablesBefore(FlowNodeModel node, FlowNodeModel stop, List<string> result, HashSet<string> seen)
        {
            if (node == null) return false;
            if (node.NodeId == stop.NodeId) return true;
            if (node.OutputBindings != null)
                foreach (var v in node.OutputBindings.Values)
                    if (!string.IsNullOrEmpty(v) && seen.Add(v)) result.Add(v);
            if (node.Children != null)
                foreach (var c in node.Children)
                    if (CollectVariablesBefore(c, stop, result, seen)) return true;
            return false;
        }

        private SectionParts CreateSection(string title)
        {
            var wrapper = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 5, 0, 5) };
            var lbl = new Label { Text = title, Dock = DockStyle.Top, Height = 26, TextAlign = ContentAlignment.MiddleLeft, BackColor = SystemColors.ControlLight, Font = new Font(this.Font, FontStyle.Bold), Padding = new Padding(6, 0, 0, 0) };
            var content = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(6, 2, 6, 4) };
            wrapper.Controls.Add(content);
            wrapper.Controls.Add(lbl);
            return new SectionParts { Wrapper = wrapper, Content = content };
        }

        private TableLayoutPanel CreateFormTable()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 0 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            return t;
        }

        private void AddRow(TableLayoutPanel table, string label, Control editor)
        {
            int row = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Height = 24 };
            if (editor != null) editor.Dock = DockStyle.Fill;
            table.Controls.Add(lbl, 0, row);
            if (editor != null) table.Controls.Add(editor, 1, row);
        }

        private void AddReadOnlyRow(TableLayoutPanel table, string label, string value)
        {
            int row = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Height = 22 };
            var val = new Label { Text = value, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Height = 22, ForeColor = Color.DimGray };
            table.Controls.Add(lbl, 0, row);
            table.Controls.Add(val, 1, row);
        }

        private void AddHint(Panel content, string text)
        {
            content.Controls.Add(new Label { Text = text, Dock = DockStyle.Top, Height = 22, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.Gray });
        }

        private decimal ClampDecimal(object raw, double? min, double? max, object defVal, decimal fallback)
        {
            decimal d;
            try { d = raw != null ? Convert.ToDecimal(raw) : (defVal != null ? Convert.ToDecimal(defVal) : fallback); } catch { d = fallback; }
            decimal lo = min.HasValue ? (decimal)min.Value : decimal.MinValue;
            decimal hi = max.HasValue ? (decimal)max.Value : decimal.MaxValue;
            return Math.Max(lo, Math.Min(hi, d));
        }

        private void OnBindingChanged(FlowNodeModel node, string portName)
        {
            if (node == null) return;
            Log($"[绑定] {node.DisplayName}.{portName} 已更新");
            if (!string.IsNullOrEmpty(node.NodeId)) _validationCache.Remove(node.NodeId);
            _treeFlow?.Invalidate();
        }

        private sealed class SectionParts
        {
            public Panel Wrapper { get; set; }
            public Panel Content { get; set; }
        }
    }
}


