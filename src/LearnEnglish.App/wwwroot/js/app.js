import { icon } from "./icons.js";
import { invoke, onEvent } from "./bridge.js";
import { stopAudio } from "./audioPlayer.js";
import { renderStudyView, stopStudyAudio } from "./views/studyView.js";
import { renderSmartcardView, unmountSmartcard } from "./views/smartcardView.js";
import { renderWeakWordsView } from "./views/weakWordsView.js";
import { renderStageManagerView } from "./views/stageManagerView.js";

const appEl = document.getElementById("app");
const modalRoot = document.getElementById("modal-root");
const toastRoot = document.getElementById("toast-root");

const state = {
  bootstrap: null,
  activeView: "stages", // "stages" | "weakWords" | "manager"
  activeStageNumber: 1,
  stageMode: "study", // "study" | "smartcard"
  managerStageNumber: null,
  renderSeq: 0
};

function escapeHtml(str) {
  return String(str ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function showToast(message, variant = "info", durationMs = 3800) {
  const el = document.createElement("div");
  el.className = `toast ${variant}`;
  el.textContent = message;
  toastRoot.appendChild(el);
  if (durationMs > 0) {
    setTimeout(() => el.remove(), durationMs);
  }
  return el;
}

function openModal(innerHtml, bindFn) {
  modalRoot.innerHTML = `<div class="modal-backdrop" role="dialog" aria-modal="true"><div class="modal-card">${innerHtml}</div></div>`;
  const backdrop = modalRoot.querySelector(".modal-backdrop");
  backdrop.addEventListener("click", (e) => {
    if (e.target === backdrop) closeModal();
  });
  bindFn?.(modalRoot.querySelector(".modal-card"));
}

function closeModal() {
  modalRoot.innerHTML = "";
}

function applyTheme(theme) {
  document.documentElement.setAttribute("data-theme", theme === "dark" ? "dark" : "light");
}

async function refreshBootstrap(preserveActiveStage = true) {
  state.bootstrap = await invoke("app:bootstrap");
  applyTheme(state.bootstrap.settings.theme);
  if (!preserveActiveStage || !state.bootstrap.stages.some((s) => s.stageNumber === state.activeStageNumber)) {
    state.activeStageNumber = state.bootstrap.unlockedStageNumber;
  }
}

function renderSidebar() {
  const b = state.bootstrap;
  const pct = b.totalStages > 0 ? Math.round((b.completedCount / b.totalStages) * 100) : 0;

  // Group stages by category while preserving order
  const groups = new Map();
  for (const s of b.stages) {
    const cat = s.category || "Khác";
    if (!groups.has(cat)) groups.set(cat, []);
    groups.get(cat).push(s);
  }

  let stagesHtml = "";
  for (const [cat, items] of groups.entries()) {
    stagesHtml += `
      <div>
        <div class="stage-group-title">${escapeHtml(cat)} (${items.length})</div>
        <div class="stage-group-items">
          ${items.map((s) => {
            const statusClass = s.isCompleted ? "completed" : s.isUnlocked ? "unlocked" : "locked";
            const statusIcon = s.isCompleted
              ? icon("check", "icon-sm")
              : s.isUnlocked
                ? String(s.stageNumber).padStart(2, "0")
                : icon("lock", "icon-sm");
            const isActive = state.activeView === "stages" && state.activeStageNumber === s.stageNumber;
            return `
              <button class="stage-item ${isActive ? "active" : ""} ${!s.isUnlocked ? "locked" : ""}"
                      data-select-stage="${s.stageNumber}"
                      data-unlocked="${s.isUnlocked ? "1" : "0"}">
                <span class="stage-status-icon ${statusClass}">${statusIcon}</span>
                <span class="stage-item-body">
                  <div class="stage-item-num">Giai đoạn ${String(s.stageNumber).padStart(2, "0")} · ${s.wordCount} từ</div>
                  <div class="stage-item-title">${escapeHtml(s.title)}</div>
                </span>
              </button>
            `;
          }).join("")}
        </div>
      </div>
    `;
  }

  return `
    <aside class="sidebar">
      <div class="sidebar-header">
        <div class="brand-row">
          <div class="brand-title">
            <img src="assets/app-icon.png" alt="LearnEnglish" class="brand-icon-img" />
            <span>LearnEnglish</span>
          </div>
          <div style="display:flex;gap:4px;">
            <button id="btn-theme-toggle" class="icon-btn" title="Đổi giao diện Sáng / Tối">
              ${b.settings.theme === "dark" ? icon("sun", "icon-sm") : icon("moon", "icon-sm")}
            </button>
            <button id="btn-open-settings" class="icon-btn" title="Cài đặt giọng đọc & học tập">
              ${icon("settings", "icon-sm")}
            </button>
          </div>
        </div>
        <div class="progress-summary">
          <div style="display:flex;justify-content:space-between;">
            <span>Hoàn thành <strong>${b.completedCount}/${b.totalStages}</strong> giai đoạn</span>
            <strong>${pct}%</strong>
          </div>
          <div class="progress-bar-track">
            <div class="progress-bar-fill" style="width:${pct}%"></div>
          </div>
        </div>
      </div>

      <nav class="nav-tabs" aria-label="Điều hướng chính">
        <button class="nav-tab ${state.activeView === "stages" ? "active" : ""}" data-nav="stages">
          <span class="nav-tab-left">${icon("layers", "icon-sm")} Lộ trình Giai đoạn</span>
          <span class="badge badge-teal">GĐ ${String(b.unlockedStageNumber).padStart(2, "0")}</span>
        </button>
        <button class="nav-tab ${state.activeView === "weakWords" ? "active" : ""}" data-nav="weakWords">
          <span class="nav-tab-left">${icon("bookmark", "icon-sm")} Từ hay quên</span>
          <span class="badge ${b.weakWordCount > 0 ? "badge-orange" : "badge-muted"}" id="sidebar-weak-badge">${b.weakWordCount}</span>
        </button>
        <button class="nav-tab ${state.activeView === "manager" ? "active" : ""}" data-nav="manager">
          <span class="nav-tab-left">${icon("sliders", "icon-sm")} Quản lý Giai đoạn</span>
          <span class="badge badge-muted">${b.totalStages}</span>
        </button>
      </nav>

      <div class="stage-list" id="sidebar-stage-list">${stagesHtml}</div>
    </aside>
  `;
}

async function renderWorkspace() {
  const seq = ++state.renderSeq;
  stopStudyAudio();
  unmountSmartcard();
  stopAudio();

  const b = state.bootstrap;
  const activeStageMeta = b.stages.find((s) => s.stageNumber === state.activeStageNumber);

  let headerTitle = "";
  let headerMeta = "";
  let headerRight = "";

  if (state.activeView === "stages" && activeStageMeta) {
    headerMeta = `Giai đoạn ${String(activeStageMeta.stageNumber).padStart(2, "0")} · ${escapeHtml(activeStageMeta.category)} · ${activeStageMeta.wordCount} từ ${activeStageMeta.isCompleted ? "· Đã hoàn thành" : ""}`;
    headerTitle = activeStageMeta.title;
    headerRight = `
      <div class="segmented" role="group" aria-label="Chế độ học">
        <button id="mode-study" class="${state.stageMode === "study" ? "active" : ""}">
          ${icon("book", "icon-sm")} Chế độ Đầy đủ
        </button>
        <button id="mode-smartcard" class="${state.stageMode === "smartcard" ? "active" : ""}">
          ${icon("sparkles", "icon-sm")} Smartcard
        </button>
      </div>
    `;
  } else if (state.activeView === "weakWords") {
    headerMeta = "Ôn tập tập trung các từ từng sai hoặc bấm Gợi ý";
    headerTitle = "Từ hay quên";
  } else {
    headerMeta = "Thêm giai đoạn, thêm/sửa từ vựng, tự lưu Markdown & tự tạo MP3 offline";
    headerTitle = "Quản lý Giai đoạn";
  }

  appEl.innerHTML = `
    ${renderSidebar()}
    <main class="workspace">
      <header class="workspace-header">
        <div class="header-title-group">
          <div class="header-meta">${headerMeta}</div>
          <h1 class="header-title">${escapeHtml(headerTitle)}</h1>
        </div>
        <div class="header-controls">${headerRight}</div>
      </header>
      <div class="workspace-body" id="workspace-body"></div>
    </main>
  `;

  bindShellEvents();

  const bodyEl = document.getElementById("workspace-body");

  try {
    if (state.activeView === "stages" && activeStageMeta) {
      if (state.stageMode === "study") {
        const stageDetail = await invoke("stage:get", { stageNumber: state.activeStageNumber, forManagement: false });
        if (seq !== state.renderSeq) return;
        renderStudyView(bodyEl, stageDetail, b.settings, {
          onRateChange: async (rate) => {
            try {
              const res = await invoke("settings:update", { playbackRate: rate });
              state.bootstrap.settings = res.settings;
              renderWorkspace();
            } catch (err) {
              showToast(err.message, "error");
            }
          },
          onGoSmartcard: () => {
            state.stageMode = "smartcard";
            renderWorkspace();
          },
          escapeHtml
        });
      } else {
        await renderSmartcardView(bodyEl, state.activeStageNumber, b.settings, {
          isWeakMode: false,
          onStageCompleted: async (res) => {
            await refreshBootstrap(true);
            if (res.nextStageNumber) {
              state.activeStageNumber = res.nextStageNumber;
              state.stageMode = "study";
            }
            renderWorkspace();
          },
          onWeakCountChanged: async () => {
            const latest = await invoke("app:bootstrap");
            state.bootstrap.weakWordCount = latest.weakWordCount;
            const badge = document.getElementById("sidebar-weak-badge");
            if (badge) {
              badge.textContent = String(latest.weakWordCount);
              badge.className = `badge ${latest.weakWordCount > 0 ? "badge-orange" : "badge-muted"}`;
            }
          },
          onSettingsChanged: (newSettings) => {
            state.bootstrap.settings = newSettings;
          },
          onShowToast: showToast,
          escapeHtml
        });
      }
    } else if (state.activeView === "weakWords") {
      await renderWeakWordsView(bodyEl, b.settings, {
        onWeakCountChanged: async () => {
          const latest = await invoke("app:bootstrap");
          state.bootstrap.weakWordCount = latest.weakWordCount;
          const badge = document.getElementById("sidebar-weak-badge");
          if (badge) {
            badge.textContent = String(latest.weakWordCount);
            badge.className = `badge ${latest.weakWordCount > 0 ? "badge-orange" : "badge-muted"}`;
          }
        },
        onShowToast: showToast,
        escapeHtml
      });
    } else if (state.activeView === "manager") {
      await renderStageManagerView(bodyEl, b, {
        selectedStageNumber: state.managerStageNumber,
        onSelectStage: (num) => {
          state.managerStageNumber = num;
          renderWorkspace();
        },
        onDataMutated: async (focusStageNum) => {
          await refreshBootstrap(true);
          state.managerStageNumber = focusStageNum;
          renderWorkspace();
        },
        onShowToast: showToast,
        openModal,
        closeModal,
        escapeHtml
      });
    }
  } catch (err) {
    if (seq === state.renderSeq) {
      showToast(err.message || "Không thể tải dữ liệu hiển thị.", "error");
    }
  }
}

function bindShellEvents() {
  document.getElementById("btn-theme-toggle")?.addEventListener("click", async () => {
    const nextTheme = state.bootstrap.settings.theme === "dark" ? "light" : "dark";
    const res = await invoke("settings:update", { theme: nextTheme });
    state.bootstrap.settings = res.settings;
    applyTheme(nextTheme);
    renderWorkspace();
  });

  document.getElementById("btn-open-settings")?.addEventListener("click", openSettingsModal);

  document.querySelectorAll("[data-nav]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      state.activeView = btn.dataset.nav;
      await refreshBootstrap(true);
      renderWorkspace();
    });
  });

  document.querySelectorAll("[data-select-stage]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const num = parseInt(btn.dataset.selectStage, 10);
      const unlocked = btn.dataset.unlocked === "1";
      if (!unlocked) {
        showToast(`Giai đoạn ${String(num).padStart(2, "0")} chưa mở khóa. Hãy hoàn thành Giai đoạn ${String(state.bootstrap.unlockedStageNumber).padStart(2, "0")} trước nhé!`, "accent");
        return;
      }
      state.activeView = "stages";
      state.activeStageNumber = num;
      renderWorkspace();
    });
  });

  document.getElementById("mode-study")?.addEventListener("click", () => {
    if (state.stageMode !== "study") {
      state.stageMode = "study";
      renderWorkspace();
    }
  });

  document.getElementById("mode-smartcard")?.addEventListener("click", () => {
    if (state.stageMode !== "smartcard") {
      state.stageMode = "smartcard";
      renderWorkspace();
    }
  });
}

