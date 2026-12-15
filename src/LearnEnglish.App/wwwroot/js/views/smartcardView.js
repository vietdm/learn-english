import { icon } from "../icons.js";
import { invoke } from "../bridge.js";
import { playAudio, toggleButtonAudio, stopAudio } from "../audioPlayer.js";

let activeKeydownHandler = null;

export function unmountSmartcard() {
  if (activeKeydownHandler) {
    window.removeEventListener("keydown", activeKeydownHandler);
    activeKeydownHandler = null;
  }
  stopAudio();
}

export async function renderSmartcardView(container, stageNumber, settings, {
  isWeakMode = false,
  onBackToStudy,
  onStageCompleted,
  onWeakCountChanged,
  onShowToast,
  escapeHtml
}) {
  unmountSmartcard();

  const sessionDirection = "mixed";
  let session = null;
  let wordsById = new Map();
  let totalWords = 0;
  let canCompleteStage = false;
  let isStageCompleted = false;

  // Per-card transient UI state
  let phase = "prompt"; // "prompt" | "revealed" | "feedback"
  let hintData = null;
  let lastResult = null;
  let answeredWord = null;
  let revealFuzzyScore = null;
  let typedInput = "";
  let isBusy = false;

  async function loadSession(forceRestart = false) {
    phase = "prompt";
    hintData = null;
    lastResult = null;
    answeredWord = null;
    revealFuzzyScore = null;
    typedInput = "";

    if (isWeakMode) {
      const res = await invoke("weakWords:startSession", { direction: sessionDirection, shuffle: true });
      session = res.session;
      wordsById = new Map(res.words.map((w) => [w.id, w]));
      totalWords = res.words.length;
      canCompleteStage = false;
      isStageCompleted = false;
    } else {
      const res = await invoke("smartcard:start", { stageNumber, direction: sessionDirection, shuffle: true, forceRestart });
      session = res.session;
      wordsById = new Map(res.stage.words.map((w) => [w.id, w]));
      totalWords = res.totalWords;
      canCompleteStage = res.canCompleteStage;
      isStageCompleted = res.isCompleted;
    }
    draw();
  }

  function currentWord() {
    if (!session || !session.queueWordIds || session.queueWordIds.length === 0) return null;
    return wordsById.get(session.queueWordIds[0]) || null;
  }

  function currentCardDirection(word) {
    if (!word) return "vi-to-en";
    const mapped = session?.cardDirections?.[word.id];
    return mapped === "en-to-vi" ? "en-to-vi" : "vi-to-en";
  }

  async function handleHint() {
    const w = currentWord();
    if (!w || phase === "feedback" || isBusy) return;
    isBusy = true;
    try {
      const cardDir = currentCardDirection(w);
      const action = isWeakMode ? "weakWords:hint" : "smartcard:hint";
      const payload = isWeakMode
        ? { direction: sessionDirection, wordId: w.id }
        : { stageNumber, direction: sessionDirection, wordId: w.id };

      hintData = await invoke(action, payload);
      session = hintData.session;
      onWeakCountChanged?.();
      if (cardDir === "en-to-vi" || hintData.hintStep >= 2) {
        playAudio({ url: w.termAudioUrl, text: w.term, rate: settings.playbackRate });
      }
      draw();
    } catch (err) {
      onShowToast?.(err.message, "error");
    } finally {
      isBusy = false;
    }
  }

  async function handleViToEnSubmit() {
    const w = currentWord();
    if (!w || isBusy) return;
    isBusy = true;
    try {
      const inputEl = container.querySelector("#sc-input");
      typedInput = inputEl ? inputEl.value : typedInput;
      answeredWord = w;

      const action = isWeakMode ? "weakWords:submitViToEn" : "smartcard:submitViToEn";
      const payload = isWeakMode
        ? { wordId: w.id, answer: typedInput, sessionDirection }
        : { stageNumber, wordId: w.id, answer: typedInput, sessionDirection };

      lastResult = await invoke(action, payload);
      session = lastResult.session;
      canCompleteStage = lastResult.canCompleteStage;
      phase = "feedback";
      onWeakCountChanged?.();

      if (settings.autoPlayOnAnswer !== false) {
        playAudio({ url: w.termAudioUrl, text: w.term, rate: settings.playbackRate });
      }
      draw();
    } catch (err) {
      onShowToast?.(err.message, "error");
    } finally {
      isBusy = false;
    }
  }

  async function handleEnToViReveal() {
    const w = currentWord();
    if (!w || isBusy) return;
    isBusy = true;
    try {
      const inputEl = container.querySelector("#sc-input");
      typedInput = inputEl ? inputEl.value.trim() : "";
      revealFuzzyScore = null;
      if (typedInput) {
        const preview = await invoke("smartcard:previewEnToVi", {
          stageNumber: isWeakMode ? 0 : stageNumber,
          wordId: w.id,
          typedVietnamese: typedInput
        });
        revealFuzzyScore = preview.fuzzyScore;
      }
      phase = "revealed";
      draw();
    } catch (err) {
      onShowToast?.(err.message, "error");
    } finally {
      isBusy = false;
    }
  }

  async function handleEnToViConfirm(remembered) {
    const w = currentWord();
    if (!w || isBusy) return;
    isBusy = true;
    try {
      const action = isWeakMode ? "weakWords:confirmEnToVi" : "smartcard:confirmEnToVi";
      const payload = isWeakMode
        ? { wordId: w.id, remembered, typedVietnamese: typedInput, sessionDirection }
        : { stageNumber, wordId: w.id, remembered, typedVietnamese: typedInput, sessionDirection };

      lastResult = await invoke(action, payload);
      session = lastResult.session;
      canCompleteStage = lastResult.canCompleteStage;
      onWeakCountChanged?.();
      goNextCard();
    } catch (err) {
      onShowToast?.(err.message, "error");
    } finally {
      isBusy = false;
    }
  }

  function goNextCard() {
    stopAudio();
    phase = "prompt";
    hintData = null;
    lastResult = null;
    answeredWord = null;
    revealFuzzyScore = null;
    typedInput = "";
    draw();
  }

  async function handleCompleteStage() {
    if (!canCompleteStage || isWeakMode) return;
    try {
      const res = await invoke("smartcard:completeStage", { stageNumber });
      onShowToast?.(
        res.nextStageNumber
          ? `Hoàn thành Giai đoạn ${String(stageNumber).padStart(2, "0")}! Đã mở khóa Giai đoạn ${String(res.nextStageNumber).padStart(2, "0")}.`
          : `Chúc mừng! Bạn đã hoàn thành Giai đoạn ${String(stageNumber).padStart(2, "0")}!`,
        "success"
      );
      onStageCompleted?.(res);
    } catch (err) {
      onShowToast?.(err.message, "error");
    }
  }

  function draw() {
    const cleanCount = session?.cleanMasteredWordIds?.length || 0;
    const remainingCount = session?.queueWordIds?.length || 0;
    const pct = totalWords > 0 ? Math.min(100, Math.round((cleanCount / totalWords) * 100)) : 0;
    const w = currentWord();
    const cardDir = currentCardDirection(w);
    const feedbackWord = phase === "feedback" ? (answeredWord || w) : w;

    let cardHtml = "";
    if (totalWords === 0) {
      cardHtml = `
        <div class="empty-state">
          <div style="font-size:18px;font-weight:800;color:var(--text-primary);margin-bottom:8px;">
            ${isWeakMode ? "Tuyệt vời! Bạn chưa có từ hay quên nào." : "Giai đoạn này chưa có từ vựng nào."}
          </div>
          <div>${isWeakMode ? "Mọi từ bạn sai hoặc bấm Gợi ý trong Smartcard sẽ tự xuất hiện tại đây." : "Hãy thêm từ vựng trong mục Quản lý Giai đoạn."}</div>
        </div>
      `;
    } else if (!w && phase !== "feedback") {
      cardHtml = `
        <div class="smartcard-card" style="text-align:center;align-items:center;">
          <div style="color:var(--success);">${icon("checkCircle", "icon-lg")}</div>
          <div style="font-size:22px;font-weight:800;">
            ${isWeakMode ? "Đã hoàn thành lượt ôn Từ hay quên!" : `Bạn đã nhớ sạch ${cleanCount}/${totalWords} từ!`}
          </div>
          <p style="margin:0;color:var(--text-muted);max-width:460px;">
            ${isWeakMode
              ? "Những từ bạn nhớ ngay lần đầu đã được gỡ khỏi danh sách Từ hay quên."
              : "Tất cả từ trong giai đoạn này đều đã vượt qua không cần gợi ý. Bấm nút bên dưới để hoàn thành và chuyển sang giai đoạn tiếp theo."}
          </p>
          <div style="display:flex;gap:10px;margin-top:6px;">
            <button id="btn-restart-session" class="btn btn-outline">${icon("refresh", "icon-sm")} Luyện lại từ đầu</button>
          </div>
        </div>
      `;
    } else if (phase === "feedback" && feedbackWord && lastResult) {
      const boxClass = lastResult.countedAsCleanMastery ? "correct" : "wrong";
      const headline = lastResult.countedAsCleanMastery
        ? (lastResult.graduatedWeakWord ? "Chính xác! Đã nhớ sạch & gỡ khỏi Từ hay quên" : "Chính xác! Đã tính nhớ sạch")
        : lastResult.wasHinted
          ? "Đã có dùng Gợi ý — Từ này sẽ quay lại cuối lượt để ôn sạch"
          : "Chưa chính xác — Từ này đã được thêm vào Từ hay quên và đưa về cuối lượt";

      cardHtml = `
        <div class="smartcard-card">
          <div class="feedback-box ${boxClass}">
            <div style="font-weight:800;font-size:15px;">${escapeHtml(headline)}</div>
            <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;margin-top:4px;">
              <span style="font-size:22px;font-weight:800;">${escapeHtml(feedbackWord.term)}</span>
              ${feedbackWord.ipa ? `<span class="ipa-pill" style="margin:0;">${escapeHtml(feedbackWord.ipa)}</span>` : ""}
              <button id="btn-play-card" class="play-btn" title="Nghe lại (Ctrl+Space)">${icon("volume", "icon-sm")}</button>
            </div>
            <div style="font-weight:700;color:var(--text-secondary);">${escapeHtml(feedbackWord.meaningVi)}</div>
            ${!lastResult.isCorrect && typedInput ? `<div style="font-size:13.5px;color:var(--error);">Bạn đã gõ: <strong>${escapeHtml(typedInput)}</strong></div>` : ""}
            ${feedbackWord.exampleEn ? `
              <div style="margin-top:6px;padding-top:8px;border-top:1px solid var(--border-subtle);display:flex;align-items:flex-start;gap:8px;">
                <button id="btn-play-example" class="play-btn" title="Nghe câu ví dụ">${icon("play", "icon-sm")}</button>
                <div>
                  <div style="font-weight:700;">${escapeHtml(feedbackWord.exampleEn)}</div>
                  <div style="font-style:italic;color:var(--text-muted);font-size:13.5px;">${escapeHtml(feedbackWord.exampleVi || "")}</div>
                </div>
              </div>
            ` : ""}
          </div>
          <div class="smartcard-actions">
            <span style="font-size:13px;color:var(--text-muted);">Nhấn <kbd>Enter</kbd> để sang thẻ tiếp theo</span>
            <button id="btn-next-card" class="btn btn-primary">Tiếp tục ${icon("arrowRight", "icon-sm")}</button>
          </div>
        </div>
      `;
    } else if (w) {
      const isViToEn = cardDir === "vi-to-en";
      const hintHtml = hintData ? `
        <div class="hint-box">
          <div style="font-size:12px;font-weight:800;text-transform:uppercase;color:var(--warning);margin-bottom:4px;">
            Gợi ý bước ${hintData.hintStep}/2 (từ này sẽ quay lại cuối lượt để ôn sạch)
          </div>
          <div class="hint-masked">${escapeHtml(hintData.hintText)}</div>
          ${hintData.fullAnswer ? `<div style="margin-top:6px;font-weight:800;font-size:16px;">Đáp án: ${escapeHtml(hintData.fullAnswer)}</div>` : ""}
        </div>
      ` : "";

      if (isViToEn) {
        cardHtml = `
          <div class="smartcard-card">
            <div>
              <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;">
                <span class="smartcard-prompt-label">Việt → Anh · Gõ từ / cụm từ tiếng Anh</span>
                <span class="badge badge-teal">Đã nhớ sạch ${cleanCount}/${totalWords}</span>
              </div>
              <div class="smartcard-prompt-main">${escapeHtml(w.meaningVi)}</div>
            </div>
            ${hintHtml}
            <div class="smartcard-input-row">
              <input id="sc-input" class="text-input smartcard-input" type="text"
                     value="${escapeHtml(typedInput)}"
                     placeholder="Gõ từ tiếng Anh rồi nhấn Enter..." autocomplete="off" spellcheck="false" />
              <button id="btn-check-answer" class="btn btn-primary btn-lg">Kiểm tra</button>
            </div>
            <div class="smartcard-actions">
              <button id="btn-hint" class="btn btn-outline btn-sm">
                ${icon("lightbulb", "icon-sm")} Gợi ý (${hintData?.hintStep || 0}/2)
              </button>
              <span style="font-size:13px;color:var(--text-muted);">Còn lại trong lượt: <strong>${remainingCount}</strong> thẻ</span>
            </div>
          </div>
        `;
      } else {
        const fuzzyPct = revealFuzzyScore !== null ? Math.round(revealFuzzyScore * 100) : null;
        const fuzzyBadge = fuzzyPct !== null
          ? `<span class="badge ${fuzzyPct >= 50 ? "badge-green" : "badge-orange"}">Khớp từ khóa: ${fuzzyPct}%</span>`
          : "";
        const revealedHtml = phase === "revealed" ? `
          <div class="feedback-box neutral">
            <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;">
              <span style="font-size:12px;font-weight:800;text-transform:uppercase;color:var(--text-subtle);">Nghĩa gốc đối chiếu</span>
              ${fuzzyBadge}
            </div>
            <div style="font-size:19px;font-weight:800;color:var(--text-primary);">${escapeHtml(w.meaningVi)}</div>
            ${typedInput ? `<div style="font-size:13.5px;color:var(--text-muted);">Bạn đã gõ: <strong>${escapeHtml(typedInput)}</strong></div>` : ""}
            ${w.exampleEn ? `
              <div style="margin-top:6px;padding-top:8px;border-top:1px solid var(--border-subtle);display:flex;align-items:flex-start;gap:8px;">
                <button id="btn-play-example" class="play-btn" title="Nghe câu ví dụ">${icon("play", "icon-sm")}</button>
                <div>
                  <div style="font-weight:700;">${escapeHtml(w.exampleEn)}</div>
                  <div style="font-style:italic;color:var(--text-muted);font-size:13.5px;">${escapeHtml(w.exampleVi || "")}</div>
                </div>
              </div>
            ` : ""}
          </div>
          <div class="smartcard-actions">
            <button id="btn-confirm-no" class="btn btn-danger btn-lg">Chưa nhớ (2)</button>
            <button id="btn-confirm-yes" class="btn btn-primary btn-lg">${icon("check", "icon-sm")} Đã nhớ (1 / Enter)</button>
          </div>
        ` : `
          <div class="smartcard-input-row">
            <input id="sc-input" class="text-input smartcard-input" type="text"
                   value="${escapeHtml(typedInput)}"
                   placeholder="Gõ nghĩa tiếng Việt (hoặc để trống rồi nhấn Enter để đối chiếu)..." autocomplete="off" />
            <button id="btn-reveal-answer" class="btn btn-primary btn-lg">Đối chiếu</button>
          </div>
          <div class="smartcard-actions">
            <button id="btn-hint" class="btn btn-outline btn-sm">
              ${icon("lightbulb", "icon-sm")} Gợi ý (${hintData?.hintStep || 0}/2)
            </button>
            <span style="font-size:13px;color:var(--text-muted);">Còn lại trong lượt: <strong>${remainingCount}</strong> thẻ</span>
          </div>
        `;

        cardHtml = `
          <div class="smartcard-card">
            <div>
              <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;">
                <span class="smartcard-prompt-label">Anh → Việt · Nhớ lại nghĩa tiếng Việt</span>
                <span class="badge badge-teal">Đã nhớ sạch ${cleanCount}/${totalWords}</span>
              </div>
              <div style="display:flex;align-items:center;gap:12px;flex-wrap:wrap;margin-top:6px;">
                <div class="smartcard-prompt-main" style="margin:0;">${escapeHtml(w.term)}</div>
                <button id="btn-play-card" class="play-btn" title="Nghe phát âm (Ctrl+Space)">${icon("volume", "icon-sm")}</button>
              </div>
              ${w.ipa ? `<div class="smartcard-ipa-lg" style="margin-top:10px;">${escapeHtml(w.ipa)}</div>` : ""}
            </div>
            ${hintHtml}
            ${revealedHtml}
          </div>
        `;
      }
    }

    const completeBannerHtml = !isWeakMode && totalWords > 0 ? `
      <div class="complete-gate-banner ${canCompleteStage ? "ready" : ""}">
        <div>
          <div style="font-weight:800;font-size:15px;">
            ${canCompleteStage
              ? "Đủ điều kiện hoàn thành Giai đoạn!"
              : `Cần nhớ sạch ${totalWords}/${totalWords} từ (không dùng Gợi ý) để mở nút Hoàn thành`}
          </div>
          <div style="font-size:13px;color:var(--text-muted);">
            Tiến độ sạch hiện tại: <strong>${cleanCount} / ${totalWords}</strong> từ (${pct}%)
          </div>
        </div>
        <button id="btn-complete-stage"
                class="btn ${canCompleteStage ? "btn-accent" : "btn-outline"} btn-lg"
                ${canCompleteStage ? "" : "disabled"}
                title="${canCompleteStage ? "Đánh dấu hoàn thành và chuyển sang giai đoạn tiếp theo" : `Còn thiếu ${Math.max(0, totalWords - cleanCount)} từ nhớ sạch`}">
          ${icon("checkCircle", "icon-sm")} ${isStageCompleted ? "Hoàn thành lượt ôn tập" : "Hoàn thành Giai đoạn"}
        </button>
      </div>
    ` : "";

    container.innerHTML = `
      <div class="smartcard-shell">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;">
          ${!isWeakMode ? `<button id="btn-back-study" class="btn btn-outline btn-sm">← Quay lại bảng từ</button>` : `<span style="font-size:13.5px;font-weight:700;color:var(--text-muted);">Tự động xáo trộn từ & chiều Anh–Việt</span>`}
          <div style="display:flex;align-items:center;gap:10px;">
            <span style="font-size:13px;font-weight:700;color:var(--text-muted);">${pct}%</span>
            <button id="btn-reset-run" class="btn btn-outline btn-sm" title="Xáo trộn lại toàn bộ từ và chiều Anh–Việt">
              ${icon("refresh", "icon-sm")} Xáo trộn lại lượt
            </button>
          </div>
        </div>

        <div class="progress-bar-track">
          <div class="progress-bar-fill" style="width:${pct}%"></div>
        </div>

        ${cardHtml}
        ${completeBannerHtml}

        <div class="shortcut-legend">
          <span><kbd>Enter</kbd> Kiểm tra / Tiếp tục</span>
          <span><kbd>F1</kbd> / <kbd>Alt+H</kbd> Gợi ý</span>
          <span><kbd>Ctrl+Space</kbd> Nghe phát âm</span>
          ${cardDir === "en-to-vi" ? `<span><kbd>1</kbd> Đã nhớ · <kbd>2</kbd> Chưa nhớ</span>` : ""}
        </div>
      </div>
    `;

    container.querySelector("#btn-back-study")?.addEventListener("click", () => {
      unmountSmartcard();
      onBackToStudy?.();
    });
    container.querySelector("#btn-reset-run")?.addEventListener("click", () => loadSession(true));
    container.querySelector("#btn-restart-session")?.addEventListener("click", () => loadSession(true));
    container.querySelector("#btn-hint")?.addEventListener("click", handleHint);
    container.querySelector("#btn-check-answer")?.addEventListener("click", handleViToEnSubmit);
    container.querySelector("#btn-reveal-answer")?.addEventListener("click", handleEnToViReveal);
    container.querySelector("#btn-confirm-yes")?.addEventListener("click", () => handleEnToViConfirm(true));
    container.querySelector("#btn-confirm-no")?.addEventListener("click", () => handleEnToViConfirm(false));
    container.querySelector("#btn-next-card")?.addEventListener("click", goNextCard);
    container.querySelector("#btn-complete-stage")?.addEventListener("click", handleCompleteStage);

    container.querySelector("#btn-play-card")?.addEventListener("click", (e) => {
      const target = phase === "feedback" ? feedbackWord : w;
      if (target) {
        toggleButtonAudio(e.currentTarget, { url: target.termAudioUrl, text: target.term, rate: settings.playbackRate });
      }
    });

    container.querySelector("#btn-play-example")?.addEventListener("click", (e) => {
      const target = phase === "feedback" ? feedbackWord : w;
      if (target) {
        toggleButtonAudio(e.currentTarget, { url: target.exampleAudioUrl, text: target.exampleEn, rate: settings.playbackRate });
      }
    });

    const inputEl = container.querySelector("#sc-input");
    if (inputEl) {
      inputEl.focus();
      inputEl.setSelectionRange(inputEl.value.length, inputEl.value.length);
    }
  }

  activeKeydownHandler = (e) => {
    if (document.querySelector(".modal-backdrop")) return;

    const w = currentWord();
    const cardDir = currentCardDirection(w);

    if (e.key === "F1" || (e.altKey && e.key.toLowerCase() === "h")) {
      e.preventDefault();
      handleHint();
      return;
    }

    if (e.ctrlKey && e.code === "Space") {
      e.preventDefault();
      const target = phase === "feedback" ? (answeredWord || w) : w;
      const canPlay = cardDir === "en-to-vi" || phase === "feedback" || (hintData && hintData.hintStep >= 2);
      if (canPlay && target) {
        const btn = container.querySelector("#btn-play-card");
        toggleButtonAudio(btn, { url: target.termAudioUrl, text: target.term, rate: settings.playbackRate });
      }
      return;
    }

    if (phase === "revealed" && cardDir === "en-to-vi") {
      if (e.key === "1" || e.key === "Enter") {
        e.preventDefault();
        handleEnToViConfirm(true);
      } else if (e.key === "2") {
        e.preventDefault();
        handleEnToViConfirm(false);
      }
      return;
    }

    if (e.key === "Enter") {
      if (phase === "feedback") {
        e.preventDefault();
        goNextCard();
      } else if (phase === "prompt" && w) {
        e.preventDefault();
        if (cardDir === "vi-to-en") {
          handleViToEnSubmit();
        } else {
          handleEnToViReveal();
        }
      }
    }
  };

  window.addEventListener("keydown", activeKeydownHandler);
  await loadSession(false);
}
