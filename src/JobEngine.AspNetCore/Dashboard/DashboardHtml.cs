namespace JobEngine.AspNetCore.Dashboard;

internal static class DashboardHtml
{
    public static string GetHtml(string basePath)
    {
        var apiBase = basePath + "/api";
        return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Background Jobs</title>
  <style>
    *{box-sizing:border-box;margin:0;padding:0}
    body{font-family:system-ui,-apple-system,sans-serif;background:#0f1419;color:#f1f5f9;min-height:100vh;line-height:1.5}
    .container{max-width:1200px;margin:0 auto;padding:2rem}
    h1{font-size:1.75rem;margin-bottom:0.25rem}
    .subtitle{color:#94a3b8;font-size:0.9rem;margin-bottom:2rem}
    .stats{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:1rem;margin-bottom:2rem}
    .stat{border-radius:12px;padding:1.25rem;background:#1e293b;border:1px solid #334155;border-left:4px solid}
    .stat.queued{border-color:#f59e0b}
    .stat.processing{border-color:#06b6d4}
    .stat.completed{border-color:#10b981}
    .stat.failed{border-color:#ef4444}
    .stat-value{font-size:1.75rem;font-weight:700}
    .stat-label{font-size:0.8rem;color:#94a3b8}
    .nav{margin-bottom:1.5rem;display:flex;gap:0.5rem}
    .nav a{padding:0.5rem 1rem;border-radius:8px;color:#94a3b8;text-decoration:none;background:#1e293b}
    .nav a:hover,.nav a.active{color:#3b82f6;background:rgba(59,130,246,0.15)}
    table{width:100%;border-collapse:collapse;background:#1e293b;border-radius:12px;overflow:hidden}
    th,td{padding:1rem;text-align:left;border-bottom:1px solid #334155}
    th{font-size:0.75rem;text-transform:uppercase;color:#94a3b8;font-weight:600}
    tr:hover td{background:rgba(255,255,255,0.03)}
    .badge{padding:0.2rem 0.6rem;border-radius:999px;font-size:0.75rem;font-weight:500}
    .badge.queued{background:rgba(245,158,11,0.2);color:#f59e0b}
    .badge.processing{background:rgba(6,182,212,0.2);color:#06b6d4}
    .badge.completed{background:rgba(16,185,129,0.2);color:#10b981}
    .badge.failed{background:rgba(239,68,68,0.2);color:#ef4444}
    .btn{padding:0.4rem 0.8rem;border-radius:6px;font-size:0.8rem;cursor:pointer;border:none;text-decoration:none;display:inline-block}
    .btn-primary{background:#3b82f6;color:#fff}
    .btn-danger{background:transparent;color:#ef4444;border:1px solid #ef4444}
    .loading,.error{text-align:center;padding:2rem;color:#94a3b8}
    .error{color:#ef4444}
    .empty{padding:3rem;text-align:center;color:#94a3b8}
  </style>
</head>
<body>
  <div class="container">
    <h1>Background Jobs</h1>
    <p class="subtitle">Monitor and manage your background jobs</p>
    <div class="nav">
      <a href="{{basePath}}" class="active">Dashboard</a>
      <a href="{{basePath}}#jobs">All Jobs</a>
      <a href="{{basePath}}#failed">Failed</a>
    </div>
    <div id="stats" class="stats">
      <div class="stat queued"><div class="stat-value" id="s-queued">-</div><div class="stat-label">Queued</div></div>
      <div class="stat processing"><div class="stat-value" id="s-processing">-</div><div class="stat-label">Processing</div></div>
      <div class="stat completed"><div class="stat-value" id="s-completed">-</div><div class="stat-label">Completed</div></div>
      <div class="stat failed"><div class="stat-value" id="s-failed">-</div><div class="stat-label">Failed</div></div>
    </div>
    <div id="jobs-section">
      <h2 style="margin-bottom:1rem;font-size:1.25rem">Jobs</h2>
      <div id="jobs-loading" class="loading">Loading...</div>
      <div id="jobs-table" style="display:none"></div>
      <div id="jobs-empty" class="empty" style="display:none">No jobs found</div>
    </div>
  </div>
  <script>
    const api = '{{apiBase}}';
    async function loadStats(){
      try{
        const r=await fetch(api+'/stats');
        const d=await r.json();
        ['queued','processing','completed','failed'].forEach(k=>{
          document.getElementById('s-'+k).textContent=d[k]??0;
        });
      }catch(e){document.getElementById('stats').innerHTML='<div class="error">Failed to load stats</div>'}
    }
    async function loadJobs(status=''){
      const loading=document.getElementById('jobs-loading');
      const table=document.getElementById('jobs-table');
      const empty=document.getElementById('jobs-empty');
      loading.style.display='block';table.style.display='none';empty.style.display='none';
      try{
        const url=status?api+'/jobs?status='+status:api+'/jobs';
        const r=await fetch(url);
        const d=await r.json();
        loading.style.display='none';
        if(!d.items||d.items.length===0){empty.style.display='block';return}
        table.style.display='block';
        table.innerHTML='<table><thead><tr><th>ID</th><th>Type</th><th>Status</th><th>Duration</th><th>Created</th></tr></thead><tbody>'+
          d.items.map(j=>'<tr><td>'+j.id+'</td><td>'+j.jobType+'</td><td><span class="badge '+j.status.toLowerCase()+'">'+j.status+'</span></td><td>'+(j.durationSeconds!=null?j.durationSeconds.toFixed(2)+'s':'—')+'</td><td>'+new Date(j.createdAt).toLocaleString()+'</td></tr>').join('')+
          '</tbody></table>';
      }catch(e){loading.innerHTML='<span class="error">Failed to load jobs</span>';loading.style.display='block'}
    }
    loadStats();loadJobs();
    setInterval(loadStats,5000);
  </script>
</body>
</html>
""";
    }
}
