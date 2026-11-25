using System.Windows;
using AutoBot.Core;

namespace AutoBot.Studio
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            WinApi.SetProcessDPIAware();
            base.OnStartup(e);
        }
    }
}

