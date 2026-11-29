let activeProblem = null;
let editingAttemptId = null;
let currentRecommendation = null;
let fullHistory = [];

function escapeHtml(str) {
  const div = document.createElement('div');
  div.textContent = str ?? '';
  return div.innerHTML;
}

async function fetchJson(url, options) {
  const res = await fetch(url, options);
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || `Request failed (${res.status})`);
  }
  if (res.status === 204) return null;
  return res.json();
}

function showError(elId, message) {
  const el = document.getElementById(elId);
  el.textContent = message;
  el.hidden = false;
}

function hideError(elId) {
  const el = document.getElementById(elId);
  el.hidden = true;
  el.textContent = '';
}

function formatPercent(rate) {
  return Math.round(rate * 100) + '%';
}

function formatDate(iso) {
  if (!iso) return 'never';
  return new Date(iso).toLocaleDateString();
}

async function loadPatterns() {
  try {
    const problems = await fetchJson('/api/problems');
    const patterns = [...new Set(problems.flatMap(p => p.patterns))].sort((a, b) => a.localeCompare(b));
    const select = document.getElementById('patternSelect');
    for (const pattern of patterns) {
      const opt = document.createElement('option');
      opt.value = pattern;
      opt.textContent = pattern;
      select.appendChild(opt);
    }
  } catch (err) {
    showError('recommendError', 'Could not load patterns: ' + err.message);
  }
}

function difficultyBadgeClass(difficulty) {
  return 'badge badge-' + difficulty.toLowerCase();
}

function problemCardHtml(problem) {
  const encoded = encodeURIComponent(JSON.stringify(problem));
  const tags = problem.patterns.map(p => `<span class="tag">${escapeHtml(p)}</span>`).join('');
  return `
    <div class="problem-card" data-problem-id="${problem.id}">
      <div class="problem-card-header">
        <a href="${problem.url}" target="_blank" rel="noopener">${escapeHtml(problem.title)}</a>
        <span class="${difficultyBadgeClass(problem.difficulty)}">${escapeHtml(problem.difficulty)}</span>
      </div>
      <div class="pattern-tags">${tags}</div>
      <button class="log-practice-btn" data-problem="${encoded}">Log practice for this</button>
    </div>`;
}

function renderRecommendation(data) {
  currentRecommendation = data;

  const container = document.getElementById('recommendationResult');
  const alternativesHtml = data.alternatives.length
    ? `<h3>Alternatives</h3><div class="alternatives">${data.alternatives.map(p => problemCardHtml(p)).join('')}</div>`
    : '';
  // A due reminder bypasses normal scoring and otherwise keeps coming back forever until you log
  // an attempt or snooze it again - "Ignore" clears it outright (DELETE the snooze) instead of
  // just skipping past it for now, which would show the exact same reminder again next time. It's
  // offered regardless of whether alternatives came bundled, since a fresh pick is re-fetched
  // after clearing rather than reused from this (now stale) response.
  const skipHtml = data.isDueReminder
    ? `<button id="skipRecommendationBtn" class="secondary-btn">Ignore — show next recommendation</button>`
    : (data.alternatives.length ? `<button id="skipRecommendationBtn" class="secondary-btn">Next recommendation →</button>` : '');
  const snoozeHtml = `
    <div class="snooze-row">
      <span class="muted">Not today? Remind me in</span>
      <button class="secondary-btn snooze-btn" data-days="3">3 days</button>
      <button class="secondary-btn snooze-btn" data-days="7">1 week</button>
    </div>`;

  container.innerHTML = `
    <div class="reason">${escapeHtml(data.reason)}</div>
    ${problemCardHtml(data.problem)}
    ${skipHtml}
    ${snoozeHtml}
    ${alternativesHtml}
  `;

  container.querySelectorAll('.log-practice-btn').forEach(btn => {
    btn.addEventListener('click', () => {
      const problem = JSON.parse(decodeURIComponent(btn.dataset.problem));
      selectProblemForFeedback(problem, { scrollToForm: true });
    });
  });

  const skipBtn = document.getElementById('skipRecommendationBtn');
  if (skipBtn) {
    skipBtn.addEventListener('click', data.isDueReminder ? ignoreCurrentDueReminder : skipCurrentRecommendation);
  }

  container.querySelectorAll('.snooze-btn').forEach(btn => {
    btn.addEventListener('click', () => snoozeCurrentRecommendation(parseInt(btn.dataset.days, 10)));
  });

  // Auto-target the top pick, but don't scroll the page around on a fresh recommendation.
  selectProblemForFeedback(data.problem, { scrollToForm: false });
}

