using System;

namespace NixRcaTrace.Core.Data
{
    public class NgUnitModel
    {
        public string MacId { get; set; }
        public string TestedAt { get; set; }
        public string DefectDetails { get; set; }
        public string Station { get; set; }

        /// <summary>Source app/node — e.g. "Testing NG" or "NixTestTrace NG"</summary>
        public string Source { get; set; } = "Testing NG";

        /// <summary>Device Serial Number (DXG/DGX identifier) from NixTestTrace</summary>
        public string DeviceSerial { get; set; } = "";

        /// <summary>True if this unit came from the NixTestTrace (DGX) node.</summary>
        public bool IsDgx => Source == "NixTestTrace NG";
    }
}