function openSettingsModal() {
  const s = state.bootstrap.settings;
  const voices = state.bootstrap.availableVoices || [];
  openModal(`
    <div class="modal-header">
      <h2>Cài đặt học tập & Giọng đọc</h2>
      <button class="icon-btn" id="m-close">${icon("x")}</button>
    </div>
    <form id="settings-form" class="form-grid">
      <div class="form-field full">
        <label class="form-label">Giọng đọc Neural Anh–Mỹ (ưu tiên dùng MP3 đã lưu offline)</label>
        <select name="voice" class="select-input">
          ${voices.map((v) => `<option value="${escapeHtml(v.id)}" ${v.id === s.voice ? "selected" : ""}>${escapeHtml(v.label)}</option>`).join("")}
        </select>
        <span style="font-size:12.5px;color:var(--text-muted);">Đổi giọng không tự tải mạng khi đang học. Nếu giọng mới chưa có MP3, app tự dùng MP3 giọng mặc định hoặc bạn có thể bấm nút tạo bên dưới.</span>
      </div>
      <div class="form-field">
        <label class="form-label">Tốc độ nghe mặc định</label>
        <select name="playbackRate" class="select-input">
          <option value="1" ${s.playbackRate >= 0.9 ? "selected" : ""}>1.0x (Chuẩn)</option>
          <option value="0.75" ${s.playbackRate < 0.9 ? "selected" : ""}>0.75x (Chậm để soi IPA)</option>
        </select>
      </div>
      <div class="form-field">
        <label class="form-label">Khoảng nghỉ Shadowing (ms)</label>
        <input name="autoplayPauseMs" type="number" min="500" max="5000" step="250" class="text-input" value="${s.autoplayPauseMs}" />
      </div>
      <div class="form-field full">
        <label style="display:flex;align-items:center;gap:8px;font-weight:700;cursor:pointer;">
          <input type="checkbox" name="autoPlayOnAnswer" ${s.autoPlayOnAnswer !== false ? "checked" : ""} />
          Tự động phát âm khi trả lời xong 1 thẻ Smartcard
        </label>
      </div>
      <div class="form-field full" style="padding-top:8px;border-top:1px solid var(--border-subtle);flex-direction:row;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
        <button type="button" class="btn btn-outline btn-sm" id="btn-gen-all-voice">
          ${icon("volume", "icon-sm")} Tạo MP3 còn thiếu cho giọng đang chọn
        </button>
        <div style="display:flex;gap:8px;">
          <button type="button" class="btn btn-outline" id="m-cancel">Đóng</button>
          <button type="submit" class="btn btn-primary">Lưu cài đặt</button>
        </div>
      </div>
    </form>
  `, (modalEl) => {
    modalEl.querySelector("#m-close")?.addEventListener("click", closeModal);
    modalEl.querySelector("#m-cancel")?.addEventListener("click", closeModal);

    modalEl.querySelector("#btn-gen-all-voice")?.addEventListener("click", async () => {
      const selectedVoice = modalEl.querySelector("[name='voice']").value;
      const res = await invoke("manager:generateAllAudio", { voice: selectedVoice });
      if (res.audioJobStarted) {
        showToast(`Đang tạo ${res.missingAudioCount} MP3 cho giọng ${selectedVoice}...`, "accent");
      } else {
        showToast(`Giọng ${selectedVoice} đã có đủ ${res.totalAudioCount} file MP3!`, "success");
      }
      closeModal();
    });

    modalEl.querySelector("#settings-form")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const fd = new FormData(e.target);
      const res = await invoke("settings:update", {
        voice: fd.get("voice"),
        playbackRate: parseFloat(fd.get("playbackRate")),
        autoplayPauseMs: parseInt(fd.get("autoplayPauseMs"), 10),
        autoPlayOnAnswer: modalEl.querySelector("[name='autoPlayOnAnswer']").checked
      });
      state.bootstrap.settings = res.settings;
      closeModal();
      showToast("Đã lưu cài đặt.", "success");
      renderWorkspace();
    });
  });
}

