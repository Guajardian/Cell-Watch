using System.Text.Json;
using System.Text.Json.Serialization;
using CellWatch.Models;

namespace CellWatch;

/// <summary>
/// Generates the CELL//WATCH HTML dashboard from diagnostic data.
/// </summary>
public static class ReportGenerator
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
    };

    /// <summary>
    /// Generate the full HTML report and write it to the given path.
    /// </summary>
    public static void Generate(DiagnosticData data, string outputPath)
    {
        File.WriteAllText(outputPath, GenerateHtml(data), System.Text.Encoding.UTF8);
    }

    /// <summary>
    /// Generate the full HTML report and return it as a string (for WebView2).
    /// </summary>
    public static string GenerateHtml(DiagnosticData data)
    {
        var json = JsonSerializer.Serialize(data, JsonOpts);
        return HtmlTemplate.Replace("__CELLWATCH_DATA__", json);
    }

    // ═══════════════════════════════════════════════════════════════
    // Inline HTML Template (identical to the PowerShell version)
    // ═══════════════════════════════════════════════════════════════
    private const string HtmlTemplate = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>CELL//WATCH — Battery Intelligence System</title>
<style>
  @import url('https://fonts.googleapis.com/css2?family=Share+Tech+Mono&family=Orbitron:wght@400;600;900&family=Exo+2:wght@300;400;600&display=swap');

  :root {
    --bg:        #080b10;
    --bg2:       #0c1018;
    --panel:     #0e1520;
    --border:    #1a2a3a;
    --accent:    #00e5ff;
    --accent2:   #ff6b35;
    --accent3:   #39ff14;
    --warn:      #ffcc00;
    --danger:    #ff2244;
    --dim:       #2a3a4a;
    --text:      #c8d8e8;
    --text-dim:  #4a6a7a;
    --glow:      0 0 12px rgba(0,229,255,0.4);
    --glow2:     0 0 12px rgba(255,107,53,0.4);
    --glow3:     0 0 12px rgba(57,255,20,0.4);
  }

  * { margin: 0; padding: 0; box-sizing: border-box; }

  body {
    background: var(--bg);
    color: var(--text);
    font-family: 'Exo 2', sans-serif;
    font-weight: 300;
    min-height: 100vh;
    overflow-x: hidden;
    background-image:
      radial-gradient(ellipse 80% 40% at 50% -10%, rgba(0,229,255,0.06) 0%, transparent 60%),
      linear-gradient(180deg, #080b10 0%, #06090d 100%);
  }

  body::before {
    content: '';
    position: fixed;
    inset: 0;
    background: repeating-linear-gradient(0deg, transparent, transparent 2px, rgba(0,0,0,0.08) 2px, rgba(0,0,0,0.08) 4px);
    pointer-events: none;
    z-index: 1000;
  }

  .container { max-width: 1100px; margin: 0 auto; padding: 24px 20px; }

  /* HEADER */
  .header {
    display: flex; align-items: flex-start; justify-content: space-between;
    margin-bottom: 32px; padding-bottom: 20px; border-bottom: 1px solid var(--border);
    animation: fadeDown 0.6s ease both;
  }
  .logo { font-family: 'Orbitron', monospace; font-weight: 900; font-size: 28px; color: var(--accent); letter-spacing: 4px; text-shadow: var(--glow); line-height: 1; }
  .logo span { color: var(--accent2); }
  .logo-sub { font-family: 'Share Tech Mono', monospace; font-size: 10px; color: var(--text-dim); letter-spacing: 3px; margin-top: 4px; }
  .header-meta { text-align: right; font-family: 'Share Tech Mono', monospace; font-size: 11px; color: var(--text-dim); line-height: 1.8; }
  .header-meta .device-name { color: var(--text); font-size: 13px; margin-bottom: 2px; }
  .status-pill { display: inline-block; padding: 2px 8px; border: 1px solid var(--accent3); color: var(--accent3); font-size: 9px; letter-spacing: 2px; text-shadow: var(--glow3); border-radius: 2px; }
  .status-pill.battery-mode { border-color: var(--accent2); color: var(--accent2); text-shadow: var(--glow2); }

  /* ALERT BANNER */
  .alert-banner {
    background: linear-gradient(135deg, rgba(255,34,68,0.08), rgba(255,204,0,0.05));
    border: 1px solid rgba(255,204,0,0.3); border-left: 3px solid var(--warn);
    padding: 12px 16px; margin-bottom: 24px; display: none; align-items: flex-start; gap: 12px;
    font-family: 'Share Tech Mono', monospace; font-size: 12px; color: var(--warn);
    animation: fadeDown 0.6s 0.1s ease both;
  }
  .alert-banner.critical { border-left-color: var(--danger); border-color: rgba(255,34,68,0.3); }
  .alert-icon { font-size: 16px; flex-shrink: 0; margin-top: 2px; }
  .alert-text strong { display: block; font-size: 13px; margin-bottom: 2px; }
  .alert-text span { color: var(--text-dim); font-size: 11px; }

  /* GRIDS */
  .grid-top { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 16px; margin-bottom: 16px; }
  .grid-mid { display: grid; grid-template-columns: 2fr 1fr; gap: 16px; margin-bottom: 16px; }
  .grid-bot { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin-bottom: 16px; }

  /* PANEL */
  .panel {
    background: var(--panel); border: 1px solid var(--border); padding: 18px; position: relative; overflow: hidden;
    animation: fadeIn 0.5s ease both;
  }
  .panel::before { content: ''; position: absolute; top: 0; left: 0; right: 0; height: 1px; background: linear-gradient(90deg, transparent, var(--accent), transparent); opacity: 0.4; }
  .panel.accent2::before { background: linear-gradient(90deg, transparent, var(--accent2), transparent); }
  .panel.accent3::before { background: linear-gradient(90deg, transparent, var(--accent3), transparent); }
  .panel.warn::before    { background: linear-gradient(90deg, transparent, var(--warn), transparent); }
  .panel.danger::before  { background: linear-gradient(90deg, transparent, var(--danger), transparent); }
  .panel::after { content: ''; position: absolute; bottom: 0; right: 0; width: 8px; height: 8px; border-right: 1px solid var(--accent); border-bottom: 1px solid var(--accent); opacity: 0.3; }
  .corner-tl { position: absolute; top: 0; left: 0; width: 8px; height: 8px; border-left: 1px solid var(--accent); border-top: 1px solid var(--accent); opacity: 0.3; }

  .panel:nth-child(1) { animation-delay: 0.1s; }
  .panel:nth-child(2) { animation-delay: 0.15s; }
  .panel:nth-child(3) { animation-delay: 0.2s; }

  .panel-label {
    font-family: 'Share Tech Mono', monospace; font-size: 9px; letter-spacing: 3px;
    color: var(--text-dim); text-transform: uppercase; margin-bottom: 12px;
    display: flex; align-items: center; gap: 8px;
  }
  .panel-label::after { content: ''; flex: 1; height: 1px; background: var(--border); }

  /* BIG STAT */
  .big-stat { font-family: 'Orbitron', monospace; font-weight: 600; font-size: 42px; line-height: 1; color: var(--accent); text-shadow: var(--glow); }
  .big-stat.orange { color: var(--accent2); text-shadow: var(--glow2); }
  .big-stat.green  { color: var(--accent3); text-shadow: var(--glow3); }
  .big-stat.warn   { color: var(--warn); }
  .big-stat.danger { color: var(--danger); }
  .big-stat-unit { font-family: 'Share Tech Mono', monospace; font-size: 12px; color: var(--text-dim); margin-top: 4px; }
  .big-stat-sub { font-family: 'Share Tech Mono', monospace; font-size: 11px; color: var(--text-dim); margin-top: 8px; }

  /* HEALTH BAR */
  .health-section { margin-top: 4px; }
  .health-numbers { display: flex; justify-content: space-between; font-family: 'Share Tech Mono', monospace; font-size: 10px; color: var(--text-dim); margin-bottom: 6px; }
  .health-bar-track { height: 8px; background: rgba(255,255,255,0.05); border: 1px solid var(--border); position: relative; overflow: hidden; }
  .health-bar-fill { height: 100%; background: linear-gradient(90deg, var(--accent2), var(--warn)); box-shadow: 0 0 8px rgba(255,204,0,0.5); position: relative; transition: width 1.2s cubic-bezier(0.4,0,0.2,1); }
  .health-bar-fill.good { background: linear-gradient(90deg, var(--accent3), var(--accent)); box-shadow: 0 0 8px rgba(57,255,20,0.5); }
  .health-bar-fill.danger { background: linear-gradient(90deg, var(--danger), var(--accent2)); box-shadow: 0 0 8px rgba(255,34,68,0.5); }
  .health-bar-fill::after { content: ''; position: absolute; right: 0; top: 0; bottom: 0; width: 2px; background: white; opacity: 0.6; }
  .health-segments { display: flex; gap: 3px; margin-top: 8px; }
  .seg { flex: 1; height: 3px; background: var(--dim); }
  .seg.filled { background: var(--accent); box-shadow: 0 0 4px rgba(0,229,255,0.5); }
  .seg.filled.orange { background: var(--accent2); box-shadow: 0 0 4px rgba(255,107,53,0.5); }
  .seg.filled.warn { background: var(--warn); }
  .seg.filled.danger { background: var(--danger); }

  /* CAPACITY TABLE */
  .cap-table { width: 100%; border-collapse: collapse; }
  .cap-table tr { border-bottom: 1px solid rgba(26,42,58,0.5); }
  .cap-table tr:last-child { border-bottom: none; }
  .cap-table td { padding: 7px 0; font-family: 'Share Tech Mono', monospace; font-size: 11px; vertical-align: middle; }
  .cap-table td:first-child { color: var(--text-dim); width: 110px; }
  .cap-table td:nth-child(2) { color: var(--text); }
  .cap-table td:last-child { text-align: right; width: 60px; }
  .cap-trend { font-size: 10px; padding: 1px 4px; border-radius: 1px; }
  .cap-trend.up { color: var(--accent3); }
  .cap-trend.down { color: var(--accent2); }
  .cap-trend.down2 { color: var(--danger); }

  /* CHART */
  .chart-wrap { position: relative; height: 100px; margin-bottom: 12px; }
  .chart-svg { width: 100%; height: 100%; }

  /* EVENTS */
  .event-list { display: flex; flex-direction: column; gap: 8px; }
  .event-item { display: flex; align-items: flex-start; gap: 10px; padding: 8px 10px; background: rgba(255,255,255,0.02); border-left: 2px solid var(--border); font-size: 12px; }
  .event-item.warn-event { border-left-color: var(--warn); background: rgba(255,204,0,0.03); }
  .event-item.ok-event { border-left-color: var(--accent3); }
  .event-item.info-event { border-left-color: var(--accent); }
  .event-item.danger-event { border-left-color: var(--danger); background: rgba(255,34,68,0.03); }
  .event-dot { width: 6px; height: 6px; border-radius: 50%; margin-top: 3px; flex-shrink: 0; }
  .warn-event .event-dot { background: var(--warn); box-shadow: 0 0 4px var(--warn); }
  .ok-event .event-dot { background: var(--accent3); box-shadow: 0 0 4px var(--accent3); }
  .info-event .event-dot { background: var(--accent); box-shadow: 0 0 4px var(--accent); }
  .danger-event .event-dot { background: var(--danger); box-shadow: 0 0 4px var(--danger); }
  .event-title { font-family: 'Share Tech Mono', monospace; font-size: 11px; color: var(--text); margin-bottom: 2px; }
  .event-desc { color: var(--text-dim); font-size: 11px; line-height: 1.4; }
  .event-time { margin-left: auto; font-family: 'Share Tech Mono', monospace; font-size: 10px; color: var(--text-dim); flex-shrink: 0; white-space: nowrap; }

  /* RECOMMENDATIONS */
  .tip-grid { display: flex; flex-direction: column; gap: 10px; }
  .tip-item { display: flex; gap: 12px; align-items: flex-start; padding: 10px 12px; background: rgba(0,229,255,0.03); border: 1px solid rgba(0,229,255,0.08); cursor: default; transition: border-color 0.2s, background 0.2s; }
  .tip-item:hover { border-color: rgba(0,229,255,0.2); background: rgba(0,229,255,0.06); }
  .tip-item.tip-warn { background: rgba(255,204,0,0.03); border-color: rgba(255,204,0,0.08); }
  .tip-item.tip-warn:hover { border-color: rgba(255,204,0,0.2); background: rgba(255,204,0,0.06); }
  .tip-item.tip-danger { background: rgba(255,34,68,0.03); border-color: rgba(255,34,68,0.08); }
  .tip-item.tip-danger:hover { border-color: rgba(255,34,68,0.2); background: rgba(255,34,68,0.06); }
  .tip-num { font-family: 'Orbitron', monospace; font-size: 20px; font-weight: 900; color: var(--accent); opacity: 0.3; line-height: 1; flex-shrink: 0; width: 28px; }
  .tip-warn .tip-num { color: var(--warn); }
  .tip-danger .tip-num { color: var(--danger); }
  .tip-title { font-family: 'Share Tech Mono', monospace; font-size: 12px; color: var(--text); margin-bottom: 3px; letter-spacing: 1px; }
  .tip-desc { font-size: 12px; color: var(--text-dim); line-height: 1.5; }

  /* USAGE PATTERN */
  .usage-days { display: flex; gap: 4px; margin-top: 4px; }
  .day-col { flex: 1; display: flex; flex-direction: column; gap: 2px; align-items: center; }
  .day-label { font-family: 'Share Tech Mono', monospace; font-size: 8px; color: var(--text-dim); margin-bottom: 3px; }
  .day-bar-wrap { width: 100%; height: 60px; display: flex; align-items: flex-end; }
  .day-bar { width: 100%; background: rgba(0,229,255,0.15); border: 1px solid rgba(0,229,255,0.2); border-bottom: none; transition: background 0.2s; }
  .day-bar:hover { background: rgba(0,229,255,0.25); }
  .day-bar.battery-day { background: rgba(255,107,53,0.2); border-color: rgba(255,107,53,0.3); }
  .day-bar.battery-day:hover { background: rgba(255,107,53,0.35); }
  .day-pct { font-family: 'Share Tech Mono', monospace; font-size: 8px; color: var(--text-dim); margin-top: 3px; }

  /* SPECS */
  .spec-list { display: flex; flex-direction: column; gap: 6px; }
  .spec-row { display: flex; justify-content: space-between; align-items: center; padding: 4px 0; border-bottom: 1px solid rgba(26,42,58,0.4); font-family: 'Share Tech Mono', monospace; font-size: 11px; }
  .spec-row:last-child { border-bottom: none; }
  .spec-key { color: var(--text-dim); }
  .spec-val { color: var(--text); }
  .spec-val.accent { color: var(--accent); }
  .spec-val.orange { color: var(--accent2); }
  .spec-val.green { color: var(--accent3); }

  /* FOOTER */
  .footer { margin-top: 24px; padding-top: 16px; border-top: 1px solid var(--border); display: flex; justify-content: space-between; align-items: center; font-family: 'Share Tech Mono', monospace; font-size: 10px; color: var(--text-dim); animation: fadeUp 0.6s 0.4s ease both; }
  .footer-cmd { color: var(--accent); opacity: 0.5; }

  /* NO DATA */
  .no-data { font-family: 'Share Tech Mono', monospace; font-size: 12px; color: var(--text-dim); text-align: center; padding: 24px; }

  /* ANIMATIONS */
  @keyframes fadeDown { from { opacity: 0; transform: translateY(-10px); } to { opacity: 1; transform: translateY(0); } }
  @keyframes fadeUp { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: translateY(0); } }
  @keyframes fadeIn { from { opacity: 0; } to { opacity: 1; } }
  @keyframes pulse { 0%, 100% { opacity: 1; } 50% { opacity: 0.4; } }
  @keyframes scanline { 0% { transform: translateY(-100%); } 100% { transform: translateY(100vh); } }
  .blink { animation: pulse 2s infinite; }
  .scanline-sweep { position: fixed; left: 0; right: 0; height: 120px; background: linear-gradient(180deg, transparent, rgba(0,229,255,0.015), transparent); pointer-events: none; z-index: 999; animation: scanline 6s linear infinite; }

  @media (max-width: 900px) {
    .grid-top, .grid-mid, .grid-bot { grid-template-columns: 1fr; }
    .header { flex-direction: column; gap: 12px; }
    .header-meta { text-align: left; }
  }
