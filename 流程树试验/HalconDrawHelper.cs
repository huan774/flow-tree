using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 流程树试验
{
    /// <summary>
    /// 专门负责在 Halcon 窗口上叠加绘制的工具类
    /// </summary>
    public static class HalconDrawHelper
    {
        public static void DrawText(HWindow window, string text, double x, double y, string color, int fontSize)
        {
            if (window == null || string.IsNullOrEmpty(text)) return;

            try
            {
                HOperatorSet.SetColor(window, color);

                // 【终极修复】使用标准的 Windows 字体格式：字体名-样式-字号
                // 推荐 Arial 或 Consolas，最安全，不会报 #5137
                string fontName = "Arial-Normal-" + fontSize;

                try
                {
                    HOperatorSet.SetFont(window, fontName);
                }
                catch
                {
                    // 如果 Arial 抛异常，用最底层的 Courier 兜底
                    HOperatorSet.SetFont(window, "Courier-Bold-" + fontSize);
                }

                HOperatorSet.SetTposition(window, y, x);
                HOperatorSet.WriteString(window, text);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("【DrawText 报错】: " + ex.Message);
            }
        }
    }
}

