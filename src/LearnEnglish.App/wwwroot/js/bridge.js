let seq = 1;
const pending = new Map();
const listeners = new Map();

function initListener() {
  if (!window.chrome || !window.chrome.webview) return;
  window.chrome.webview.addEventListener("message", (event) => {
    const msg = typeof event.data === "string" ? JSON.parse(event.data) : event.data;
    if (!msg) return;

    if (msg.event) {
      const set = listeners.get(msg.event);
      if (set) {
        for (const fn of set) {
          try { fn(msg.data); } catch (e) { console.error(e); }
        }
      }
      return;
    }

    if (msg.id && pending.has(msg.id)) {
      const { resolve, reject } = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.ok) {
        resolve(msg.data);
      } else {
        reject(new Error(msg.error || "Đã xảy ra lỗi không xác định."));
      }
    }
  });
}

initListener();

export function invoke(action, payload = {}) {
  return new Promise((resolve, reject) => {
    if (!window.chrome || !window.chrome.webview) {
      reject(new Error("WebView2 bridge không khả dụng."));
      return;
    }
    const id = `req_${seq++}_${Date.now()}`;
    pending.set(id, { resolve, reject });
    window.chrome.webview.postMessage({ id, action, payload });
  });
}

export function onEvent(eventName, handler) {
  if (!listeners.has(eventName)) {
    listeners.set(eventName, new Set());
  }
  listeners.get(eventName).add(handler);
  return () => listeners.get(eventName)?.delete(handler);
}