</style>
</head>
<body>
<div class="scanline-sweep"></div>

<div class="container">

  <!-- HEADER -->
  <div class="header">
    <div class="logo-block">
      <div class="logo">CELL<span>//</span>WATCH</div>
      <div class="logo-sub">BATTERY INTELLIGENCE SYSTEM v2.0</div>
    </div>
    <div class="header-meta">
      <div class="device-name" id="deviceName">—</div>
      <div id="headerInfo">—</div>
      <div id="headerReport">—</div>
      <br>
      <span class="status-pill blink" id="statusPill">● —</span>
    </div>
  </div>

  <!-- ALERT BANNER (hidden by default) -->
  <div class="alert-banner" id="alertBanner">
    <div class="alert-icon">⚠</div>
    <div class="alert-text" id="alertText"></div>
  </div>

  <!-- TOP ROW -->
  <div class="grid-top">
    <!-- Health -->
    <div class="panel warn" id="healthPanel">
      <div class="corner-tl"></div>
      <div class="panel-label">Battery Health</div>
      <div class="big-stat warn" id="healthPct">—</div>
      <div class="big-stat-unit">CAPACITY RETAINED</div>
      <div class="health-section" style="margin-top:14px">
        <div class="health-numbers">
          <span>WORN</span>
          <span id="healthCapLabel">— / — mWh</span>
          <span>NEW</span>
        </div>
        <div class="health-bar-track">
          <div class="health-bar-fill" id="healthBarFill" style="width:0%"></div>
        </div>
        <div class="health-segments" id="healthSegments"></div>
      </div>
      <div class="big-stat-sub" style="margin-top:10px" id="healthDesignLabel">—</div>
    </div>

    <!-- Active Runtime -->
    <div class="panel accent3">
      <div class="corner-tl"></div>
      <div class="panel-label">Est. Active Runtime</div>
      <div class="big-stat green" id="activeRuntime">—</div>
      <div class="big-stat-unit">AT FULL CHARGE (OBSERVED)</div>
      <div class="big-stat-sub" style="margin-top:12px">AT DESIGN CAPACITY</div>
      <div style="font-family:'Orbitron',monospace; font-size:18px; color:var(--text-dim); margin-top:4px;" id="designActiveRuntime">—</div>
      <div class="big-stat-sub" style="margin-top:12px; color: var(--text-dim)" id="lostTimeLabel"></div>
    </div>

    <!-- Standby Runtime -->
    <div class="panel">
      <div class="corner-tl"></div>
      <div class="panel-label">Est. Standby Runtime</div>
      <div class="big-stat" id="standbyRuntime">—</div>
      <div class="big-stat-unit">AT FULL CHARGE (OBSERVED)</div>
      <div class="big-stat-sub" style="margin-top:12px" id="standbySubLabel"></div>
      <div style="font-family:'Orbitron',monospace; font-size:18px; color:var(--text-dim); margin-top:4px;" id="standbySubValue"></div>
    </div>
  </div>

  <!-- MID ROW -->
  <div class="grid-mid">
    <!-- Capacity History Chart -->
    <div class="panel">
      <div class="corner-tl"></div>
      <div class="panel-label" id="chartLabel">Capacity History</div>
      <div class="chart-wrap" id="chartWrap">
        <svg class="chart-svg" id="chartSvg" viewBox="0 0 500 100" preserveAspectRatio="none"></svg>
      </div>
      <table class="cap-table" id="capTable">
        <tbody id="capTableBody"></tbody>
      </table>
    </div>

    <!-- Usage Pattern -->
    <div class="panel accent2">
      <div class="corner-tl"></div>
      <div class="panel-label">Power Source — Last 14 Days</div>
      <div class="usage-days" id="usageDays"></div>
      <div style="margin-top:12px; display:flex; gap:16px; font-family:'Share Tech Mono',monospace; font-size:10px; color:var(--text-dim)">
        <span><span style="color:var(--accent)">■</span> AC Power</span>
        <span><span style="color:var(--accent2)">■</span> Battery</span>
      </div>
      <div style="margin-top:14px; font-family:'Share Tech Mono',monospace; font-size:11px; color:var(--text-dim); line-height:1.7" id="usageSummary"></div>
    </div>
  </div>

  <!-- BOTTOM ROW -->
  <div class="grid-bot">
    <!-- Events -->
    <div class="panel danger">
      <div class="corner-tl"></div>
      <div class="panel-label">Recent Events Log</div>
      <div class="event-list" id="eventList"></div>
    </div>

    <!-- Recommendations -->
    <div class="panel">
      <div class="corner-tl"></div>
      <div class="panel-label">Intel &amp; Recommendations</div>
      <div class="tip-grid" id="tipGrid"></div>
    </div>
  </div>

  <!-- SPECS ROW -->
  <div class="panel" style="margin-bottom:16px">
    <div class="corner-tl"></div>
    <div class="panel-label">Hardware Profile</div>
    <div style="display:grid; grid-template-columns: repeat(4, 1fr); gap: 0 24px;" id="specsGrid"></div>
  </div>

  <!-- FOOTER -->
  <div class="footer">
    <span class="footer-cmd">C:\&gt; CellWatch.exe</span>
    <span id="footerMeta">CELL//WATCH v2.0</span>
  </div>

