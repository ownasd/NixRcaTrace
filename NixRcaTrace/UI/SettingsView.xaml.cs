using System;
using System.Windows;
using System.Windows.Controls;
using NixRcaTrace.Core.Data;
using Dapper;

namespace NixRcaTrace.UI
{
    public partial class SettingsView : Page
    {
        public SettingsView()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (txtAdminPassword.Password == "admin123") // Default password
            {
                pnlAuth.Visibility = Visibility.Collapsed;
                pnlAdmin.Visibility = Visibility.Visible;
                LoadFirebaseSettings();
            }
            else
            {
                lblAuthError.Text = "Invalid Admin Password";
            }
        }

        private void LoadFirebaseSettings()
        {
            txtFirebaseUrl.Text       = Database.GetSetting("FirebaseUrl", "https://your-project-default-rtdb.firebaseio.com/");
            txtFirebaseNode.Text      = Database.GetSetting("FirebaseNode", "EndToEndTraceability");
            txtNixTestTraceNode.Text  = Database.GetSetting("NixTestTraceNode", "");
        }

        private void BtnSaveFirebase_Click(object sender, RoutedEventArgs e)
        {
            string url  = txtFirebaseUrl.Text.Trim();
            string node = txtFirebaseNode.Text.Trim();
            string ngNode = txtNixTestTraceNode.Text.Trim();

            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(node))
            {
                MessageBox.Show("Firebase URL and Main Node cannot be empty.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Database.SaveSetting("FirebaseUrl",      url);
            Database.SaveSetting("FirebaseNode",     node);
            Database.SaveSetting("NixTestTraceNode", ngNode);

            lblFirebaseSaved.Visibility = Visibility.Visible;
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to delete records matching this ID?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                string id = txtDeleteId.Text.Trim();
                using var conn = Database.GetConnection();
                conn.Execute("DELETE FROM RcaRecords WHERE MacId = @Id", new { Id = id });
                conn.Execute("DELETE FROM MaterialRejections WHERE PartIdentifier = @Id", new { Id = id });
                
                MessageBox.Show("Local deletion executed (Firebase node must be cleaned manually via console if pushed).");
                txtDeleteId.Clear();
            }
        }
    }
}
