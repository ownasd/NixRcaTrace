using System;
using System.Windows;
using System.Windows.Controls;
using NixRcaTrace.Core.Data;
using Dapper;

namespace NixRcaTrace.UI
{
    public partial class AssemblyRejectionView : Page
    {
        public AssemblyRejectionView()
        {
            InitializeComponent();
            cmbCategory.SelectedIndex = 0;
            txtPartIdentifier.Focus();
        }

        private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtPartIdentifier.Text) || string.IsNullOrEmpty(txtQuantity.Text))
            {
                MessageBox.Show("Please enter Part Identifier and Quantity.");
                return;
            }

            int qty = 1;
            int.TryParse(txtQuantity.Text, out qty);

            var rejectData = new
            {
                RejectDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                MaterialCategory = (cmbCategory.SelectedItem as ComboBoxItem)?.Content.ToString(),
                PartIdentifier = txtPartIdentifier.Text,
                RejectReason = txtReason.Text,
                Quantity = qty,
                HandoverTo = txtHandover.Text,
                Status = "Logged"
            };

            // Save Local
            using var conn = Database.GetConnection();
            conn.Execute(@"INSERT INTO MaterialRejections 
                (RejectDate, MaterialCategory, PartIdentifier, RejectReason, Quantity, HandoverTo, Synced) 
                VALUES (@RejectDate, @MaterialCategory, @PartIdentifier, @RejectReason, @Quantity, @HandoverTo, 0)",
                rejectData);

            // Sync Firebase
            bool success = await FirebaseHelper.PushMaterialRejectionAsync(rejectData);
            if (success)
            {
                conn.Execute("UPDATE MaterialRejections SET Synced = 1 WHERE RejectDate = @RejectDate AND PartIdentifier = @PartIdentifier", rejectData);
                MessageBox.Show("Material Rejection successfully logged to central system.", "Success");
                ClearForm();
            }
            else
            {
                MessageBox.Show("Saved locally. Background sync required.", "Offline Warning");
                ClearForm();
            }
        }

        private void ClearForm()
        {
            txtPartIdentifier.Clear();
            txtQuantity.Text = "1";
            txtReason.Clear();
            txtHandover.Clear();
            txtPartIdentifier.Focus();
        }
    }
}