</div>

<script>
// ═══════════════════════════════════════════════════════════════
// EMBEDDED DIAGNOSTIC DATA (injected by C#)
// ═══════════════════════════════════════════════════════════════
const D = __CELLWATCH_DATA__;

// ═══════════════════════════════════════════════════════════════
// UTILITY FUNCTIONS
// ═══════════════════════════════════════════════════════════════
const fmt = n => n != null ? n.toLocaleString() : '—';
const pct = (a, b) => b > 0 ? ((a / b) * 100) : 0;

function minsToStr(mins) {
  if (!mins || mins <= 0) return '—';
  const h = Math.floor(mins / 60);
  const m = Math.round(mins % 60);
  return h > 0 ? `${h}<span style="font-size:0.55em">h</span> ${m}<span style="font-size:0.55em">m</span>` : `${m}<span style="font-size:0.55em">m</span>`;
}

function minsToStrPlain(mins) {
  if (!mins || mins <= 0) return '—';
  const h = Math.floor(mins / 60);
  const m = Math.round(mins % 60);
  return h > 0 ? `${h}h ${m}m` : `${m}m`;
}

function shortDate(dateStr) {
  if (!dateStr) return '—';
  try {
    const d = new Date(dateStr);
    const months = ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'];
    return `${months[d.getMonth()]} ${d.getDate()}`;
  } catch { return dateStr.substring(0, 10); }
}

