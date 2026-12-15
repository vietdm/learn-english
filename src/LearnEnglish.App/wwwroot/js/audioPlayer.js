import { icon } from "./icons.js";

let activeAudio = null;
let activeUtterance = null;
let activeFinish = null;
let activeButtonEl = null;

function clearActiveButton() {
  if (!activeButtonEl) return;
  const btn = activeButtonEl;
  activeButtonEl = null;
  btn.classList.remove("playing");
  if (btn.dataset.idleHtml) {
    btn.innerHTML = btn.dataset.idleHtml;
  }
  if (btn.dataset.idleLabel) {
    btn.setAttribute("aria-label", btn.dataset.idleLabel);
  }
}

export function stopAudio() {
  if (activeAudio) {
    try {
      activeAudio.onended = null;
      activeAudio.onerror = null;
      activeAudio.pause();
      activeAudio.currentTime = 0;
    } catch {}
    activeAudio = null;
  }
  if (window.speechSynthesis) {
    try { window.speechSynthesis.cancel(); } catch {}
  }
  activeUtterance = null;
  clearActiveButton();
  if (activeFinish) {
    const fn = activeFinish;
    activeFinish = null;
    fn();
  }
}

export function playAudio({ url, text, rate = 1.0 }) {
  stopAudio();
  return new Promise((resolve) => {
    let settled = false;
    const finish = () => {
      if (settled) return;
      settled = true;
      activeFinish = null;
      activeUtterance = null;
      clearActiveButton();
      resolve();
    };
    activeFinish = finish;

    if (url) {
      const audio = new Audio(url);
      audio.preservesPitch = true;
      audio.playbackRate = rate;
      activeAudio = audio;
      audio.onended = () => {
        activeAudio = null;
        finish();
      };
      audio.onerror = () => {
        activeAudio = null;
        speakFallback(text, rate, finish);
      };
      audio.play().catch(() => {
        activeAudio = null;
        speakFallback(text, rate, finish);
      });
    } else {
      speakFallback(text, rate, finish);
    }
  });
}

export function toggleButtonAudio(btn, { url, text, rate = 1.0 }) {
  if (!btn) {
    return playAudio({ url, text, rate });
  }
  // Clicking the currently playing button stops it
  if (activeButtonEl === btn) {
    stopAudio();
    return Promise.resolve();
  }

  if (!btn.dataset.idleHtml) {
    btn.dataset.idleHtml = btn.innerHTML;
  }
  if (!btn.dataset.idleLabel) {
    btn.dataset.idleLabel = btn.getAttribute("aria-label") || "";
  }

  stopAudio();
  activeButtonEl = btn;
  btn.classList.add("playing");
  btn.innerHTML = icon("pause", "icon-sm");
  btn.setAttribute("aria-label", "Dừng phát âm thanh");

  const promise = playAudio({ url, text, rate });
  // playAudio calls stopAudio first, so re-attach active button visuals right after
  activeButtonEl = btn;
  btn.classList.add("playing");
  btn.innerHTML = icon("pause", "icon-sm");
  btn.setAttribute("aria-label", "Dừng phát âm thanh");
  return promise;
}

function speakFallback(text, rate, onDone) {
  if (!text || !window.speechSynthesis) {
    onDone();
    return;
  }
  try {
    window.speechSynthesis.cancel();
    const utter = new SpeechSynthesisUtterance(text);
    activeUtterance = utter;
    utter.lang = "en-US";
    utter.rate = rate;
    const voices = window.speechSynthesis.getVoices();
    const usVoice = voices.find((v) => v.lang && v.lang.toLowerCase().startsWith("en-us")) ||
                    voices.find((v) => v.lang && v.lang.toLowerCase().startsWith("en"));
    if (usVoice) utter.voice = usVoice;
    utter.onend = onDone;
    utter.onerror = onDone;
    window.speechSynthesis.speak(utter);
  } catch {
    onDone();
  }
}

export class ShadowingPlayer {
  constructor() {
    this.running = false;
    this.abortToken = 0;
  }

  stop() {
    this.running = false;
    this.abortToken++;
    stopAudio();
  }

  async start(words, { rate = 1.0, pauseMs = 1500, onWordStart, onClipStart, onFinish }) {
    this.stop();
    this.running = true;
    const token = ++this.abortToken;

    for (const w of words) {
      if (!this.running || token !== this.abortToken) break;
      onWordStart?.(w.id);

      onClipStart?.(w.id, "term");
      await playAudio({ url: w.termAudioUrl, text: w.term, rate });
      onClipStart?.(null, null);
      if (!this.running || token !== this.abortToken) break;
      await sleep(Math.max(500, Math.round(pauseMs * 0.7)));

      if (w.exampleEn) {
        if (!this.running || token !== this.abortToken) break;
        onClipStart?.(w.id, "example");
        await playAudio({ url: w.exampleAudioUrl, text: w.exampleEn, rate });
        onClipStart?.(null, null);
        if (!this.running || token !== this.abortToken) break;
        await sleep(pauseMs);
      }
    }

    if (token === this.abortToken) {
      this.running = false;
      onClipStart?.(null, null);
      onFinish?.();
    }
  }
}

function sleep(ms) {
  return new Promise((r) => setTimeout(r, ms));
}
