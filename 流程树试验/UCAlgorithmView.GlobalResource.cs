using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using 流程树试验.Operators;

namespace MultiSerVIsion.Solution.Presentation.UserControls
{
    public partial class UCAlgorithmView
    {
        private HDrawingObject _globalDrawingObject;

        public void ShowGlobalResourceManager()
        {
            // 【修复1】彻底拦截无图情况，连弹窗都不创建
            HObject baseImg = GetCurrentBaseImage();
            if (baseImg == null || !baseImg.IsInitialized())
            {
                MessageBox.Show("当前没有有效的图像数据，请先在主界面选图或运行一次。", "提示");
                return;
            }

            Form dialog = new Form
            {
                Text = "全局资源管理器（独立生命周期）",
                Size = new Size(1000, 700),
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
            dialog.Controls.Add(split);
            dialog.Shown += (s, e) => { split.SplitterDistance = 220; };

            // ================= 左侧面板 =================
            var panelLeft = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };

            var listBox = new ListBox { Dock = DockStyle.Fill };
            foreach (var key in GlobalVariableStore.GetKeys()) listBox.Items.Add(key);

            var btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 200 }; // 增高容纳新按钮
            var btnStartDraw = new Button { Text = "1. 开始绘制 ROI", Dock = DockStyle.Top, Height = 35 };
            var btnSaveDraw = new Button { Text = "2. 保存当前 ROI", Dock = DockStyle.Top, Height = 35, Enabled = false };
            var btnCropToTemplate = new Button { Text = "3. 裁剪选中ROI为模板", Dock = DockStyle.Top, Height = 35 };
            var btnDeleteSelected = new Button { Text = "删除选中的全局变量", Dock = DockStyle.Top, Height = 35 }; // 新增
            var btnClear = new Button { Text = "清空全局变量", Dock = DockStyle.Top, Height = 35 };

            btnPanel.Controls.Add(btnClear);
            btnPanel.Controls.Add(btnDeleteSelected); // 加入面板
            btnPanel.Controls.Add(btnCropToTemplate);
            btnPanel.Controls.Add(btnSaveDraw);
            btnPanel.Controls.Add(btnStartDraw);

            panelLeft.Controls.Add(listBox);
            panelLeft.Controls.Add(btnPanel);

            // ================= 右侧面板 =================
            var hWindow = new HSmartWindowControl { Dock = DockStyle.Fill };
            split.Panel1.Controls.Add(panelLeft);
            split.Panel2.Controls.Add(hWindow);

            // 自适应铺图
            Action refreshImage = () =>
            {
                var img = GetCurrentBaseImage();
                if (img != null && img.IsInitialized())
                {
                    hWindow.HalconWindow.DispObj(img);
                    HTuple w, h;
                    HOperatorSet.GetImageSize(img, out w, out h);
                  /*  hWindow.HalconWindow.SetPart(0, 0, h.D - 1, w.D - 1);*/
                    FitImageToWindow(hWindow, img); // 【替换】
                }
            };
         