function dateLabel(dateStr) {
  if (!dateStr) return '—';
  try {
    const d = new Date(dateStr);
    return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: '2-digit' });
  } catch { return dateStr; }
}

// ═══════════════════════════════════════════════════════════════
// CORE METRICS
// ═══════════════════════════════════════════════════════════════
const bat = D.battery || {};
const sys = D.system || {};
const designCap = bat.designCap || 0;
const fullChargeCap = bat.fullChargeCap || 0;
const healthPct = designCap > 0 ? Math.round(pct(fullChargeCap, designCap) * 10) / 10 : 0;
const lostCap = designCap - fullChargeCap;
const cycleCount = bat.cycleCount || 0;

const rt = D.runtime || {};
const activeMin = rt.activeMinutes || 0;
const standbyMin = rt.standbyMinutes || 0;
const designActiveMin = rt.designActiveMinutes || 0;
const designStandbyMin = rt.designStandbyMinutes || 0;

// ═══════════════════════════════════════════════════════════════
// HEADER
// ═══════════════════════════════════════════════════════════════
document.getElementById('deviceName').textContent = sys.product || sys.computerName || 'Unknown Device';
document.getElementById('headerInfo').textContent = `${sys.computerName || ''} | BIOS ${sys.bios || 'N/A'}`;
document.getElementById('headerReport').textContent = `REPORT: ${D.reportDate || '—'}`;

const statusPill = document.getElementById('statusPill');
if (D.currentAc) {
  statusPill.textContent = `● AC CONNECTED${D.currentCharge ? ' — ' + D.currentCharge + '%' : ''}`;
} else {
  statusPill.textContent = `● ON BATTERY${D.currentCharge ? ' — ' + D.currentCharge + '%' : ''}`;
  statusPill.classList.add('battery-mode');
}

// ═══════════════════════════════════════════════════════════════
// HEALTH CARD
// ═══════════════════════════════════════════════════════════════
const healthEl = document.getElementById('healthPct');
healthEl.innerHTML = `${healthPct}<span style="font-size:20px">%</span>`;

const healthPanel = document.getElementById('healthPanel');
if (healthPct >= 80) {
  healthEl.className = 'big-stat green';
  healthPanel.className = 'panel accent3';
} else if (healthPct >= 60) {
  healthEl.className = 'big-stat warn';
  healthPanel.className = 'panel warn';
} else if (healthPct >= 40) {
  healthEl.className = 'big-stat orange';
  healthPanel.className = 'panel accent2';
} else {
  healthEl.className = 'big-stat danger';
  healthPanel.className = 'panel danger';
}

