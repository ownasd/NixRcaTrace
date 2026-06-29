using System;
using System.Configuration;
using System.Data;
using System.Windows;
using NixRcaTrace.Core.Data;

namespace NixRcaTrace
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Database.Initialize();
        }
    }
}
