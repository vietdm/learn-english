import { icon } from "../icons.js";
import { invoke } from "../bridge.js";
import { toggleButtonAudio } from "../audioPlayer.js";

export async function renderStageManagerView(container, bootstrap, {
  selectedStageNumber,
  onSelectStage,
  onDataMutated,
  onShowToast,
  openModal,
  closeModal,
  escapeHtml
}) {
  const stages = bootstrap.stages || [];
  let activeNum = selectedStageNumber || (stages.length > 0 ? stages[stages.length - 1].stageNumber : null);
  let activeDetail = null;

  if (activeNum) {
    try {
      activeDetail = await invoke("stage:get", { stageNumber: activeNum, forManagement: true });
    } catch {
      activeDetail = null;
    }
  }

  const stageRowsHtml = stages.map((s) => {
    const audioFull = s.audioTotal > 0 && s.audioReady >= s.audioTotal;
    const badgeClass = audioFull ? "badge-green" : "badge-orange";
    return `
      <button class="manager-stage-row ${s.stageNumber === activeNum ? "active" : ""}" data-mgr-stage="${s.stageNumber}">
        <div style="min-width:0;">
          <div style="font-size:11.5px;font-weight:800;color:var(--text-subtle);">GĐ ${String(s.stageNumber).padStart(2, "0")} · ${escapeHtml(s.category)}</div>
          <div style="font-weight:800;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;max-width:175px;">${escapeHtml(s.title)}</div>
        </div>
        <div style="display:flex;flex-direction:column;align-items:flex-end;gap:4px;">
          <span class="badge badge-muted">${s.wordCount} từ</span>
          <span class="badge ${badgeClass}">${s.audioReady}/${s.audioTotal} MP3</span>
        </div>
      </button>
    `;
  }).join("");

  let detailHtml = `<div class="empty-state">Chọn một giai đoạn bên trái hoặc bấm <strong>Thêm Giai đoạn mới</strong>.</div>`;
  if (activeDetail) {
    const missingCount = Math.max(0, activeDetail.audioTotal - activeDetail.audioReady);
    detailHtml = `
      <div class="panel-card" style="margin-bottom:16px;">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;margin-bottom:14px;">
          <div>
            <div style="font-size:12px;font-weight:800;color:var(--primary);text-transform:uppercase;">
              Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")} · File: data/stages/stage-${String(activeDetail.stageNumber).padStart(2, "0")}.md
            </div>
            <h3 style="margin:2px 0 0;font-size:20px;font-weight:800;">${escapeHtml(activeDetail.title)}</h3>
          </div>
          <div style="display:flex;gap:8px;flex-wrap:wrap;">
            ${missingCount > 0 ? `
              <button id="btn-gen-stage-audio" class="btn btn-accent btn-sm">
                ${icon("volume", "icon-sm")} Tạo ${missingCount} MP3 còn thiếu
              </button>
            ` : `<span class="badge badge-green" style="padding:6px 12px;">Đủ ${activeDetail.audioReady}/${activeDetail.audioTotal} MP3 offline</span>`}
            <button id="btn-edit-stage-meta" class="btn btn-outline btn-sm">${icon("edit", "icon-sm")} Sửa thông tin</button>
            <button id="btn-delete-stage" class="btn btn-danger btn-sm">${icon("trash", "icon-sm")} Xóa giai đoạn</button>
          </div>
        </div>

        <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;padding-top:12px;border-top:1px solid var(--border-subtle);">
          <div style="font-size:14px;font-weight:700;color:var(--text-secondary);">
            Danh sách từ vựng (${activeDetail.words.length} từ) — Thêm/sửa sẽ tự lưu Markdown & tự tạo MP3 ngay
          </div>
          <div style="display:flex;gap:8px;">
            <button id="btn-bulk-import" class="btn btn-outline btn-sm">${icon("upload", "icon-sm")} Dán bảng Markdown</button>
            <button id="btn-add-word" class="btn btn-primary btn-sm">${icon("plus", "icon-sm")} Thêm từ mới</button>
          </div>
        </div>
      </div>

      <div class="panel-card" style="overflow-x:auto;">
        ${activeDetail.words.length === 0
          ? `<div style="text-align:center;padding:32px;color:var(--text-muted);">Chưa có từ nào trong giai đoạn này. Bấm <strong>Thêm từ mới</strong> hoặc <strong>Dán bảng Markdown</strong>.</div>`
          : `
            <table class="word-table">
              <thead>
                <tr>
                  <th style="width:42px;">#</th>
                  <th>Từ / IPA</th>
                  <th>Nghĩa tiếng Việt</th>
                  <th>Câu ví dụ</th>
                  <th style="width:92px;">Audio</th>
                  <th style="width:92px;">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                ${activeDetail.words.map((w) => `
                  <tr>
                    <td style="font-weight:800;color:var(--text-subtle);">${w.index}</td>
                    <td>
                      <div style="font-weight:800;">${escapeHtml(w.term)}</div>
                      <div style="font-family:var(--font-ipa);font-size:13px;color:var(--primary);">${escapeHtml(w.ipa)}</div>
                    </td>
                    <td>${escapeHtml(w.meaningVi)}</td>
                    <td>
                      <div style="font-weight:600;">${escapeHtml(w.exampleEn)}</div>
                      <div style="font-style:italic;color:var(--text-muted);font-size:13px;">${escapeHtml(w.exampleVi)}</div>
                    </td>
                    <td>
                      <div style="display:flex;gap:4px;">
                        <button class="play-btn ${w.termAudioUrl ? "" : "fallback-only"}"
                                data-play-url="${escapeHtml(w.termAudioUrl || "")}" data-play-text="${escapeHtml(w.term)}"
                                title="Nghe từ">${icon("volume", "icon-sm")}</button>
                        ${w.exampleEn ? `
                          <button class="play-btn ${w.exampleAudioUrl ? "" : "fallback-only"}"
                                  data-play-url="${escapeHtml(w.exampleAudioUrl || "")}" data-play-text="${escapeHtml(w.exampleEn)}"
                                  title="Nghe ví dụ">${icon("play", "icon-sm")}</button>
                        ` : ""}
                      </div>
                    </td>
                    <td>
                      <div style="display:flex;gap:4px;">
                        <button class="icon-btn" data-edit-word="${escapeHtml(w.id)}" title="Sửa từ">${icon("edit", "icon-sm")}</button>
                        <button class="icon-btn" style="color:var(--error);" data-del-word="${escapeHtml(w.id)}" title="Xóa từ">${icon("trash", "icon-sm")}</button>
                      </div>
                    </td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
          `}
      </div>
    `;
  }

  container.innerHTML = `
    <div class="workspace-inner view-enter" style="max-width:1200px;">
      <div class="manager-grid">
        <div class="panel-card">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px;">
            <strong style="font-size:15px;">Tất cả giai đoạn (${stages.length})</strong>
            <button id="btn-create-stage" class="btn btn-primary btn-sm">${icon("plus", "icon-sm")} Giai đoạn mới</button>
          </div>
          <div class="manager-stage-list">${stageRowsHtml}</div>
        </div>
        <div id="manager-detail-pane" class="view-enter">${detailHtml}</div>
      </div>
    </div>
  `;

  container.querySelectorAll("[data-mgr-stage]").forEach((btn) => {
    btn.addEventListener("click", () => {
      onSelectStage(parseInt(btn.dataset.mgrStage, 10));
    });
  });

  container.querySelectorAll("[data-play-text]").forEach((btn) => {
    btn.addEventListener("click", () => {
      toggleButtonAudio(btn, {
        url: btn.dataset.playUrl || null,
        text: btn.dataset.playText,
        rate: bootstrap.settings?.playbackRate || 1.0
      });
    });
  });

  container.querySelector("#btn-create-stage")?.addEventListener("click", () => {
    openStageModal(null);
  });

  container.querySelector("#btn-edit-stage-meta")?.addEventListener("click", () => {
    if (activeDetail) openStageModal(activeDetail);
  });

  container.querySelector("#btn-delete-stage")?.addEventListener("click", async () => {
    if (!activeDetail) return;
    openModal(`
      <div class="modal-header">
        <h2>Xóa Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")}?</h2>
        <button class="icon-btn" id="m-close">${icon("x")}</button>
      </div>
      <p style="margin:0;color:var(--text-secondary);">
        Thao tác này sẽ xóa file <code>data/stages/stage-${String(activeDetail.stageNumber).padStart(2, "0")}.md</code> (${activeDetail.words.length} từ) trong thư mục dự án. Không thể hoàn tác.
      </p>
      <div style="display:flex;justify-content:flex-end;gap:10px;">
        <button class="btn btn-outline" id="m-cancel">Hủy</button>
        <button class="btn btn-danger" id="m-confirm-del">${icon("trash", "icon-sm")} Xác nhận xóa</button>
      </div>
    `, (modalEl) => {
      modalEl.querySelector("#m-close")?.addEventListener("click", closeModal);
      modalEl.querySelector("#m-cancel")?.addEventListener("click", closeModal);
      modalEl.querySelector("#m-confirm-del")?.addEventListener("click", async () => {
        await invoke("manager:deleteStage", { stageNumber: activeDetail.stageNumber });
        closeModal();
        onShowToast?.(`Đã xóa Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")}.`, "success");
        onDataMutated(null);
      });
    });
  });

  container.querySelector("#btn-gen-stage-audio")?.addEventListener("click", async () => {
    if (!activeDetail) return;
    const res = await invoke("manager:generateStageAudio", { stageNumber: activeDetail.stageNumber });
    if (res.audioJobStarted) {
      onShowToast?.(`Đang tạo ${res.missingAudioCount} file MP3 cho Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")}...`, "accent");
    } else {
      onShowToast?.("Giai đoạn này đã có đủ toàn bộ file MP3.", "success");
    }
  });

  container.querySelector("#btn-add-word")?.addEventListener("click", () => {
    if (activeDetail) openWordModal(null);
  });

  container.querySelectorAll("[data-edit-word]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const w = activeDetail?.words.find((x) => x.id === btn.dataset.editWord);
      if (w) openWordModal(w);
    });
  });

  container.querySelectorAll("[data-del-word]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      if (!activeDetail) return;
      await invoke("manager:deleteWord", { stageNumber: activeDetail.stageNumber, wordId: btn.dataset.delWord });
      onShowToast?.("Đã xóa từ vựng và cập nhật file Markdown.", "success");
      onDataMutated(activeDetail.stageNumber);
    });
  });

  container.querySelector("#btn-bulk-import")?.addEventListener("click", () => {
    if (!activeDetail) return;
    let previewWords = [];
    openModal(`
      <div class="modal-header">
        <h2>Dán bảng Markdown vào Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")}</h2>
        <button class="icon-btn" id="m-close">${icon("x")}</button>
      </div>
      <div class="form-field">
        <label class="form-label">Dán bảng Markdown từ Gemini (định dạng 5 cột giống repo learn-english)</label>
        <textarea id="bulk-md" class="text-area" rows="8" placeholder="| 1 | **deploy** | /dɪˈplɔɪ/ | triển khai | We deploy daily.<br> *Chúng tôi triển khai hằng ngày.* |"></textarea>
      </div>
      <div style="display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">
        <label style="display:flex;align-items:center;gap:8px;font-size:13.5px;font-weight:700;cursor:pointer;">
          <input type="checkbox" id="bulk-replace" /> Thay thế toàn bộ từ hiện có trong giai đoạn
        </label>
        <button class="btn btn-outline btn-sm" id="btn-bulk-preview">Xem trước kết quả tách</button>
      </div>
      <div id="bulk-preview-box" style="font-size:13.5px;color:var(--text-muted);"></div>
      <div style="display:flex;justify-content:flex-end;gap:10px;">
        <button class="btn btn-outline" id="m-cancel">Hủy</button>
        <button class="btn btn-primary" id="btn-bulk-submit">${icon("upload", "icon-sm")} Lưu & Tự tạo MP3</button>
      </div>
    `, (modalEl) => {
      modalEl.querySelector("#m-close")?.addEventListener("click", closeModal);
      modalEl.querySelector("#m-cancel")?.addEventListener("click", closeModal);
      const previewEl = modalEl.querySelector("#bulk-preview-box");
      const textEl = modalEl.querySelector("#bulk-md");

      const runPreview = async () => {
        const res = await invoke("manager:previewBulkMarkdown", {
          stageNumber: activeDetail.stageNumber,
          markdown: textEl.value
        });
        previewWords = res.words || [];
        previewEl.innerHTML = previewWords.length === 0
          ? `<span style="color:var(--error);">Chưa nhận diện được dòng bảng Markdown hợp lệ nào.</span>`
          : `<span style="color:var(--success);font-weight:700;">Nhận diện được ${previewWords.length} từ hợp lệ:</span> ${previewWords.slice(0, 6).map((x) => escapeHtml(x.term)).join(", ")}${previewWords.length > 6 ? "..." : ""}`;
      };

      modalEl.querySelector("#btn-bulk-preview")?.addEventListener("click", runPreview);
      modalEl.querySelector("#btn-bulk-submit")?.addEventListener("click", async () => {
        try {
          const res = await invoke("manager:bulkImportWords", {
            stageNumber: activeDetail.stageNumber,
            markdown: textEl.value,
            replaceExisting: modalEl.querySelector("#bulk-replace").checked
          });
          closeModal();
          onShowToast?.(
            res.audioJobStarted
              ? `Đã lưu ${res.importedCount} từ vào Markdown và đang tạo ${res.missingAudioCount} MP3...`
              : `Đã lưu ${res.importedCount} từ vào Markdown!`,
            "success"
          );
          onDataMutated(activeDetail.stageNumber);
        } catch (err) {
          onShowToast?.(err.message, "error");
        }
      });
    });
  });

  function openStageModal(existing) {
    const isEdit = Boolean(existing);
    openModal(`
      <div class="modal-header">
        <h2>${isEdit ? `Sửa Giai đoạn ${String(existing.stageNumber).padStart(2, "0")}` : "Tạo Giai đoạn mới"}</h2>
        <button class="icon-btn" id="m-close">${icon("x")}</button>
      </div>
      <form id="stage-form" class="form-grid">
        <div class="form-field full">
          <label class="form-label">Tên giai đoạn *</label>
          <input name="title" class="text-input" required value="${escapeHtml(existing?.title || "")}" placeholder="Ví dụ: System Design & Caching" />
        </div>
        <div class="form-field full">
          <label class="form-label">Nhóm chủ đề</label>
          <input name="category" class="text-input" value="${escapeHtml(existing?.category || "Tự thêm")}" placeholder="Đời sống / Công nghệ / Tự thêm" />
        </div>
        <div class="form-field full">
          <label class="form-label">Câu mẫu tiếng Anh (tùy chọn — sẽ tự tạo MP3)</label>
          <input name="sampleEn" class="text-input" value="${escapeHtml(existing?.sample?.en || "")}" placeholder="Cache hot keys to reduce database load." />
        </div>
        <div class="form-field full">
          <label class="form-label">Dịch câu mẫu tiếng Việt</label>
          <input name="sampleVi" class="text-input" value="${escapeHtml(existing?.sample?.vi || "")}" placeholder="Lưu bộ nhớ đệm các khóa hay dùng để giảm tải CSDL." />
        </div>
        <div class="form-field full">
          <label class="form-label">Hướng dẫn thực hành (tiếng Việt)</label>
          <input name="practiceInstructionVi" class="text-input" value="${escapeHtml(existing?.practice?.instructionVi || "")}" />
        </div>
        <div class="form-field full">
          <label class="form-label">Gợi ý chủ đề thực hành (tiếng Anh)</label>
          <input name="practicePromptEn" class="text-input" value="${escapeHtml(existing?.practice?.promptEn || "")}" />
        </div>
        <div class="form-field full" style="flex-direction:row;justify-content:flex-end;gap:10px;margin-top:6px;">
          <button type="button" class="btn btn-outline" id="m-cancel">Hủy</button>
          <button type="submit" class="btn btn-primary">${isEdit ? "Lưu thay đổi" : "Tạo Giai đoạn"}</button>
        </div>
      </form>
    `, (modalEl) => {
      modalEl.querySelector("#m-close")?.addEventListener("click", closeModal);
      modalEl.querySelector("#m-cancel")?.addEventListener("click", closeModal);
      modalEl.querySelector("#stage-form")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const fd = new FormData(e.target);
        const payload = {
          title: fd.get("title"),
          category: fd.get("category"),
          sampleEn: fd.get("sampleEn"),
          sampleVi: fd.get("sampleVi"),
          practiceInstructionVi: fd.get("practiceInstructionVi"),
          practicePromptEn: fd.get("practicePromptEn")
        };
        try {
          let res;
          if (isEdit) {
            res = await invoke("manager:updateStage", { stageNumber: existing.stageNumber, ...payload });
          } else {
            res = await invoke("manager:createStage", payload);
          }
          closeModal();
          onShowToast?.(isEdit ? "Đã cập nhật Giai đoạn." : `Đã tạo Giai đoạn ${String(res.stage.stageNumber).padStart(2, "0")}!`, "success");
          onDataMutated(res.stage.stageNumber);
        } catch (err) {
          onShowToast?.(err.message, "error");
        }
      });
    });
  }

  function openWordModal(existingWord) {
    const isEdit = Boolean(existingWord);
    openModal(`
      <div class="modal-header">
        <h2>${isEdit ? "Sửa từ vựng" : `Thêm từ mới vào Giai đoạn ${String(activeDetail.stageNumber).padStart(2, "0")}`}</h2>
        <button class="icon-btn" id="m-close">${icon("x")}</button>
      </div>
      <form id="word-form" class="form-grid">
        <div class="form-field">
          <label class="form-label">Từ hoặc cụm từ (EN) *</label>
          <input name="term" class="text-input" required value="${escapeHtml(existingWord?.term || "")}" placeholder="latency" />
        </div>
        <div class="form-field">
          <label class="form-label">Phiên âm IPA (Anh–Mỹ)</label>
          <input name="ipa" class="text-input" style="font-family:var(--font-ipa);" value="${escapeHtml(existingWord?.ipa || "")}" placeholder="/ˈleɪtənsi/" />
        </div>
        <div class="form-field full">
          <label class="form-label">Nghĩa tiếng Việt *</label>
          <input name="meaningVi" class="text-input" required value="${escapeHtml(existingWord?.meaningVi || "")}" placeholder="độ trễ" />
        </div>
        <div class="form-field full">
          <label class="form-label">Câu ví dụ tiếng Anh (sẽ tự tạo MP3 khi lưu)</label>
          <input name="exampleEn" class="text-input" value="${escapeHtml(existingWord?.exampleEn || "")}" placeholder="Caching lowers API latency." />
        </div>
        <div class="form-field full">
          <label class="form-label">Bản dịch câu ví dụ (tiếng Việt)</label>
          <input name="exampleVi" class="text-input" value="${escapeHtml(existingWord?.exampleVi || "")}" placeholder="Bộ nhớ đệm giúp giảm độ trễ của API." />
        </div>
        <div class="form-field full" style="flex-direction:row;justify-content:flex-end;gap:10px;margin-top:6px;">
          <button type="button" class="btn btn-outline" id="m-cancel">Hủy</button>
          <button type="submit" class="btn btn-primary">${icon("sparkles", "icon-sm")} Lưu & Tự tạo MP3</button>
        </div>
      </form>
    `, (modalEl) => {
      modalEl.querySelector("#m-close")?.addEventListener("click", closeModal);
      modalEl.querySelector("#m-cancel")?.addEventListener("click", closeModal);
      modalEl.querySelector("#word-form")?.addEventListener("submit", async (e) => {
        e.preventDefault();
        const fd = new FormData(e.target);
        try {
          const res = await invoke("manager:upsertWord", {
            stageNumber: activeDetail.stageNumber,
            wordId: existingWord?.id || null,
            term: fd.get("term"),
            ipa: fd.get("ipa"),
            meaningVi: fd.get("meaningVi"),
            exampleEn: fd.get("exampleEn"),
            exampleVi: fd.get("exampleVi")
          });
          closeModal();
          onShowToast?.(
            res.audioJobStarted
              ? `Đã lưu từ vào Markdown & đang tự tạo ${res.missingAudioCount} file MP3...`
              : "Đã lưu từ vào Markdown (MP3 đã có sẵn).",
            "success"
          );
          onDataMutated(activeDetail.stageNumber);
        } catch (err) {
          onShowToast?.(err.message, "error");
        }
      });
    });
  }
}
