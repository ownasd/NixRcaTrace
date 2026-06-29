using System;
using System.Windows;
using NixRcaTrace.UI;

namespace NixRcaTrace
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            NavigatePage("Dashboard", new DashboardView());
        }

        private void NavigatePage(string title, object page)
        {
            lblPageTitle.Text = title;
            MainFrame.Navigate(page);
        }

        private void Nav_Dashboard_Click(object sender, RoutedEventArgs e)
        {
            NavigatePage("Dashboard Overview", new DashboardView());
        }

        private void Nav_TestingRca_Click(object sender, RoutedEventArgs e)
        {
            NavigatePage("Testing Root Cause Analysis", new TestingRcaView());
        }

        private void Nav_Material_Click(object sender, RoutedEventArgs e)
        {
            NavigatePage("Material Rejections", new AssemblyRejectionView());
        }

        private void Nav_Reports_Click(object sender, RoutedEventArgs e)
        {
            NavigatePage("E2E Traceability Reports", new ReportsView());
        }

        private void Nav_Settings_Click(object sender, RoutedEventArgs e)
        {
            NavigatePage("System Settings", new SettingsView());
        }
    }
}