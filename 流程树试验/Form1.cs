using HalconDotNet;
using MultiSerVIsion.Solution.Presentation.UserControls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 流程树试验
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            this.WindowState = FormWindowState.Maximized;
            var panel1=new Panel();
            panel1.Dock = DockStyle.Fill;

            var ucAlgorithmView = new UCAlgorithmView();
            panel1.Controls.Add(ucAlgorithmView);
            this.Controls.Add(panel1);
            var view=ucAlgorithmView as UCAlgorithmView;

            view.AttachImageView(new HSmartWindowControl());
        }
    }
}
