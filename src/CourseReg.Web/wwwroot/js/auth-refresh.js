(() => {
  "use strict";

  const LOCK_NAME = "coursereg-auth-refresh";
  const CHANNEL_NAME = "coursereg-auth";
  const REFRESH_LEAD_SECONDS = 60;
  const RETRY_SECONDS = 30;
  const TIMER_TOLERANCE_MS = 1000;
  let inFlightRefresh = null;
  let refreshTimer = 0;
  let refreshDueAt = null;

  const channel = typeof BroadcastChannel === "function"
    ? new BroadcastChannel(CHANNEL_NAME)
    : null;

  function getCsrfToken() {
    const meta = document.querySelector('meta[name="request-verification-token"]');
    if (meta && meta.content) {
      return meta.content;
    }

    const input = document.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : "";
  }

  async function executeRefreshRequest() {
    // Tuyệt đối không lưu token vào localStorage hoặc sessionStorage; trình duyệt gửi cookie HttpOnly tự động.
    const csrfToken = getCsrfToken();
    const response = await fetch("/auth/refresh", {
      method: "POST",
      credentials: "same-origin",
      headers: {
        "Accept": "application/json",
        "X-CSRF-TOKEN": csrfToken
      }
    });

    if (response.ok) {
      const payload = await response.json().catch(() => null);
      const expiresInSeconds = payload ? payload.expiresInSeconds : null;
      scheduleRefresh(expiresInSeconds);
      if (channel) {
        channel.postMessage({ type: "refreshed", expiresInSeconds });
      }
      return "refreshed";
    }

    if (response.status === 401) {
      stopSchedule();
      if (channel) {
        channel.postMessage({ type: "session-expired" });
      }
      return "expired";
    }

    return "failed";
  }

  function refreshOnce() {
    if (inFlightRefresh) {
      return inFlightRefresh;
    }

    const run = () => executeRefreshRequest().catch(() => "failed");
    const promise = navigator.locks && typeof navigator.locks.request === "function"
      ? navigator.locks.request(LOCK_NAME, { mode: "exclusive" }, run)
      : run();

    inFlightRefresh = promise.finally(() => {
      inFlightRefresh = null;
    });

    return inFlightRefresh;
  }

  // Làm mới trước khi access JWT hết hạn. Tab ẩn chờ đến khi được mở lại để phiên bỏ quên vẫn hết hạn idle.
  function scheduleRefresh(expiresInSeconds) {
    if (!Number.isFinite(expiresInSeconds)) {
      return;
    }

    // Token hạn rất ngắn thì làm mới ở nửa vòng đời để không gọi liên tục.
    setRefreshDue(Math.max(expiresInSeconds - REFRESH_LEAD_SECONDS, expiresInSeconds / 2, 0));
  }

  function setRefreshDue(delaySeconds) {
    stopSchedule();
    refreshDueAt = Date.now() + delaySeconds * 1000;
    refreshTimer = window.setTimeout(refreshIfDue, delaySeconds * 1000);
  }

  function stopSchedule() {
    window.clearTimeout(refreshTimer);
    refreshDueAt = null;
  }

  async function refreshIfDue() {
    if (refreshDueAt === null || Date.now() + TIMER_TOLERANCE_MS < refreshDueAt || document.visibilityState !== "visible") {
      return;
    }

    if (await refreshOnce() === "failed") {
      setRefreshDue(RETRY_SECONDS);
    }
  }

  document.addEventListener("visibilitychange", refreshIfDue);

  if (channel) {
    channel.addEventListener("message", (event) => {
      if (event.data && event.data.type === "refreshed") {
        scheduleRefresh(event.data.expiresInSeconds);
      } else if (event.data && event.data.type === "session-expired") {
        stopSchedule();
      }
    });
  }

  const expiryMeta = document.querySelector('meta[name="access-expires-in"]');
  if (expiryMeta) {
    scheduleRefresh(Number.parseInt(expiryMeta.content, 10));
  }

  // Trang trung gian /auth/refresh: khôi phục phiên rồi quay lại trang cũ; lỗi tạm thời thì giữ nút Tiếp tục.
  const resume = document.querySelector("[data-session-resume]");
  if (resume) {
    refreshOnce().then((outcome) => {
      if (outcome === "refreshed") {
        window.location.replace(resume.dataset.returnUrl);
      } else if (outcome === "expired") {
        window.location.replace(resume.dataset.loginUrl);
      }
    });
  }

  // Ngăn gửi trùng biểu mẫu khi người dùng nhấn nhiều lần.
  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement) || !form.hasAttribute("data-disable-on-submit")) {
      return;
    }

    const submitButton = form.querySelector('button[type="submit"]');
    if (!submitButton) {
      return;
    }

    if (submitButton.disabled) {
      event.preventDefault();
      return;
    }

    submitButton.disabled = true;
    const submittingText = submitButton.getAttribute("data-submitting-text");
    if (submittingText) {
      submitButton.textContent = submittingText;
    }
  });

  window.CourseRegAuth = Object.freeze({
    refreshSession: async () => await refreshOnce() === "refreshed"
  });
})();