async function snoozeCurrentRecommendation(days) {
  if (!currentRecommendation) return;

  const snoozed = currentRecommendation.problem;
  hideError('recommendError');
  try {
    const result = await fetchJson(`/api/problems/${snoozed.id}/snooze`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ days })
    });

    const remindOn = new Date(/Z$/.test(result.remindAtUtc) ? result.remindAtUtc : result.remindAtUtc + 'Z').toLocaleDateString();
    const [next, ...rest] = currentRecommendation.alternatives;
    if (next) {
      renderRecommendation({
        problem: next,
        reason: `Snoozed "${snoozed.title}" — you'll be reminded on ${remindOn}. Here's another option.`,
        alternatives: rest
      });
    } else {
      currentRecommendation = null;
      activeProblem = null;
      document.getElementById('recommendationResult').innerHTML =
        `<p class="success">Snoozed "${escapeHtml(snoozed.title)}" — you'll be reminded on ${remindOn}.</p>`;
      document.getElementById('feedbackForm').hidden = true;
      document.getElementById('activeProblemLabel').textContent =
        'No problem selected yet — get a recommendation above and click "Log practice for this".';
    }
  } catch (err) {
    showError('recommendError', 'Could not snooze: ' + err.message);
  }
}

function skipCurrentRecommendation() {
  // Client-side only, for this session: promotes the next alternative to the main slot rather
  // than re-scoring from scratch. Nothing is persisted, so if you skip and don't log an outcome,
  // a fresh "Today's pick" or "Recommend" later can still land back on the same original problem
  // - skipping is "not this, right now," not "never suggest this again."
  if (!currentRecommendation || currentRecommendation.alternatives.length === 0) {
    return;
  }

  const [next, ...rest] = currentRecommendation.alternatives;
  renderRecommendation({
    problem: next,
    reason: 'You skipped the previous suggestion — here\'s another option.',
    alternatives: rest
  });
}

async function ignoreCurrentDueReminder() {
  // Unlike skipCurrentRecommendation, this persists: a due reminder doesn't go away on its own,
  // so clearing it (rather than just skipping past it for now) is what stops it coming back
  // tomorrow. Re-fetches "today" fresh afterward rather than reusing this response's alternatives,
  // which can legitimately be empty (the due problem can itself be the regular pick's own top
  // candidate, in which case there's nothing else bundled to fall back on).
  if (!currentRecommendation) return;

  const ignored = currentRecommendation.problem;
  hideError('recommendError');
  try {
    await fetchJson(`/api/problems/${ignored.id}/snooze`, { method: 'DELETE' });
  } catch (err) {
    showError('recommendError', 'Could not ignore: ' + err.message);
    return;
  }

  await getTodayRecommendation();
}

function updateActiveCardHighlight() {
  document.querySelectorAll('#recommendationResult .problem-card').forEach(card => {
    const isActive = activeProblem && Number(card.dataset.problemId) === activeProblem.id;
    card.classList.toggle('problem-card-active', isActive);

    const btn = card.querySelector('.log-practice-btn');
    btn.textContent = isActive ? 'Selected for feedback ✓' : 'Log practice for this';
    btn.disabled = isActive;
  });
}

function setRecommendLoading(isLoading, loadingLabel) {
  const recommendBtn = document.getElementById('recommendBtn');
  const todayBtn = document.getElementById('todayBtn');
  recommendBtn.disabled = isLoading;
  todayBtn.disabled = isLoading;
  recommendBtn.textContent = isLoading && loadingLabel === 'recommend' ? 'Searching…' : 'Recommend';
  todayBtn.textContent = isLoading && loadingLabel === 'today' ? 'Searching…' : "Today's pick";
}

async function getRecommendation() {
  hideError('recommendError');
  const pattern = document.getElementById('patternSelect').value || null;
  const difficulty = document.getElementById('difficultySelect').value || null;
  const input = document.getElementById('inputText').value.trim() || null;

  setRecommendLoading(true, 'recommend');
  try {
    const data = await fetchJson('/api/recommendations', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ pattern, difficulty, input })
    });
    renderRecommendation(data);
  } catch (err) {
    showError('recommendError', err.message);
  } finally {
    setRecommendLoading(false);
  }
}

async function getTodayRecommendation() {
  hideError('recommendError');
  setRecommendLoading(true, 'today');
  try {
    const data = await fetchJson('/api/recommendations/today');
    renderRecommendation(data);
  } catch (err) {
    showError('recommendError', err.message);
  } finally {
    setRecommendLoading(false);
  }
}

