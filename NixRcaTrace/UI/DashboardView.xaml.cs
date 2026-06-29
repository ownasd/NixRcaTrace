using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using NixRcaTrace.Core.Data;
using Dapper;

namespace NixRcaTrace.UI
{
    public partial class DashboardView : Page
    {
        public DashboardView()
        {
            InitializeComponent();
            LoadData();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using var conn = Database.GetConnection();
                var rcaCount = conn.QuerySingleOrDefault<int>("SELECT COUNT(*) FROM RcaRecords");
                var matCount = conn.QuerySingleOrDefault<int>("SELECT COUNT(*) FROM MaterialRejections");
                
                lblPendingRca.Text = rcaCount.ToString();
                lblMaterialReject.Text = matCount.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error fetching stats");
            }
        }
    }
}
