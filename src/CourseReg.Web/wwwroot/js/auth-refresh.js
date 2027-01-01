(() => {
  "use strict";

  const LOCK_NAME = "coursereg-auth-refresh";
  const CHANNEL_NAME = "coursereg-auth";
  let inFlightRefresh = null;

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
      if (channel) {
        channel.postMessage({ type: "refreshed", expiresAtUtc: payload ? payload.expiresAtUtc : null });
      }
      return true;
    }

    if (response.status === 401) {
      if (channel) {
        channel.postMessage({ type: "session-expired" });
      }
      return false;
    }

    return false;
  }

  function refreshSessionSingleFlight() {
    if (inFlightRefresh) {
      return inFlightRefresh;
    }

    const run = () => executeRefreshRequest();
    const promise = navigator.locks && typeof navigator.locks.request === "function"
      ? navigator.locks.request(LOCK_NAME, { mode: "exclusive" }, run)
      : run();

    inFlightRefresh = promise.finally(() => {
      inFlightRefresh = null;
    });

    return inFlightRefresh;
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
    refreshSession: refreshSessionSingleFlight
  });
})();