function selectProblemForFeedback(problem, { scrollToForm = false } = {}) {
  activeProblem = problem;
  editingAttemptId = null;

  const label = document.getElementById('activeProblemLabel');
  label.textContent = `Logging feedback for: ${problem.title} (${problem.difficulty})`;
  document.getElementById('feedbackForm').hidden = false;
  document.getElementById('feedbackForm').reset();
  document.getElementById('feedbackProblemId').value = problem.id;
  document.getElementById('feedbackSubmitBtn').textContent = 'Log feedback';
  document.getElementById('cancelEditBtn').hidden = true;
  document.getElementById('feedbackMessage').hidden = true;

  updateActiveCardHighlight();
  flashLabel(label);

  if (scrollToForm) {
    document.getElementById('feedbackSection').scrollIntoView({ behavior: 'smooth', block: 'start' });
  }
}

function startEditingAttempt(attempt) {
  activeProblem = null;
  editingAttemptId = attempt.id;

  const label = document.getElementById('activeProblemLabel');
  label.textContent = `Editing feedback for: ${attempt.problemTitle}`;
  document.getElementById('feedbackForm').hidden = false;
  document.getElementById('feedbackProblemId').value = attempt.problemId;
  document.getElementById('solvedSelect').value = String(attempt.solved);
  document.getElementById('attemptsInput').value = attempt.attempts;
  document.getElementById('timeTakenInput').value = attempt.timeTakenMinutes ?? '';
  document.getElementById('usedHintInput').checked = attempt.usedHint;
  document.getElementById('confidenceSelect').value = attempt.confidence ?? '';
  document.getElementById('notesInput').value = attempt.notes ?? '';
  document.getElementById('shouldRevisitInput').checked = attempt.shouldRevisit;
  document.getElementById('feedbackSubmitBtn').textContent = 'Update feedback';
  document.getElementById('cancelEditBtn').hidden = false;
  document.getElementById('feedbackMessage').hidden = true;

  updateActiveCardHighlight();
  flashLabel(label);
  document.getElementById('feedbackSection').scrollIntoView({ behavior: 'smooth', block: 'start' });
}

function cancelEditingAttempt() {
  editingAttemptId = null;
  activeProblem = null;
  document.getElementById('feedbackForm').reset();
  document.getElementById('feedbackForm').hidden = true;
  document.getElementById('activeProblemLabel').textContent =
    'No problem selected yet — get a recommendation above and click "Log practice for this".';
  document.getElementById('cancelEditBtn').hidden = true;
}

function flashLabel(label) {
  // Briefly flash the label so switching targets (a different problem, or into edit mode) is
  // visibly obvious, not just a silent text change in a card the user isn't looking at.
  label.classList.remove('flash');
  void label.offsetWidth; // restart the CSS animation if it's already mid-flash
  label.classList.add('flash');
}

async function submitFeedback(event) {
  event.preventDefault();
  if (!activeProblem && !editingAttemptId) return;

  const timeTaken = document.getElementById('timeTakenInput').value;
  const confidence = document.getElementById('confidenceSelect').value;

  const body = {
    solved: document.getElementById('solvedSelect').value === 'true',
    attempts: parseInt(document.getElementById('attemptsInput').value, 10) || 1,
    timeTakenMinutes: timeTaken ? parseInt(timeTaken, 10) : null,
    usedHint: document.getElementById('usedHintInput').checked,
    confidence: confidence ? parseInt(confidence, 10) : null,
    notes: document.getElementById('notesInput').value || null,
    shouldRevisit: document.getElementById('shouldRevisitInput').checked
  };

  const isEditing = editingAttemptId !== null;
  const url = isEditing ? `/api/practice/${editingAttemptId}` : '/api/practice';
  if (!isEditing) {
    body.problemId = activeProblem.id;
  }

  const msgEl = document.getElementById('feedbackMessage');
  msgEl.hidden = true;

  try {
    await fetchJson(url, {
      method: isEditing ? 'PUT' : 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });

    msgEl.textContent = isEditing ? 'Feedback updated.' : 'Feedback logged.';
    msgEl.className = 'success';
    msgEl.hidden = false;

    document.getElementById('feedbackForm').reset();
    document.getElementById('feedbackForm').hidden = true;
    document.getElementById('cancelEditBtn').hidden = true;
    activeProblem = null;
    editingAttemptId = null;
    document.getElementById('activeProblemLabel').textContent =
      'No problem selected yet — get a recommendation above and click "Log practice for this".';

    await refreshProgress();
  } catch (err) {
    msgEl.textContent = (isEditing ? 'Could not update feedback: ' : 'Could not log feedback: ') + err.message;
    msgEl.className = 'error';
    msgEl.hidden = false;
  }
}