document.getElementById('healthCapLabel').textContent = `${fmt(fullChargeCap)} / ${fmt(designCap)} mWh`;
document.getElementById('healthDesignLabel').textContent = `DESIGN: ${fmt(designCap)} mWh  |  LOST: ${fmt(lostCap)} mWh`;

const healthFill = document.getElementById('healthBarFill');
healthFill.className = 'health-bar-fill' + (healthPct >= 80 ? ' good' : healthPct < 50 ? ' danger' : '');
setTimeout(() => { healthFill.style.width = healthPct + '%'; }, 300);

const segContainer = document.getElementById('healthSegments');
const filledSegs = Math.round(healthPct / 5);
for (let i = 0; i < 20; i++) {
  const seg = document.createElement('div');
  seg.className = 'seg';
  if (i < filledSegs) {
    if (i >= 16) seg.className = 'seg filled warn';
    else if (i >= 13) seg.className = 'seg filled orange';
    else seg.className = 'seg filled';
  }
  segContainer.appendChild(seg);
}

// ═══════════════════════════════════════════════════════════════
// RUNTIME CARDS
// ═══════════════════════════════════════════════════════════════
document.getElementById('activeRuntime').innerHTML = activeMin > 0 ? minsToStr(activeMin) : '—';
document.getElementById('designActiveRuntime').innerHTML = designActiveMin > 0 ? minsToStr(designActiveMin) : '—';

if (activeMin > 0 && designActiveMin > activeMin) {
  const lostMin = designActiveMin - activeMin;
  document.getElementById('lostTimeLabel').textContent = `Lost ~${minsToStrPlain(lostMin).replace(/<[^>]*>/g, '')} from degradation`;
} else if (activeMin > 0) {
  document.getElementById('lostTimeLabel').textContent = '';
}

document.getElementById('standbyRuntime').innerHTML = standbyMin > 0 ? minsToStr(standbyMin) : '—';

const sleepSessions = D.sleepSessions || [];
const anomalousSessions = sleepSessions.filter(s => {
  if (s.drainPercent > 0 && s.durationMin > 0) {
    const drainPerHour = s.drainPercent / (s.durationMin / 60);
    return drainPerHour > 5;
  }
  return false;
});

const standbySubLabel = document.getElementById('standbySubLabel');
const standbySubValue = document.getElementById('standbySubValue');
if (anomalousSessions.length > 0) {
  const worst = anomalousSessions.reduce((a, b) => (a.drainPercent || 0) > (b.drainPercent || 0) ? a : b);
  standbySubLabel.textContent = `ANOMALY DETECTED (${shortDate(worst.startTime)})`;
  standbySubValue.innerHTML = `${Math.round(worst.drainPercent)}% drain in ${minsToStrPlain(worst.durationMin)}`;
  standbySubValue.style.color = 'var(--danger)';
  standbySubValue.style.textShadow = '0 0 8px rgba(255,34,68,0.5)';
} else if (designStandbyMin > standbyMin && standbyMin > 0) {
  standbySubLabel.textContent = 'AT DESIGN CAPACITY';
  standbySubValue.innerHTML = minsToStr(designStandbyMin);
}

// ═══════════════════════════════════════════════════════════════
// CAPACITY HISTORY CHART
// ═══════════════════════════════════════════════════════════════
const capHistory = (D.capacityHistory || []).filter(c => c.fullCharge > 0);
const chartSvg = document.getElementById('chartSvg');

