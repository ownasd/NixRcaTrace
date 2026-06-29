using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Newtonsoft.Json.Linq;
using NixRcaTrace.Core.Data;
using Dapper;

namespace NixRcaTrace.UI
{
    public partial class TestingRcaView : Page
    {
        public TestingRcaView()
        {
            InitializeComponent();
            txtMacId.Focus();
            _ = LoadPendingNgUnits();
        }

        private async System.Threading.Tasks.Task LoadPendingNgUnits()
        {
            dgPendingNg.ItemsSource = null;
            var list = await FirebaseHelper.FetchPendingTestingNgUnitsAsync();
            dgPendingNg.ItemsSource = list;
        }

        private async void BtnRefreshNg_Click(object sender, RoutedEventArgs e)
        {
            await LoadPendingNgUnits();
        }

        private async void DgPendingNg_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPendingNg.SelectedItem is NgUnitModel selectedItem)
            {
                txtMacId.Text = selectedItem.MacId;
                await FetchData();
            }
        }

        private async void TxtMacId_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await FetchData();
            }
        }

        private async void BtnFetch_Click(object sender, RoutedEventArgs e)
        {
            await FetchData();
        }

        private async System.Threading.Tasks.Task FetchData()
        {
            string macId = txtMacId.Text.Trim();
            if (string.IsNullOrEmpty(macId)) return;

            string json = await FirebaseHelper.FetchMacHistoryAsync(macId);
            if (string.IsNullOrEmpty(json) || json == "null")
            {
                txtHistoryInfo.Text = "No previous history found for this Serial ID.";
                return;
            }

            try
            {
                var data = Newtonsoft.Json.Linq.JObject.Parse(json);
                string asmData  = data["AssemblyApp"]?["Timestamp"]?.ToString() ?? "N/A";
                string tstStatus = data["TestingApp"]?["Status"]?.ToString() ?? "N/A";
                string tstSerial = data["TestingApp"]?["DeviceSerialNo"]?.ToString()
                                ?? data["TestingApp"]?["DeviceSerial"]?.ToString() ?? "";
                string tstDefect = data["TestingApp"]?["DefectDetails"]?.ToString() ?? "";
                string tstStation = data["TestingApp"]?["StationName"]?.ToString() ?? "";
                bool rcaDone = data["RcaApp"] != null;

                string info = $"✅ Record Found!\n" +
                              $"Assembled At : {asmData}\n" +
                              $"Testing Status: {tstStatus}";
                if (!string.IsNullOrEmpty(tstSerial))
                    info += $"\nDevice Serial : {tstSerial}";
                if (!string.IsNullOrEmpty(tstDefect))
                    info += $"\nDefect Details: {tstDefect}";
                if (!string.IsNullOrEmpty(tstStation))
                    info += $"\nStation       : {tstStation}";
                if (rcaDone)
                    info += "\n⚠️ RCA already submitted for this unit!";

                txtHistoryInfo.Text = info;

                // Auto-fill defect details in form if empty
                if (string.IsNullOrEmpty(txtRootCause.Text) && !string.IsNullOrEmpty(tstDefect))
                    txtRootCause.Text = tstDefect;
            }
            catch
            {
                txtHistoryInfo.Text = "Raw Data: " + json;
            }
        }

        private async void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string macId = txtMacId.Text.Trim();
            if (string.IsNullOrEmpty(macId))
            {
                MessageBox.Show("Please enter or scan a MAC ID.");
                return;
            }

            var rcaData = new
            {
                RcaDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                RootCause = txtRootCause.Text,
                Engineer = txtEngineer.Text,
                ActionTaken = txtActionTaken.Text,
                HandoverTo = txtHandover.Text,
                Status = "Pending Rework"
            };

            // Save to Local DB
            using var conn = Database.GetConnection();
            conn.Execute("INSERT INTO RcaRecords (MacId, RcaDate, RootCause, Engineer, ActionTaken, HandoverTo, Synced) VALUES (@MacId, @RcaDate, @RootCause, @Engineer, @ActionTaken, @HandoverTo, 0)", 
                new { MacId = macId, rcaData.RcaDate, rcaData.RootCause, rcaData.Engineer, rcaData.ActionTaken, rcaData.HandoverTo });

            // Sync to Firebase
            bool success = await FirebaseHelper.SyncRcaDataAsync(macId, rcaData);
            if (success)
            {
                conn.Execute("UPDATE RcaRecords SET Synced = 1 WHERE MacId = @MacId AND RcaDate = @RcaDate", new { MacId = macId, rcaData.RcaDate });
                MessageBox.Show("RCA successfully logged and unit handed over to Rework.", "Success");
                ClearForm();
                _ = LoadPendingNgUnits();
            }
            else
            {
                MessageBox.Show("Saved locally. Background sync required.", "Offline Warning");
                ClearForm();
            }
        }

        private void ClearForm()
        {
            txtMacId.Clear();
            txtRootCause.Clear();
            txtActionTaken.Clear();
            txtEngineer.Clear();
            txtHandover.Clear();
            txtHistoryInfo.Text = "";
            txtMacId.Focus();
        }
    }
}