            dialog.Load += (s, e) => refreshImage();
            // 删除选中
            btnDeleteSelected.Click += (s, e) =>
            {
                if (listBox.SelectedItem == null) return;
                string selName = listBox.SelectedItem.ToString();
                if (MessageBox.Show("确定要删除 " + selName + " 吗？", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    GlobalVariableStore.Remove(selName);
                    listBox.Items.Remove(selName);
                    refreshImage();
                }
            };
            // 开始绘制
            btnStartDraw.Click += (s, e) =>
            {
                refreshImage(); // 清空之前画的东西

                HTuple handle;
                HOperatorSet.CreateDrawingObjectRectangle2(300, 300, 0, 100, 50, out handle);
                HOperatorSet.SetDrawingObjectParams(handle, "color", "green");
                HOperatorSet.SetDrawingObjectParams(handle, "line_width", 3);
                HOperatorSet.AttachDrawingObjectToWindow(hWindow.HalconWindow, handle);

                if (_globalDrawingObject != null) _globalDrawingObject.Dispose();
                _globalDrawingObject = new HDrawingObject(handle.H.Handle);

                btnSaveDraw.Enabled = true;
                btnStartDraw.Enabled = false;
            };

            // 保存绘制
            btnSaveDraw.Click += (s, e) =>
            {
                if (_globalDrawingObject == null) return;

                HTuple row = _globalDrawingObject.GetDrawingObjectParams("row");
                HTuple col = _globalDrawingObject.GetDrawingObjectParams("column");
                HTuple phi = _globalDrawingObject.GetDrawingObjectParams("phi");
                HTuple len1 = _globalDrawingObject.GetDrawingObjectParams("length1");
                HTuple len2 = _globalDrawingObject.GetDrawingObjectParams("length2");

                HObject region;
                HOperatorSet.GenRectangle2(out region, row.D, col.D, phi.D, len1.D, len2.D);

                string defaultName = GetUniqueName("ROI_1");
                string name = Microsoft.VisualBasic.Interaction.InputBox("请输入全局 ROI 名称：", "保存全局资源", defaultName);

                if (!string.IsNullOrWhiteSpace(name))
                {
                    string fullName = "[全局] " + name.Trim();

                    // 检查是否手动输入了已存在的名字
                    if (GlobalVariableStore.GetKeys().Contains(fullName))
                    {
                        var result = MessageBox.Show("该名称已存在，是否覆盖？", "警告", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (result == DialogResult.No) return;
                    }

                    GlobalVariableStore.Set(fullName, region);
                    if (!listBox.Items.Contains(fullName)) listBox.Items.Add(fullName);
                    listBox.SelectedItem = fullName;
                    MessageBox.Show("全局 ROI 已保存：" + fullName);
                }
                else
                {
                    region.Dispose();
                }

                _globalDrawingObject.Dispose();
                _globalDrawingObject = null;
                btnSaveDraw.Enabled = false;
                btnStartDraw.Enabled = true;
                refreshImage();
            };

            // 【新增】裁剪 ROI 为模板
            btnCropToTemplate.Click += (s, e) =>
            {
                if (listBox.SelectedItem == null)
                {
                    MessageBox.Show("请先在左侧列表选中一个 ROI 变量。", "提示");
                    return;
                }

                string roiName = listBox.SelectedItem.ToString();
                var roiObj = GlobalVariableStore.Get(roiName) as HObject;

                if (roiObj == null)
                {
                    MessageBox.Show("选中的变量不是有效的区域对象。", "提示");
                    return;
                }

                var img = GetCurrentBaseImage();
                if (img == null) return;

                try
                {
                    // 1. 裁剪图像
                    HObject clippedRegion, domainImg, croppedImg;
                    HOperatorSet.Intersection(roiObj, img, out clippedRegion);
                    HOperatorSet.ReduceDomain(img, clippedRegion, out domainImg);
                    HOperatorSet.CropDomain(domainImg, out croppedImg);

                    clippedRegion.Dispose();
                    domainImg.Dispose();

                    string defaultName = GetUniqueName("Template_1");
                    string name = Microsoft.VisualBasic.Interaction.InputBox("请输入模板名称：", "保存全局模板",  defaultName);

                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        string fullName = "[全局] " + name.Trim();

                        // 检查是否手动输入了已存在的名字
                        if (GlobalVariableStore.GetKeys().Contains(fullName))
                        {
                            var result = MessageBox.Show("该名称已存在，是否覆盖？", "警告", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                            if (result == DialogResult.No) return;
                        }

                        GlobalVariableStore.Set(fullName, croppedImg);
                        if (!listBox.Items.Contains(fullName)) listBox.Items.Add(fullName);
                        listBox.SelectedItem = fullName;
                        MessageBox.Show("全局 ROI 已保存：" + fullName);
                    }
                    else
                    {
                        croppedImg.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("裁剪失败：" + ex.Message);
                }
            };

            // 点击列表查看变量
            listBox.SelectedIndexChanged += (s, e) =>
            {
                if (listBox.SelectedItem == null) return;
                string selName = listBox.SelectedItem.ToString();
                var obj = GlobalVariableStore.Get(selName) as HObject;
                if (obj == null) return;

                try
                {
                    HTuple objClass;
                    HOperatorSet.GetObjClass(obj, out objClass);

                    if (objClass.S == "image")
                    {
                        // 如果是图像（模板），直接铺满显示
                        hWindow.HalconWindow.DispObj(obj);
                        HTuple w, h;
                        HOperatorSet.GetImageSize(obj, out w, out h);
                        /*   hWindow.HalconWindow.SetPart(0, 0, h.D - 1, w.D - 1);*/

                        FitImageToWindow(hWindow, obj);
                    }
                    else
                    {
                        // 如果是 Region，铺底图并画红框
                        refreshImage();
                        HOperatorSet.SetColor(hWindow.HalconWindow, "red");
                        HOperatorSet.SetDraw(hWindow.HalconWindow, "margin");
                        HOperatorSet.SetLineWidth(hWindow.HalconWindow, 3);
                        HOperatorSet.DispObj(obj, hWindow.HalconWindow);
                    }
                }
                catch { }
            };

            // 清空
            btnClear.Click += (s, e) =>
            {
                GlobalVariableStore.Clear();
                listBox.Items.Clear();
                refreshImage();
            };

            dialog.FormClosed += (s, e) =>
            {
                if (_globalDrawingObject != null)
                {
                    _globalDrawingObject.Dispose();
                    _globalDrawingObject = null;
                }
            };

            dialog.ShowDialog(this);
        }

        // 辅助方法：统一获取当前的图像（优先黑板，其次预览图）
        private HObject GetCurrentBaseImage()
        {
            if (_executionContext != null && _executionContext.HasVariable("Image1"))
                return _executionContext.GetVariable("Image1") as HObject;
            return _lastPreviewImage;
        }
        private void FitImageToWindow(HSmartWindowControl hWindow, HObject img)
        {
            if (hWindow == null || img == null) return;

            HTuple w, h;
            HOperatorSet.GetImageSize(img, out w, out h);

            // 计算图像和控件的宽高比
            double imgRatio = (double)w.D / h.D;
            double winRatio = (double)hWindow.Width / hWindow.Height;

            double partW, partH;
            if (imgRatio > winRatio)
            {
                // 图像更宽，以宽度为准，高度上下留黑边
                partW = w.D;
                partH = w.D / winRatio;
            }
            else
            {
                // 图像更高，以高度为准，宽度左右留黑边
                partH = h.D;
                partW = h.D * winRatio;
            }

            // 居中计算
            double row1 = (h.D - partH) / 2.0;
            double col1 = (w.D - partW) / 2.0;

            hWindow.HalconWindow.DispObj(img);
            hWindow.HalconWindow.SetPart(row1, col1, row1 + partH, col1 + partW);
        }
        private string GetUniqueName(string prefix)
        {
            int index = 1;
            string baseName = prefix;
            while (GlobalVariableStore.GetKeys().Contains("[全局] " + baseName))
            {
                baseName = prefix + "_" + index;
                index++;
            }
            return baseName;
        }
    }
}