if (capHistory.length > 1) {
  const firstDate = capHistory[0].date;
  document.getElementById('chartLabel').textContent = `Capacity History — ${dateLabel(firstDate)} → Present`;

  const svgW = 500, svgH = 100;
  const maxCap = designCap > 0 ? designCap : Math.max(...capHistory.map(c => c.fullCharge)) * 1.1;
  const minCap = Math.min(...capHistory.map(c => c.fullCharge)) * 0.85;
  const range = maxCap - minCap;

  for (let y of [25, 50, 75]) {
    const line = document.createElementNS('http://www.w3.org/2000/svg', 'line');
    Object.entries({ x1: 0, y1: y, x2: svgW, y2: y, stroke: 'rgba(255,255,255,0.04)', 'stroke-width': 1 }).forEach(([k, v]) => line.setAttribute(k, v));
    chartSvg.appendChild(line);
  }

  if (designCap > 0) {
    const designY = Math.round((1 - (designCap - minCap) / range) * (svgH - 10) + 5);
    const refLine = document.createElementNS('http://www.w3.org/2000/svg', 'line');
    Object.entries({ x1: 0, y1: designY, x2: svgW, y2: designY, stroke: 'rgba(57,255,20,0.2)', 'stroke-width': 1, 'stroke-dasharray': '4,4' }).forEach(([k, v]) => refLine.setAttribute(k, v));
    chartSvg.appendChild(refLine);
    const refText = document.createElementNS('http://www.w3.org/2000/svg', 'text');
    refText.setAttribute('x', 5); refText.setAttribute('y', Math.max(designY - 2, 12));
    refText.setAttribute('fill', 'rgba(57,255,20,0.4)'); refText.setAttribute('font-family', 'Share Tech Mono');
    refText.setAttribute('font-size', '8'); refText.textContent = `DESIGN ${fmt(designCap)}`;
    chartSvg.appendChild(refText);
  }

  const points = capHistory.map((c, i) => {
    const x = Math.round(i / Math.max(1, capHistory.length - 1) * svgW);
    const y = Math.round((1 - (c.fullCharge - minCap) / range) * (svgH - 10) + 5);
    return { x, y, cap: c.fullCharge };
  });
  const pointsStr = points.map(p => `${p.x},${p.y}`).join(' ');

  const defs = document.createElementNS('http://www.w3.org/2000/svg', 'defs');
  const grad = document.createElementNS('http://www.w3.org/2000/svg', 'linearGradient');
  grad.setAttribute('id', 'cg'); grad.setAttribute('x1', '0'); grad.setAttribute('y1', '0');
  grad.setAttribute('x2', '0'); grad.setAttribute('y2', '1');
  const s1 = document.createElementNS('http://www.w3.org/2000/svg', 'stop');
  s1.setAttribute('offset', '0%'); s1.setAttribute('stop-color', 'rgba(0,229,255,0.3)');
  const s2 = document.createElementNS('http://www.w3.org/2000/svg', 'stop');
  s2.setAttribute('offset', '100%'); s2.setAttribute('stop-color', 'rgba(0,229,255,0)');
  grad.appendChild(s1); grad.appendChild(s2); defs.appendChild(grad); chartSvg.appendChild(defs);
  const polygon = document.createElementNS('http://www.w3.org/2000/svg', 'polygon');
  polygon.setAttribute('points', `${pointsStr} ${svgW},${svgH} 0,${svgH}`);
  polygon.setAttribute('fill', 'url(#cg)');
  chartSvg.appendChild(polygon);

  const polyline = document.createElementNS('http://www.w3.org/2000/svg', 'polyline');
  polyline.setAttribute('points', pointsStr);
  polyline.setAttribute('fill', 'none'); polyline.setAttribute('stroke', 'var(--accent)');
  polyline.setAttribute('stroke-width', '1.5');
  chartSvg.appendChild(polyline);

  const last = points[points.length - 1];
  const dot = document.createElementNS('http://www.w3.org/2000/svg', 'circle');
  dot.setAttribute('cx', last.x); dot.setAttribute('cy', last.y); dot.setAttribute('r', 3);
  dot.setAttribute('fill', 'var(--accent2)'); dot.setAttribute('style', 'filter:drop-shadow(0 0 4px var(--accent2))');
  chartSvg.appendChild(dot);
  const dotLabel = document.createElementNS('http://www.w3.org/2000/svg', 'text');
  dotLabel.setAttribute('x', last.x - 35); dotLabel.setAttribute('y', last.y + 14);
  dotLabel.setAttribute('fill', 'var(--accent2)'); dotLabel.setAttribute('font-family', 'Share Tech Mono');
  dotLabel.setAttribute('font-size', '8'); dotLabel.textContent = fmt(last.cap);
  chartSvg.appendChild(dotLabel);

  const tableBody = document.getElementById('capTableBody');
  const step = Math.max(1, Math.floor(capHistory.length / 5));
  const entries = [];
  for (let i = 0; i < capHistory.length; i += step) entries.push(capHistory[i]);
  if (entries[entries.length - 1] !== capHistory[capHistory.length - 1]) entries.push(capHistory[capHistory.length - 1]);

  let prevPct = null;
  entries.forEach((c, idx) => {
    const cpct = designCap > 0 ? Math.round(pct(c.fullCharge, designCap) * 10) / 10 : 0;
    let trendClass = '', trendSymbol = '';
    if (prevPct !== null) {
      const diff = cpct - prevPct;
      if (diff > 1) { trendClass = 'up'; trendSymbol = '▲ '; }
      else if (diff < -3) { trendClass = 'down2'; trendSymbol = '▼▼ '; }
      else if (diff < -0.5) { trendClass = 'down'; trendSymbol = '▼ '; }
    }
    prevPct = cpct;
    const isLast = idx === entries.length - 1;
    const label = isLast ? `${dateLabel(c.date)} NOW` : dateLabel(c.date);
    const row = document.createElement('tr');
    row.innerHTML = `<td>${label}</td><td>${fmt(c.fullCharge)} mWh</td><td><span class="cap-trend ${trendClass}">${trendSymbol}${cpct}%</span></td>`;
    tableBody.appendChild(row);
  });
} else {
  document.getElementById('chartWrap').innerHTML = '<div class="no-data">Insufficient capacity history data</div>';
}

// ═══════════════════════════════════════════════════════════════
// USAGE PATTERN
// ═══════════════════════════════════════════════════════════════
const usageDaysEl = document.getElementById('usageDays');
const recentUsage = D.recentUsage || [];

if (recentUsage.length > 0) {
  const dayMap = {};
  recentUsage.forEach(u => {
    if (!u.timestamp) return;
    const dayKey = u.timestamp.substring(0, 10);
    if (!dayMap[dayKey]) dayMap[dayKey] = { ac: 0, bat: 0, total: 0 };
    if (u.acOnline) dayMap[dayKey].ac++;
    else dayMap[dayKey].bat++;
    dayMap[dayKey].total++;
  });

  const days = Object.keys(dayMap).sort().slice(-14);
  let totalAc = 0, totalBat = 0, batteryDays = 0;

  days.forEach(d => {
    const info = dayMap[d];
    const isBatDay = info.bat > info.ac;
    const pctActive = Math.max(10, Math.min(100, Math.round((info.total / Math.max(...Object.values(dayMap).map(v => v.total))) * 100)));
    totalAc += info.ac;
    totalBat += info.bat;
    if (isBatDay) batteryDays++;

    const dayNum = d.substring(8, 10);
    const col = document.createElement('div');
    col.className = 'day-col';
    col.innerHTML = `
      <div class="day-label">${dayNum}</div>
      <div class="day-bar-wrap"><div class="day-bar${isBatDay ? ' battery-day' : ''}" style="height:${pctActive}%"></div></div>
      <div class="day-pct">${isBatDay ? 'BAT' : 'AC'}</div>`;
    usageDaysEl.appendChild(col);
  });

  const totalEntries = totalAc + totalBat;
  const acPct = totalEntries > 0 ? Math.round(totalAc / totalEntries * 100) : 0;
  const pattern = acPct > 70 ? 'Desk-primary user' : acPct > 40 ? 'Hybrid user' : 'Mobile-primary user';

  document.getElementById('usageSummary').innerHTML =
    `BATTERY DAYS: <span style="color:var(--accent2)">${batteryDays} of ${days.length}</span><br>` +
    `AC DOMINANCE: <span style="color:var(--accent)">${acPct}%</span> of usage time<br>` +
    `PATTERN: <span style="color:var(--text)">${pattern}</span>`;
} else {
  usageDaysEl.innerHTML = '<div class="no-data">No recent usage data</div>';
}

// ═══════════════════════════════════════════════════════════════
// EVENTS LOG
// ═══════════════════════════════════════════════════════════════
const eventList = document.getElementById('eventList');
const events = [];

