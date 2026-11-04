using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 流程树试验
{
    public class DisplaySettingDialog :Form
    {
        public int LineWidth { get; set; } = 3;
        public Color LineColor { get; set; } = Color.LimeGreen;
        public bool ShowResultText { get; set; } = true;
        public string OkText { get; set; } = "OK";
        public string NgText { get; set; } = "NG";
        public Color OkColor { get; set; } = Color.LimeGreen;
        public Color NgColor { get; set; } = Color.Red;
        public int FontSize { get; set; } = 40;
        public string TextPosition { get; set; } = "TopLeft"; // TopLeft, TopRight, BottomLeft, BottomRight

        public DisplaySettingDialog()
        {
            this.Text = "显示与文本设置";
            this.Size = new Size(320, 350);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 11, Padding = new Padding(10) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            // 线宽
            table.Controls.Add(new Label { Text = "线条宽度:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 0);
            var nudWidth = new NumericUpDown { Minimum = 1, Maximum = 20, Value = LineWidth, Dock = DockStyle.Fill };
            table.Controls.Add(nudWidth, 1, 0);

            // 线色
            table.Controls.Add(new Label { Text = "线条颜色:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 1);
            var btnLineColor = new Button { Text = "选择颜色", Dock = DockStyle.Fill, BackColor = LineColor };
            btnLineColor.Click += (s, e) => { using (var cd = new ColorDialog()) { if (cd.ShowDialog() == DialogResult.OK) { LineColor = cd.Color; btnLineColor.BackColor = cd.Color; } } };
            table.Controls.Add(btnLineColor, 1, 1);

            // 是否显示文本
            table.Controls.Add(new Label { Text = "显示结果文本:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 2);
            var chkText = new CheckBox { Checked = ShowResultText, Dock = DockStyle.Fill };
            table.Controls.Add(chkText, 1, 2);

            // OK 文本
            table.Controls.Add(new Label { Text = "OK 文本:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 3);
            var txtOk = new TextBox { Text = OkText, Dock = DockStyle.Fill };
            table.Controls.Add(txtOk, 1, 3);

            // OK 颜色
            table.Controls.Add(new Label { Text = "OK 颜色:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 4);
            var btnOkColor = new Button { Text = "选择颜色", Dock = DockStyle.Fill, BackColor = OkColor };
            btnOkColor.Click += (s, e) => { using (var cd = new ColorDialog()) { if (cd.ShowDialog() == DialogResult.OK) { OkColor = cd.Color; btnOkColor.BackColor = cd.Color; } } };
            table.Controls.Add(btnOkColor, 1, 4);

            // NG 文本
            table.Controls.Add(new Label { Text = "NG 文本:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 5);
            var txtNg = new TextBox { Text = NgText, Dock = DockStyle.Fill };
            table.Controls.Add(txtNg, 1, 5);

            // NG 颜色
            table.Controls.Add(new Label { Text = "NG 颜色:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 6);
            var btnNgColor = new Button { Text = "选择颜色", Dock = DockStyle.Fill, BackColor = NgColor };
            btnNgColor.Click += (s, e) => { using (var cd = new ColorDialog()) { if (cd.ShowDialog() == DialogResult.OK) { NgColor = cd.Color; btnNgColor.BackColor = cd.Color; } } };
            table.Controls.Add(btnNgColor, 1, 6);

            // 字体大小
            table.Controls.Add(new Label { Text = "字体大小:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 7);
            var nudFont = new NumericUpDown { Minimum = 10, Maximum = 200, Value = FontSize, Dock = DockStyle.Fill };
            table.Controls.Add(nudFont, 1, 7);

            // 位置
            table.Controls.Add(new Label { Text = "文本位置:", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, 8);
            var cmbPos = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            cmbPos.Items.AddRange(new object[] { "TopLeft", "TopRight", "BottomLeft", "BottomRight" });
            cmbPos.SelectedItem = TextPosition;
            table.Controls.Add(cmbPos, 1, 8);

            // 按钮
            var btnPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var btnCancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Width = 80 };
            var btnOk = new Button { Text = "确定", DialogResult = DialogResult.OK, Width = 80 };
            btnPanel.Controls.Add(btnCancel);
            btnPanel.Controls.Add(btnOk);
            table.Controls.Add(btnPanel, 0, 9);
            table.SetColumnSpan(btnPanel, 2);

            this.Controls.Add(table);
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;

            btnOk.Click += (s, e) =>
            {
                LineWidth = (int)nudWidth.Value;
                ShowResultText = chkText.Checked;
                OkText = txtOk.Text;
                NgText = txtNg.Text;
                FontSize = (int)nudFont.Value;
                TextPosition = cmbPos.SelectedItem.ToString();
            };
        }
    }
}
    