// Live audio generation progress toast
let progressToastEl = null;
onEvent("audio:progress", async (ev) => {
  if (!progressToastEl || !document.body.contains(progressToastEl)) {
    progressToastEl = showToast("", "accent", 0);
  }
  if (!ev.isDone) {
    progressToastEl.textContent = `Đang tạo audio MP3: ${ev.completed}/${ev.total} (mới: ${ev.generated}${ev.failed > 0 ? `, lỗi: ${ev.failed}` : ""})...`;
  } else {
    progressToastEl.className = `toast ${ev.failed > 0 ? "error" : "success"}`;
    progressToastEl.textContent = ev.failed > 0
      ? `Tạo audio xong: thành công ${ev.generated}, lỗi ${ev.failed} (kiểm tra kết nối mạng rồi bấm "Tạo MP3 còn thiếu").`
      : `Đã tạo xong ${ev.generated} file MP3 offline!`;
    const ref = progressToastEl;
    progressToastEl = null;
    setTimeout(() => ref.remove(), 4500);

    await refreshBootstrap(true);
    if (!document.querySelector(".modal-backdrop") &&
        (state.activeView === "manager" || (state.activeView === "stages" && state.stageMode === "study"))) {
      renderWorkspace();
    }
  }
});

// Global Ctrl+1 / Ctrl+2 mode toggle
window.addEventListener("keydown", (e) => {
  if (document.querySelector(".modal-backdrop")) return;
  if (e.ctrlKey && e.key === "1" && state.activeView === "stages") {
    e.preventDefault();
    if (state.stageMode !== "study") {
      state.stageMode = "study";
      renderWorkspace();
    }
  } else if (e.ctrlKey && e.key === "2" && state.activeView === "stages") {
    e.preventDefault();
    if (state.stageMode !== "smartcard") {
      state.stageMode = "smartcard";
      renderWorkspace();
    }
  }
});

// Boot
(async () => {
  try {
    await refreshBootstrap(false);
    await renderWorkspace();
  } catch (err) {
    appEl.innerHTML = `<div style="padding:32px;color:var(--error);font-weight:700;">Lỗi khởi động ứng dụng: ${escapeHtml(err.message)}</div>`;
  }
})();
