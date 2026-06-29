using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Dapper;
using Microsoft.Win32;
using NixRcaTrace.Core;
using NixRcaTrace.Core.Data;

namespace NixRcaTrace.UI
{
    public partial class ReportsView : Page
    {
        private List<RcaRecordModel> _rcaData;
        private List<MaterialRejectionModel> _materialData;

        public ReportsView()
        {
            InitializeComponent();
            dpFrom.SelectedDate = DateTime.Now.AddDays(-30);
            dpTo.SelectedDate = DateTime.Now;
            LoadData();
        }

        private void CmbReportType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgRca == null || dgMaterial == null) return;
            
            if (cmbReportType.SelectedIndex == 0)
            {
                dgRca.Visibility = Visibility.Visible;
                dgMaterial.Visibility = Visibility.Collapsed;
            }
            else
            {
                dgRca.Visibility = Visibility.Collapsed;
                dgMaterial.Visibility = Visibility.Visible;
            }
            LoadData();
        }

        private void BtnApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using var conn = Database.GetConnection();
                string search = txtSearch.Text.Trim();
                string fromDate = dpFrom.SelectedDate?.ToString("yyyy-MM-dd") ?? "2000-01-01";
                string toDate = dpTo.SelectedDate?.ToString("yyyy-MM-dd") ?? "2099-12-31";
                
                // For SQLite we need to match datetime format or use >= date operators
                // Dates are saved as "yyyy-MM-dd HH:mm:ss"

                if (cmbReportType.SelectedIndex == 0)
                {
                    string sql = @"SELECT * FROM RcaRecords 
                                   WHERE SUBSTR(RcaDate, 1, 10) >= @FromDate 
                                   AND SUBSTR(RcaDate, 1, 10) <= @ToDate";
                                   
                    if (!string.IsNullOrEmpty(search))
                    {
                        sql += " AND (MacId LIKE @Search OR RootCause LIKE @Search)";
                    }
                    sql += " ORDER BY Id DESC";

                    _rcaData = conn.Query<RcaRecordModel>(sql, new { FromDate = fromDate, ToDate = toDate, Search = $"%{search}%" }).ToList();
                    dgRca.ItemsSource = _rcaData;
                }
                else
                {
                    string sql = @"SELECT * FROM MaterialRejections 
                                   WHERE SUBSTR(RejectDate, 1, 10) >= @FromDate 
                                   AND SUBSTR(RejectDate, 1, 10) <= @ToDate";
                                   
                    if (!string.IsNullOrEmpty(search))
                    {
                        sql += " AND (PartIdentifier LIKE @Search OR RejectReason LIKE @Search)";
                    }
                    sql += " ORDER BY Id DESC";

                    _materialData = conn.Query<MaterialRejectionModel>(sql, new { FromDate = fromDate, ToDate = toDate, Search = $"%{search}%" }).ToList();
                    dgMaterial.ItemsSource = _materialData;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading data: " + ex.Message);
            }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "CSV File|*.csv",
                Title = "Export Report",
                FileName = cmbReportType.SelectedIndex == 0 ? "RCA_Records.csv" : "Material_Rejections.csv"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    if (cmbReportType.SelectedIndex == 0)
                    {
                        if (_rcaData == null || !_rcaData.Any()) return;
                        CSVExportUtility.ExportToCSV(_rcaData, sfd.FileName);
                    }
                    else
                    {
                        if (_materialData == null || !_materialData.Any()) return;
                        CSVExportUtility.ExportToCSV(_materialData, sfd.FileName);
                    }
                    MessageBox.Show("Data exported successfully!", "Success");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to export data: " + ex.Message, "Error");
                }
            }
        }
    }

    public class RcaRecordModel
    {
        public int Id { get; set; }
        public string MacId { get; set; }
        public string RcaDate { get; set; }
        public string RootCause { get; set; }
        public string Engineer { get; set; }
        public string ActionTaken { get; set; }
        public string HandoverTo { get; set; }
        public int Synced { get; set; }
    }

    public class MaterialRejectionModel
    {
        public int Id { get; set; }
        public string RejectDate { get; set; }
        public string MaterialCategory { get; set; }
        public string PartIdentifier { get; set; }
        public string RejectReason { get; set; }
        public int Quantity { get; set; }
        public string HandoverTo { get; set; }
        public int Synced { get; set; }
    }
}
