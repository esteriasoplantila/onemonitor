<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="OneMonitor.Dashboard" %>
<!DOCTYPE html>
<html>
<head runat="server">
  <title>OneMonitor – Data Flow Dashboard</title>
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <link href="Content/dashboard.css" rel="stylesheet" />
</head>
<body>
<form id="form1" runat="server">
  <asp:ScriptManager ID="sm" runat="server" EnablePageMethods="true" />
  <div class="page">
    <h2>OneMonitor – Data Flow Dashboard</h2>

    <div class="toolbar">
      <button type="button" id="btnShowAll" class="btn">Show all flows</button>
    </div>

    <div id="legend" class="legend"></div>
    <div id="routeBar">Click a <b>source</b> to see its full route…</div>

    <div class="mainRow">
      <div id="dashWrap">
        <svg id="dashSvg" preserveAspectRatio="xMinYMin slice"></svg>
        <div id="tip" class="tooltip"></div>
      </div>

      <div id="summary">
        <h3>Pay Attention</h3>
        <div id="summaryBody"><div id="emptySummary">No discrepancies right now.</div></div>
      </div>
    </div>
  </div>
</form>

<script>
    (function () {
        const svg = document.getElementById('dashSvg');
        const legend = document.getElementById('legend');
        const routeBar = document.getElementById('routeBar');
        const tip = document.getElementById('tip');
        const btnShowAll = document.getElementById('btnShowAll');
        const summaryBody = document.getElementById('summaryBody');

        let layout = null, metrics = {}, activeSources = null;

        const byId = id => layout.nodes.find(n => n.id === id);
        const isDest = id => (id === 'DWH' || id === 'BC' || id === 'NAV');
        const resUrl = u => u ? u.replace(/^~\//, '') : null;
        const groupBy = (arr, keyFn) => arr.reduce((m, x) => { const k = keyFn(x); (m[k] || (m[k] = [])).push(x); return m; }, {})

        function showTip(html, x, y) { tip.innerHTML = html; tip.style.left = (x + 12) + 'px'; tip.style.top = (y + 12) + 'px'; tip.style.opacity = 1; }
        function hideTip() { tip.style.opacity = 0; }

        function drawLane(a, b, laneIdx, lanes, color) {
            const x1 = a.x + a.w, y1 = a.y + a.h / 2;
            const x2 = b.x, y2 = b.y + b.h / 2;
            const spread = 10;
            const offset = (lanes <= 1 || isDest(b.id)) ? 0 : (laneIdx - (lanes - 1) / 2) * spread;
            const midX = (x1 + x2) / 2;
            const pts = `${x1},${y1 + offset} ${midX},${y1 + offset} ${midX},${y2 + offset} ${x2},${y2}`;
            const pl = document.createElementNS('http://www.w3.org/2000/svg', 'polyline');
            pl.setAttribute('points', pts); pl.setAttribute('stroke', color);
            pl.setAttribute('fill', 'none'); pl.setAttribute('class', 'link'); pl.setAttribute('marker-end', 'url(#arrow)');
            return { pl, mid: { x: (x1 + x2) / 2, y: (y1 + y2) / 2 + offset } };
        }

        function buildLegend() {
            legend.innerHTML = '';
            const seen = {};
            layout.flows.forEach(f => {
                if (!seen[f.sourceId]) {
                    seen[f.sourceId] = true;
                    const chip = document.createElement('div'); chip.className = 'chip'; chip.dataset.src = f.sourceId;
                    const sw = document.createElement('div'); sw.className = 'swatch'; sw.style.background = f.color;
                    const name = byId(f.sourceId)?.name || f.sourceId;
                    const lbl = document.createElement('small'); lbl.textContent = name;
                    chip.appendChild(sw); chip.appendChild(lbl);
                    chip.addEventListener('click', () => filterBySources(new Set([f.sourceId]), true));
                    legend.appendChild(chip);
                }
            });
        }
        function setLegendActive(srcSet) {
            [...legend.querySelectorAll('.chip')].forEach(ch => {
                const isOn = srcSet && srcSet.has(ch.dataset.src);
                ch.classList.toggle('active', !!isOn);
            });
        }

        function draw(visibleSet = null) {
            svg.innerHTML = '';
            svg.setAttribute('viewBox', `0 0 ${layout.canvas.width} ${layout.canvas.height}`);

            const defs = document.createElementNS('http://www.w3.org/2000/svg', 'defs');
            const marker = document.createElementNS('http://www.w3.org/2000/svg', 'marker');
            marker.setAttribute('id', 'arrow'); marker.setAttribute('viewBox', '0 0 10 10');
            marker.setAttribute('refX', '10'); marker.setAttribute('refY', '5');
            marker.setAttribute('markerWidth', '6'); marker.setAttribute('markerHeight', '6');
            marker.setAttribute('orient', 'auto');
            const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
            path.setAttribute('d', 'M 0 0 L 10 5 L 0 10 z'); path.setAttribute('fill', '#0b1220');
            marker.appendChild(path); defs.appendChild(marker); svg.appendChild(defs);

            buildLegend();

            const flowsForLane = visibleSet ? layout.flows.filter(f => visibleSet.has(f.sourceId)) : layout.flows;
            const groups = groupBy(flowsForLane, f => f.from + '->' + f.to);

            layout.flows.forEach(f => {
                const a = byId(f.from), b = byId(f.to);
                const srcList = [...new Set((groups[f.from + '->' + f.to] || []).map(x => x.sourceId))].sort();
                const laneIdx = Math.max(0, srcList.indexOf(f.sourceId));
                const lanes = Math.max(1, srcList.length);

                const { pl, mid } = drawLane(a, b, laneIdx, lanes, f.color);
                pl.dataset.source = f.sourceId; pl.dataset.key = f.from + '->' + f.to; svg.appendChild(pl);

                const g = document.createElementNS('http://www.w3.org/2000/svg', 'g');
                const rect = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
                rect.setAttribute('x', mid.x - 18); rect.setAttribute('y', mid.y - 12);
                rect.setAttribute('width', '36'); rect.setAttribute('height', '24'); rect.setAttribute('class', 'badge');
                const txt = document.createElementNS('http://www.w3.org/2000/svg', 'text');
                txt.setAttribute('x', mid.x); txt.setAttribute('y', mid.y + 1);
                txt.setAttribute('class', 'badge-text'); txt.textContent = '…';
                g.appendChild(rect); g.appendChild(txt);

                const money = document.createElementNS('http://www.w3.org/2000/svg', 'text');
                money.setAttribute('x', mid.x + 22); money.setAttribute('y', mid.y + 5);
                money.setAttribute('class', 'money-icon'); money.textContent = '💰'; money.style.display = 'none';
                g.appendChild(money);

                svg.appendChild(g);

                const show = (ev) => {
                    const m = metrics[f.from + '->' + f.to + '->' + f.sourceId] || {};
                    const html = `<b>${byId(f.from).name} → ${byId(f.to).name}</b><br/>
          Docs: ${m.DocExpected?.toLocaleString?.() || 0} vs ${m.DocActual?.toLocaleString?.() || 0}<br/>
          ExtPrice: ${m.ExtPriceExpected?.toLocaleString?.() || 0} vs ${m.ExtPriceActual?.toLocaleString?.() || 0}<br/>
          Tender: ${m.TenderAmountExpected?.toLocaleString?.() || 0} vs ${m.TenderAmountActual?.toLocaleString?.() || 0}<br/>
          Flags: Doc=${m.DocumentFlag || 0}, Money=${m.MoneyFlag || 0}`;
                    showTip(html, ev.clientX, ev.clientY);
                };
                pl.addEventListener('mousemove', show); pl.addEventListener('mouseleave', hideTip);
                g.addEventListener('mousemove', show); g.addEventListener('mouseleave', hideTip);

                f._line = pl; f._badge = rect; f._txt = txt; f._money = money;
            });

            layout.nodes.forEach(n => {
                const g = document.createElementNS('http://www.w3.org/2000/svg', 'g'); g.style.cursor = 'pointer';
                const r = document.createElementNS('http://www.w3.org/2000/svg', 'rect');
                r.setAttribute('x', n.x); r.setAttribute('y', n.y); r.setAttribute('width', n.w); r.setAttribute('height', n.h);
                r.setAttribute('class', 'node'); g.appendChild(r);

                if (n.logo) {
                    const img = document.createElementNS('http://www.w3.org/2000/svg', 'image');
                    img.setAttributeNS('http://www.w3.org/1999/xlink', 'href', resUrl(n.logo));
                    img.setAttribute('x', n.x + 10); img.setAttribute('y', n.y + 9);
                    img.setAttribute('width', 30); img.setAttribute('height', 30);
                    img.setAttribute('class', 'node-logo'); g.appendChild(img);
                }

                const t = document.createElementNS('http://www.w3.org/2000/svg', 'text');
                t.setAttribute('x', n.x + (n.logo ? 48 : 12)); t.setAttribute('y', n.y + n.h / 2 + 4);
                t.setAttribute('class', 'node-title'); t.textContent = n.name; g.appendChild(t);

                g.addEventListener('click', () => onNodeClick(n.id));
                svg.appendChild(g);
            });

            if (Object.keys(metrics).length > 0) applyMetricBadges();
            if (visibleSet) applyVisibility(visibleSet);
        }

        function applyMetricBadges() {
            layout.flows.forEach(f => {
                const m = metrics[f.from + '->' + f.to + '->' + f.sourceId]; if (!m) return;
                const diff = (m.DocExpected - m.DocActual);
                f._txt.textContent = (diff | 0);
                f._badge.setAttribute('class', 'badge ' + (m.DocumentFlag == 1 ? 'bad' : ''));
                f._money.style.display = (m.MoneyFlag == 1 ? 'block' : 'none');
            });
            buildSummary();
        }

        function applyVisibility(srcSet) {
            layout.flows.forEach(f => {
                const on = srcSet.has(f.sourceId);
                f._line.classList.toggle('hidden', !on);
                f._badge.classList.toggle('hidden', !on);
                f._txt.parentNode.classList.toggle('hidden', !on);
            });
            [...legend.querySelectorAll('.chip')].forEach(ch => {
                const isOn = srcSet && srcSet.has(ch.dataset.src);
                ch.classList.toggle('active', !!isOn);
            });
        }

        function showAll() { activeSources = null; draw(null); routeBar.innerHTML = 'Click a <b>source</b> to see its full route…'; }

        function filterBySources(srcSet, updateRouteBar) {
            activeSources = srcSet; draw(srcSet);
            if (updateRouteBar && srcSet.size === 1) {
                const srcId = [...srcSet][0];
                const names = computeSourceRoute(srcId).map(id => byId(id)?.name || id).join(' → ');
                routeBar.innerHTML = `<b>Route:</b> ${names} → <b>DWH, BC, NAV</b>`;
            } else if (updateRouteBar) {
                routeBar.innerHTML = 'Showing multiple sources…';
            }
        }

        function onNodeClick(nodeId) {
            const touching = new Set(layout.flows.filter(f => f.from === nodeId || f.to === nodeId).map(f => f.sourceId));
            filterBySources(touching, true);
        }

        function computeSourceRoute(srcId) {
            const fset = layout.flows.filter(f => f.sourceId === srcId);
            const next = {}; fset.forEach(f => { next[f.from] = f.to; });
            const route = [srcId]; let cur = srcId, guard = 0;
            while (cur !== 'RPRO' && guard < 100) { const nx = next[cur]; if (!nx) break; route.push(nx); cur = nx; guard++; }
            if (cur !== 'RPRO') route.push('RPRO'); return route;
        }

        function buildSummary() {
            const issues = {};
            layout.flows.forEach(f => {
                const m = metrics[f.from + '->' + f.to + '->' + f.sourceId]; if (!m) return;
                if (m.DocumentFlag == 1 || m.MoneyFlag == 1) {
                    (issues[f.sourceId] || (issues[f.sourceId] = [])).push({
                        from: byId(f.from).name, to: byId(f.to).name,
                        diff: (m.DocExpected - m.DocActual), money: m.MoneyFlag == 1
                    });
                }
            });

            if (Object.keys(issues).length === 0) {
                summaryBody.innerHTML = '<div id="emptySummary">No discrepancies right now.</div>'; return;
            }

            let html = '<table><thead><tr><th style="width:30%">Source Flow</th><th>Node issues</th></tr></thead><tbody>';
            Object.keys(issues).sort().forEach(src => {
                const rows = issues[src].map(x => `${x.from} → ${x.to} <b>(${x.diff})</b>${x.money ? ' 💰' : ''}`).join('<br/>');
                html += `<tr><td><b>${byId(src).name}</b></td><td>${rows}</td></tr>`;
            });
            html += '</tbody></table>'; summaryBody.innerHTML = html;
        }

        // boot
        PageMethods.GetLayout(function (resp) {
            layout = resp; draw(null);
            PageMethods.GetMetrics(function (mrows) {
                metrics = {}; mrows.forEach(m => { metrics[m.key] = m; });
                applyMetricBadges();
            }, console.error);
        }, console.error);

        btnShowAll.addEventListener('click', showAll);
        document.addEventListener('keydown', e => { if (e.key === 'Escape') showAll(); });
    })();
</script>
</body>
</html>
