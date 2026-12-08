/* ==========================================================================
   ExamFlow.Web — Pure Frontend UI Interaction Layer
   (No HTML screen templates, no backend/API logic — pure DOM UI behaviors)
   ========================================================================== */
(function (global) {
  'use strict';

  function escapeHtml(str) {
    if (str === null || str === undefined) return '';
    return String(str)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function toast(message, type) {
    var root = document.getElementById('toast-root');
    if (!root) return;
    var el = document.createElement('div');
    el.className = 'toast-item toast-item--' + (type || 'info');
    el.innerHTML = '<span>' + escapeHtml(message) + '</span>';
    root.appendChild(el);
    setTimeout(function () {
      if (el.parentNode) el.parentNode.removeChild(el);
    }, 3400);
  }

  /* Parse raw text syntax into structured questions (for Live Preview on G-01 & L-03) */
  function parseExamText(raw) {
    var blocks = String(raw || '').trim().split(/\n\s*\n/).filter(Boolean);
    return blocks.map(function (block, idx) {
      var lines = block.split('\n').map(function (l) { return l.trim(); }).filter(Boolean);
      var qContent = (lines[0] || '').replace(/^Câu\s*\d+\s*[:.]\s*/i, '');
      var explanation = null;
      var options = [];
      lines.slice(1).forEach(function (line) {
        if (/^Giải thích\s*:/i.test(line)) {
          explanation = line.replace(/^Giải thích\s*:\s*/i, '').trim();
          return;
        }
        var isCorrect = line.charAt(0) === '*';
        var clean = line.replace(/^\*/, '').trim();
        var m = clean.match(/^([A-Z])[\.\)]\s*(.+)$/);
        var label = m ? m[1] : String.fromCharCode(65 + options.length);
        var optContent = m ? m[2] : clean;
        options.push({
          option_order: options.length + 1,
          option_label: label,
          content: optContent,
          is_correct: isCorrect
        });
      });
      var correctCount = options.filter(function (o) { return o.is_correct; }).length;
      var qType = options.length === 0 ? 'TEXT_ONLY' : (correctCount > 1 ? 'MULTIPLE_CHOICE' : 'SINGLE_CHOICE');
      return {
        question_order: idx + 1,
        question_type: qType,
        content: qContent,
        explanation: explanation,
        options: options
      };
    });
  }

  /* 1. App Shell Popovers & Mobile Sidebar */
  function initAppShell() {
    var sidebar = document.getElementById('ef-app-sidebar');
    var sidebarBtn = document.getElementById('ef-sidebar-toggle');
    var notifBtn = document.getElementById('ef-notif-toggle');
    var notifPop = document.getElementById('ef-notif-popover');
    var userBtn = document.getElementById('ef-user-menu-toggle');
    var userPop = document.getElementById('ef-user-popover');

    if (sidebarBtn && sidebar) {
      sidebarBtn.addEventListener('click', function (e) {
        e.stopPropagation();
        sidebar.classList.toggle('is-open');
      });
    }

    if (notifBtn && notifPop) {
      notifBtn.addEventListener('click', function (e) {
        e.stopPropagation();
        var willOpen = notifPop.hasAttribute('hidden');
        if (userPop) userPop.setAttribute('hidden', '');
        if (willOpen) notifPop.removeAttribute('hidden');
        else notifPop.setAttribute('hidden', '');
      });
    }

    if (userBtn && userPop) {
      userBtn.addEventListener('click', function (e) {
        e.stopPropagation();
        var willOpen = userPop.hasAttribute('hidden');
        if (notifPop) notifPop.setAttribute('hidden', '');
        if (willOpen) userPop.removeAttribute('hidden');
        else userPop.setAttribute('hidden', '');
      });
    }

    document.addEventListener('click', function (e) {
      if (!e.target.closest('.topbar-actions')) {
        if (notifPop) notifPop.setAttribute('hidden', '');
        if (userPop) userPop.setAttribute('hidden', '');
      }
      if (sidebar && !e.target.closest('.app-sidebar') && !e.target.closest('#ef-sidebar-toggle')) {
        sidebar.classList.remove('is-open');
      }
    });
  }

  /* 2. Generic Tabs ([data-tab-group] + [data-tab-panel]) */
  function initTabs() {
    document.addEventListener('click', function (e) {
      var btn = e.target.closest('[data-tab-group][data-tab-key]');
      if (!btn) return;
      var group = btn.getAttribute('data-tab-group');
      var key = btn.getAttribute('data-tab-key');

      document.querySelectorAll('[data-tab-group="' + group + '"]').forEach(function (b) {
        b.classList.toggle('is-active', b.getAttribute('data-tab-key') === key);
      });
      document.querySelectorAll('[data-tab-panel="' + group + '"]').forEach(function (p) {
        if (p.getAttribute('data-tab-value') === key) p.removeAttribute('hidden');
        else p.setAttribute('hidden', '');
      });
    });
  }

  /* 3. Generic Modals ([data-modal-open], [data-modal-close]) */
  function initModals() {
    document.addEventListener('click', function (e) {
      var opener = e.target.closest('[data-modal-open]');
      if (opener) {
        var id = opener.getAttribute('data-modal-open');
        var modal = document.getElementById(id);
        if (modal) modal.removeAttribute('hidden');
        return;
      }
      var closer = e.target.closest('[data-modal-close]');
      if (closer) {
        var backdrop = closer.closest('.modal-backdrop');
        if (backdrop) backdrop.setAttribute('hidden', '');
        return;
      }
      if (e.target.classList && e.target.classList.contains('modal-backdrop')) {
        e.target.setAttribute('hidden', '');
      }
    });

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') {
        document.querySelectorAll('.modal-backdrop:not([hidden])').forEach(function (m) {
          m.setAttribute('hidden', '');
        });
      }
    });
  }

  /* 4. Toast Feedback Triggers ([data-toast]) */
  function initToasts() {
    document.addEventListener('click', function (e) {
      var el = e.target.closest('[data-toast]');
      if (!el) return;
      toast(el.getAttribute('data-toast'), el.getAttribute('data-toast-type') || 'info');
    });
  }

  /* 5. G-01 Landing Hero Live Preview */
  function initHeroPreview() {
    var input = document.getElementById('ef-hero-input');
    var preview = document.getElementById('ef-hero-preview');
    if (!input || !preview) return;

    function render() {
      var items = parseExamText(input.value);
      var qs = items.map(function (q) {
        var opts = q.options.map(function (o) {
          return '<div style="font-size:13px;padding:2px 0;' + (o.is_correct ? 'color:var(--color-sky-deep);font-weight:600' : '') + '">' + escapeHtml(o.option_label + '. ' + o.content) + '</div>';
        }).join('');
        return '<div style="margin-bottom:14px"><div style="font-size:13px;font-weight:600;margin-bottom:4px">Câu ' + q.question_order + ': ' + escapeHtml(q.content) + '</div>' + opts + '</div>';
      }).join('');

      preview.innerHTML =
        '<div style="border-bottom:1px solid var(--color-hairline);padding-bottom:10px;margin-bottom:12px;display:flex;justify-content:space-between;align-items:center">' +
        '  <div><div style="font-size:11px;font-weight:700;color:var(--color-ink-soft)">TRƯỜNG THPT CHUYÊN CHU VĂN AN</div><div style="font-size:14px;font-weight:600">Kiểm tra 15 phút — Live Preview</div></div>' +
        '  <span class="badge badge-ink">' + items.length + ' câu</span>' +
        '</div>' + qs;
    }

    input.addEventListener('input', render);
  }

  /* 6. L-03 Split Exam Editor Live Preview & Paper Controls */
  function initExamEditor() {
    var rawTa = document.getElementById('ed-raw-text');
    var paperEl = document.getElementById('ed-live-paper');
    var parsedPane = document.getElementById('ed-pane-parsed');
    var statusEl = document.getElementById('ed-parse-status');
    var badgeEl = document.getElementById('ed-preview-badge');
    var paperSel = document.getElementById('ed-paper');
    var titleInput = document.getElementById('ed-title');
    if (!rawTa || !paperEl) return;

    function renderEditorPreview() {
      var questions = parseExamText(rawTa.value);
      var paperSize = paperSel ? paperSel.value : 'A4';
      var titleVal = titleInput ? titleInput.value : 'Bài kiểm tra';
      if (statusEl) {
        statusEl.textContent = 'Đã nhận diện ' + questions.length + ' câu hỏi hợp lệ';
      }
      if (badgeEl) {
        badgeEl.textContent = 'LIVE PREVIEW · ' + paperSize + ' · 1 CỘT';
      }

      if (parsedPane) {
        parsedPane.innerHTML = questions.map(function (q) {
          var optsHtml = q.options.map(function (o) {
            return '<div class="type-body-sm" style="padding:3px 8px;border-radius:4px;' +
              (o.is_correct ? 'background:var(--color-emerald-tint);color:var(--color-emerald);font-weight:600' : '') + '">' +
              escapeHtml(o.option_label + '. ' + o.content) + '</div>';
          }).join('');
          return '<div class="card" style="padding:12px;margin-bottom:8px">' +
            '<div class="flex justify-between items-center"><strong>Câu ' + q.question_order + '</strong><span class="badge badge-sky">' + q.question_type + '</span></div>' +
            '<div style="margin:6px 0;font-size:13px">' + escapeHtml(q.content) + '</div>' +
            optsHtml +
            (q.explanation ? '<div class="type-body-sm" style="margin-top:6px;color:var(--color-sky-deep)">Giải thích: ' + escapeHtml(q.explanation) + '</div>' : '') +
            '</div>';
        }).join('');
      }

      var paperBody = questions.map(function (q) {
        var opts = q.options.map(function (o) {
          return '<div style="font-size:13px;padding:2px 0;' + (o.is_correct ? 'color:var(--color-sky-deep);font-weight:600' : '') + '">' + escapeHtml(o.option_label + '. ' + o.content) + '</div>';
        }).join('');
        return '<div style="margin-bottom:14px"><div style="font-size:13px;font-weight:600;margin-bottom:4px">Câu ' + q.question_order + ': ' + escapeHtml(q.content) + '</div>' + opts + '</div>';
      }).join('');

      paperEl.innerHTML =
        '<div style="border-bottom:1px solid var(--color-hairline);padding-bottom:10px;margin-bottom:12px;display:flex;justify-content:space-between;align-items:center">' +
        '  <div><div style="font-size:11px;font-weight:700;color:var(--color-ink-soft)">MẪU ĐẦU ĐỀ CHUẨN (' + escapeHtml(paperSize) + ')</div><div style="font-size:14px;font-weight:600">' + escapeHtml(titleVal) + '</div></div>' +
        '  <span class="badge badge-ink">Mã 101</span>' +
        '</div>' + paperBody;
    }

    rawTa.addEventListener('input', renderEditorPreview);
    if (paperSel) paperSel.addEventListener('change', renderEditorPreview);
    if (titleInput) titleInput.addEventListener('input', renderEditorPreview);
    renderEditorPreview();
  }

  /* 7. L-07 OMR Answer Sheet Live Preview */
  function initAnswerSheetPreview() {
    var countSel = document.getElementById('omr-count');
    var paperSel = document.getElementById('omr-paper');
    var gridEl = document.getElementById('omr-preview-grid');
    var badgeEl = document.getElementById('omr-preview-badge');
    if (!countSel || !gridEl) return;

    function renderOmr() {
      var n = Number(countSel.value) || 40;
      var paper = paperSel ? paperSel.value : 'A4';
      if (badgeEl) badgeEl.textContent = 'LIVE PREVIEW · ' + paper + ' · ' + n + ' CÂU';
      var items = [];
      for (var i = 1; i <= n; i++) {
        items.push(
          '<div style="display:flex;align-items:center;gap:6px;font-size:12px;padding:3px 0">' +
          '<strong style="width:26px;text-align:right">' + i + '.</strong>' +
          '<span style="display:inline-flex;gap:4px">' +
          '<span class="badge badge-grey">A</span><span class="badge badge-grey">B</span><span class="badge badge-grey">C</span><span class="badge badge-grey">D</span>' +
          '</span></div>'
        );
      }
      gridEl.innerHTML = items.join('');
    }

    countSel.addEventListener('change', renderOmr);
    if (paperSel) paperSel.addEventListener('change', renderOmr);
    renderOmr();
  }

  /* 8. Student UI Toggle Helpers (S-05 Offline Bubble, S-06 Take Exam Palette) */
  function initStudentInteractive() {
    document.addEventListener('click', function (e) {
      var offBtn = e.target.closest('[data-off-q]');
      if (offBtn) {
        var q = offBtn.getAttribute('data-off-q');
        document.querySelectorAll('[data-off-q="' + q + '"]').forEach(function (b) {
          b.classList.remove('is-active');
        });
        offBtn.classList.add('is-active');
      }

      var flagBtn = e.target.closest('[data-flag-q]');
      if (flagBtn) {
        flagBtn.classList.toggle('is-active');
        flagBtn.textContent = flagBtn.classList.contains('is-active') ? 'Đã gắn cờ' : 'Xem lại';
      }

      var jumpBtn = e.target.closest('[data-jump-q]');
      if (jumpBtn) {
        var target = document.getElementById(jumpBtn.getAttribute('data-jump-q'));
        if (target) target.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    });
  }

  document.addEventListener('DOMContentLoaded', function () {
    initAppShell();
    initTabs();
    initModals();
    initToasts();
    initHeroPreview();
    initExamEditor();
    initAnswerSheetPreview();
    initStudentInteractive();
  });

  global.ExamFlowUI = {
    toast: toast,
    parseExamText: parseExamText
  };
})(window);
