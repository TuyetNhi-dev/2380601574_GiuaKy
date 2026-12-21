/* Tiện ích dùng chung cho giao diện TOEIC Reading (sinh viên + giảng viên) */
(function () {
  'use strict';

  function csrfToken() {
    var m = document.cookie.match(/(?:^|;\s*)XSRF-TOKEN=([^;]*)/);
    return m ? decodeURIComponent(m[1]) : '';
  }

  /**
   * Gọi API ABP. path: "StudentExam/SaveAnswer" (=> /api/services/app/...) hoặc URL bắt đầu bằng "/".
   * body: object (JSON), FormData, URLSearchParams hoặc undefined.
   * Trả về phần "result" của AjaxResponse; ném Error(message) nếu thất bại.
   */
  async function api(method, path, body) {
    var url = path.charAt(0) === '/' ? path : '/api/services/app/' + path;
    var opts = {
      method: method,
      credentials: 'same-origin',
      headers: {
        'X-XSRF-TOKEN': csrfToken(),
        'X-Requested-With': 'XMLHttpRequest',
        'Accept': 'application/json'
      }
    };
    if (body instanceof FormData || body instanceof URLSearchParams) {
      opts.body = body;
    } else if (body !== undefined) {
      opts.headers['Content-Type'] = 'application/json';
      opts.body = JSON.stringify(body);
    }

    var res;
    try {
      res = await fetch(url, opts);
    } catch (e) {
      throw new Error('Không kết nối được máy chủ. Vui lòng kiểm tra mạng.');
    }

    var data = null;
    try { data = await res.json(); } catch (e) { /* không phải JSON */ }

    if (data && data.__abp) {
      if (data.success) {
        if (data.result == null && data.targetUrl) return { targetUrl: data.targetUrl };
        return data.result;
      }
      if (data.unAuthorizedRequest) {
        window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(location.pathname + location.search);
      }
      var err = new Error((data.error && (data.error.message || data.error.details)) || 'Có lỗi xảy ra.');
      err.details = data.error && data.error.details;
      throw err;
    }
    if (!res.ok) throw new Error('Có lỗi xảy ra (mã ' + res.status + ').');
    return data;
  }

  function escapeHtml(s) {
    return String(s == null ? '' : s)
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }

  /** Hiển thị đoạn văn: tách đoạn, in đậm "To:/From:/Subject:" và tô màu vị trí [131]. */
  function passageHtml(text, pClass, markClass) {
    pClass = pClass || 'font-body text-body-lg text-on-surface text-pretty';
    markClass = markClass || 'font-headline text-primary';
    return String(text || '').split(/\n\s*\n/).map(function (block) {
      var html = block.split('\n').map(function (line) {
        var safe = escapeHtml(line);
        safe = safe.replace(/^(To|From|Subject|Date|Re|Cc):/i, '<strong class="font-semibold">$1:</strong>');
        return safe;
      }).join('<br>');
      html = html.replace(/\[(\d{3})\]/g, '<strong class="' + markClass + '">[$1]</strong>');
      return '<p class="' + pClass + '">' + html + '</p>';
    }).join('');
  }

  var toastTimer;
  function toast(message, kind) {
    var el = document.getElementById('toeic-toast');
    if (!el) {
      el = document.createElement('div');
      el.id = 'toeic-toast';
      el.setAttribute('role', 'status');
      el.className = 'fixed left-1/2 -translate-x-1/2 bottom-24 z-[60] max-w-[92vw] px-4 py-3 rounded-md shadow-lg font-body text-body-md';
      document.body.appendChild(el);
    }
    el.className = el.className.replace(/\b(bg|text)-(error|success|on-surface|surface)[\w-]*\b/g, '');
    el.className += kind === 'error' ? ' bg-error text-white' : kind === 'success' ? ' bg-success text-white' : ' bg-on-surface text-surface';
    el.textContent = message;
    el.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.hidden = true; }, 3500);
  }

  function icons() {
    if (window.lucide) window.lucide.createIcons();
  }

  document.addEventListener('DOMContentLoaded', icons);

  window.toeic = { api: api, escapeHtml: escapeHtml, passageHtml: passageHtml, toast: toast, icons: icons };
})();
