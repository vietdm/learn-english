import { icon } from "../icons.js";
import { toggleButtonAudio, ShadowingPlayer } from "../audioPlayer.js";

const shadowing = new ShadowingPlayer();

export function stopStudyAudio() {
  shadowing.stop();
}

export function renderStudyView(container, stage, settings, { onRateChange, onGoSmartcard, escapeHtml }) {
  shadowing.stop();
  let activeShadowWordId = null;
  let activeShadowClip = null; // { wordId, part: "term" | "example" }

  const updateShadowUI = () => {
    const btn = container.querySelector("#btn-shadowing");
    if (btn) {
      btn.innerHTML = shadowing.running
        ? `${icon("stop", "icon-sm")} Dừng nghe liên tiếp`
        : `${icon("play", "icon-sm")} Nghe liên tiếp (Shadowing)`;
      btn.className = shadowing.running ? "btn btn-accent btn-sm" : "btn btn-outline btn-sm";
    }
    container.querySelectorAll(".vocab-card").forEach((el) => {
      const isMatch = el.dataset.wordId === activeShadowWordId;
      el.classList.toggle("shadowing-active", isMatch);
      if (isMatch) {
        el.scrollIntoView({ behavior: "smooth", block: "center" });
      }
    });
    container.querySelectorAll("[data-clip-part]").forEach((playEl) => {
      if (!playEl.dataset.idleHtml) playEl.dataset.idleHtml = playEl.innerHTML;
      const isClipActive = activeShadowClip &&
        playEl.dataset.clipWordId === activeShadowClip.wordId &&
        playEl.dataset.clipPart === activeShadowClip.part;
      playEl.classList.toggle("playing", Boolean(isClipActive));
      playEl.innerHTML = isClipActive ? icon("pause", "icon-sm") : playEl.dataset.idleHtml;
    });
  };

  const wordsHtml = stage.words.length === 0
    ? `<div class="empty-state">Giai đoạn này chưa có từ vựng nào. Hãy thêm từ trong mục <strong>Quản lý Giai đoạn</strong>.</div>`
    : stage.words.map((w) => `
      <article class="vocab-card" data-word-id="${escapeHtml(w.id)}">
        <div class="vocab-index">${String(w.index).padStart(2, "0")}</div>
        <div>
          <div class="vocab-term-row">
            <span class="vocab-term">${escapeHtml(w.term)}</span>
            <button class="play-btn ${w.termAudioUrl ? "" : "fallback-only"}"
                    data-clip-word-id="${escapeHtml(w.id)}"
                    data-clip-part="term"
                    data-play-url="${escapeHtml(w.termAudioUrl || "")}"
                    data-play-text="${escapeHtml(w.term)}"
                    title="${w.termAudioUrl ? "Nghe phát âm từ" : "Nghe bằng giọng fallback Windows (chưa có MP3)"}"
                    aria-label="Nghe từ ${escapeHtml(w.term)}">
              ${icon("volume", "icon-sm")}
            </button>
            ${w.isWeak ? `<span class="badge badge-orange">Hay quên</span>` : ""}
          </div>
          ${w.ipa ? `<div class="ipa-pill">${escapeHtml(w.ipa)}</div>` : ""}
          <div class="vocab-meaning">${escapeHtml(w.meaningVi)}</div>
        </div>
        <div class="vocab-example-box">
          <button class="play-btn ${w.exampleAudioUrl ? "" : "fallback-only"}"
                  data-clip-word-id="${escapeHtml(w.id)}"
                  data-clip-part="example"
                  data-play-url="${escapeHtml(w.exampleAudioUrl || "")}"
                  data-play-text="${escapeHtml(w.exampleEn)}"
                  title="${w.exampleAudioUrl ? "Nghe câu ví dụ" : "Nghe câu ví dụ bằng giọng fallback Windows"}"
                  aria-label="Nghe câu ví dụ">
            ${icon("play", "icon-sm")}
          </button>
          <div>
            <div class="vocab-example-en">${escapeHtml(w.exampleEn || "—")}</div>
            ${w.exampleVi ? `<div class="vocab-example-vi">${escapeHtml(w.exampleVi)}</div>` : ""}
          </div>
        </div>
      </article>
    `).join("");

  const sampleHtml = stage.sample ? `
    <section class="footer-card">
      <h3>${icon("sparkles", "icon-sm")} Câu mẫu tổng hợp</h3>
      <div style="display:flex;align-items:flex-start;gap:12px;">
        <button class="play-btn ${stage.sample.audioUrl ? "" : "fallback-only"}"
                data-play-url="${escapeHtml(stage.sample.audioUrl || "")}"
                data-play-text="${escapeHtml(stage.sample.en)}"
                title="Nghe câu mẫu" aria-label="Nghe câu mẫu">
          ${icon("volume", "icon-sm")}
        </button>
        <div>
          <div style="font-size:16px;font-weight:800;color:var(--text-primary);">${escapeHtml(stage.sample.en)}</div>
          ${stage.sample.vi ? `<div style="margin-top:4px;font-style:italic;color:var(--text-muted);">${escapeHtml(stage.sample.vi)}</div>` : ""}
        </div>
      </div>
    </section>
  ` : "";

  const practiceHtml = stage.practice ? `
    <section class="footer-card">
      <h3>${icon("edit", "icon-sm")} Thực hành cuối bài</h3>
      ${stage.practice.instructionVi ? `<p style="margin:0 0 10px;color:var(--text-secondary);font-size:14.5px;">${escapeHtml(stage.practice.instructionVi)}</p>` : ""}
      ${stage.practice.promptEn ? `<div style="padding:10px 14px;border-radius:var(--radius-sm);background:var(--bg-muted);font-weight:700;color:var(--primary);">${escapeHtml(stage.practice.promptEn)}</div>` : ""}
    </section>
  ` : "";

  const curRate = settings.playbackRate || 1.0;

  container.innerHTML = `
    <div class="workspace-inner view-enter">
      <div class="study-toolbar">
        <div class="study-toolbar-group">
          <span style="font-size:13px;font-weight:700;color:var(--text-muted);">Tốc độ nghe:</span>
          <div class="segmented" role="group" aria-label="Tốc độ phát âm">
            <button data-rate="1" class="${curRate > 0.87 ? "active" : ""}">1.0x Chuẩn</button>
            <button data-rate="0.75" class="${curRate > 0.62 && curRate <= 0.87 ? "active" : ""}">0.75x Chậm</button>
            <button data-rate="0.5" class="${curRate <= 0.62 ? "active" : ""}">0.5x Rất chậm</button>
          </div>
          <button id="btn-shadowing" class="btn btn-outline btn-sm" ${stage.words.length === 0 ? "disabled" : ""}>
            ${icon("play", "icon-sm")} Nghe liên tiếp (Shadowing)
          </button>
        </div>
        <button id="btn-go-smartcard" class="btn btn-primary btn-sm" ${stage.words.length === 0 ? "disabled" : ""}>
          Luyện Smartcard ${icon("arrowRight", "icon-sm")}
        </button>
      </div>

      <div class="vocab-list">${wordsHtml}</div>

      ${(sampleHtml || practiceHtml) ? `<div class="stage-footer-grid">${sampleHtml}${practiceHtml}</div>` : ""}
    </div>
  `;

  let currentRate = settings.playbackRate || 1.0;

  container.querySelectorAll("[data-rate]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const rate = parseFloat(btn.dataset.rate);
      currentRate = rate;
      settings.playbackRate = rate;
      container.querySelectorAll("[data-rate]").forEach((b) => {
        b.classList.toggle("active", parseFloat(b.dataset.rate) === rate);
      });
      onRateChange(rate);
    });
  });

  container.querySelector("#btn-go-smartcard")?.addEventListener("click", () => {
    shadowing.stop();
    onGoSmartcard();
  });

  container.querySelector("#btn-shadowing")?.addEventListener("click", () => {
    if (shadowing.running) {
      shadowing.stop();
      activeShadowWordId = null;
      activeShadowClip = null;
      updateShadowUI();
      return;
    }
    shadowing.start(stage.words, {
      getRate: () => currentRate,
      pauseMs: settings.autoplayPauseMs || 1500,
      onWordStart: (id) => {
        activeShadowWordId = id;
        updateShadowUI();
      },
      onClipStart: (wordId, part) => {
        activeShadowClip = wordId ? { wordId, part } : null;
        updateShadowUI();
      },
      onFinish: () => {
        activeShadowWordId = null;
        activeShadowClip = null;
        updateShadowUI();
      }
    });
    updateShadowUI();
  });

  container.querySelectorAll("[data-play-text]").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (shadowing.running) {
        shadowing.stop();
        activeShadowWordId = null;
        activeShadowClip = null;
        updateShadowUI();
      }
      toggleButtonAudio(btn, {
        url: btn.dataset.playUrl || null,
        text: btn.dataset.playText,
        rate: currentRate
      });
    });
  });
}