if (recentUsage.length > 1) {
  let prevEntry = null;
  for (let i = recentUsage.length - 1; i >= Math.max(0, recentUsage.length - 50); i--) {
    const u = recentUsage[i];
    if (!prevEntry) { prevEntry = u; continue; }

    if (u.chargeCapacity > 0 && u.fullChargeCapacity > 0 &&
        u.chargeCapacity >= u.fullChargeCapacity * 0.98 && u.acOnline) {
      events.push({
        type: 'ok', title: 'FULL CHARGE COMPLETED',
        desc: `Charged to ~100% (${fmt(u.chargeCapacity)} mWh). Healthy charge cycle on AC.`,
        time: u.timestamp
      });
    }

    if (!u.acOnline && prevEntry && prevEntry.chargeCapacity > 0 && u.chargeCapacity > 0) {
      const drop = prevEntry.chargeCapacity - u.chargeCapacity;
      const dropPct = designCap > 0 ? (drop / designCap * 100) : 0;
      if (dropPct > 20) {
        events.push({
          type: 'warn', title: 'SIGNIFICANT DISCHARGE',
          desc: `${fmt(prevEntry.chargeCapacity)} → ${fmt(u.chargeCapacity)} mWh (${Math.round(dropPct)}% drop) during active battery use.`,
          time: u.timestamp
        });
      }
    }
    prevEntry = u;
  }
}

anomalousSessions.forEach(s => {
  const drainPerHour = s.durationMin > 0 ? Math.round(s.drainPercent / (s.durationMin / 60) * 10) / 10 : 0;
  events.push({
    type: 'warn', title: 'ANOMALOUS STANDBY DRAIN',
    desc: `${Math.round(s.startBattery)}% → ${Math.round(s.endBattery)}% during standby (~${drainPerHour}%/hr). Normal is <2%/hr. Check wake sources.`,
    time: s.startTime
  });
});

events.push({
  type: 'info', title: 'REPORT GENERATED',
  desc: `CellWatch.exe diagnostics executed. FCC: ${fmt(fullChargeCap)} mWh. ${D.currentAc ? 'On AC' : 'On Battery'} at ${D.currentCharge || '?'}%.`,
  time: new Date().toISOString()
});

events.sort((a, b) => new Date(b.time) - new Date(a.time));
events.slice(0, 6).forEach(ev => {
  const evClass = ev.type === 'warn' ? 'warn-event' : ev.type === 'ok' ? 'ok-event' : ev.type === 'danger' ? 'danger-event' : 'info-event';
  const d = new Date(ev.time);
  const months = ['JAN','FEB','MAR','APR','MAY','JUN','JUL','AUG','SEP','OCT','NOV','DEC'];
  const timeStr = `${months[d.getMonth()]} ${d.getDate()}<br>${String(d.getHours()).padStart(2,'0')}:${String(d.getMinutes()).padStart(2,'0')}`;
  const item = document.createElement('div');
  item.className = `event-item ${evClass}`;
  item.innerHTML = `
    <div class="event-dot"></div>
    <div class="event-body">
      <div class="event-title">${ev.title}</div>
      <div class="event-desc">${ev.desc}</div>
    </div>
    <div class="event-time">${timeStr}</div>`;
  eventList.appendChild(item);
});

if (events.length === 0) {
  eventList.innerHTML = '<div class="no-data">No notable events detected</div>';
}

// ═══════════════════════════════════════════════════════════════
// INTELLIGENT RECOMMENDATIONS
// ═══════════════════════════════════════════════════════════════
const tips = [];

if (healthPct < 40) {
  tips.push({ level: 'danger', title: 'CRITICAL: REPLACE BATTERY IMMEDIATELY',
    desc: `Battery health is at ${healthPct}% — severely degraded. You've lost ${fmt(lostCap)} mWh of capacity. System may shut down unexpectedly under load. Order a replacement part (${bat.id || bat.manufacturer || 'check manufacturer specs'}) immediately.` });
} else if (healthPct < 60) {
  tips.push({ level: 'danger', title: 'REPLACE BATTERY SOON',
    desc: `At ${healthPct}% health, your battery is significantly worn. Active runtime is substantially reduced. Plan replacement within 1-3 months.` });
} else if (healthPct < 80) {
  tips.push({ level: 'warn', title: 'PLAN BATTERY REPLACEMENT IN ~6-12 MO',
    desc: `At ${healthPct}% health, degradation is notable. You've lost ${fmt(lostCap)} mWh. ${bat.id ? `Look for ${bat.id} replacement parts.` : 'Check your laptop manufacturer for replacement options.'}` });
}

if (anomalousSessions.length > 0) {
  tips.push({ level: 'warn', title: 'INVESTIGATE STANDBY DRAIN',
    desc: `Detected ${anomalousSessions.length} anomalous sleep session(s) with excessive battery drain. Run "powercfg /sleepstudy" for details. Check Task Scheduler for wake timers and review background apps.` });
}

const totalAcEntries = recentUsage.filter(u => u.acOnline).length;
const acDominance = recentUsage.length > 0 ? totalAcEntries / recentUsage.length * 100 : 0;
if (acDominance > 70 && healthPct < 90) {
  const mfr = (sys.manufacturer || '').toLowerCase();
  let chargeApp = 'your laptop manufacturer\'s power management software';
  if (mfr.includes('hp')) chargeApp = 'HP Command Center or HP Battery Health Manager in BIOS';
  else if (mfr.includes('dell')) chargeApp = 'Dell Power Manager';
  else if (mfr.includes('lenovo')) chargeApp = 'Lenovo Vantage';
  else if (mfr.includes('asus')) chargeApp = 'MyASUS Battery Health Charging';
  else if (mfr.includes('acer')) chargeApp = 'Acer Care Center';

  tips.push({ level: 'warn', title: 'SET CHARGE LIMIT TO 80%',
    desc: `You're on AC power ${Math.round(acDominance)}% of the time. Capping charge at 80% via ${chargeApp} will significantly slow degradation. Full-charge storage accelerates capacity loss.` });
}

if (cycleCount > 500) {
  tips.push({ level: 'warn', title: 'HIGH CYCLE COUNT',
    desc: `Battery has completed ${cycleCount} charge cycles. Most Li-Ion batteries are rated for 300-500 cycles. Performance degradation is expected. Consider replacement planning.` });
} else if (cycleCount > 300) {
  tips.push({ level: 'info', title: 'CYCLE COUNT MONITORING',
    desc: `Battery has completed ${cycleCount} charge cycles. Approaching the typical 300-500 cycle rated lifespan. No immediate concern, but monitor health percentage over time.` });
}