async function deleteAttempt(attemptId) {
  if (!confirm('Delete this practice entry? This cannot be undone.')) return;

  try {
    await fetchJson(`/api/practice/${attemptId}`, { method: 'DELETE' });
    if (editingAttemptId === attemptId) {
      cancelEditingAttempt();
    }
    await refreshProgress();
  } catch (err) {
    showError('progressError', 'Could not delete entry: ' + err.message);
  }
}

function renderStats(stats) {
  document.getElementById('statsStrip').innerHTML = `
    <span>${stats.totalAttempts} attempts</span>
    <span>${stats.totalSolved} solved</span>
    <span>${stats.totalFailed} failed</span>
    <span>${stats.distinctProblemsSolved} problems solved</span>
  `;
}

function renderWeakPatterns(patterns) {
  const practiced = patterns.filter(p => p.solved + p.failed > 0);
  const rows = practiced.map(p => `
      <tr>
        <td>${escapeHtml(p.pattern)}</td>
        <td>${p.solved}</td>
        <td>${p.failed}</td>
        <td>${formatPercent(p.successRate)}</td>
        <td>${formatDate(p.lastAttemptedUtc)}</td>
      </tr>`).join('');

  document.getElementById('weakPatternsTable').innerHTML = rows
    ? `<table><thead><tr><th>Pattern</th><th>Solved</th><th>Failed</th><th>Success</th><th>Last attempted</th></tr></thead><tbody>${rows}</tbody></table>`
    : '<p class="muted">No practice logged yet.</p>';
}

function renderHistory(history) {
  const items = history.slice().reverse().map(a => {
    const notes = a.notes ? `<div class="notes">${escapeHtml(a.notes)}</div>` : '';
    const confidence = a.confidence ? `, confidence ${a.confidence}/5` : '';
    const encoded = encodeURIComponent(JSON.stringify(a));
    return `<li>
      <div class="history-row">
        <span>${a.solved ? '✅' : '❌'} <strong>${escapeHtml(a.problemTitle)}</strong> — ${formatDate(a.attemptedAtUtc)}${confidence}</span>
        <span class="history-actions">
          <button class="edit-attempt-btn link-btn" data-attempt="${encoded}">Edit</button>
          <button class="delete-attempt-btn link-btn" data-attempt-id="${a.id}">Delete</button>
        </span>
      </div>
      ${notes}
    </li>`;
  }).join('');

  const list = document.getElementById('historyList');
  const emptyMessage = fullHistory.length === 0 ? 'No practice logged yet.' : 'No history matches your filters.';
  list.innerHTML = items ? `<ul>${items}</ul>` : `<p class="muted">${emptyMessage}</p>`;

  list.querySelectorAll('.edit-attempt-btn').forEach(btn => {
    btn.addEventListener('click', () => startEditingAttempt(JSON.parse(decodeURIComponent(btn.dataset.attempt))));
  });
  list.querySelectorAll('.delete-attempt-btn').forEach(btn => {
    btn.addEventListener('click', () => deleteAttempt(parseInt(btn.dataset.attemptId, 10)));
  });
}

function applyHistoryFilters() {
  const query = document.getElementById('historySearchInput').value.trim().toLowerCase();
  const status = document.getElementById('historyStatusFilter').value;

  const filtered = fullHistory.filter(a => {
    if (status === 'solved' && !a.solved) return false;
    if (status === 'failed' && a.solved) return false;
    if (query) {
      const haystack = `${a.problemTitle} ${a.notes ?? ''}`.toLowerCase();
      if (!haystack.includes(query)) return false;
    }
    return true;
  });

  renderHistory(filtered);
}

async function refreshProgress() {
  hideError('progressError');
  try {
    const [stats, weakPatterns, history] = await Promise.all([
      fetchJson('/api/practice/stats'),
      fetchJson('/api/practice/weak-patterns'),
      fetchJson('/api/practice/history')
    ]);
    renderStats(stats);
    renderWeakPatterns(weakPatterns);
    fullHistory = history;
    applyHistoryFilters();
  } catch (err) {
    showError('progressError', 'Could not load progress: ' + err.message);
  }
}

document.addEventListener('DOMContentLoaded', () => {
  loadPatterns();
  refreshProgress();
  document.getElementById('recommendBtn').addEventListener('click', getRecommendation);
  document.getElementById('todayBtn').addEventListener('click', getTodayRecommendation);
  document.getElementById('feedbackForm').addEventListener('submit', submitFeedback);
  document.getElementById('cancelEditBtn').addEventListener('click', cancelEditingAttempt);
  document.getElementById('historySearchInput').addEventListener('input', applyHistoryFilters);
  document.getElementById('historyStatusFilter').addEventListener('change', applyHistoryFilters);
});
