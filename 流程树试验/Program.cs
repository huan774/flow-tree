using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 流程树试验
{
    internal static class Program
    {
        public static IServiceProvider Services { get; private set; }
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 1. 注册所有服务与依赖
          /*  var services = new ServiceCollection();
            ConfigureServices(services);

            // 2. 构建依赖注入容器
            Services = services.BuildServiceProvider();

            // 3. 从容器获取主窗体，自动注入其所有依赖
            var mainForm = Services.GetRequiredService<Form1>();

            Application.Run(mainForm);*/

            Application.Run(new Form1());
        }

        private static void ConfigureServices(IServiceCollection services)
        {
        }
    }
}