if (capHistory.length > 3) {
  const caps = capHistory.map(c => c.fullCharge);
  const recent = caps.slice(-5);
  const maxRecent = Math.max(...recent);
  const minRecent = Math.min(...recent);
  const variance = designCap > 0 ? (maxRecent - minRecent) / designCap * 100 : 0;
  if (variance > 5) {
    tips.push({ level: 'info', title: 'RECALIBRATE BATTERY SENSOR',
      desc: `Capacity readings fluctuate by ~${fmt(maxRecent - minRecent)} mWh (${Math.round(variance)}%) between measurements. This may indicate sensor drift. Perform a full discharge to ~5% followed by a slow charge to 100% to recalibrate.` });
  }
}

if (capHistory.length > 3 && designCap > 0) {
  const n = capHistory.length;
  const lastFew = capHistory.slice(-Math.min(6, n));
  if (lastFew.length >= 2) {
    const firstCap = lastFew[0].fullCharge;
    const lastCap = lastFew[lastFew.length - 1].fullCharge;
    const weeksDiff = lastFew.length;
    const lossPerWeek = (firstCap - lastCap) / weeksDiff;
    if (lossPerWeek > 0 && healthPct > 40) {
      const mWhTo60 = fullChargeCap - designCap * 0.6;
      const weeksTo60 = mWhTo60 > 0 ? Math.round(mWhTo60 / lossPerWeek) : 0;
      const monthsTo60 = Math.round(weeksTo60 / 4.3);
      if (monthsTo60 > 0 && monthsTo60 < 36) {
        tips.push({ level: 'info', title: 'DEGRADATION TREND PROJECTION',
          desc: `At the current rate of ~${fmt(Math.round(lossPerWeek))} mWh/week loss, battery may reach 60% health in approximately ${monthsTo60} months. This is an estimate — actual degradation depends on usage patterns, temperature, and charging habits.` });
      }
    }
  }
}

if (healthPct >= 90) {
  tips.push({ level: 'info', title: 'BATTERY IN EXCELLENT CONDITION',
    desc: `At ${healthPct}% health, your battery is performing well. Continue good charging practices to maintain longevity. Avoid extreme temperatures and sustained 100% charge when possible.` });
} else if (healthPct >= 80 && tips.filter(t => t.level !== 'info').length === 0) {
  tips.push({ level: 'info', title: 'BATTERY IN GOOD CONDITION',
    desc: `At ${healthPct}% health, your battery is in acceptable condition. Normal degradation is expected over time. Monitor the trend in future reports.` });
}

if (tips.length < 3) {
  tips.push({ level: 'info', title: 'OPTIMIZE BATTERY LONGEVITY',
    desc: 'Keep battery between 20-80% when possible. Avoid exposing laptop to extreme heat (>35°C). Use balanced power plan for everyday tasks. Unplug peripherals when on battery to reduce drain.' });
}

const tipGrid = document.getElementById('tipGrid');
tips.forEach((tip, i) => {
  const cls = tip.level === 'danger' ? 'tip-danger' : tip.level === 'warn' ? 'tip-warn' : '';
  const el = document.createElement('div');
  el.className = `tip-item ${cls}`;
  el.innerHTML = `
    <div class="tip-num">${String(i + 1).padStart(2, '0')}</div>
    <div class="tip-content">
      <div class="tip-title">${tip.title}</div>
      <div class="tip-desc">${tip.desc}</div>
    </div>`;
  tipGrid.appendChild(el);
});

// ═══════════════════════════════════════════════════════════════
// ALERT BANNER
// ═══════════════════════════════════════════════════════════════
const alertBanner = document.getElementById('alertBanner');
const criticalTips = tips.filter(t => t.level === 'danger');

if (criticalTips.length > 0) {
  alertBanner.className = 'alert-banner critical';
  alertBanner.style.display = 'flex';
  document.getElementById('alertText').innerHTML = `<strong>${criticalTips[0].title}</strong><span>${criticalTips[0].desc}</span>`;
} else if (anomalousSessions.length > 0) {
  alertBanner.style.display = 'flex';
  const worst = anomalousSessions[0];
  document.getElementById('alertText').innerHTML =
    `<strong>ANOMALOUS STANDBY DRAIN DETECTED</strong>` +
    `<span>Battery drained excessively during sleep. ${Math.round(worst.drainPercent)}% lost in ${minsToStrPlain(worst.durationMin)}. Investigate background wake processes.</span>`;
} else if (healthPct < 70) {
  alertBanner.style.display = 'flex';
  document.getElementById('alertText').innerHTML =
    `<strong>BATTERY HEALTH BELOW 70%</strong>` +
    `<span>Current capacity: ${fmt(fullChargeCap)} of ${fmt(designCap)} mWh (${healthPct}%). Consider replacement planning.</span>`;
}

// ═══════════════════════════════════════════════════════════════
// HARDWARE SPECS
// ═══════════════════════════════════════════════════════════════
const specsGrid = document.getElementById('specsGrid');
const specCols = [
  [
    ['DEVICE', sys.product || '—'],
    ['HOST', sys.computerName || '—'],
    ['BIOS', sys.bios || '—', 'accent'],
  ],
  [
    ['BATTERY', bat.id || bat.manufacturer || '—'],
    ['MFG', bat.manufacturer || '—'],
    ['SERIAL', bat.serial || '—'],
  ],
  [
    ['CHEMISTRY', bat.chemistry === 'LiP' ? 'Li-Polymer' : bat.chemistry === 'Li-I' || bat.chemistry === 'LiI' ? 'Li-Ion' : bat.chemistry || '—'],
    ['DESIGN', `${fmt(designCap)} mWh`, 'green'],
    ['CURRENT MAX', `${fmt(fullChargeCap)} mWh`, 'orange'],
  ],
  [
    ['PLATFORM', sys.platform || '—'],
    ['STANDBY', sys.standbyType || 'N/A', 'accent'],
    ['CYCLES', cycleCount > 0 ? String(cycleCount) : 'N/A'],
  ],
];

specCols.forEach(col => {
  const list = document.createElement('div');
  list.className = 'spec-list';
  col.forEach(([key, val, cls]) => {
    const row = document.createElement('div');
    row.className = 'spec-row';
    row.innerHTML = `<span class="spec-key">${key}</span><span class="spec-val${cls ? ' ' + cls : ''}">${val}</span>`;
    list.appendChild(row);
  });
  specsGrid.appendChild(list);
});

// FOOTER
document.getElementById('footerMeta').textContent = `CELL//WATCH v2.0  |  DATA SOURCE: POWERCFG  |  ${D.reportDate || '—'}`;
</script>
</body>
</html>
""";
}
