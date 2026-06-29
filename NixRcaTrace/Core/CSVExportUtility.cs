using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Reflection;

namespace NixRcaTrace.Core
{
    public static class CSVExportUtility
    {
        public static void ExportToCSV<T>(IEnumerable<T> data, string fileName)
        {
            try
            {
                var sb = new StringBuilder();
                var props = typeof(T).GetProperties();

                // Headers
                for (int i = 0; i < props.Length; i++)
                {
                    sb.Append(FormatCSV(props[i].Name));
                    if (i < props.Length - 1) sb.Append(",");
                }
                sb.AppendLine();

                // Rows
                foreach (var item in data)
                {
                    for (int i = 0; i < props.Length; i++)
                    {
                        var val = props[i].GetValue(item);
                        sb.Append(FormatCSV(val?.ToString() ?? ""));
                        if (i < props.Length - 1) sb.Append(",");
                    }
                    sb.AppendLine();
                }

                File.WriteAllText(fileName, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Logger.LogError("ExportToCSV", ex);
                throw;
            }
        }

        private static string FormatCSV(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Contains(",") || text.Contains("\"") || text.Contains("\n") || text.Contains("\r"))
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            return text;
        }
    }
}
