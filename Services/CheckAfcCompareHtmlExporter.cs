using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace JExporter
{
    /// <summary>
    /// CheckAFCData FRM 대조 결과 — 파일별 공간 뷰 + 검색/정렬/Excel 다운로드 HTML.
    /// </summary>
    public static class CheckAfcCompareHtmlExporter
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.None
        };

        public static string Export(CheckAfcHtmlReport report, string directory)
        {
            if (report == null)
                return null;

            string dir = string.IsNullOrWhiteSpace(directory)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : directory;
            Directory.CreateDirectory(dir);

            string fileName = $"CheckAFCData_Report_{report.Project ?? "PRJ"}_{report.GeneratedAt:yyyyMMdd_HHmmss}.html";
            string path = Path.Combine(dir, fileName);
            try
            {
                string json = JsonConvert.SerializeObject(report, JsonSettings);
                File.WriteAllText(path, BuildHtml(report, json), Encoding.UTF8);
                Logger.Info("[CheckAFC][HTML] 생성 완료 — {Path}, Files={Count}", path, report.Files?.Count ?? 0);
                return path;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "[CheckAFC][HTML] 생성 실패");
                return null;
            }
        }

        public static bool TryOpen(string htmlPath)
        {
            if (string.IsNullOrWhiteSpace(htmlPath) || !File.Exists(htmlPath))
                return false;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = htmlPath, UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "[CheckAFC][HTML] 브라우저 오픈 실패");
                return false;
            }
        }

        private static string BuildHtml(CheckAfcHtmlReport report, string jsonPayload)
        {
            jsonPayload = jsonPayload.Replace("</", "<\\/");

            int totalRows = report.Files?.Sum(f => f.Rows?.Count ?? 0) ?? 0;
            int totalMatch = report.Files?.SelectMany(f => f.Rows ?? Enumerable.Empty<CheckAfcCompareRowDto>())
                .Count(r => r.Kind == CheckAfcCompareKind.Match) ?? 0;
            int totalMismatch = report.Files?.SelectMany(f => f.Rows ?? Enumerable.Empty<CheckAfcCompareRowDto>())
                .Count(r => r.Kind == CheckAfcCompareKind.Mismatch) ?? 0;
            int totalError = report.Files?.SelectMany(f => f.Rows ?? Enumerable.Empty<CheckAfcCompareRowDto>())
                .Count(r => r.Kind == CheckAfcCompareKind.Error) ?? 0;
            int totalAdded = report.Files?.SelectMany(f => f.Rows ?? Enumerable.Empty<CheckAfcCompareRowDto>())
                .Count(r => r.Kind == CheckAfcCompareKind.Added) ?? 0;

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"ko\"><head><meta charset=\"utf-8\"/>");
            sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"/>");
            sb.AppendLine("<title>CheckAFCData — FRM 대조 리포트</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:'Segoe UI',Malgun Gothic,sans-serif;margin:0;background:#eef2f7;color:#1e293b;}");
            sb.AppendLine(".wrap{max-width:1400px;margin:0 auto;padding:20px 24px 48px;}");
            sb.AppendLine("h1{font-size:22px;margin:0 0 6px;}");
            sb.AppendLine(".meta{font-size:13px;color:#64748b;margin-bottom:16px;}");
            sb.AppendLine(".cards{display:flex;flex-wrap:wrap;gap:10px;margin-bottom:20px;}");
            sb.AppendLine(".card{background:#fff;border:1px solid #dbe3ee;border-radius:8px;padding:10px 14px;min-width:100px;}");
            sb.AppendLine(".card span{display:block;font-size:11px;color:#64748b;text-transform:uppercase;}");
            sb.AppendLine(".card b{font-size:20px;}");
            sb.AppendLine(".card.match b{color:#16a34a;}.card.mismatch b{color:#d97706;}.card.error b{color:#dc2626;}.card.added b{color:#2563eb;}");
            sb.AppendLine(".tabs{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:12px;}");
            sb.AppendLine(".tab{border:1px solid #cbd5e1;background:#fff;border-radius:6px;padding:8px 12px;font-size:12px;cursor:pointer;}");
            sb.AppendLine(".tab.active{background:#1e3a5f;color:#fff;border-color:#1e3a5f;}");
            sb.AppendLine(".file-panel{display:none;background:#fff;border:1px solid #dbe3ee;border-radius:10px;padding:16px;margin-bottom:20px;}");
            sb.AppendLine(".file-panel.active{display:block;}");
            sb.AppendLine(".toolbar{display:flex;flex-wrap:wrap;gap:10px;align-items:center;margin:12px 0;}");
            sb.AppendLine(".toolbar input,.toolbar select{padding:6px 10px;border:1px solid #cbd5e1;border-radius:6px;font-size:13px;}");
            sb.AppendLine(".btn{padding:6px 12px;border:1px solid #1e3a5f;background:#1e3a5f;color:#fff;border-radius:6px;cursor:pointer;font-size:13px;}");
            sb.AppendLine(".map-wrap{border:1px solid #e2e8f0;border-radius:8px;background:#0f172a;padding:8px;margin-bottom:12px;}");
            sb.AppendLine("canvas.map{display:block;width:100%;max-width:100%;height:auto;border-radius:4px;}");
            sb.AppendLine(".legend{display:flex;flex-wrap:wrap;gap:12px;font-size:12px;margin:8px 0 4px;}");
            sb.AppendLine(".legend i{display:inline-block;width:10px;height:10px;border-radius:50%;margin-right:4px;vertical-align:middle;}");
            sb.AppendLine("table.grid{width:100%;border-collapse:collapse;font-size:12px;}");
            sb.AppendLine("table.grid th,table.grid td{border:1px solid #e2e8f0;padding:6px 8px;text-align:left;}");
            sb.AppendLine("table.grid th{background:#1e3a5f;color:#fff;cursor:pointer;user-select:none;position:sticky;top:0;}");
            sb.AppendLine("table.grid th:hover{background:#2d4a6f;}");
            sb.AppendLine("tr.kind-match{background:#f0fdf4;} tr.kind-mismatch{background:#fffbeb;} tr.kind-error{background:#fef2f2;} tr.kind-added{background:#eff6ff;}");
            sb.AppendLine(".skip{color:#94a3b8;font-style:italic;padding:24px;}");
            sb.AppendLine("</style></head><body>");
            sb.AppendLine("<div class=\"wrap\">");
            sb.AppendLine("<h1>CheckAFCData — FRM 대조 리포트</h1>");
            sb.AppendLine($"<div class=\"meta\">Project: <b>{H(report.Project)}</b> · 생성: {report.GeneratedAt:yyyy-MM-dd HH:mm:ss} · CAD 파일 {report.Files?.Count ?? 0}개 · 노즐 행 {totalRows}건</div>");

            sb.AppendLine("<div class=\"cards\">");
            sb.AppendLine($"<div class=\"card match\"><span>일치</span><b>{totalMatch}</b></div>");
            sb.AppendLine($"<div class=\"card mismatch\"><span>불일치</span><b>{totalMismatch}</b></div>");
            sb.AppendLine($"<div class=\"card error\"><span>오류</span><b>{totalError}</b></div>");
            sb.AppendLine($"<div class=\"card added\"><span>증설</span><b>{totalAdded}</b></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class=\"tabs\" id=\"file-tabs\"></div>");
            sb.AppendLine("<div id=\"file-panels\"></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<script type=\"application/json\" id=\"report-data\">");
            sb.Append(jsonPayload);
            sb.AppendLine("</script>");
            sb.AppendLine(HtmlScript());
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        private static string HtmlScript()
        {
            return @"
<script>
(function(){
  const KIND_COLORS={match:'#22c55e',mismatch:'#f59e0b',error:'#ef4444',added:'#3b82f6',other:'#94a3b8'};
  const KIND_RANK={error:4,mismatch:3,added:2,match:1,other:0};
  const report=JSON.parse(document.getElementById('report-data').textContent);
  const files=report.files||[];
  const tabs=document.getElementById('file-tabs');
  const panels=document.getElementById('file-panels');

  files.forEach((f,idx)=>{
    const tab=document.createElement('button');
    tab.type='button';
    tab.className='tab'+(idx===0?' active':'');
    const err=(f.rows||[]).filter(r=>r.kind==='error').length;
    const mm=(f.rows||[]).filter(r=>r.kind==='mismatch').length;
    tab.textContent=(f.fileName||('File '+idx))+(err+mm>0?' ⚠':'');
    tab.onclick=()=>selectFile(idx);
    tabs.appendChild(tab);

    const panel=document.createElement('div');
    panel.className='file-panel'+(idx===0?' active':'');
    panel.id='panel-'+idx;
    if(f.skipped){
      panel.innerHTML='<p class=""skip"">SKIP — '+escapeHtml(f.skipMessage||'')+'</p>';
    } else {
      panel.innerHTML=buildPanelInner(f, idx);
    }
    panels.appendChild(panel);
    if(!f.skipped) wirePanel(idx, f);
  });

  function selectFile(i){
    document.querySelectorAll('.tab').forEach((t,j)=>t.classList.toggle('active',j===i));
    document.querySelectorAll('.file-panel').forEach((p,j)=>p.classList.toggle('active',j===i));
    const c=document.querySelector('#panel-'+i+' canvas.map');
    if(c) drawMap(c, files[i].rows||[]);
  }

  function buildPanelInner(f, idx){
    const rows=f.rows||[];
    const c=countKinds(rows);
    return '<h2 style=""margin:0 0 8px;font-size:16px;"">'+escapeHtml(f.fileName||'')+'</h2>'+
      '<div class=""meta"">'+escapeHtml(f.filePath||'')+'</div>'+
      '<div class=""cards"">'+
      card('일치',c.match,'match')+card('불일치',c.mismatch,'mismatch')+card('오류',c.error,'error')+card('증설',c.added,'added')+
      '</div>'+
      '<div class=""legend""><span><i style=""background:#22c55e""></i>일치</span><span><i style=""background:#f59e0b""></i>불일치</span><span><i style=""background:#ef4444""></i>오류</span><span><i style=""background:#3b82f6""></i>증설</span><span>· 격자=구역 밀도(심각도)</span></div>'+
      '<div class=""map-wrap""><canvas class=""map"" id=""map-'+idx+'"" width=""1100"" height=""420""></canvas></div>'+
      '<div class=""toolbar"">'+
      '<input type=""search"" id=""search-'+idx+'"" placeholder=""검색 (LN, NO, BDI, UT…)"" size=""36""/>'+
      '<select id=""kind-'+idx+'""><option value="""">구분 전체</option><option value=""match"">일치</option><option value=""mismatch"">불일치</option><option value=""error"">오류</option><option value=""added"">증설</option></select>'+
      '<button type=""button"" class=""btn"" id=""xls-'+idx+'"">Excel 다운로드</button>'+
      '</div>'+
      '<div style=""overflow:auto;max-height:420px;""><table class=""grid"" id=""tbl-'+idx+'""><thead><tr>'+
      '<th data-k=""lateral"">Lateral</th><th data-k=""nozzle"">NO</th><th data-k=""cadBdi"">CAD BDI</th><th data-k=""frmBdi"">FRM BDI</th>'+
      '<th data-k=""utility"">UT</th><th data-k=""mappingResult"">Mapping</th><th data-k=""checkResult"">Check</th>'+
      '<th data-k=""kindLabelKo"">구분</th><th data-k=""posX"">X</th><th data-k=""posY"">Y</th><th data-k=""isTarget"">Target</th>'+
      '</tr></thead><tbody></tbody></table></div>';
  }

  function card(label,n,cls){return '<div class=""card '+cls+'""><span>'+label+'</span><b>'+n+'</b></div>';}

  function wirePanel(idx,f){
    const rows=(f.rows||[]).slice();
    const tbl=document.querySelector('#tbl-'+idx+' tbody');
    const search=document.getElementById('search-'+idx);
    const kind=document.getElementById('kind-'+idx);
    let sortKey=null, sortDir=1;
    function render(){
      let list=rows.filter(filterRow);
      if(sortKey) list=list.slice().sort((a,b)=>cmp(a,b,sortKey)*sortDir);
      tbl.innerHTML=list.map(rowHtml).join('');
    }
    function filterRow(r){
      if(kind.value && r.kind!==kind.value) return false;
      if(!search.value) return true;
      const q=search.value.toLowerCase();
      const hay=[r.lateral,r.nozzle,r.cadBdi,r.frmBdi,r.utility,r.mappingResult,r.checkResult,r.kindLabelKo].join(' ').toLowerCase();
      return hay.indexOf(q)>=0;
    }
    search.oninput=render;
    kind.onchange=render;
    document.getElementById('xls-'+idx).onclick=()=>downloadCsv(f.fileName||'report', rows.filter(filterRow));
    document.querySelectorAll('#tbl-'+idx+' th').forEach(th=>{
      th.onclick=()=>{
        const k=th.getAttribute('data-k');
        if(sortKey===k) sortDir=-sortDir; else {sortKey=k;sortDir=1;}
        render();
      };
    });
    render();
    const canvas=document.getElementById('map-'+idx);
    if(canvas) drawMap(canvas, rows);
  }

  function rowHtml(r){
    return '<tr class=""kind-'+(r.kind||'other')+'"">'+
      td(r.lateral)+td(r.nozzle)+td(r.cadBdi)+td(r.frmBdi)+td(r.utility)+td(r.mappingResult)+td(r.checkResult)+
      td(r.kindLabelKo)+td(fmt(r.posX))+td(fmt(r.posY))+td(r.isTarget?'Y':'')+'</tr>';
  }
  function td(v){return '<td>'+escapeHtml(v==null?'':String(v))+'</td>';}
  function fmt(n){return (typeof n==='number'&&isFinite(n))?n.toFixed(1):'';}

  function cmp(a,b,key){
    const va=a[key], vb=b[key];
    if(typeof va==='number'&&typeof vb==='number') return va-vb;
    return String(va||'').localeCompare(String(vb||''), 'ko');
  }

  function countKinds(rows){
    const o={match:0,mismatch:0,error:0,added:0};
    rows.forEach(r=>{ if(o[r.kind]!=null) o[r.kind]++; });
    return o;
  }

  function drawMap(canvas, rows){
    const ctx=canvas.getContext('2d');
    const w=canvas.width, h=canvas.height;
    ctx.fillStyle='#0f172a';
    ctx.fillRect(0,0,w,h);
    const pts=(rows||[]).filter(r=>isFinite(r.posX)&&isFinite(r.posY));
    if(!pts.length){
      ctx.fillStyle='#94a3b8';
      ctx.font='14px Segoe UI';
      ctx.fillText('좌표 없음 — 표만 참고하세요', 24, 32);
      return;
    }
    let minX=Infinity,maxX=-Infinity,minY=Infinity,maxY=-Infinity;
    pts.forEach(p=>{ minX=Math.min(minX,p.posX); maxX=Math.max(maxX,p.posX); minY=Math.min(minY,p.posY); maxY=Math.max(maxY,p.posY); });
    const padX=(maxX-minX)*0.08||100, padY=(maxY-minY)*0.08||100;
    minX-=padX; maxX+=padX; minY-=padY; maxY+=padY;
    const gx=28, gy=14;
    const cells=Array(gx*gy).fill(0);
    const cellKind=Array(gx*gy).fill('other');
    pts.forEach(p=>{
      const tx=(p.posX-minX)/(maxX-minX||1);
      const ty=1-(p.posY-minY)/(maxY-minY||1);
      const ix=Math.min(gx-1,Math.max(0,Math.floor(tx*gx)));
      const iy=Math.min(gy-1,Math.max(0,Math.floor(ty*gy)));
      const i=iy*gx+ix;
      cells[i]++;
      if((KIND_RANK[p.kind]||0)>(KIND_RANK[cellKind[i]]||0)) cellKind[i]=p.kind||'other';
    });
    const margin=36, pw=w-margin*2, ph=h-margin*2;
    for(let iy=0;iy<gy;iy++){
      for(let ix=0;ix<gx;ix++){
        const i=iy*gx+ix;
        if(!cells[i]) continue;
        const col=KIND_COLORS[cellKind[i]]||'#334155';
        ctx.fillStyle=hexA(col, Math.min(0.75, 0.25+cells[i]*0.12));
        const x=margin+(ix/gx)*pw, y=margin+(iy/gy)*ph;
        ctx.fillRect(x,y,pw/gx+1,ph/gy+1);
      }
    }
    pts.forEach(p=>{
      const x=margin+((p.posX-minX)/(maxX-minX||1))*pw;
      const y=margin+(1-(p.posY-minY)/(maxY-minY||1))*ph;
      ctx.beginPath();
      ctx.fillStyle=KIND_COLORS[p.kind]||'#94a3b8';
      ctx.arc(x,y, p.kind==='error'?5:4, 0, Math.PI*2);
      ctx.fill();
      ctx.strokeStyle='rgba(255,255,255,0.35)';
      ctx.stroke();
    });
    ctx.strokeStyle='#475569';
    ctx.strokeRect(margin,margin,pw,ph);
  }

  function hexA(hex,a){
    const r=parseInt(hex.slice(1,3),16), g=parseInt(hex.slice(3,5),16), b=parseInt(hex.slice(5,7),16);
    return 'rgba('+r+','+g+','+b+','+a+')';
  }

  function downloadCsv(name, rows){
    const head=['CAD File','Lateral','NO','CAD BDI','FRM BDI','UT','Mapping','Check','구분','X','Y','Target'];
    const lines=[head.join(',')];
    rows.forEach(r=>{
      lines.push([r.cadFile,r.lateral,r.nozzle,r.cadBdi,r.frmBdi,r.utility,r.mappingResult,r.checkResult,r.kindLabelKo,r.posX,r.posY,r.isTarget?'Y':'']
        .map(csvCell).join(','));
    });
    const blob=new Blob(['\ufeff'+lines.join('\r\n')],{type:'text/csv;charset=utf-8;'});
    const a=document.createElement('a');
    a.href=URL.createObjectURL(blob);
    a.download=(name||'CheckAFCData')+'_compare.csv';
    a.click();
  }
  function csvCell(v){
    const s=v==null?'':String(v);
    if(s.indexOf(',')>=0||s.indexOf('""')>=0||s.indexOf('\n')>=0) return '""'+s.replace(/""/g,'""""')+'""';
    return s;
  }
  function escapeHtml(s){
    return String(s).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/""/g,'&quot;');
  }
})();
</script>";
        }

        private static string H(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }
    }
}