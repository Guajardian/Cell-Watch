namespace CellWatch.Models;

/// <summary>
/// Top-level container for all diagnostic data.
/// </summary>
public sealed class DiagnosticData
{
    public string ReportDate { get; set; } = "";
    public SystemInfo System { get; set; } = new();
    public BatteryInfo Battery { get; set; } = new();
    public List<CapacityEntry> CapacityHistory { get; set; } = [];
    public List<UsageEntry> RecentUsage { get; set; } = [];
    public List<UsageHistoryEntry> UsageHistory { get; set; } = [];
    public RuntimeEstimates Runtime { get; set; } = new();
    public List<SleepSession> SleepSessions { get; set; } = [];
    public bool HasSleepStudy { get; set; }
    public bool CurrentAc { get; set; } = true;
    public int CurrentCharge { get; set; }
}

public sealed class SystemInfo
{
    public string ComputerName { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Product { get; set; } = "";
    public string Bios { get; set; } = "";
    public string BiosDate { get; set; } = "";
    public string OsBuild { get; set; } = "";
    public string Platform { get; set; } = "Mobile";
    public string StandbyType { get; set; } = "N/A";
}

public sealed class BatteryInfo
{
    public string Id { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Serial { get; set; } = "";
    public string Chemistry { get; set; } = "";
    public int DesignCap { get; set; }
    public int FullChargeCap { get; set; }
    public int CycleCount { get; set; }
}

public sealed class CapacityEntry
{
    public string Date { get; set; } = "";
    public int FullCharge { get; set; }
    public int Design { get; set; }
}

public sealed class UsageEntry
{
    public string Timestamp { get; set; } = "";
    public bool AcOnline { get; set; }
    public int ChargeCapacity { get; set; }
    public int FullChargeCapacity { get; set; }
    public int Discharge { get; set; }
}

public sealed class UsageHistoryEntry
{
    public string Date { get; set; } = "";
    public int AcMinutes { get; set; }
    public int BatteryMinutes { get; set; }
}

public sealed class RuntimeEstimates
{
    public int ActiveMinutes { get; set; }
    public int StandbyMinutes { get; set; }
    public int DesignActiveMinutes { get; set; }
    public int DesignStandbyMinutes { get; set; }
}

public sealed class SleepSession
{
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string Type { get; set; } = "";
    public int DurationMin { get; set; }
    public double StartBattery { get; set; } = -1;
    public double EndBattery { get; set; } = -1;
    public double DrainPercent { get; set; } = -1;
    public List<Offender> Offenders { get; set; } = [];
}

public sealed class Offender
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
}
