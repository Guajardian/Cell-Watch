using System.Diagnostics;
using System.Management;
using System.Security.Principal;
using CellWatch.Models;

namespace CellWatch;

/// <summary>
/// Runs powercfg diagnostics and parses XML results into structured data.
/// </summary>
public static class BatteryAnalyzer
{
    private const int DurationDays = 14;

    /// <summary>
    /// Check if a battery exists on this system via WMI.
    /// </summary>
    public static bool HasBattery()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Battery");
            using var results = searcher.Get();
            return results.Count > 0;
        }
        catch { return false; }
    }

    /// <summary>
    /// Get current battery status from WMI.
    /// </summary>
    public static (bool acOnline, int chargePercent) GetCurrentStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT BatteryStatus, EstimatedChargeRemaining FROM Win32_Battery");
            using var results = searcher.Get();
            foreach (ManagementObject obj in results)
            {
                var status = Convert.ToInt32(obj["BatteryStatus"]);
                var charge = Convert.ToInt32(obj["EstimatedChargeRemaining"]);
                // BatteryStatus: 1 = discharging, 2 = AC/connected
                return (status != 1, charge);
            }
        }
        catch { }
        return (true, 0);
    }

    /// <summary>
    /// Get design capacity and full charge capacity from WMI (fallback).
    /// </summary>
    public static (int designCap, int fullChargeCap) GetWmiCapacity()
    {
        int design = 0, full = 0;
        try
        {
            using var ds = new ManagementObjectSearcher(@"root\WMI", "SELECT DesignedCapacity FROM BatteryStaticData");
            foreach (ManagementObject obj in ds.Get())
                design = Convert.ToInt32(obj["DesignedCapacity"]);
        }
        catch { }
        try
        {
            using var fs = new ManagementObjectSearcher(@"root\WMI", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity");
            foreach (ManagementObject obj in fs.Get())
                full = Convert.ToInt32(obj["FullChargedCapacity"]);
        }
        catch { }
        return (design, full);
    }

    /// <summary>
    /// Run powercfg commands and return paths to the generated XML files.
    /// </summary>
    public static (string batteryXml, string? sleepXml) RunDiagnostics(string tempDir)
    {
        Directory.CreateDirectory(tempDir);

        var batteryXmlPath = Path.Combine(tempDir, "battery-report.xml");
        var sleepXmlPath = Path.Combine(tempDir, "sleep-study.xml");

        // Battery report
        RunPowerCfg($"/batteryreport /xml /output \"{batteryXmlPath}\" /duration {DurationDays}");

        if (!File.Exists(batteryXmlPath))
            throw new InvalidOperationException("Failed to generate battery report. Ensure you are running as Administrator.");

        // Sleep study (optional — may not be supported)
        string? sleepResult = null;
        try
        {
            RunPowerCfg($"/sleepstudy /xml /output \"{sleepXmlPath}\" /duration {DurationDays}");
            if (File.Exists(sleepXmlPath))
                sleepResult = sleepXmlPath;
        }
        catch { }

        return (batteryXmlPath, sleepResult);
    }

    /// <summary>
    /// Parse the battery report XML into our data model.
    /// </summary>
    public static DiagnosticData Parse(string batteryXmlPath, string? sleepXmlPath)
    {
        var data = new DiagnosticData
        {
            ReportDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };

        ParseBatteryReport(batteryXmlPath, data);

        if (sleepXmlPath != null && File.Exists(sleepXmlPath))
        {
            try
            {
                ParseSleepStudy(sleepXmlPath, data);
                data.HasSleepStudy = true;
            }
            catch { data.HasSleepStudy = false; }
        }

        // WMI fallback for capacity
        if (data.Battery.DesignCap == 0 || data.Battery.FullChargeCap == 0)
        {
            var (wmiDesign, wmiFull) = GetWmiCapacity();
            if (data.Battery.DesignCap == 0 && wmiDesign > 0) data.Battery.DesignCap = wmiDesign;
            if (data.Battery.FullChargeCap == 0 && wmiFull > 0) data.Battery.FullChargeCap = wmiFull;
        }

        // Current status
        var (ac, charge) = GetCurrentStatus();
        data.CurrentAc = ac;
        data.CurrentCharge = charge;

        return data;
    }

    // ─────────────────────────────────────────────────────
    // Battery Report XML Parsing
    // ─────────────────────────────────────────────────────

    private static void ParseBatteryReport(string path, DiagnosticData data)
    {
        var doc = new System.Xml.XmlDocument();
        doc.Load(path);

        // Create namespace manager for the document
        var nsMgr = new System.Xml.XmlNamespaceManager(doc.NameTable);
        // Detect default namespace
        var root = doc.DocumentElement;
        if (root != null && !string.IsNullOrEmpty(root.NamespaceURI))
        {
            nsMgr.AddNamespace("br", root.NamespaceURI);
        }

        // Try with namespace prefix, then without
        ParseSystemInfo(doc, nsMgr, data);
        ParseBatteryInfo(doc, nsMgr, data);
        ParseCapacityHistory(doc, nsMgr, data);
        ParseRecentUsage(doc, nsMgr, data);
        ParseUsageHistory(doc, nsMgr, data);
        ParseRuntimeEstimates(doc, nsMgr, data);
    }

    private static System.Xml.XmlNode? FindNode(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, params string[] localNames)
    {
        foreach (var name in localNames)
        {
            // Try with namespace
            var node = doc.SelectSingleNode($"//br:{name}", nsMgr);
            if (node != null) return node;

            // Try without namespace
            node = doc.SelectSingleNode($"//*[local-name()='{name}']");
            if (node != null) return node;
        }
        return null;
    }

    private static System.Xml.XmlNodeList? FindNodes(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, string parentLocal, string childLocal)
    {
        // Try: //parent/child with namespace
        var nodes = doc.SelectNodes($"//br:{parentLocal}/br:{childLocal}", nsMgr);
        if (nodes != null && nodes.Count > 0) return nodes;

        // Try without namespace
        nodes = doc.SelectNodes($"//*[local-name()='{parentLocal}']/*[local-name()='{childLocal}']");
        if (nodes != null && nodes.Count > 0) return nodes;

        // Try just the child anywhere
        nodes = doc.SelectNodes($"//*[local-name()='{childLocal}']");
        return nodes;
    }

    private static string NodeText(System.Xml.XmlNode? parent, string childName)
    {
        if (parent == null) return "";
        // Try direct child
        var child = parent[childName];
        if (child != null) return child.InnerText.Trim();
        // Try local-name match
        foreach (System.Xml.XmlNode n in parent.ChildNodes)
        {
            if (n.LocalName.Equals(childName, StringComparison.OrdinalIgnoreCase))
                return n.InnerText.Trim();
        }
        return "";
    }

    private static int NodeInt(System.Xml.XmlNode? parent, string childName)
    {
        var text = NodeText(parent, childName);
        return int.TryParse(text, out int v) ? v : 0;
    }

    private static void ParseSystemInfo(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var node = FindNode(doc, nsMgr, "SystemInformation");
        data.System = new SystemInfo
        {
            ComputerName = NodeText(node, "ComputerName").OrDefault(Environment.MachineName),
            Manufacturer = NodeText(node, "SystemManufacturer").OrDefault("Unknown"),
            Product = NodeText(node, "SystemProductName").OrDefault("Unknown"),
            Bios = NodeText(node, "BiosVersion").OrDefault("Unknown"),
            BiosDate = NodeText(node, "BiosDate"),
            OsBuild = NodeText(node, "OsBuild"),
            Platform = NodeText(node, "PlatformRole").OrDefault("Mobile"),
            StandbyType = NodeText(node, "ConnectedStandby").OrDefault("N/A"),
        };
    }

    private static void ParseBatteryInfo(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var batteries = FindNode(doc, nsMgr, "Batteries");
        System.Xml.XmlNode? bat = null;
        if (batteries != null)
        {
            bat = batteries.SelectSingleNode("*[local-name()='Battery']");
        }
        bat ??= FindNode(doc, nsMgr, "Battery");

        data.Battery = new BatteryInfo
        {
            Id = NodeText(bat, "Id").OrDefault(NodeText(bat, "DeviceName")),
            Manufacturer = NodeText(bat, "Manufacturer").OrDefault("Unknown"),
            Serial = NodeText(bat, "SerialNumber").OrDefault("N/A"),
            Chemistry = NodeText(bat, "Chemistry").OrDefault("Unknown"),
            DesignCap = NodeInt(bat, "DesignCapacity"),
            FullChargeCap = NodeInt(bat, "FullChargeCapacity"),
            CycleCount = NodeInt(bat, "CycleCount"),
        };
    }

    private static void ParseCapacityHistory(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var nodes = FindNodes(doc, nsMgr, "FullChargeCapacityHistory", "CapacityData");
        if (nodes == null || nodes.Count == 0)
            nodes = FindNodes(doc, nsMgr, "BatteryCapacityHistory", "CapacityData");
        if (nodes == null) return;

        foreach (System.Xml.XmlNode cn in nodes)
        {
            var startDate = NodeText(cn, "StartDate");
            if (string.IsNullOrEmpty(startDate))
                startDate = NodeText(cn, "Timestamp");
            // Also check Period sub-element
            if (string.IsNullOrEmpty(startDate))
            {
                var period = cn.SelectSingleNode("*[local-name()='Period']");
                if (period != null)
                    startDate = NodeText(period, "StartDate");
            }

            var fc = NodeInt(cn, "FullChargeCapacity");
            var dc = NodeInt(cn, "DesignCapacity");
            if (dc == 0) dc = data.Battery.DesignCap;

            if (fc > 0 && !string.IsNullOrEmpty(startDate))
            {
                data.CapacityHistory.Add(new CapacityEntry { Date = startDate, FullCharge = fc, Design = dc });
            }
        }
    }

    private static void ParseRecentUsage(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var nodes = FindNodes(doc, nsMgr, "RecentUsage", "Usage");
        if (nodes == null) return;

        foreach (System.Xml.XmlNode un in nodes)
        {
            var ts = NodeText(un, "Timestamp");
            if (string.IsNullOrEmpty(ts)) continue;

            var acStr = NodeText(un, "AcOnline");
            bool acOnline = acStr == "1" || acStr.Equals("true", StringComparison.OrdinalIgnoreCase);

            data.RecentUsage.Add(new UsageEntry
            {
                Timestamp = ts,
                AcOnline = acOnline,
                ChargeCapacity = NodeInt(un, "ChargeCapacity"),
                FullChargeCapacity = NodeInt(un, "FullChargeCapacity"),
                Discharge = NodeInt(un, "Discharge"),
            });
        }
    }

    private static void ParseUsageHistory(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var nodes = FindNodes(doc, nsMgr, "UsageHistory", "UsageData");
        if (nodes == null) return;

        foreach (System.Xml.XmlNode uh in nodes)
        {
            var date = NodeText(uh, "StartDate");
            if (string.IsNullOrEmpty(date))
                date = NodeText(uh, "Timestamp");
            if (string.IsNullOrEmpty(date)) continue;

            int acMin = 0, batMin = 0;
            try
            {
                var acDur = NodeText(uh, "AcDuration");
                if (!string.IsNullOrEmpty(acDur))
                    acMin = (int)System.Xml.XmlConvert.ToTimeSpan(acDur).TotalMinutes;
            }
            catch { }
            try
            {
                var batDur = NodeText(uh, "BatteryDuration");
                if (!string.IsNullOrEmpty(batDur))
                    batMin = (int)System.Xml.XmlConvert.ToTimeSpan(batDur).TotalMinutes;
            }
            catch { }

            data.UsageHistory.Add(new UsageHistoryEntry { Date = date, AcMinutes = acMin, BatteryMinutes = batMin });
        }
    }

    private static void ParseRuntimeEstimates(System.Xml.XmlDocument doc, System.Xml.XmlNamespaceManager nsMgr, DiagnosticData data)
    {
        var rtNodes = FindNodes(doc, nsMgr, "RuntimeEstimates", "RuntimeData");
        if (rtNodes == null || rtNodes.Count == 0) return;

        var latest = rtNodes[rtNodes.Count - 1]!;

        // At full charge
        var atfc = latest.SelectSingleNode("*[local-name()='RuntimeAtFullCharge']") ?? latest;
        data.Runtime.ActiveMinutes = ParseDuration(NodeText(atfc, "ActiveRuntime"));
        data.Runtime.StandbyMinutes = ParseDuration(
            NodeText(atfc, "ConnectedStandbyRuntime").OrNull() ?? NodeText(atfc, "StandbyRuntime"));

        // At design capacity
        var atdc = latest.SelectSingleNode("*[local-name()='RuntimeAtDesignCapacity']");
        if (atdc != null)
        {
            data.Runtime.DesignActiveMinutes = ParseDuration(NodeText(atdc, "ActiveRuntime"));
            data.Runtime.DesignStandbyMinutes = ParseDuration(
                NodeText(atdc, "ConnectedStandbyRuntime").OrNull() ?? NodeText(atdc, "StandbyRuntime"));
        }

        // Fallback: estimate from discharge rates
        if (data.Runtime.ActiveMinutes == 0 && data.RecentUsage.Count > 1 && data.Battery.FullChargeCap > 0)
        {
            var batteryEntries = data.RecentUsage.Where(u => !u.AcOnline && u.Discharge > 0).ToList();
            if (batteryEntries.Count > 0)
            {
                var avgDischarge = batteryEntries.Average(e => e.Discharge);
                if (avgDischarge > 0)
                {
                    data.Runtime.ActiveMinutes = (int)(data.Battery.FullChargeCap / avgDischarge * 60);
                    if (data.Battery.DesignCap > 0)
                        data.Runtime.DesignActiveMinutes = (int)(data.Battery.DesignCap / avgDischarge * 60);
                }
            }
        }
    }

    // ─────────────────────────────────────────────────────
    // Sleep Study XML Parsing
    // ─────────────────────────────────────────────────────

    private static void ParseSleepStudy(string path, DiagnosticData data)
    {
        var doc = new System.Xml.XmlDocument();
        doc.Load(path);

        var sessions = doc.SelectNodes("//*[local-name()='SleepSession']");
        if (sessions == null || sessions.Count == 0)
            sessions = doc.SelectNodes("//*[local-name()='Scenario']");
        if (sessions == null) return;

        foreach (System.Xml.XmlNode ss in sessions)
        {
            var session = new SleepSession
            {
                StartTime = NodeText(ss, "StartTime"),
                EndTime = NodeText(ss, "EndTime"),
                Type = NodeText(ss, "Type"),
            };

            if (string.IsNullOrEmpty(session.StartTime)) continue;

            // Duration
            try
            {
                var dur = NodeText(ss, "Duration");
                if (!string.IsNullOrEmpty(dur))
                    session.DurationMin = (int)System.Xml.XmlConvert.ToTimeSpan(dur).TotalMinutes;
            }
            catch { }

            // Battery percentages
            session.StartBattery = ParseDouble(NodeText(ss, "StartCapacityPercent").Replace("%", ""));
            if (session.StartBattery < 0)
                session.StartBattery = ParseDouble(NodeText(ss, "StartBatteryPercentage"));

            session.EndBattery = ParseDouble(NodeText(ss, "EndCapacityPercent").Replace("%", ""));
            if (session.EndBattery < 0)
                session.EndBattery = ParseDouble(NodeText(ss, "EndBatteryPercentage"));

            session.DrainPercent = ParseDouble(NodeText(ss, "BatteryDrainPercent"));
            if (session.DrainPercent < 0)
                session.DrainPercent = ParseDouble(NodeText(ss, "EnergyChange"));

            if (session.StartBattery >= 0 && session.EndBattery >= 0 && session.DrainPercent < 0)
                session.DrainPercent = session.StartBattery - session.EndBattery;

            // Offenders
            var offNodes = ss.SelectNodes("*[local-name()='TopOffenders']/*[local-name()='Offender']");
            offNodes ??= ss.SelectNodes("*[local-name()='TopOffender']");
            if (offNodes != null)
            {
                foreach (System.Xml.XmlNode off in offNodes)
                {
                    session.Offenders.Add(new Offender
                    {
                        Name = NodeText(off, "Name").OrDefault(off.InnerText.Trim()),
                        Type = NodeText(off, "Type"),
                    });
                }
            }

            data.SleepSessions.Add(session);
        }
    }

    // ─────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────

    private static int ParseDuration(string? durationStr)
    {
        if (string.IsNullOrWhiteSpace(durationStr) || durationStr == "-") return 0;
        try
        {
            var ts = System.Xml.XmlConvert.ToTimeSpan(durationStr.Trim());
            return (int)ts.TotalMinutes;
        }
        catch { return 0; }
    }

    private static double ParseDouble(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return -1;
        return double.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : -1;
    }

    private static void RunPowerCfg(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powercfg.exe",
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        using var process = Process.Start(psi)!;
        process.WaitForExit(30_000);
    }
}

// ─────────────────────────────────────────────────────
// Extension helpers
// ─────────────────────────────────────────────────────
public static class StringExtensions
{
    public static string OrDefault(this string? s, string fallback = "")
        => string.IsNullOrWhiteSpace(s) ? fallback : s;

    public static string? OrNull(this string? s)
        => string.IsNullOrWhiteSpace(s) ? null : s;
}
