using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NixRcaTrace.Core;

namespace NixRcaTrace.Core.Data
{
    public static class FirebaseHelper
    {
        private static readonly HttpClient client = new HttpClient();

        public static async Task<bool> SyncRcaDataAsync(string macId, object data)
        {
            try
            {
                string baseUrl = Database.GetSetting("FirebaseUrl", "").Trim();
                if (string.IsNullOrEmpty(baseUrl)) return false;
                if (!baseUrl.EndsWith("/")) baseUrl += "/";

                string node = Database.GetSetting("FirebaseNode", "EndToEndTraceability");
                string url = $"{baseUrl}{node}/{macId}/RcaApp.json";

                string json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PutAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Logger.LogError("FirebaseHelper.SyncRcaDataAsync", ex);
                return false;
            }
        }

        public static async Task<bool> PushMaterialRejectionAsync(object data)
        {
            try
            {
                string baseUrl = Database.GetSetting("FirebaseUrl", "").Trim();
                if (string.IsNullOrEmpty(baseUrl)) return false;
                if (!baseUrl.EndsWith("/")) baseUrl += "/";

                string url = $"{baseUrl}MaterialRejections.json";

                string json = JsonConvert.SerializeObject(data);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync(url, content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Logger.LogError("FirebaseHelper.PushMaterialRejectionAsync", ex);
                return false;
            }
        }

        public static async Task<string> FetchMacHistoryAsync(string macId)
        {
             try
            {
                string baseUrl = Database.GetSetting("FirebaseUrl", "").Trim();
                if (string.IsNullOrEmpty(baseUrl)) return null;
                if (!baseUrl.EndsWith("/")) baseUrl += "/";

                string node = Database.GetSetting("FirebaseNode", "EndToEndTraceability");
                string url = $"{baseUrl}{node}/{macId}.json";

                HttpResponseMessage response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                     return await response.Content.ReadAsStringAsync();
                }
                return null;
            }
            catch (Exception ex)
            {
                Logger.LogError("FirebaseHelper.FetchMacHistoryAsync", ex);
                return null;
            }
        }
        
        public static async Task<bool> DeleteMaterialRejectionAsync(string recordId)
        {
            try
            {
                string baseUrl = Database.GetSetting("FirebaseUrl", "").Trim();
                if (string.IsNullOrEmpty(baseUrl)) return false;
                if (!baseUrl.EndsWith("/")) baseUrl += "/";

                string url = $"{baseUrl}MaterialRejections/{recordId}.json";
                HttpResponseMessage response = await client.DeleteAsync(url);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Logger.LogError("FirebaseHelper.DeleteMaterialRejectionAsync", ex);
                return false;
            }
        }

        public static async Task<System.Collections.Generic.List<NgUnitModel>> FetchPendingTestingNgUnitsAsync()
        {
            var list = new System.Collections.Generic.List<NgUnitModel>();
            try
            {
                string baseUrl = Database.GetSetting("FirebaseUrl", "").Trim();
                if (string.IsNullOrEmpty(baseUrl)) return list;
                if (!baseUrl.EndsWith("/")) baseUrl += "/";

                // ── Primary node (EndToEndTraceability) ──────────────────────────
                string primaryNode = Database.GetSetting("FirebaseNode", "EndToEndTraceability");
                await FetchNgFromNodeAsync(baseUrl, primaryNode, "Testing NG", list);

                // ── Secondary node (NixTestTrace-specific, if configured) ─────────
                // Only scan if the user configured a separate node name.
                string secondaryNode = Database.GetSetting("NixTestTraceNode", "").Trim();
                if (!string.IsNullOrEmpty(secondaryNode) && secondaryNode != primaryNode)
                {
                    await FetchNgFromNodeAsync(baseUrl, secondaryNode, "NixTestTrace NG", list);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("FirebaseHelper.FetchPendingTestingNgUnitsAsync", ex);
            }
            return list;
        }

        /// <summary>
        /// Fetches NG units from a specific Firebase node and appends them to the list.
        /// Handles both Dictionary-style and raw JObject nodes.
        /// Skips units that already have an RcaApp entry.
        /// </summary>
        private static async System.Threading.Tasks.Task FetchNgFromNodeAsync(
            string baseUrl,
            string nodeName,
            string sourceLabel,
            System.Collections.Generic.List<NgUnitModel> list)
        {
            try
            {
                string url = $"{baseUrl}{nodeName}.json";
                HttpResponseMessage response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return;

                string json = await response.Content.ReadAsStringAsync();
                if (json == "null" || string.IsNullOrWhiteSpace(json)) return;

                // Parse as generic JObject so we can handle any structure.
                var root = Newtonsoft.Json.Linq.JObject.Parse(json);

                foreach (var prop in root.Properties())
                {
                    try
                    {
                        string macId = prop.Name;
                        var macNode = prop.Value as Newtonsoft.Json.Linq.JObject;
                        if (macNode == null) continue;

                        // Skip if RCA already done
                        bool hasRca = macNode["RcaApp"] != null && macNode["RcaApp"].Type != Newtonsoft.Json.Linq.JTokenType.Null;
                        if (hasRca) continue;

                        var testingToken = macNode["TestingApp"];
                        if (testingToken == null || testingToken.Type == Newtonsoft.Json.Linq.JTokenType.Null) continue;

                        string status = testingToken["Status"]?.ToString() ?? "";
                        if (!status.Equals("NG", StringComparison.OrdinalIgnoreCase) &&
                            !status.Equals("FAIL", StringComparison.OrdinalIgnoreCase)) continue;

                        // Already in list from another node? skip duplicates.
                        if (list.Exists(u => u.MacId.Equals(macId, StringComparison.OrdinalIgnoreCase))) continue;

                        list.Add(new NgUnitModel
                        {
                            MacId         = macId,
                            TestedAt      = testingToken["TestedAt"]?.ToString() ?? "",
                            DefectDetails = testingToken["DefectDetails"]?.ToString() ?? "",
                            Station       = testingToken["StationName"]?.ToString() ?? "",
                            DeviceSerial  = testingToken["DeviceSerialNo"]?.ToString()
                                         ?? testingToken["DeviceSerial"]?.ToString() ?? "",
                            Source        = sourceLabel
                        });
                    }
                    catch (Exception innerEx)
                    {
                        Logger.LogError($"FirebaseHelper.FetchNgFromNodeAsync[{prop.Name}]", innerEx);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"FirebaseHelper.FetchNgFromNodeAsync[{nodeName}]", ex);
            }
        }
    }
}
