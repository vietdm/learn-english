import { icon } from "./icons.js";

let playToken = 0;
let activeAudio = null;
let activeUtterance = null;
let activeResolve = null;
let activeButtonEl = null;

function restoreButton(btn) {
  if (!btn) return;
  btn.classList.remove("playing");
  if (btn.dataset.idleHtml) {
    btn.innerHTML = btn.dataset.idleHtml;
  }
  if (btn.dataset.idleLabel) {
    btn.setAttribute("aria-label", btn.dataset.idleLabel);
  }
}

function clearActiveButton() {
  if (!activeButtonEl) return;
  const btn = activeButtonEl;
  activeButtonEl = null;
  restoreButton(btn);
}

export function stopAudio() {
  playToken++;

  if (activeAudio) {
    const a = activeAudio;
    activeAudio = null;
    try {
      a.onended = null;
      a.onerror = null;
      a.pause();
      a.currentTime = 0;
      a.removeAttribute("src");
    } catch {}
  }

  if (activeUtterance) {
    activeUtterance.onend = null;
    activeUtterance.onerror = null;
    activeUtterance = null;
  }

  if (window.speechSynthesis && (window.speechSynthesis.speaking || window.speechSynthesis.pending)) {
    try { window.speechSynthesis.cancel(); } catch {}
  }

  clearActiveButton();

  if (activeResolve) {
    const fn = activeResolve;
    activeResolve = null;
    fn();
  }
}

export function playAudio({ url, text, rate = 1.0, buttonEl = null }) {
  stopAudio();
  const myToken = ++playToken;

  if (buttonEl) {
    if (!buttonEl.dataset.idleHtml) {
      buttonEl.dataset.idleHtml = buttonEl.innerHTML;
    }
    if (!buttonEl.dataset.idleLabel) {
      buttonEl.dataset.idleLabel = buttonEl.getAttribute("aria-label") || "";
    }
    activeButtonEl = buttonEl;
    buttonEl.classList.add("playing");
    buttonEl.innerHTML = icon("pause", "icon-sm");
    buttonEl.setAttribute("aria-label", "Dừng phát âm thanh");
  }

  return new Promise((resolve) => {
    let settled = false;
    const finish = () => {
      if (settled) return;
      settled = true;
      if (myToken === playToken) {
        activeResolve = null;
        activeAudio = null;
        activeUtterance = null;
        clearActiveButton();
      }
      resolve();
    };
    activeResolve = finish;

    if (url) {
      const audio = new Audio();
      audio.preload = "auto";
      audio.src = url;
      audio.preservesPitch = true;
      audio.defaultPlaybackRate = rate;
      audio.playbackRate = rate;
      activeAudio = audio;

      audio.onended = () => {
        if (myToken !== playToken) return;
        finish();
      };

      audio.onerror = () => {
        if (myToken !== playToken) return;
        activeAudio = null;
        speakFallback(text, rate, myToken, finish);
      };

      const playPromise = audio.play();
      if (playPromise && typeof playPromise.then === "function") {
        playPromise.then(() => {
          if (myToken === playToken && activeAudio === audio) {
            audio.playbackRate = rate;
          }
        }).catch(() => {
          if (myToken !== playToken) return;
          activeAudio = null;
          speakFallback(text, rate, myToken, finish);
        });
      }
    } else {
      speakFallback(text, rate, myToken, finish);
    }
  });
}

export function toggleButtonAudio(btn, { url, text, rate = 1.0 }) {
  if (!btn) {
    return playAudio({ url, text, rate });
  }
  if (activeButtonEl === btn) {
    stopAudio();
    return Promise.resolve();
  }
  return playAudio({ url, text, rate, buttonEl: btn });
}

function speakFallback(text, rate, myToken, onDone) {
  if (myToken !== playToken || !text || !window.speechSynthesis) {
    onDone();
    return;
  }
  try {
    const utter = new SpeechSynthesisUtterance(text);
    activeUtterance = utter;
    utter.lang = "en-US";
    utter.rate = rate;
    const voices = window.speechSynthesis.getVoices();
    const usVoice = voices.find((v) => v.lang && v.lang.toLowerCase().startsWith("en-us")) ||
                    voices.find((v) => v.lang && v.lang.toLowerCase().startsWith("en"));
    if (usVoice) utter.voice = usVoice;

    utter.onend = () => {
      if (myToken !== playToken) return;
      onDone();
    };
    utter.onerror = () => {
      if (myToken !== playToken) return;
      onDone();
    };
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

  async start(words, { getRate, pauseMs = 1500, onWordStart, onClipStart, onFinish }) {
    this.stop();
    this.running = true;
    const token = ++this.abortToken;

    for (const w of words) {
      if (!this.running || token !== this.abortToken) break;
      onWordStart?.(w.id);

      onClipStart?.(w.id, "term");
      await playAudio({ url: w.termAudioUrl, text: w.term, rate: getRate() });
      onClipStart?.(null, null);
      if (!this.running || token !== this.abortToken) break;
      await sleep(Math.max(500, Math.round(pauseMs * 0.7)));

      if (w.exampleEn) {
        if (!this.running || token !== this.abortToken) break;
        onClipStart?.(w.id, "example");
        await playAudio({ url: w.exampleAudioUrl, text: w.exampleEn, rate: getRate() });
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
