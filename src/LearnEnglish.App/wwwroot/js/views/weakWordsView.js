import { icon } from "../icons.js";
import { invoke } from "../bridge.js";
import { toggleButtonAudio } from "../audioPlayer.js";
import { renderSmartcardView, unmountSmartcard } from "./smartcardView.js";

export async function renderWeakWordsView(container, settings, { onWeakCountChanged, onShowToast, escapeHtml }) {
  unmountSmartcard();
  let mode = "list"; // "list" | "drill"

  async function drawList() {
    const res = await invoke("weakWords:list");
    const items = res.items || [];

    if (mode === "drill") {
      container.innerHTML = `
        <div class="workspace-inner">
          <div style="margin-bottom:16px;">
            <button id="btn-back-weak-list" class="btn btn-outline btn-sm">← Quay lại danh sách Từ hay quên</button>
          </div>
          <div id="weak-drill-root"></div>
        </div>
      `;
      container.querySelector("#btn-back-weak-list")?.addEventListener("click", () => {
        unmountSmartcard();
        mode = "list";
        drawList();
      });
      await renderSmartcardView(container.querySelector("#weak-drill-root"), 0, settings, {
        isWeakMode: true,
        onWeakCountChanged,
        onShowToast,
        escapeHtml
      });
      return;
    }

    const listHtml = items.length === 0
      ? `<div class="empty-state">
           <div style="font-size:18px;font-weight:800;color:var(--text-primary);margin-bottom:6px;">Chưa có từ hay quên nào</div>
           <div>Những từ bạn gõ sai hoặc bấm Gợi ý trong Smartcard sẽ tự gom vào đây để bạn ôn tập nhanh.</div>
         </div>`
      : `<div class="vocab-list">
           ${items.map((w, idx) => `
             <article class="vocab-card">
               <div class="vocab-index">${String(idx + 1).padStart(2, "0")}</div>
               <div>
                 <div class="vocab-term-row">
                   <span class="vocab-term">${escapeHtml(w.term)}</span>
                   <button class="play-btn" data-play-url="${escapeHtml(w.termAudioUrl || "")}" data-play-text="${escapeHtml(w.term)}" title="Nghe phát âm">
                     ${icon("volume", "icon-sm")}
                   </button>
                   <span class="badge badge-teal">GĐ ${String(w.stageNumber).padStart(2, "0")}</span>
                   <span class="badge badge-orange">Sai/Gợi ý: ${w.missCount} lần</span>
                 </div>
                 ${w.ipa ? `<div class="ipa-pill">${escapeHtml(w.ipa)}</div>` : ""}
                 <div class="vocab-meaning">${escapeHtml(w.meaningVi)}</div>
               </div>
               <div class="vocab-example-box" style="justify-content:space-between;">
                 <div style="display:flex;gap:10px;align-items:flex-start;">
                   <button class="play-btn" data-play-url="${escapeHtml(w.exampleAudioUrl || "")}" data-play-text="${escapeHtml(w.exampleEn)}" title="Nghe câu ví dụ">
                     ${icon("play", "icon-sm")}
                   </button>
                   <div>
                     <div class="vocab-example-en">${escapeHtml(w.exampleEn || "")}</div>
                     <div class="vocab-example-vi">${escapeHtml(w.exampleVi || "")}</div>
                   </div>
                 </div>
                 <button class="btn btn-outline btn-sm" data-dismiss-id="${escapeHtml(w.id)}" title="Đánh dấu đã thuộc và gỡ khỏi danh sách">
                   ${icon("check", "icon-sm")} Đã thuộc
                 </button>
               </div>
             </article>
           `).join("")}
         </div>`;

    container.innerHTML = `
      <div class="workspace-inner view-enter">
        <div class="study-toolbar">
          <div style="font-size:14px;color:var(--text-secondary);font-weight:700;">
            Tổng cộng <strong>${items.length}</strong> từ cần ôn kỹ · Một từ tự động tốt nghiệp khi bạn nhớ sạch ngay lần đầu tiên trong phiên ôn.
          </div>
          <button id="btn-start-weak-drill" class="btn btn-accent btn-sm" ${items.length === 0 ? "disabled" : ""}>
            ${icon("sparkles", "icon-sm")} Ôn tập bằng Smartcard
          </button>
        </div>
        ${listHtml}
      </div>
    `;

    container.querySelector("#btn-start-weak-drill")?.addEventListener("click", () => {
      mode = "drill";
      drawList();
    });

    container.querySelectorAll("[data-play-text]").forEach((btn) => {
      btn.addEventListener("click", () => {
        toggleButtonAudio(btn, {
          url: btn.dataset.playUrl || null,
          text: btn.dataset.playText,
          rate: settings.playbackRate
        });
      });
    });

    container.querySelectorAll("[data-dismiss-id]").forEach((btn) => {
      btn.addEventListener("click", async () => {
        await invoke("weakWords:dismiss", { wordId: btn.dataset.dismissId });
        onWeakCountChanged?.();
        onShowToast?.("Đã gỡ từ khỏi danh sách Từ hay quên.", "success");
        drawList();
      });
    });
  }

  await drawList();
}
