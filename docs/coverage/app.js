// Encina Coverage Dashboard — reads data/latest.json
(async function () {
  'use strict';

  const DATA_URL = 'data/latest.json';

  // ── Helpers ──────────────────────────────────────────────────────────
  function pctColor(pct, target) {
    if (pct >= target) return 'green';
    if (pct >= target * 0.8) return 'yellow';
    return 'red';
  }

  function barHtml(pct, target, forceRed = false) {
    let color = 'var(--bar-red)';
    if (forceRed) { /* keep red */ }
    else if (pct >= target) color = 'var(--bar-green)';
    else if (pct >= target * 0.8) color = 'var(--bar-yellow)';
    const targetLeft = Math.min(target, 100);
    return `<div class="bar-container">
      <div class="bar-fill" style="width:${Math.min(pct, 100)}%;background:${color}"></div>
      ${target > 0 ? `<div class="bar-target" style="left:${targetLeft}%"></div>` : ''}
    </div>`;
  }

  function statusIcon(pct, target) {
    if (pct >= target) return '<span class="status-pass">PASS</span>';
    if (pct >= target * 0.8) return '<span class="status-warn">WARN</span>';
    return '<span class="status-fail">FAIL</span>';
  }

  function flagPct(perFlag, flag) {
    const d = perFlag?.[flag];
    if (!d) return null;
    return d.total > 0 ? d.coverage : 0;
  }

  // A perFlag value of history.json is a bare percentage in entries written before #3797 and an object
  // { coverage, covered, total, attainment? } since; null when the entry has no data for the flag.
  function histFlag(h, flag) {
    const v = h.perFlag?.[flag];
    if (v == null) return null;
    return typeof v === 'number' ? { coverage: v } : v;
  }

  // Effective target = per-flag targets weighted by each flag's applicable lines (obligations
  // model). 0 when the package has no targets or no applicable lines. Shared by the package
  // table and the Copy to Excel handler so both report the same number.
  function effectiveTargetOf(pkg) {
    if (!pkg.perFlagTarget || !pkg.perFlag) return 0;
    let totalApplicable = 0, totalTargetLines = 0;
    for (const [flag, flagTarget] of Object.entries(pkg.perFlagTarget)) {
      const applicable = pkg.perFlag?.[flag]?.total ?? 0;
      totalApplicable += applicable;
      totalTargetLines += Math.round(applicable * flagTarget / 100);
    }
    return totalApplicable > 0 ? Math.round(totalTargetLines * 100 / totalApplicable * 100) / 100 : 0;
  }

  // Map category short codes to flag names
  const FLAG_SHORT = { U: 'unit', G: 'guard', C: 'contract', P: 'property', I: 'integration' };

  function isApplicableFlag(catTests, flag) {
    if (!catTests) return false;
    const short = Object.entries(FLAG_SHORT).find(([, v]) => v === flag);
    return short ? catTests.includes(short[0]) : false;
  }

  // 3-state cell with per-flag target coloring
  // perFlagTarget: { "unit": 85, "guard": 70, ... } or null
  function flagCell(perFlag, flag, catTests, perFlagTarget) {
    // If manifest has targets, use ONLY manifest to determine applicability.
    // Fall back to category only if no manifest targets exist.
    const applicable = perFlagTarget != null
      ? perFlagTarget[flag] != null
      : isApplicableFlag(catTests, flag);
    const pct = flagPct(perFlag, flag);

    if (!applicable) return '<td class="na" title="Not applicable">-</td>';
    if (pct === null) return '<td class="nodata" title="No coverage data (expected)">?</td>';

    const flagTarget = perFlagTarget?.[flag];
    const targetStr = flagTarget != null ? ` / ${flagTarget}%` : '';
    const title = `${Math.round(pct)}%${targetStr}`;

    if (pct === 0) return `<td class="zero" title="${title}">0%</td>`;

    // Color based on per-flag target (compare rounded to avoid 37.96% < 38% showing amber)
    if (flagTarget != null) {
      const rounded = Math.round(pct);
      if (rounded >= flagTarget) return `<td class="pct flag-pass" title="${title}">${rounded}%</td>`;
      if (rounded >= Math.round(flagTarget * 0.8)) return `<td class="pct flag-warn" title="${title}">${rounded}%</td>`;
      return `<td class="pct flag-fail" title="${title}">${rounded}%</td>`;
    }

    return `<td class="pct" title="${title}">${Math.round(pct)}%</td>`;
  }

  // Target cell for a specific flag — shows target% or lines depending on mode
  function flagTargetCell(perFlagTarget, flag, catTests, perFlag) {
    const applicable = perFlagTarget != null
      ? perFlagTarget[flag] != null
      : isApplicableFlag(catTests, flag);
    if (!applicable) return '<td class="na tgt-val">-</td>';
    const tgt = perFlagTarget?.[flag];
    if (tgt == null) return '<td class="tgt-val">-</td>';
    if (showLines) {
      const d = perFlag?.[flag];
      const applicableLines = d?.total ?? 0;
      const targetLines = Math.round(applicableLines * tgt / 100);
      return `<td class="tgt-val">${targetLines.toLocaleString()}</td>`;
    }
    return `<td class="tgt-val">${tgt}%</td>`;
  }

  // Applicable lines cell — shows total lines for this flag or '-' if not applicable
  function flagLinesCell(perFlag, flag, perFlagTarget) {
    const applicable = perFlagTarget != null ? perFlagTarget[flag] != null : false;
    if (!applicable) return '<td class="na tgt-val">-</td>';
    const d = perFlag?.[flag];
    if (!d || d.total === 0) return '<td class="tgt-val">0</td>';
    return `<td class="tgt-val">${d.total.toLocaleString()}</td>`;
  }

  // Show lines mode: coverage as "covered/total" instead of "%"
  let showLines = false;

  function flagCellValue(perFlag, flag, perFlagTarget) {
    const applicable = perFlagTarget != null ? perFlagTarget[flag] != null : false;
    if (!applicable) return '<td class="na">-</td>';
    const d = perFlag?.[flag];
    if (!d) return '<td class="nodata">?</td>';
    if (showLines) {
      const flagTarget = perFlagTarget?.[flag];
      let cls = 'num';
      if (flagTarget != null && d.total > 0) {
        const pct = d.coverage ?? (d.covered * 100 / d.total);
        const rounded = Math.round(pct);
        if (rounded >= flagTarget) cls = 'num flag-pass';
        else if (rounded >= Math.round(flagTarget * 0.8)) cls = 'num flag-warn';
        else cls = 'num flag-fail';
      } else if (d.covered === 0) {
        cls = 'zero';
      }
      return `<td class="${cls}">${d.covered.toLocaleString()}</td>`;
    }
    // Delegate to flagCell for % mode with colors
    return null; // signal to use flagCell
  }

  // For TSV export
  function flagCellText(perFlag, flag, catTests, perFlagTarget) {
    const applicable = perFlagTarget != null
      ? perFlagTarget[flag] != null
      : isApplicableFlag(catTests, flag);
    const pct = flagPct(perFlag, flag);
    if (!applicable) return '-';
    if (pct === null) return '?';
    return Math.round(pct) + '%';
  }

  // ── Fetch data ──────────────────────────────────────────────────────
  let data;
  try {
    const resp = await fetch(DATA_URL);
    if (!resp.ok) throw new Error(`HTTP ${resp.status}: ${resp.statusText}`);
    data = await resp.json();
  } catch (err) {
    document.getElementById('timestamp').textContent = '';
    document.getElementById('overall-pct').textContent = 'No data';
    document.getElementById('overall-pct').className = 'big-number red';
    document.getElementById('overall-lines').innerHTML =
      `<span class="error">Could not load <code>${DATA_URL}</code>: ${err.message}<br>
       The CI pipeline needs to complete at least once to generate coverage data.</span>`;
    return;
  }

  // ── Citations (SPEC-001): cov:<Package>/<path> → ["file:line", ...] ──
  // Optional: the dashboard works without it (first publish, or cited-by.json missing).
  let citedBy = {};
  try {
    const res = await fetch('data/cited-by.json');
    const parsed = res.ok ? await res.json() : {};
    citedBy = parsed && typeof parsed === 'object' && !Array.isArray(parsed) ? parsed : {};
  } catch { citedBy = {}; }

  // cited-by.json is data written by a CI job from repository files: escape it before it
  // reaches innerHTML or an attribute.
  function escapeHtml(value) {
    return String(value)
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }

  // Every documentation location that cites any file of the package, de-duplicated.
  function citationsForPackage(pkgName) {
    const prefix = `cov:${pkgName}/`;
    const locations = new Set();
    for (const [docRef, locs] of Object.entries(citedBy)) {
      if (!docRef.startsWith(prefix) || !Array.isArray(locs)) continue;
      for (const loc of locs) if (typeof loc === 'string') locations.add(loc);
    }
    return [...locations].sort();
  }

  function citationsHtml(locations) {
    if (locations.length === 0) {
      return '<span class="na" title="No documentation cites this package">—</span>';
    }
    return locations.map(loc => {
      const colon = loc.lastIndexOf(':');
      const file = colon > 0 ? loc.substring(0, colon) : loc;
      const line = colon > 0 ? loc.substring(colon + 1) : '';
      const url = `https://github.com/dlrivada/Encina/blob/main/${encodeURI(file)}#L${encodeURIComponent(line)}`;
      const label = `${file.split('/').pop()}:${line}`;
      return `<a href="${escapeHtml(url)}" target="_blank" rel="noopener" title="${escapeHtml(loc)}">${escapeHtml(label)}</a>`;
    }).join('<br>');
  }

  // ── Overall ─────────────────────────────────────────────────────────
  const ts = new Date(data.timestamp);
  document.getElementById('timestamp').textContent =
    `Generated: ${ts.toISOString().replace('T', ' ').slice(0, 19)} UTC`;

  const ov = data.overall;
  document.getElementById('overall-pct').textContent = `${ov.coverage}%`;
  document.getElementById('overall-pct').className =
    `big-number ${ov.coverage >= 80 ? 'green' : (ov.coverage >= 60 ? 'yellow' : 'red')}`;
  document.getElementById('overall-lines').textContent =
    ov.obligations
      ? `${(ov.met ?? 0).toLocaleString()} / ${ov.obligations.toLocaleString()} obligations met`
      : `${ov.lines.toLocaleString()} lines`;

  // Show link to download raw Cobertura XML artifacts if runId is available
  if (data.runId) {
    const rawLink = document.createElement('a');
    rawLink.href = `https://github.com/dlrivada/Encina/actions/runs/${data.runId}`;
    rawLink.textContent = 'Download raw coverage data';
    rawLink.target = '_blank';
    rawLink.style.cssText = 'display:block;margin-top:0.5em;font-size:0.85em;color:#58a6ff;';
    document.getElementById('overall-lines').parentElement?.appendChild(rawLink);
  }

  // ── Target attainment (#2542) ───────────────────────────────────────
  // Reads overall.attainment and the top-level fileTargets array of latest.json. Both are absent in a
  // snapshot from an older schema: the card then says so and stays quiet. Nothing here is coloured by a
  // project-wide cut-off; only a row's status compares that row with its own target.
  (function renderAttainment() {
    const att = ov.attainment;
    const rows = Array.isArray(data.fileTargets) ? data.fileTargets : [];
    const ratioEl = document.getElementById('att-ratio');
    if (!att) {
      ratioEl.textContent = 'n/a';
      document.getElementById('att-ratio-label').textContent = 'Target attainment is not available in this snapshot yet.';
      return;
    }

    const num = (v, digits) => (v == null ? 'n/a' : Number(v).toFixed(digits));
    const pctOf = (v) => (v == null ? 'n/a' : `${(v * 100).toFixed(1)}%`);
    ratioEl.textContent = pctOf(att.ratio);
    document.getElementById('att-ratio-label').textContent =
      `targets met (${att.met.toLocaleString()} of ${att.pairs.toLocaleString()} file/flag targets)`;
    document.getElementById('att-details').textContent =
      `line-weighted attainment ${pctOf(att.lineWeighted)} · mean gap ${num(att.meanGap, 1)} points · ` +
      `${att.linesToCover.toLocaleString()} lines to cover`;
    document.getElementById('att-counts').textContent =
      `no data: ${att.noData.toLocaleString()} · without line count: ${(att.unweighted ?? 0).toLocaleString()} · ` +
      `of which zero-target: ${att.zeroTarget.toLocaleString()} · obligations figure: ${ov.coverage}% (see Overall)`;

    if (rows.length === 0) return;

    // Waived pairs (target 0) per package, so each one can be reviewed (#2870).
    const zeroByPackage = new Map();
    for (const r of rows.filter(x => x.status === 'zero-target')) {
      if (!zeroByPackage.has(r.package)) zeroByPackage.set(r.package, []);
      zeroByPackage.get(r.package).push(`${r.file} (${r.flag})`);
    }
    const zeroEl = document.getElementById('att-zero');
    if (zeroByPackage.size > 0) {
      zeroEl.innerHTML = '<summary>Zero-target pairs per package</summary>' +
        [...zeroByPackage.entries()].sort(([a], [b]) => a.localeCompare(b)).map(([pkg, files]) =>
          `<details class="att-small"><summary>${escapeHtml(pkg)}: ${files.length.toLocaleString()}</summary>` +
          `<ul>${files.sort().map(f => `<li>${escapeHtml(f)}</li>`).join('')}</ul></details>`).join('');
      zeroEl.style.display = '';
    }

    const PAGE = 50;
    let shown = PAGE;
    const sort = { column: 'gap', direction: 'desc' };
    const filters = { pkg: '', flag: '', status: '', text: '' };

    const fill = (id, values) => {
      const select = document.getElementById(id);
      for (const v of [...new Set(values)].sort()) {
        const option = document.createElement('option');
        option.value = v;
        option.textContent = v;
        select.appendChild(option);
      }
    };
    fill('att-package', rows.map(r => r.package));
    fill('att-flag', rows.map(r => r.flag));
    document.getElementById('att-controls').style.display = '';
    document.getElementById('attainment-table').style.display = '';

    const keyOf = (r, col) => (col === 'file' ? `${r.package}/${r.file}`.toLowerCase() : (r[col] ?? -1));

    function statusHtml(r) {
      if (r.status === 'met') return '<span class="status-pass">MET</span>';
      // A target of 0 is a declared waiver: neither met nor below (#2870), so it must not reach the BELOW fall-through.
      if (r.status === 'zero-target') return '<span style="color:var(--text-muted)" title="Target of 0: waived, not counted in the attainment figures">ZERO</span>';
      // Below its own target: warn from 80% of the target (methodology three-state rule), else fail.
      return (r.measured ?? 0) >= r.target * 0.8
        ? '<span class="status-warn">BELOW</span>' : '<span class="status-fail">BELOW</span>';
    }

    function rowHtml(r) {
      const measuredCell = r.measured == null
        ? '<td class="na pct" title="No coverage data">no data</td>'
        : `<td class="pct">${Number(r.measured).toFixed(2)}%</td>`;
      // Floored, never rounded: a pair below its target must not show 100.0% or a gap of 0.00.
      const gapShown = (Math.floor(Number(r.gap) * 100 + 1e-9) / 100).toFixed(2);
      const attShown = (Math.floor(Number(r.attainment) * 1000 + 1e-9) / 10).toFixed(1);
      return `<tr>
        <td class="att-file">${escapeHtml(r.package)}/${escapeHtml(r.file)}</td>
        <td>${escapeHtml(r.flag)}</td>
        ${measuredCell}
        <td class="pct tgt-val">${escapeHtml(r.target)}%</td>
        <td class="pct">${gapShown}</td>
        <td class="pct">${attShown}%</td>
        <td class="num">${Number(r.linesToCover).toLocaleString()}</td>
        <td>${statusHtml(r)}</td>
      </tr>`;
    }

    function draw() {
      const text = filters.text.toLowerCase();
      const visible = rows.filter(r =>
        (!filters.pkg || r.package === filters.pkg) &&
        (!filters.flag || r.flag === filters.flag) &&
        (!filters.status || r.status === filters.status) &&
        (!text || `${r.package}/${r.file}`.toLowerCase().includes(text)));
      const dir = sort.direction === 'asc' ? 1 : -1;
      visible.sort((a, b) => {
        const ka = keyOf(a, sort.column), kb = keyOf(b, sort.column);
        const order = ka < kb ? -1 : (ka > kb ? 1 : 0);
        if (order !== 0) return order * dir;
        const byFile = keyOf(a, 'file').localeCompare(keyOf(b, 'file'));
        return byFile !== 0 ? byFile : a.flag.localeCompare(b.flag);
      });
      document.querySelector('#attainment-table tbody').innerHTML = visible.slice(0, shown).map(rowHtml).join('');
      document.getElementById('att-pager').textContent =
        `Showing ${Math.min(shown, visible.length).toLocaleString()} of ${visible.length.toLocaleString()} file/flag targets`;
      document.getElementById('att-more').style.display = visible.length > shown ? '' : 'none';
      document.querySelectorAll('#attainment-table th[data-att-sort]').forEach(th => {
        th.classList.remove('sort-asc', 'sort-desc');
        if (th.dataset.attSort === sort.column) th.classList.add(`sort-${sort.direction}`);
      });
    }

    document.querySelectorAll('#attainment-table th[data-att-sort]').forEach(th => {
      th.setAttribute('data-sort', th.dataset.attSort); // reuse the sortable header styling
      th.addEventListener('click', () => {
        const col = th.dataset.attSort;
        const textColumn = ['file', 'flag', 'status'].includes(col);
        const firstDirection = textColumn ? 'asc' : 'desc';
        sort.direction = sort.column === col
          ? (sort.direction === 'desc' ? 'asc' : 'desc')
          : firstDirection;
        sort.column = col;
        shown = PAGE;
        draw();
      });
    });
    const onFilter = (id, key) => document.getElementById(id).addEventListener('input', e => {
      filters[key] = e.target.value;
      shown = PAGE;
      draw();
    });
    onFilter('att-package', 'pkg');
    onFilter('att-flag', 'flag');
    onFilter('att-status', 'status');
    onFilter('att-search', 'text');
    document.getElementById('att-more').addEventListener('click', () => { shown += PAGE; draw(); });
    draw();
  })();

  // ── Prefix-based filter buttons (derived from package names) ─────────
  const filtersDiv = document.querySelector('.filters');
  const allPackages = data.packages || [];

  // Derive group prefixes: Encina.ADO.* → ADO, Encina.Compliance.* → Compliance, etc.
  const prefixGroups = new Set();
  for (const pkg of allPackages) {
    const parts = pkg.name.replace('Encina.', '').split('.');
    if (parts.length > 0 && parts[0] !== 'Encina') prefixGroups.add(parts[0]);
  }
  for (const prefix of [...prefixGroups].sort()) {
    const btn = document.createElement('button');
    btn.className = 'filter-btn';
    btn.dataset.filter = prefix;
    btn.textContent = prefix;
    filtersDiv.appendChild(btn);
  }

  // ── Packages ────────────────────────────────────────────────────────
  const pkgBody = document.querySelector('#package-table tbody');
  let activeFilter = 'all';
  let searchTerm = '';

  // False only for a package the report marked as having a manifest and no measured lines (#2827).
  const isMeasured = (pkg) => pkg.measured !== false;

  // Sort state: { column: string|null, direction: 'asc'|'desc'|null }
  let sortState = { column: null, direction: null };

  // Extract sortable value from a package for a given column
  function sortValue(pkg, col) {
    if (col === 'name') return pkg.name.toLowerCase();
    if (!isMeasured(pkg)) return -Infinity; // not measured sorts below any measured value, including 0% and negative gaps
    if (col === 'lines') return pkg.lines;
    if (col === 'combined') return pkg.coverage;
    if (col === 'gap') {
      // Sum of negative flag gaps (lines), or positive if all met
      if (!pkg.perFlagTarget || !pkg.perFlag) return 0;
      let sumNeg = 0, sumPos = 0, hasNeg = false;
      for (const [flag, ft] of Object.entries(pkg.perFlagTarget)) {
        const d = pkg.perFlag?.[flag];
        const covered = d?.covered ?? 0;
        const applicable = d?.total ?? 0;
        const targetLines = Math.round(applicable * ft / 100);
        const gap = covered - targetLines;
        if (Math.round(d ? (d.total > 0 ? d.coverage : 0) : 0) < ft) {
          hasNeg = true; sumNeg += gap;
        } else { sumPos += gap; }
      }
      return hasNeg ? sumNeg : sumPos;
    }
    // Flag columns: unit, guard, contract, property, integration
    const d = pkg.perFlag?.[col];
    if (!d) return -1; // no data sorts last
    return d.total > 0 ? d.coverage : 0;
  }

  function renderPackages() {
    pkgBody.innerHTML = '';
    const filtered = allPackages.filter(p => {
      if (activeFilter !== 'all' && !p.name.replace('Encina.', '').startsWith(activeFilter)) return false;
      if (searchTerm && !p.name.toLowerCase().includes(searchTerm)) return false;
      return true;
    });

    // Apply sort
    if (sortState.column && sortState.direction) {
      const col = sortState.column;
      const dir = sortState.direction === 'asc' ? 1 : -1;
      filtered.sort((a, b) => {
        const va = sortValue(a, col), vb = sortValue(b, col);
        if (typeof va === 'string') return va.localeCompare(vb) * dir;
        return va === vb ? 0 : (va - vb) * dir; // equal check keeps two -Infinity values from giving NaN
      });
    }

    for (const pkg of filtered) {
      // A package with a manifest and no measured lines (#2827): one "not measured" cell, never 0%,
      // never a pass or a fail. Old snapshots have no `measured` field and count as measured.
      if (!isMeasured(pkg)) {
        const nm = document.createElement('tr');
        nm.id = `pkg-${pkg.name}`;
        nm.className = 'pkg-not-measured';
        nm.innerHTML = `
          <td class="pkg-name" data-pkg="${pkg.name}">${pkg.name}</td>
          <td class="nodata" colspan="19" title="This package has a coverage manifest but no coverage data was measured for it">not measured</td>
          <td class="cited-in">${citationsHtml(citationsForPackage(pkg.name))}</td>`;
        pkgBody.appendChild(nm);
        continue;
      }

      const catTests = null;

      // Effective target = weighted by applicable lines per flag (obligations model)
      const effectiveTarget = effectiveTargetOf(pkg);
      let allFlagsMeetTarget = true;
      let sumNegativeGapLines = 0;
      let sumPositiveGapLines = 0;
      let hasNegativeGaps = false;
      if (pkg.perFlagTarget && pkg.perFlag) {
        for (const [flag, flagTarget] of Object.entries(pkg.perFlagTarget)) {
          const d = pkg.perFlag?.[flag];
          const flagApplicable = d?.total ?? 0;
          const flagCovered = d?.covered ?? 0;
          const flagTargetLines = Math.round(flagApplicable * flagTarget / 100);
          const pct = d ? (d.total > 0 ? d.coverage : 0) : 0;
          const roundedPct = Math.round(pct);
          if (roundedPct < flagTarget) {
            allFlagsMeetTarget = false;
            hasNegativeGaps = true;
            sumNegativeGapLines += (flagCovered - flagTargetLines); // negative value
          } else {
            sumPositiveGapLines += (flagCovered - flagTargetLines); // positive value
          }
        }
      } else {
        allFlagsMeetTarget = true;
      }

      // Gap = sum of negative flag gaps (lines short), or sum of positive if all met
      const gapLinesVal = hasNegativeGaps ? sumNegativeGapLines : sumPositiveGapLines;
      const gapClass = allFlagsMeetTarget ? 'gap-positive' : 'gap-negative';
      const gapStr = (gapLinesVal >= 0 ? '+' : '') + gapLinesVal.toLocaleString();
      const gapLines = gapStr;

      // Render flag group: value + target + applicable lines
      function flagGroup(flag) {
        const linesCell = flagCellValue(pkg.perFlag, flag, pkg.perFlagTarget);
        const valueCell = linesCell ?? flagCell(pkg.perFlag, flag, catTests, pkg.perFlagTarget);
        return `${valueCell}${flagTargetCell(pkg.perFlagTarget, flag, catTests, pkg.perFlag)}${flagLinesCell(pkg.perFlag, flag, pkg.perFlagTarget)}`;
      }

      const tr = document.createElement('tr');
      // Anchor targeted by the dashboardUrl of every coverage DocRef (#pkg-<Package>).
      tr.id = `pkg-${pkg.name}`;
      tr.innerHTML = `
        <td class="pkg-name" data-pkg="${pkg.name}">${pkg.name}</td>
        ${flagGroup('unit')}
        ${flagGroup('guard')}
        ${flagGroup('contract')}
        ${flagGroup('property')}
        ${flagGroup('integration')}
        <td class="pct ${showLines ? (allFlagsMeetTarget ? 'flag-pass' : 'flag-fail') : ''}">${showLines ? Math.round(pkg.coverage * pkg.lines / 100).toLocaleString() : pkg.coverage + '%'}</td>
        <td class="${gapClass}">${showLines ? gapLines : gapStr}</td>
        <td>${barHtml(pkg.coverage, effectiveTarget, !allFlagsMeetTarget)}</td>
        <td class="num">${pkg.lines.toLocaleString()}</td>
        <td class="cited-in">${citationsHtml(citationsForPackage(pkg.name))}</td>`;
      pkgBody.appendChild(tr);
    }
  }

  renderPackages();

  // Deep link from a covref table (dashboardUrl = .../coverage/#pkg-<Package>): the rows are
  // rendered after load, so the browser's own anchor jump happened before they existed.
  function scrollToHashedPackage() {
    for (const previous of document.querySelectorAll('tr.pkg-highlight')) {
      previous.classList.remove('pkg-highlight');
    }
    if (!location.hash.startsWith('#pkg-')) return;
    let id;
    try {
      id = decodeURIComponent(location.hash.substring(1));
    } catch {
      return; // malformed escape in a hand-typed URL: ignore it rather than abort initialisation
    }
    const row = document.getElementById(id);
    if (!row) return;
    row.classList.add('pkg-highlight');
    row.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }
  scrollToHashedPackage();
  window.addEventListener('hashchange', scrollToHashedPackage);

  // ── Untracked packages warning ────────────────────────────────────
  if (data.untrackedPackages?.length > 0) {
    const section = document.getElementById('package-table').parentElement;
    const warning = document.createElement('div');
    warning.className = 'untracked-warning';
    warning.style.cssText = 'margin:1.5rem 0;padding:1rem 1.5rem;border:1px solid #f0ad4e;border-radius:8px;background:rgba(240,173,78,0.08)';
    const list = data.untrackedPackages.map(p => `<li><code>${p}</code></li>`).join('');
    warning.innerHTML = `
      <h3 style="margin:0 0 0.5rem;color:#f0ad4e">⚠ Packages Without Coverage Manifest (${data.untrackedPackages.length})</h3>
      <p style="margin:0 0 0.5rem;opacity:0.85">These packages exist in <code>src/</code> but have no manifest in
      <code>.github/coverage-manifest/</code>. Their coverage is not tracked.</p>
      <ul style="margin:0.5rem 0;padding-left:1.5rem">${list}</ul>
      <p style="margin:0.5rem 0 0;opacity:0.7;font-size:0.85em">To fix: generate a manifest with
      <code>dotnet run .github/scripts/generate-coverage-manifest.cs</code></p>
    `;
    section.appendChild(warning);
  }

  // ── Unmeasured packages warning (#2827) ───────────────────────────
  // Derived from the rows themselves when the list is absent, so it also works on a snapshot that
  // carries `measured` but not `unmeasuredPackages`.
  const unmeasuredNames = Array.isArray(data.unmeasuredPackages)
    ? data.unmeasuredPackages
    : allPackages.filter(p => !isMeasured(p)).map(p => p.name);
  if (unmeasuredNames.length > 0) {
    const section = document.getElementById('package-table').parentElement;
    const warning = document.createElement('div');
    warning.className = 'unmeasured-warning';
    warning.style.cssText = 'margin:1.5rem 0;padding:1rem 1.5rem;border:1px solid #f0ad4e;border-radius:8px;background:rgba(240,173,78,0.08)';
    const list = unmeasuredNames.map(p => `<li><code>${p}</code></li>`).join('');
    warning.innerHTML = `
      <h3 style="margin:0 0 0.5rem;color:#f0ad4e">⚠ Packages Not Measured (${unmeasuredNames.length})</h3>
      <p style="margin:0 0 0.5rem;opacity:0.85">These packages have a manifest in
      <code>.github/coverage-manifest/</code> but no coverage data was measured for them. They are shown as
      <em>not measured</em>, not as 0%, and are not counted as met.</p>
      <ul style="margin:0.5rem 0;padding-left:1.5rem">${list}</ul>
    `;
    section.appendChild(warning);
  }

  // ── Column sorting ─────────────────────────────────────────────────
  function updateSortHeaders() {
    document.querySelectorAll('#package-table th[data-sort]').forEach(th => {
      th.classList.remove('sort-asc', 'sort-desc');
      if (th.dataset.sort === sortState.column) {
        if (sortState.direction === 'asc') th.classList.add('sort-asc');
        else if (sortState.direction === 'desc') th.classList.add('sort-desc');
      }
    });
  }

  document.querySelector('#package-table thead').addEventListener('click', e => {
    const th = e.target.closest('th[data-sort]');
    if (!th) return;
    const col = th.dataset.sort;
    if (sortState.column === col) {
      // Cycle: asc → desc → none
      if (sortState.direction === 'asc') sortState.direction = 'desc';
      else if (sortState.direction === 'desc') { sortState.column = null; sortState.direction = null; }
    } else {
      sortState.column = col;
      sortState.direction = 'asc';
    }
    updateSortHeaders();
    renderPackages();
  });

  // ── Filter buttons ──────────────────────────────────────────────────
  filtersDiv.addEventListener('click', e => {
    if (!e.target.classList.contains('filter-btn')) return;
    document.querySelectorAll('.filter-btn').forEach(b => b.classList.remove('active'));
    e.target.classList.add('active');
    activeFilter = e.target.dataset.filter;
    renderPackages();
  });

  // ── Search ──────────────────────────────────────────────────────────
  document.getElementById('pkg-search').addEventListener('input', e => {
    searchTerm = e.target.value.toLowerCase();
    renderPackages();
  });

  // ── Toggle %/Lines mode ─────────────────────────────────────────────
  document.getElementById('toggle-mode').addEventListener('click', e => {
    showLines = !showLines;
    e.target.textContent = showLines ? 'Show %' : 'Show Lines';
    renderPackages();
  });

  // ── Copy to Excel (TSV) ────────────────────────────────────────────
  document.getElementById('copy-table').addEventListener('click', async e => {
    const btn = e.target;
    const headers = ['Package', 'Unit', 'U Tgt', 'U Lines', 'Guard', 'G Tgt', 'G Lines', 'Contract', 'C Tgt', 'C Lines', 'Property', 'P Tgt', 'P Lines', 'Integ', 'I Tgt', 'I Lines', 'Combined', 'Gap', 'Lines'];
    const rows = [headers.join('\t')];
    for (const pkg of allPackages) {
      // Unmeasured packages are skipped (#2827, #2922): the table lists them as "not measured";
      // a spreadsheet gets only rows with numbers.
      if (!isMeasured(pkg)) continue;
      const catTests = null;
      const gap = pkg.coverage - effectiveTargetOf(pkg);
      const ft = pkg.perFlagTarget || {};
      const fl = (flag) => pkg.perFlag?.[flag]?.total ?? '-';
      rows.push([
        pkg.name,
        flagCellText(pkg.perFlag, 'unit', catTests, pkg.perFlagTarget), ft.unit != null ? ft.unit + '%' : '-', fl('unit'),
        flagCellText(pkg.perFlag, 'guard', catTests, pkg.perFlagTarget), ft.guard != null ? ft.guard + '%' : '-', fl('guard'),
        flagCellText(pkg.perFlag, 'contract', catTests, pkg.perFlagTarget), ft.contract != null ? ft.contract + '%' : '-', fl('contract'),
        flagCellText(pkg.perFlag, 'property', catTests, pkg.perFlagTarget), ft.property != null ? ft.property + '%' : '-', fl('property'),
        flagCellText(pkg.perFlag, 'integration', catTests, pkg.perFlagTarget), ft.integration != null ? ft.integration + '%' : '-', fl('integration'),
        Math.round(pkg.coverage) + '%',
        (gap >= 0 ? '+' : '') + Math.round(gap) + '%',
        pkg.lines
      ].join('\t'));
    }
    await navigator.clipboard.writeText(rows.join('\n'));
    btn.textContent = 'Copied!';
    btn.classList.add('copied');
    setTimeout(() => { btn.textContent = 'Copy to Excel'; btn.classList.remove('copied'); }, 2000);
  });

  // ── File detail (click package name) ────────────────────────────────
  pkgBody.addEventListener('click', e => {
    const td = e.target.closest('.pkg-name');
    if (!td) return;
    const pkgName = td.dataset.pkg;
    const pkg = allPackages.find(p => p.name === pkgName);
    if (!pkg || !pkg.files || pkg.files.length === 0) return;

    document.getElementById('files-pkg-name').textContent = pkgName;
    const filesBody = document.querySelector('#files-table tbody');
    filesBody.innerHTML = '';

    for (const f of pkg.files) {
      const shortName = f.relativePath
        ? f.relativePath.replace(`src/${pkgName}/`, '')
        : f.file || f.name || 'unknown';
      const tr = document.createElement('tr');
      tr.innerHTML = `
        <td>${shortName}</td>
        <td class="num">${f.totalLines}</td>
        <td class="num">${typeof f.covered === 'number' ? f.covered.toFixed(1) : (f.coveredLines ?? 0)}</td>
        <td class="pct">${f.percentage}%</td>
        <td>${barHtml(f.percentage, 0)}</td>`;
      filesBody.appendChild(tr);
    }

    document.getElementById('files-section').style.display = '';
    document.getElementById('files-section').scrollIntoView({ behavior: 'smooth' });
  });

  document.getElementById('files-close').addEventListener('click', () => {
    document.getElementById('files-section').style.display = 'none';
  });

  // ── Flag colors (consistent across charts) ────────────────────────
  const FLAG_COLORS = {
    combined: '#58a6ff',
    attainment: '#d29922',
    unit: '#8b5cf6',
    guard: '#f97316',
    contract: '#06b6d4',
    property: '#84cc16',
    integration: '#ec4899'
  };

  // ── Toggle button logic ────────────────────────────────────────────
  // Combined = radio (deselects all others). Others = checkboxes (deselect Combined).
  function setupToggles(containerId, onChangeCallback) {
    const container = document.getElementById(containerId);
    if (!container) return;
    const buttons = container.querySelectorAll('.toggle-btn');

    buttons.forEach(btn => {
      btn.addEventListener('click', () => {
        const flag = btn.dataset.flag;
        if (flag === 'combined' || flag === 'attainment') {
          // Radio: activate this one, deactivate all others (attainment is a different measure, never mixed)
          buttons.forEach(b => b.classList.toggle('active', b.dataset.flag === flag));
        } else {
          // Checkbox: toggle this flag, deactivate Combined and Targets met
          btn.classList.toggle('active');
          container.querySelector('[data-flag="combined"]')?.classList.remove('active');
          container.querySelector('[data-flag="attainment"]')?.classList.remove('active');
          // If nothing selected, reactivate Combined
          const anyActive = [...buttons].some(b => b.dataset.flag !== 'combined' && b.classList.contains('active'));
          if (!anyActive) {
            container.querySelector('[data-flag="combined"]')?.classList.add('active');
          }
        }
        const selected = [...buttons].filter(b => b.classList.contains('active')).map(b => b.dataset.flag);
        onChangeCallback(selected);
      });
    });

    return [...buttons].filter(b => b.classList.contains('active')).map(b => b.dataset.flag);
  }

  // ── Sunburst chart ─────────────────────────────────────────────────
  function renderSunburst(selectedFlags) {
    const canvas = document.getElementById('sunburst');
    if (!canvas || allPackages.length === 0) return;

    // Square canvas sized by available height (card height is set by JS from left column)
    const dpr = window.devicePixelRatio || 1;
    const card = canvas.closest('.top-right') || canvas.parentElement;
    const togglesH = card.querySelector('.chart-toggles')?.offsetHeight ?? 0;
    const h2H = card.querySelector('h2')?.offsetHeight ?? 0;
    const padding = 32; // card padding top+bottom
    const displaySize = Math.max(card.clientHeight - h2H - togglesH - padding, 200);
    canvas.width = displaySize * dpr;
    canvas.height = displaySize * dpr;
    canvas.style.width = displaySize + 'px';
    canvas.style.height = displaySize + 'px';

    const ctx = canvas.getContext('2d');
    ctx.scale(dpr, dpr);
    const cx = displaySize / 2;
    const cy = displaySize / 2;
    const outerR = displaySize * 0.45;
    const innerR = displaySize * 0.175;

    ctx.clearRect(0, 0, displaySize, displaySize);

    const isCombined = selectedFlags.includes('combined');
    const totalLines = allPackages.reduce((s, p) => s + p.lines, 0);

    // Compute coverage for each package based on selected flags
    function pkgCoverage(pkg) {
      if (isCombined) return pkg.coverage;
      if (!pkg.perFlag) return 0;
      let totalT = 0, totalC = 0;
      for (const flag of selectedFlags) {
        const d = pkg.perFlag[flag];
        if (d && d.total > 0) { totalT += d.total; totalC += d.covered; }
      }
      return totalT > 0 ? Math.round(totalC * 100 / totalT * 100) / 100 : 0;
    }

    // Compute overall for center text
    let ovTotalT = 0, ovTotalC = 0;
    if (isCombined) {
      ovTotalC = ov.met ?? ov.covered ?? 0;
      ovTotalT = ov.obligations ?? ov.lines ?? 1;
    } else {
      for (const pkg of allPackages) {
        if (!pkg.perFlag) continue;
        for (const flag of selectedFlags) {
          const d = pkg.perFlag[flag];
          if (d && d.total > 0) { ovTotalT += d.total; ovTotalC += d.covered; }
        }
      }
    }
    const overallPctForCenter = ovTotalT > 0 ? Math.round(ovTotalC * 100 / ovTotalT * 100) / 100 : 0;

    // Pre-compute effective target for each package (same logic as table)
    function pkgEffectiveTarget(pkg) {
      if (!pkg.perFlagTarget || !pkg.perFlag) return 50; // fallback
      let totalApplicable = 0, totalTargetLines = 0;
      for (const [flag, ft] of Object.entries(pkg.perFlagTarget)) {
        const d = pkg.perFlag?.[flag];
        const applicable = d?.total ?? 0;
        totalApplicable += applicable;
        totalTargetLines += Math.round(applicable * ft / 100);
      }
      return totalApplicable > 0 ? totalTargetLines * 100 / totalApplicable : 50;
    }

    // Check if all flags meet their individual targets
    function pkgAllFlagsMet(pkg) {
      if (!pkg.perFlagTarget) return false; // no targets = can't be green
      if (!pkg.perFlag) return false;
      for (const [flag, ft] of Object.entries(pkg.perFlagTarget)) {
        const d = pkg.perFlag?.[flag];
        const pct = d ? (d.total > 0 ? d.coverage : 0) : 0;
        if (Math.round(pct) < ft) return false;
      }
      return true;
    }

    let angle = -Math.PI / 2;
    for (const pkg of allPackages.sort((a, b) => b.lines - a.lines)) {
      if (!isMeasured(pkg) || !(pkg.lines > 0)) continue; // nothing measured, nothing to draw
      const sweep = (pkg.lines / totalLines) * Math.PI * 2;
      const cov = pkgCoverage(pkg);
      // Color based on per-flag target compliance (consistent with table)
      const allMet = pkgAllFlagsMet(pkg);
      const effectiveT = pkgEffectiveTarget(pkg);
      // Force red when any flag misses target (same logic as BAR column)
      ctx.fillStyle = allMet ? '#238636' : '#da3633';
      ctx.globalAlpha = 0.6 + (cov / 100) * 0.4;
      ctx.beginPath();
      ctx.arc(cx, cy, outerR, angle, angle + sweep);
      ctx.arc(cx, cy, innerR, angle + sweep, angle, true);
      ctx.closePath();
      ctx.fill();

      if (sweep > 0.15) {
        const mid = angle + sweep / 2;
        const labelR = (outerR + innerR) / 2;
        const lx = cx + Math.cos(mid) * labelR;
        const ly = cy + Math.sin(mid) * labelR;
        ctx.globalAlpha = 1;
        ctx.fillStyle = '#e6edf3';
        ctx.font = '9px sans-serif';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        const shortName = pkg.name.replace('Encina.', '').replace('Compliance.', 'C.');
        ctx.fillText(shortName, lx, ly);
      }
      angle += sweep;
    }

    // Center text
    ctx.globalAlpha = 1;
    ctx.fillStyle = '#e6edf3';
    ctx.font = 'bold 24px sans-serif';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(`${overallPctForCenter}%`, cx, cy - 8);
    ctx.font = '11px sans-serif';
    ctx.fillStyle = '#8b949e';
    const label = isCombined ? 'weighted' : selectedFlags.join('+');
    ctx.fillText(label, cx, cy + 12);
  }

  setupToggles('sunburst-toggles', renderSunburst);

  function layoutTopGrid() {
    const left = document.querySelector('.top-left');
    const right = document.querySelector('.top-right');
    const container = document.querySelector('.top-grid');
    if (!left || !right || !container) return;

    // Reset to let left take natural size
    left.style.width = '';
    right.style.height = '';
    right.style.width = '';

    // Step 1: Left heights are natural (CSS handles this). Read total height.
    const leftH = left.offsetHeight;

    // Step 2: Set right height = left height. Anchor it.
    right.style.height = leftH + 'px';

    // Force reflow so card.clientHeight is updated before renderSunburst reads it
    void right.offsetHeight;

    // Step 3: Render sunburst — canvas is square based on available height.
    renderSunburst(['combined']);

    // Step 4: Read actual canvas width and set right width to fit content.
    const canvas = document.getElementById('sunburst');
    const rightPad = 40; // card padding left+right
    const rightW = (canvas ? canvas.offsetWidth : 200) + rightPad;
    right.style.width = rightW + 'px';

    // Step 5: Left width = container width - right width - gap
    const gap = 16; // 1rem
    const containerW = container.clientWidth;
    left.style.width = (containerW - rightW - gap) + 'px';

    // Step 6: Re-render trend chart at new left width
    if (typeof renderTrendChart === 'function' && historyData && historyData.length > 0) {
      renderTrendChart(historyData, ['combined']);
    }
  }

  // Run layout once after everything renders. No resize handler — zoom
  // changes visual scale but pixel measurements become unreliable.
  requestAnimationFrame(() => requestAnimationFrame(layoutTopGrid));

  // ── Trend chart (coverage over time) ───────────────────────────────
  let historyData = null;
  let trendSelection = ['combined'];

  try {
    const histResp = await fetch('data/history.json');
    if (histResp.ok) {
      historyData = await histResp.json();
      if (historyData.length > 0) {
        renderTrendChart(historyData, trendSelection);
      } else {
        document.getElementById('trend-info').textContent = 'No history data yet — will populate after the next CI run.';
      }
    }
  } catch { /* history.json not available yet */ }

  setupToggles('trend-toggles', (selected) => {
    trendSelection = selected;
    if (historyData && historyData.length > 0) renderTrendChart(historyData, selected);
  });

  // "Show lines" is not one of the series toggles: it changes what the selected series plot.
  document.getElementById('trend-lines')?.addEventListener('click', (event) => {
    const on = event.currentTarget.classList.toggle('active');
    event.currentTarget.setAttribute('aria-pressed', String(on));
    if (historyData && historyData.length > 0) renderTrendChart(historyData, trendSelection);
  });

  // A grid step of 1, 2 or 5 times a power of ten, for about five lines over a range of line counts.
  function niceStep(range) {
    const raw = range / 5;
    const magnitude = Math.pow(10, Math.floor(Math.log10(raw)));
    const factor = [1, 2, 5, 10].find(f => f * magnitude >= raw) ?? 10;
    return Math.max(1, factor * magnitude);
  }

  function renderTrendChart(history, selectedFlags) {
    const canvas = document.getElementById('trend-chart');
    if (!canvas) return;
    const container = canvas.parentElement;
    const dpr = window.devicePixelRatio || 1;
    const displayW = container.clientWidth - 40;
    const displayH = 250;
    canvas.width = displayW * dpr;
    canvas.height = displayH * dpr;
    canvas.style.width = displayW + 'px';
    canvas.style.height = displayH + 'px';
    const ctx = canvas.getContext('2d');
    ctx.scale(dpr, dpr);
    const W = displayW, H = displayH;
    const pad = { top: 20, right: 20, bottom: 40, left: 50 };
    const plotW = W - pad.left - pad.right;
    const plotH = H - pad.top - pad.bottom;

    const isCombined = selectedFlags.includes('combined');
    const isAttainment = selectedFlags.includes('attainment');

    // "Targets met" is a ratio of pairs, so there are no line counts to show for it.
    const linesRequested = document.getElementById('trend-lines')?.classList.contains('active') ?? false;
    const linesMode = linesRequested && !isAttainment;

    // An entry without the value (written before it was recorded) is skipped, never plotted as 0.
    const toPoints = (pick) => history
      .map(h => ({ t: new Date(h.timestamp), v: pick(h) }))
      .filter(p => p.v != null);

    // Build series: one per selected flag (two in lines mode: covered and coverable)
    const series = [];
    if (isAttainment) {
      // Share of per-file targets met
      series.push({
        flag: 'attainment',
        color: FLAG_COLORS.attainment,
        points: toPoints(h => h.attainment?.ratio != null ? Math.round(h.attainment.ratio * 1000) / 10 : null)
      });
    } else if (linesMode) {
      for (const flag of (isCombined ? ['combined'] : selectedFlags)) {
        const color = FLAG_COLORS[flag] || '#888';
        // Combined counts obligations (met of total), a flag counts lines (covered of coverable)
        const covered = flag === 'combined' ? h => h.met ?? null : h => histFlag(h, flag)?.covered ?? null;
        const total = flag === 'combined' ? h => h.obligations ?? null : h => histFlag(h, flag)?.total ?? null;
        series.push({ flag: flag === 'combined' ? 'obligations met' : `${flag} covered`, color, points: toPoints(covered) });
        series.push({ flag: flag === 'combined' ? 'obligations' : `${flag} coverable`, color, dash: [4, 4], points: toPoints(total) });
      }
    } else if (isCombined) {
      series.push({ flag: 'combined', color: FLAG_COLORS.combined, points: toPoints(h => h.coverage ?? null) });
    } else {
      for (const flag of selectedFlags) {
        // Guard is plotted as attainment against its per-file targets: its denominator is every line of a
        // file while guard tests only run argument checks, so the raw percentage stays flat (#3797).
        const isGuard = flag === 'guard';
        series.push({
          flag: isGuard ? 'guard attainment' : flag,
          color: FLAG_COLORS[flag] || '#888',
          isAttainmentSeries: isGuard,
          points: toPoints(isGuard
            ? h => {
              const weighted = histFlag(h, flag)?.attainment?.lineWeighted;
              return weighted != null ? Math.round(weighted * 1000) / 10 : null;
            }
            : h => histFlag(h, flag)?.coverage ?? null)
        });
      }
    }

    const drawn = series.filter(s => s.points.length > 0);
    const missing = series.filter(s => s.points.length === 0).map(s => s.flag);
    if (drawn.length === 0) {
      ctx.fillStyle = '#0d1117';
      ctx.fillRect(0, 0, W, H);
      document.getElementById('trend-info').textContent =
        `No history yet for ${missing.join(', ')} — it starts with the first run that records it.`;
      return;
    }

    // Compute Y range across all series: percentages stay within 0-100, line counts do not
    const allValues = drawn.flatMap(s => s.points.map(p => p.v));
    const low = Math.min(...allValues);
    const high = Math.max(...allValues);
    const margin = linesMode ? Math.max(1, (high - low) * 0.05) : 5;
    const minV = Math.max(0, low - margin);
    const maxV = linesMode ? high + margin : Math.min(100, high + margin);
    // The x axis covers every series: they need not start at the same entry
    const timestamps = [...new Set(drawn.flatMap(s => s.points.map(p => p.t.getTime())))]
      .sort((a, b) => a - b)
      .map(time => new Date(time));
    const minT = timestamps[0].getTime();
    const maxT = timestamps[timestamps.length - 1].getTime();
    const rangeT = maxT - minT || 1;
    const rangeV = maxV - minV || 1;

    function x(t) { return pad.left + ((t.getTime() - minT) / rangeT) * plotW; }
    function y(v) { return pad.top + plotH - ((v - minV) / rangeV) * plotH; }

    // Background
    ctx.fillStyle = '#0d1117';
    ctx.fillRect(0, 0, W, H);

    // Grid lines
    ctx.strokeStyle = '#21262d';
    ctx.lineWidth = 1;
    const gridStep = linesMode ? niceStep(rangeV) : 10;
    for (let v = Math.ceil(minV / gridStep) * gridStep; v <= maxV; v += gridStep) {
      ctx.beginPath();
      ctx.moveTo(pad.left, y(v));
      ctx.lineTo(W - pad.right, y(v));
      ctx.stroke();
      ctx.fillStyle = '#8b949e';
      ctx.font = '10px sans-serif';
      ctx.textAlign = 'right';
      ctx.textBaseline = 'middle';
      const label = !linesMode ? v + '%' : (v >= 1000 ? v / 1000 + 'k' : String(v));
      ctx.fillText(label, pad.left - 6, y(v));
    }

    // Target line at 85% (coverage series only: attainment has no project-wide target and line counts are not
    // percentages; #1656 tracks the line itself)
    const percentageOnly = !isAttainment && !linesMode && !drawn.some(s => s.isAttainmentSeries);
    if (percentageOnly && minV <= 85 && maxV >= 85) {
      ctx.strokeStyle = '#9e6a03';
      ctx.lineWidth = 1;
      ctx.setLineDash([4, 4]);
      ctx.beginPath();
      ctx.moveTo(pad.left, y(85));
      ctx.lineTo(W - pad.right, y(85));
      ctx.stroke();
      ctx.setLineDash([]);
      ctx.fillStyle = '#9e6a03';
      ctx.font = '9px sans-serif';
      ctx.textAlign = 'left';
      ctx.fillText('target 85%', W - pad.right - 55, y(85) - 6);
    }

    // Draw each series
    for (const s of drawn) {
      // Line (dashed for coverable line counts)
      ctx.strokeStyle = s.color;
      ctx.lineWidth = 2;
      ctx.setLineDash(s.dash ?? []);
      ctx.beginPath();
      s.points.forEach((p, i) => {
        const px = x(p.t), py = y(p.v);
        if (i === 0) ctx.moveTo(px, py); else ctx.lineTo(px, py);
      });
      ctx.stroke();
      ctx.setLineDash([]);

      // Fill area (only for single series)
      if (drawn.length === 1) {
        ctx.globalAlpha = 0.1;
        ctx.fillStyle = s.color;
        ctx.lineTo(x(s.points[s.points.length - 1].t), pad.top + plotH);
        ctx.lineTo(x(s.points[0].t), pad.top + plotH);
        ctx.closePath();
        ctx.fill();
        ctx.globalAlpha = 1;
      }

      // Dots
      for (const p of s.points) {
        const px = x(p.t), py = y(p.v);
        ctx.fillStyle = s.color;
        ctx.beginPath();
        ctx.arc(px, py, 3, 0, Math.PI * 2);
        ctx.fill();
      }
    }

    // Legend (when multiple series)
    if (drawn.length > 1) {
      let lx = pad.left + 5;
      ctx.font = '10px sans-serif';
      ctx.textBaseline = 'top';
      ctx.textAlign = 'left';
      for (const s of drawn) {
        ctx.fillStyle = s.color;
        ctx.fillRect(lx, 4, 12, 12);
        ctx.fillStyle = '#e6edf3';
        ctx.fillText(s.flag, lx + 16, 5);
        lx += ctx.measureText(s.flag).width + 30;
      }
    }

    // X-axis labels
    ctx.fillStyle = '#8b949e';
    ctx.font = '9px sans-serif';
    ctx.textAlign = 'center';
    ctx.textBaseline = 'top';
    const step = Math.max(1, Math.floor(timestamps.length / 8));
    for (let i = 0; i < timestamps.length; i += step) {
      const t = timestamps[i];
      ctx.fillText(t.toLocaleDateString('en', { month: 'short', day: 'numeric' }), x(t), pad.top + plotH + 6);
    }
    if (timestamps.length > 1) {
      const last = timestamps[timestamps.length - 1];
      ctx.fillText(last.toLocaleDateString('en', { month: 'short', day: 'numeric' }), x(last), pad.top + plotH + 6);
    }

    // Info text: the dates, change and latest value are those of the first drawn series, which is named when
    // there are several (series can differ in length)
    const mainSeries = drawn[0];
    const latest = mainSeries.points[mainSeries.points.length - 1];
    const first = mainSeries.points[0];
    const delta = Math.round((latest.v - first.v) * 100) / 100;
    const arrow = delta > 0 ? '\u2191' : (delta < 0 ? '\u2193' : '\u2192');
    const flagLabel = isAttainment ? ' (targets met)'
      : (linesMode || !isCombined ? ` (${drawn.map(s => s.flag).join(', ')})` : '');
    const change = linesMode
      ? `${delta > 0 ? '+' : ''}${delta.toLocaleString()} ${mainSeries.flag}, latest ${latest.v.toLocaleString()}`
      : `${delta > 0 ? '+' : ''}${delta}% change${drawn.length > 1 ? ` in ${mainSeries.flag}` : ''}, latest ${latest.v}%`;
    const notes = [
      missing.length > 0 ? `no history yet for ${missing.join(', ')}` : null,
      linesRequested && isAttainment ? 'Targets met has no line counts' : null
    ].filter(n => n != null).map(n => ` \u2014 ${n}`).join('');
    document.getElementById('trend-info').textContent =
      `${mainSeries.points.length} data points${flagLabel} \u2014 ${first.t.toLocaleDateString()} to ${latest.t.toLocaleDateString()} \u2014 ${arrow} ${change}${notes}`;
  }
})();
