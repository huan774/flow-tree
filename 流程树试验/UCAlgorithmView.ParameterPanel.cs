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
        //============================================================
        // 参数面板字段
        // 职责：按 OperatorMetadata 动态生成三段式表单
        //       基本信息(只读) / 参数调节 / 输入输出绑定
        // ============================================================
   
        // ============================================================
        // 对外入口：由 TreeFlow_AfterSelect 调用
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

                // Dock=Top：后添加的在上方。目标从上到下：基本信息 → 参数 → 绑定
                // 所以倒序添加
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
        // 一、基本信息（可折叠，只读）
        // ============================================================
        private Panel BuildInfoSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateCollapsibleSection("基本信息", true);
            var table = CreateFormTable();
            parts.Content.Controls.Add(table);

            AddReadOnlyRow(table, "节点ID", node.NodeId ?? "-");
            AddReadOnlyRow(table, "显示名", node.DisplayName ?? "-");
            AddReadOnlyRow(table, "算子类型", node.OperatorType ?? "-");
            AddReadOnlyRow(table, "分类", meta?.Category ?? "-");
            AddReadOnlyRow(table, "描述", meta?.Description ?? "-");
            AddReadOnlyRow(table, "启用", node.Enabled ? "是" : "否");
            AddReadOnlyRow(table, "断点", node.IsBreakpoint ? "是" : "否");
            return parts.Wrapper;
        }

      
        // ============================================================
        // 二、参数调节（按 OperatorMetadata.Parameters 生成）
        // ============================================================
        private Panel BuildParamSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateCollapsibleSection("参数调节", true);

            if (meta == null || meta.Parameters == null || meta.Parameters.Count == 0)
            {
                AddHint(parts.Content, "（该算子无可调参数）");
                return parts.Wrapper;
            }

            var table = CreateFormTable();
            parts.Content.Controls.Add(table);

            foreach (var p in meta.Parameters)
                AddRow(table, p.DisplayName ?? p.Name, CreateParameterEditor(p, node));

            // 【新增】如果是 ROI，在最下方加一个绘制按钮
            if (node.OperatorType == "Roi")
            {
                int rowIndex = table.RowCount;
                table.RowCount = rowIndex + 1;
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                var btnDraw = new Button { Text = "在图像上绘制 ROI", Dock = DockStyle.Fill, Height = 30 };
                btnDraw.Click += (s, e) =>
                {
                    StartDrawROI(node);
                };
                table.Controls.Add(btnDraw, 0, rowIndex);
                table.SetColumnSpan(btnDraw, 2);


            }
            // 【新增】如果是 RegionAlign，加一个获取基准的按钮
            if (node.OperatorType == "RegionAlign")
            {
                int rowIndex = table.RowCount;
                table.RowCount = rowIndex + 1;
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                // 【修改】明确按钮语义
                var btnGetBase = new Button { Text = "一键读取【当前匹配结果】作为基准", Dock = DockStyle.Fill, Height = 30 };
                btnGetBase.Click += (s, e) =>
                {
                    try
                    {
                        // 【关键修改】直接去读 ActualRow/Col 绑定的变量黑板值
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

                        Log(string.Format("已提取当前匹配结果作为基准: Row={0:F1}, Col={1:F1}", actRow, actCol));
                        BuildParameterPanel(node);
                    }
                    catch (Exception ex) { MessageBox.Show("读取失败: " + ex.Message); }
                };
                table.Controls.Add(btnGetBase, 0, rowIndex);
                table.SetColumnSpan(btnGetBase, 2);
            }

            return parts.Wrapper;
        }
        // 三、输入输出绑定（集合选择）
        // ============================================================
        private Panel BuildBindingSection(FlowNodeModel node, OperatorMetadata meta)
        {
            var parts = CreateCollapsibleSection("输入输出绑定", true);

            if (meta == null || ((meta.Inputs == null || meta.Inputs.Count == 0) &&
                                 (meta.Outputs == null || meta.Outputs.Count == 0)))
            {
                AddHint(parts.Content, "（该算子无输入输出端口）");
                return parts.Wrapper;
            }

            var table = CreateFormTable();
            parts.Content.Controls.Add(table);

            if (meta.Inputs != null)
                foreach (var port in meta.Inputs)
                    AddRow(table, port.Name + (port.Required ? " *" : ""),
                           CreateBindingEditor(port, node, isInput: true));

            if (meta.Outputs != null)
                foreach (var port in meta.Outputs)
                    AddRow(table, port.Name + " (输出)",
                           CreateBindingEditor(port, node, isInput: false));

            return parts.Wrapper;
        }


        // ============================================================
        // 参数编辑器：按 DataType 生成行内控件，不用集合弹窗
        // ============================================================
        private Control CreateParameterEditor(ParameterDefinition p, FlowNodeModel node)
        {
            object curVal = null;
            if (node.ParameterValues != null)
                node.ParameterValues.TryGetValue(p.Name, out curVal);

            switch (p.DataType)
            {
                case "int":
                    {
                        var nud = new NumericUpDown
                        {
                            DecimalPlaces = 0,
                            Minimum = p.Min.HasValue ? (decimal)p.Min.Value : int.MinValue,
                            Maximum = p.Max.HasValue ? (decimal)p.Max.Value : int.MaxValue,
                            Value = ClampDecimal(curVal, p.Min, p.Max, p.DefaultValue, 0m)
                        };
                        nud.ValueChanged += (s, e) =>
                        {
                            if (_paramEditingNodeId != node.NodeId) return;
                            node.ParameterValues[p.Name] = (int)nud.Value;
                            OnParameterChanged(node, p.Name);
                        };
                        return nud;
                    }
                case "double":
                    {
                        var nud = new NumericUpDown
                        {
                            DecimalPlaces = 2,
                            Increment = 0.1m,
                            Minimum = p.Min.HasValue ? (decimal)p.Min.Value : -1000000m,
                            Maximum = p.Max.HasValue ? (decimal)p.Max.Value : 1000000m
                        };
                        nud.Value = ClampDecimal(curVal, p.Min, p.Max, p.DefaultValue, 0m);
                        nud.ValueChanged += (s, e) =>
                        {
                            if (_paramEditingNodeId != node.NodeId) return;
                            node.ParameterValues[p.Name] = (double)nud.Value;
                            OnParameterChanged(node, p.Name);
                        };
                        return nud;
                    }
                case "bool":
                    {
                        bool init = curVal is bool b ? b : (p.DefaultValue is bool db && db);
                        var chk = new CheckBox { Checked = init, Text = "" };
                        chk.CheckedChanged += (s, e) =>
                        {
                            if (_paramEditingNodeId != node.NodeId) return;
                            node.ParameterValues[p.Name] = chk.Checked;
                            OnParameterChanged(node, p.Name);
                        };
                        return chk;
                    }
                case "enum":
                    {
                        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                        if (p.EnumValues != null) combo.Items.AddRange(p.EnumValues);

                        string cur = curVal?.ToString() ?? p.DefaultValue?.ToString();
                        if (!string.IsNullOrEmpty(cur) && combo.Items.Contains(cur))
                            combo.SelectedItem = cur;
                        else if (combo.Items.Count > 0)
                            combo.SelectedIndex = 0;

                        combo.SelectedIndexChanged += (s, e) =>
                        {
                            if (_paramEditingNodeId != node.NodeId) return;
                            if (combo.SelectedItem != null)
                                node.ParameterValues[p.Name] = combo.SelectedItem.ToString();
                            OnParameterChanged(node, p.Name);

                            // 【关键修复】：如果是图源的 Source 变了，重建面板，刷新 FilePath 的按钮逻辑
                            if (node.OperatorType == "ImageSource" && p.Name == "Source")
                            {
                                BuildParameterPanel(node);
                            }
                        };

                        return combo;
                    }
                default: // string —— 路径类参数追加"..."浏览按钮
                    {
                        var container = new Panel { Dock = DockStyle.Fill, Height = 24 };
                        var txt = new TextBox
                        {
                            Dock = DockStyle.Fill,
                            Text = curVal?.ToString() ?? p.DefaultValue?.ToString() ?? ""
                        };
                        txt.TextChanged += (s, e) =>
                        {
                            if (_paramEditingNodeId != node.NodeId) return;
                            node.ParameterValues[p.Name] = txt.Text;
                            OnParameterChanged(node, p.Name);
                        };
                        container.Controls.Add(txt);

                        // 判断是否弹窗：优先用 ParameterDefinition.DialogMode；
                        FileDialogMode dialogMode = p.DialogMode;
                        if (p.Name.IndexOf("Path", StringComparison.OrdinalIgnoreCase) >= 0 || p.Name.IndexOf("File", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            // 特判：如果是图像源的 FilePath 且 Source 是 Directory
                            if (node.OperatorType == "ImageSource" && p.Name == "FilePath")
                            {
                                string srcVal = node.ParameterValues.ContainsKey("Source") ? node.ParameterValues["Source"].ToString() : "File";
                                if (srcVal == "Directory") dialogMode = FileDialogMode.Folder;
                                else dialogMode = FileDialogMode.Open;
                            }
                            else if (dialogMode == FileDialogMode.None)
                            {
                                dialogMode = FileDialogMode.Open;
                            }
                        }

                        if (dialogMode != FileDialogMode.None)
                        {
                            var btn = new Button { Text = "...", Dock = DockStyle.Right, Width = 30 };
                            btn.Click += (s, e) =>
                            {
                                if (dialogMode == FileDialogMode.Save)
                                {
                                    using (var dlg = new SaveFileDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.FileName; }
                                }
                                else if (dialogMode == FileDialogMode.Folder)
                                {
                                    using (var dlg = new FolderBrowserDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.SelectedPath; }
                                }
                                else
                                {
                                    using (var dlg = new OpenFileDialog()) { if (dlg.ShowDialog(this) == DialogResult.OK) txt.Text = dlg.FileName; }
                                }
                            };
                            container.Controls.Add(btn);
                        }
                        return container;
                    }
            }
        }

        // ============================================================
        // 绑定编辑器：行内 ComboBox + "..." 弹窗（复杂绑定）
        // ============================================================
        private Control CreateBindingEditor(PortDefinition port, FlowNodeModel node, bool isInput)
        {
            var container = new Panel { Dock = DockStyle.Fill, Height = 24 };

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
                WriteBinding(node, port.Name, combo.Text, isInput);
                OnBindingChanged(node, port.Name);
            };

            var btn = new Button { Text = "...", Dock = DockStyle.Right, Width = 30 };
            btn.Click += (s, e) =>
            {
                using (var dlg = new VariablePickerDialog(GetAvailableVariables(node), port))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        combo.Text = dlg.SelectedVariable ?? "";
                }
            };

            container.Controls.Add(combo);
            container.Controls.Add(btn);
            return container;
        }

        private static void WriteBinding(FlowNodeModel node, string portName, string value, bool isInput)
        {
            if (isInput)
            {
                if (node.InputBindings == null) node.InputBindings = new Dictionary<string, string>();
                node.InputBindings[portName] = value ?? "";
            }
            else
            {
                if (node.OutputBindings == null) node.OutputBindings = new Dictionary<string, string>();
                node.OutputBindings[portName] = value ?? "";
            }
        }

        // ============================================================
        // 可用变量：DFS 顺序上当前节点之前所有节点的 OutputBindings 值
        // ============================================================
        private IEnumerable<string> GetAvailableVariables(FlowNodeModel currentNode)
        {
            var result = new List<string>();
            if (_rootFlow == null || currentNode == null) return result;
            var seen = new HashSet<string>();

            // 1. 先放全局变量
            foreach (var gVar in GlobalVariableStore.GetKeys())
            {
                if (!seen.Contains(gVar))
                {
                    seen.Add(gVar);
                    result.Add(gVar);
                }
            }

            // 2. 再放当前节点之前的局部变量
            CollectVariablesBefore(_rootFlow, currentNode, result, seen);
            return result;
        }

        private bool CollectVariablesBefore(FlowNodeModel node, FlowNodeModel stop,
                                            List<string> result, HashSet<string> seen)
        {
            if (node == null) return false;
            if (node.NodeId == stop.NodeId) return true;   // 到达当前节点，停止

            if (node.OutputBindings != null)
            {
                foreach (var v in node.OutputBindings.Values)
                {
                    if (!string.IsNullOrEmpty(v) && !seen.Contains(v))
                    {
                        seen.Add(v);
                        result.Add(v);
                    }
                }
            }

            if (node.Children != null)
                foreach (var c in node.Children)
                    if (CollectVariablesBefore(c, stop, result, seen)) return true;

            return false;
        }

        // ============================================================
        // 折叠分组
        // ============================================================
        /*  private Panel CreateCollapsibleSection(string title, out Panel contentPanel, bool expanded)
          {
              var wrapper = new Panel
              {
                  Dock = DockStyle.Top,
                  AutoSize = true,
                  AutoSizeMode = AutoSizeMode.GrowAndShrink,
                  Padding = new Padding(0, 2, 0, 2)
              };

              var headerBtn = new Button
              {
                  Text = (expanded ? "▼ " : "▶ ") + title,
                  Dock = DockStyle.Top,
                  Height = 26,
                  TextAlign = ContentAlignment.MiddleLeft,
                  FlatStyle = FlatStyle.Flat,
                  BackColor = SystemColors.ControlLight,
                  Font = new Font(this.Font, FontStyle.Bold)
              };
              headerBtn.FlatAppearance.BorderSize = 0;

              contentPanel = new Panel
              {
                  Dock = DockStyle.Top,
                  AutoSize = true,
                  AutoSizeMode = AutoSizeMode.GrowAndShrink,
                  Visible = expanded,
                  Padding = new Padding(6, 2, 6, 4)
              };

              headerBtn.Click += (s, e) =>
              {
                  contentPanel.Visible = !contentPanel.Visible;
                  headerBtn.Text = (contentPanel.Visible ? "▼ " : "▶ ") + title;
              };

              wrapper.Controls.Add(contentPanel);   // 先加，处于下方
              wrapper.Controls.Add(headerBtn);      // 后加，处于上方
              return wrapper;
          }
  */
        private SectionParts CreateCollapsibleSection(string title, bool expanded)
        {
            var wrapper = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 2, 0, 2)
            };

            var headerBtn = new Button
            {
                Text = (expanded ? "▼ " : "▶ ") + title,
                Dock = DockStyle.Top,
                Height = 26,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = SystemColors.ControlLight,
                Font = new Font(this.Font, FontStyle.Bold)
            };
            headerBtn.FlatAppearance.BorderSize = 0;

            var contentPanel = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Visible = expanded,
                Padding = new Padding(6, 2, 6, 4)
            };

            headerBtn.Click += (s, e) =>
            {
                contentPanel.Visible = !contentPanel.Visible;
                headerBtn.Text = (contentPanel.Visible ? "▼ " : "▶ ") + title;
            };

            wrapper.Controls.Add(contentPanel);   // 先加，处于下方
            wrapper.Controls.Add(headerBtn);      // 后加，处于上方

            return new SectionParts
            {
                Wrapper = wrapper,
                Content = contentPanel,
                Header = headerBtn,
                Title = title
            };
        }
        // ============================================================
        // 表单辅助
        // ============================================================
        private TableLayoutPanel CreateFormTable()
        {
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 0,
                Padding = new Padding(0),
                GrowStyle = TableLayoutPanelGrowStyle.AddRows
            };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            return t;
        }

        private void AddRow(TableLayoutPanel table, string label, Control editor)
        {
            int row = table.RowCount;
            table.RowCount = row + 1;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false,
                Height = 24
            };
            if (editor != null) editor.Dock = DockStyle.Fill;

            table.Controls.Add(lbl, 0, row);
            if (editor != null) table.Controls.Add(editor, 1, row);
        }

        private void AddReadOnlyRow(TableLayoutPanel table, string label, string value)
        {
            int row = table.RowCount;
            table.RowCount = row + 1;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lbl = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false,
                Height = 22
            };
            var val = new Label
            {
                Text = value,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false,
                Height = 22,
                ForeColor = Color.DimGray
            };
            table.Controls.Add(lbl, 0, row);
            table.Controls.Add(val, 1, row);
        }

        private void AddHint(Panel content, string text)
        {
            content.Controls.Add(new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.Gray
            });
        }

        // ============================================================
        // 数值归一化（兼容旧字典里装箱的 int/long/double）
        // ============================================================
        private decimal ClampDecimal(object raw, double? min, double? max, object defVal, decimal fallback)
        {
            decimal d;
            if (raw != null)
            {
                try { d = Convert.ToDecimal(raw); } catch { d = fallback; }
            }
            else if (defVal != null)
            {
                try { d = Convert.ToDecimal(defVal); } catch { d = fallback; }
            }
            else d = fallback;

            decimal lo = min.HasValue ? (decimal)min.Value : decimal.MinValue;
            decimal hi = max.HasValue ? (decimal)max.Value : decimal.MaxValue;
            if (d < lo) d = lo;
            if (d > hi) d = hi;
            return d;
        }

        // ============================================================
        // 变更钩子（后续接 Presenter、清校验缓存）
        // ============================================================
        private void OnParameterChanged(FlowNodeModel node, string paramName)
        {
            if (node == null) return;

            // 只要用户手动修改了 ROI 的任何坐标，就认为已经配置过
            if (node.OperatorType == "Roi" &&
                (paramName == "Row" || paramName == "Col" || paramName == "Length1" || paramName == "Length2" || paramName == "Phi"))
            {
                node.ParameterValues["IsDrawn"] = true;
            }

            Log(string.Format("[参数] {0}.{1} 已更新", node.DisplayName, paramName));
            if (!string.IsNullOrEmpty(node.NodeId))
            {
                _validationCache.Remove(node.NodeId);
                _treeFlow?.Invalidate();
            }

            TryRefreshImage(node, paramName);

            // 【核心重构】已运行节点，单点重跑：所见即所得
            if (!_isRunning && _executionContext != null && _executionContext.HasVariable("Image1"))
            {
                // 检查该节点是不是已经跑过了（如果黑板里有它的输出，或者它是图源节点）
                bool hasRun = true;
                var meta = OperatorRegistry.GetOperator(node.OperatorType);
                if (meta != null && meta.Outputs != null)
                {
                    foreach (var port in meta.Outputs)
                    {
                        string outVar = node.OutputBindings.ContainsKey(port.Name) ? node.OutputBindings[port.Name] : null;
                        if (!string.IsNullOrEmpty(outVar) && !_executionContext.HasVariable(outVar) && port.Name != "Image")
                        {
                            hasRun = false;
                            break;
                        }
                    }
                }

                if (hasRun && node.OperatorType != "ImageSource")
                {
                    try
                    {
                        var executor = OperatorExecutorRegistry.Get(node.OperatorType);
                        if (executor != null)
                        {
                            executor.Execute(node, _executionContext);
                            SetNodeState(node.NodeId, NodeRunState.Success, 0);
                            ShowNodeOutput(node);
                            RefreshVariableGrid();
                            UpdateStatus("实时预览已刷新: " + node.DisplayName);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log("[实时预览报错] " + ex.Message);
                    }
                }
            }
        }

        // ============================================================
        // 参数变化 → 尝试刷新图像区
        // 仅处理：ImageSource 的 FilePath 变化，且 Source=File
        // ============================================================
        private void TryRefreshImage(FlowNodeModel node, string paramName)
        {
            if (node == null || (paramName != "FilePath" && paramName != "Source")) return;
            if (node.OperatorType != "ImageSource") return;

            string source = node.ParameterValues.ContainsKey("Source") ? node.ParameterValues["Source"] as string : "File";
            string path = node.ParameterValues.ContainsKey("FilePath") ? node.ParameterValues["FilePath"] as string : null;

            if (string.IsNullOrEmpty(path)) return;

            if (source == "Directory")
            {
                if (!Directory.Exists(path))
                {
                    Log("[图像] 文件夹不存在: " + path);
                    return;
                }

                // 查找第一张图并预览
                string[] files = Directory.GetFiles(path, "*.*", SearchOption.TopDirectoryOnly);
                string firstImg = null;
                foreach (var f in files)
                {
                    string ext = Path.GetExtension(f).ToLower();
                    if (ext == ".bmp" || ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".tif")
                    {
                        firstImg = f; break;
                    }
                }

                if (firstImg != null)
                {
                    DisplayImage(firstImg);
                    // 重置该目录的执行游标，防止预览的图和运行的图错位
                    var imgSource = OperatorExecutorRegistry.Get("ImageSource") as ImageSourceExecutor;
                    if (imgSource != null) imgSource.ResetState(/*path*/);
                }
                else
                {
                    Log("[图像] 文件夹中没有支持的图片文件");
                }
            }
            else
            {
                if (File.Exists(path))
                {
                    DisplayImage(path);
                }
                else
                {
                    Log("[图像] 文件不存在: " + path);
                }
            }
        }

        // ============================================================
        // 读图并显示到 HSmartWindowControl
        // ============================================================
        private void DisplayImage(string path)
        {
            if (_halconWindow == null)
            {
                UpdateStatus("图像控件未挂载");
                Log("[图像] 图像控件未挂载，无法显示");
                return;
            }

            HObject img = null;
            try
            {
                HOperatorSet.ReadImage(out img, path);
                // 【关键修复】显示前必须清空窗口，防止选图叠加
                _halconWindow.HalconWindow.ClearWindow();
                _halconWindow.HalconWindow.DispObj(img);
            
                FitImageToWindow(_halconWindow, img); // 【替换】
                UpdateStatus("已显示: " + Path.GetFileName(path));
                Log("[图像] 已显示: " + path);

                // 【关键修复】将预览图强行塞入黑板，解决状态不同步
                if (_lastPreviewImage != null) { try { _lastPreviewImage.Dispose(); } catch { } }
                HOperatorSet.CopyImage(img, out _lastPreviewImage);

                // 假设当前选中的是 ImageSource 节点，顺手把黑板里的 Image1 也更新
                var sel = _treeFlow.SelectedNode;
                if (sel != null && sel.Tag is FlowNodeModel node && node.OperatorType == "ImageSource")
                {
                    string outVar = node.OutputBindings.ContainsKey("Image") ? node.OutputBindings["Image"] : "Image1";
                    HObject ctxImg;
                    HOperatorSet.CopyImage(img, out ctxImg);
                    _executionContext.SetVariable(outVar, ctxImg);
                }
            }
            catch (Exception ex)
            {
                UpdateStatus("图像读取失败");
                Log("[图像] 读取失败: " + ex.Message);
            }
            finally
            {
                if (img != null)
                {
                    try { img.Dispose(); } catch { }
                }
            }
        }
        // ============================================================
        // 执行期：将节点输出显示到 Halcon 控件
        // ============================================================
        private void ShowNodeOutput(FlowNodeModel node)
        {
            if (_halconWindow == null || _executionContext == null || node == null) return;

            // 1. 防重影拦截
            if (_activeDrawingObject != null && _currentDrawingNode != null && _currentDrawingNode.NodeId == node.NodeId)
            {
                bool isArray = false;
                if (node.ParameterValues.ContainsKey("IsArray") && node.ParameterValues["IsArray"] != null)
                    bool.TryParse(node.ParameterValues["IsArray"].ToString(), out isArray);
                if (!isArray) return;
            }

            var meta = OperatorRegistry.GetOperator(node.OperatorType);
            if (meta == null) return;

            string outVar = null;
            string outType = null;

            // 找当前节点的图形输出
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
                {
                    bgObj = _executionContext.GetVariable(bgVarName) as HObject;
                }
                // 如果当前输出就是图像，直接拿它当底图
                if (outType == "HObject" && mainGraphic != null && mainGraphic.IsInitialized())
                {
                    bgObj = mainGraphic;
                }

                if (bgObj != null && bgObj.IsInitialized())
                {
                    FitImageToWindow(_halconWindow, bgObj);
                }

                // ================= 2. 智能寻找要叠加的图形 =================
                // 如果当前节点没有图形输出（比如 Compare 节点），尝试往上找最近的一个 Region
                HObject graphicToDraw = mainGraphic;

                // 如果当前节点没有图形输出（比如 Compare、DisplayText），强制往前找最近的 Region
                if (graphicToDraw == null && outType != "HObject")
                {
                    string prevRegVar = FindLatestRegionVariable(node);
                    if (!string.IsNullOrEmpty(prevRegVar) && _executionContext.HasVariable(prevRegVar))
                    {
                        graphicToDraw = _executionContext.GetVariable(prevRegVar) as HObject;
                    }
                }

                if (graphicToDraw != null && outType != "HObject")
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
                    {
                        HalconDrawHelper.DrawText(_halconWindow.HalconWindow, ov.Text, ov.X, ov.Y, ov.Color, ov.FontSize);
                    }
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

                    if (isOk) { top = 20; left = 20; } // OK 在左上
                    else { top = 20; left = imgW - 200; } // NG 在右上

                    HalconDrawHelper.DrawText(_halconWindow.HalconWindow, txt, left, top, color, DisplayFontSize);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("渲染异常: " + ex.Message);
            }
        }
        /// <summary>
        /// 智能回溯：寻找当前节点上游最适合作为底图的图像变量
        /// </summary>
        private string FindBestBackgroundImage(FlowNodeModel targetNode, string currentOutVar)
        {
            if (_rootFlow == null) return "Image1";

            var allNodes = new List<FlowNodeModel>();
            CollectModelDfs(_rootFlow, allNodes);

            int targetIdx = allNodes.FindIndex(n => n.NodeId == targetNode.NodeId);
            if (targetIdx < 0) return "Image1";

            // 从当前节点往前倒推找，找最近的一个图像输出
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
            return "Image1"; // 实在找不到，兜底原图
        }
        /// <summary>
        /// 智能回溯：寻找当前节点上游最近的一个区域(Region)输出
        /// </summary>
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

        // 辅助方法：在树里找父节点模型
        private FlowNodeModel FindParentNodeModel(FlowNodeModel target)
        {
            if (_rootFlow == null || target == null) return null;
            return FindParentRecursive(_rootFlow, target);
        }

        private FlowNodeModel FindParentRecursive(FlowNodeModel current, FlowNodeModel target)
        {
            if (current.Children != null)
            {
                foreach (var child in current.Children)
                {
                    if (child == target) return current;
                    var res = FindParentRecursive(child, target);
                    if (res != null) return res;
                }
            }
            return null;
        }

        private void OnBindingChanged(FlowNodeModel node, string portName)
        {
            if (node == null) return;
            Log($"[绑定] {node.DisplayName}.{portName} 已更新");

            if (!string.IsNullOrEmpty(node.NodeId))
            {
                _validationCache.Remove(node.NodeId);
                _treeFlow?.Invalidate();
            }
        }
        private sealed class SectionParts
        {
            public Panel Wrapper { get; set; }
            public Panel Content { get; set; }
            public Button Header { get; set; }
            public string Title { get; set; }
        }
        // ============================================================
        // 复杂绑定弹窗：变量选择
        // ============================================================
        private sealed class VariablePickerDialog : Form
        {
            public string SelectedVariable { get; private set; }

            public VariablePickerDialog(IEnumerable<string> variables, PortDefinition port)
            {
                Text = "选择变量 - " + (port?.Name ?? "") + " (" + (port?.DataType ?? "") + ")";
                Width = 360;
                Height = 400;
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;

                var list = new ListBox { Dock = DockStyle.Fill };
                if (variables != null)
                    foreach (var v in variables) list.Items.Add(v);

                var input = new TextBox { Dock = DockStyle.Top, Text = port?.DefaultVariable ?? "" };

                var btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 36 };
                var btnOk = new Button { Text = "确定", Dock = DockStyle.Right, Width = 80 };
                var btnCancel = new Button { Text = "取消", Dock = DockStyle.Right, Width = 80, DialogResult = DialogResult.Cancel };

                btnOk.Click += (s, e) =>
                {
                    SelectedVariable = string.IsNullOrWhiteSpace(input.Text)
                        ? (list.SelectedItem?.ToString() ?? "")
                        : input.Text.Trim();
                    DialogResult = DialogResult.OK;
                    Close();
                };
                list.DoubleClick += (s, e) =>
                {
                    if (list.SelectedItem != null)
                    {
                        SelectedVariable = list.SelectedItem.ToString();
                        DialogResult = DialogResult.OK;
                        Close();
                    }
                };
                list.SelectedIndexChanged += (s, e) =>
                {
                    if (list.SelectedItem != null) input.Text = list.SelectedItem.ToString();
                };

                btnPanel.Controls.Add(btnCancel);
                btnPanel.Controls.Add(btnOk);

                Controls.Add(list);
                Controls.Add(input);
                Controls.Add(btnPanel);

                AcceptButton = btnOk;
                CancelButton = btnCancel;
            }
        }
    }
}

