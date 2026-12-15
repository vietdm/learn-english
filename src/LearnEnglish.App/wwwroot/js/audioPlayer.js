let activeAudio = null;
let activeReject = null;

export function stopAudio() {
  if (activeAudio) {
    try {
      activeAudio.pause();
      activeAudio.currentTime = 0;
    } catch {}
    activeAudio = null;
  }
  if (window.speechSynthesis) {
    try { window.speechSynthesis.cancel(); } catch {}
  }
  if (activeReject) {
    const fn = activeReject;
    activeReject = null;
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
      activeReject = null;
      resolve();
    };
    activeReject = finish;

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

function speakFallback(text, rate, onDone) {
  if (!text || !window.speechSynthesis) {
    onDone();
    return;
  }
  try {
    window.speechSynthesis.cancel();
    const utter = new SpeechSynthesisUtterance(text);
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

  async start(words, { rate = 1.0, pauseMs = 1500, onWordStart, onFinish }) {
    this.stop();
    this.running = true;
    const token = ++this.abortToken;

    for (const w of words) {
      if (!this.running || token !== this.abortToken) break;
      onWordStart?.(w.id);

      await playAudio({ url: w.termAudioUrl, text: w.term, rate });
      if (!this.running || token !== this.abortToken) break;
      await sleep(Math.max(500, Math.round(pauseMs * 0.7)));

      if (w.exampleEn) {
        if (!this.running || token !== this.abortToken) break;
        await playAudio({ url: w.exampleAudioUrl, text: w.exampleEn, rate });
        if (!this.running || token !== this.abortToken) break;
        await sleep(pauseMs);
      }
    }

    if (token === this.abortToken) {
      this.running = false;
      onFinish?.();
    }
  }
}

function sleep(ms) {
  return new Promise((r) => setTimeout(r, ms));
}
