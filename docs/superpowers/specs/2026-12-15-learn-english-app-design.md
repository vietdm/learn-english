# LearnEnglish — Portable Windows Vocabulary & IPA App Design

**Date:** 2026-12-15
**Owner:** Personal study tool (single user, no accounts)
**Target Platform:** Windows 10/11 portable desktop application (zero installation)

---

## 1. Intent & Why

The user already authored 30 structured English vocabulary lessons (600 terms: Stages 01–20 everyday life, Stages 21–30 fullstack engineering) in `https://github.com/vietdm/learn-english`, each containing 20 words/phrases with American English IPA, Vietnamese meanings, bilingual example sentences, a synthesis sentence (`Câu mẫu`), and a speaking/writing prompt (`Thực hành`).

Because study happens irregularly rather than on a strict daily calendar, calling lessons "Days" creates unnecessary pressure. The user wants a dedicated, distraction-free, portable Windows app that:
- Organizes lessons as sequential **Stages (Giai đoạn)** instead of Days.
- Pairs reading/listening with active-recall **Smartcard** drilling and natural **American English voice playback** matching the IPA.
- Lets the user **manage and add new stages/words directly inside the app** (with automatic MP3 generation on submit) without ever having to rebuild the app.
- Keeps **100% of files, data, audio, cache, and progress strictly inside the project folder**, never modifying or deleting anything outside it.

---

## 2. Goals, Non-Goals, and Anti-Goals

### Goals
- **Zero-install portable Windows app:** Double-click `.exe` inside the project folder and run immediately.
- **Strict project-folder containment:** All code, stage Markdown files, MP3 audio, learning progress, settings, and WebView2 runtime cache live inside `e:\PROJECTS\LearnEnglish`. External paths may only be read (if user imports a file), never written, edited, or deleted.
- **Sequential stage progression:** Start at Stage 1; unlock Stage `N+1` only after passing `N` cleanly in Smartcard mode and clicking **"Hoàn thành Giai đoạn"**. Previously unlocked/completed stages remain accessible for review and re-study anytime.
- **Two study modes per stage:**
  1. **Chế độ Đầy đủ (Full Study):** Complete vocabulary list with Word/Phrase, American IPA, Vietnamese meaning, bilingual example sentence, individual word & sentence voice playback, `0.75x / 1.0x` speed control, sequential Auto-play / Shadowing, plus `Câu mẫu` (with audio) and `Thực hành`.
  2. **Chế độ Smartcard:** Active recall in both directions (**Việt → Anh** and **Anh → Việt**), 2-step Hint, queue recycling for missed/hinted words, full keyboard shortcuts, and gated **"Hoàn thành Giai đoạn"** button.
- **Offline-first Neural American English audio:** All 30 initial stages (600 words + 600 example sentences + 30 sample sentences) have pre-generated American English Neural MP3 files stored inside the project folder. Adding/editing words in the app automatically generates MP3s for new/modified items on submit, with offline-safe fallback.
- **Built-in Stage & Vocabulary Manager:** Add new stages (Stage 31+), edit stage details, add/edit/delete words (individually or via bulk Markdown table paste), saving directly to local Markdown files without rebuilding the app.
- **Weak Words ("Từ hay quên"):** Automatically collect words missed or hinted during Smartcard sessions for targeted quick review.
- **Polished UI/UX (`ui-ux-pro-max`):** Calm, focused, high-contrast Light & Dark desktop workspace with clear IPA typography and keyboard-first ergonomics.

### Non-Goals
- User accounts, authentication, cloud sync, or multi-user profiles.
- Mobile (iOS/Android) or macOS/Linux builds.
- Speech recognition / microphone pronunciation grading (listening + shadowing only).
- Gamification clutter (leaderboards, streak punishments, XP shops).

### Anti-Goals (Failure Conditions Even If Technically Working)
- **Leaking state outside the project folder:** Writing WebView2 profiles to `%LOCALAPPDATA%`, config to `%APPDATA%`, or temp files outside the project directory violates the user's strict containment rule.
- **Unfair Smartcard grading on long Vietnamese definitions:** Requiring exact character-for-character typing of long explanatory Vietnamese meanings (e.g., *"chuỗi dùng đại diện thông tin xác thực hoặc quyền truy cập, tùy cơ chế"*) in EN → VI mode would make the app frustrating to use.
- **Broken IPA glyphs or robotic default voice:** Garbled Unicode IPA symbols (`ɚ`, `ɝ`, `ɹ`, `ʃ`, `θ`) or robotic SAPI-only playback would undermine the pronunciation goal.
- **Requiring app rebuilds to add content:** Adding Stage 31+ must be pure runtime data creation + audio generation.

---

## 3. Hard Constraints

1. **Strict Sandbox / Containment Boundary (Enforced in C# Host):**
   - Resolve `ProjectRoot` once at startup (folder containing `data/`, walking up from executable location if launched from `app/` or `bin/`).
   - Every write/create/delete helper validates that the canonical full path starts with `ProjectRoot + Path.DirectorySeparatorChar`; any attempt outside `ProjectRoot` throws immediately.
   - WebView2 user-data folder is explicitly pinned to `<ProjectRoot>/data/webview2/`.
   - **Zero `%TEMP%` extraction (Design call):** Publish as a **framework-dependent, non-single-file** portable app under `app/` (`app/LearnEnglish.exe` + companion DLLs using the already-installed `.NET 10` WindowsDesktop runtime and Windows Evergreen WebView2) paired with a lightweight root launcher (`LearnEnglish.cmd` or shortcut at project root). Avoids `.NET` single-file extraction to `%TEMP%\.net\`. A separate self-contained publish profile (`--self-contained`) can optionally be provided in build docs if the user ever copies the folder to another PC without `.NET 10`.
2. **Offline-First Operation:**
   - Studying, Smartcard drills, progress persistence, Weak Words, audio playback for generated MP3s, and editing stage text must all work with **zero internet connection**.
   - Internet is only used when generating new Neural MP3 files via Edge TTS; if offline during submit, text saves immediately and missing audio falls back to Windows speech synthesis until regenerated.
3. **Minimal Dependencies:**
   - Uses `.NET 10 SDK` + `Microsoft.WindowsDesktop.App 10` + `WebView2` (all already installed on the target machine).
   - Zero Node.js / npm / `node_modules` build dependency; frontend uses clean vanilla ES modules + CSS custom properties.
   - Zero runtime Python dependency; Neural Edge TTS MP3 generation is implemented natively in C# inside the app.

---

## 4. Technical Approaches Considered

| Approach | Summary | Trade-offs |
|---|---|---|
| **1. C# (.NET 10) + WebView2 Portable `.exe` *(Selected)*** | WinForms/WPF desktop window hosting Windows built-in WebView2 with virtual host mapping (`https://app.local/`) serving local UI & MP3s; pure C# backend handles Markdown I/O, progress JSON, path-containment guard, and native Edge Neural TTS generation. | Uses `.NET 10 SDK` & `WebView2 158` already installed on this machine; zero extra toolchains; full `ui-ux-pro-max` visual fidelity; native pitch-preserved `0.75x` audio in `<audio>`; portable `.exe` (~2 MB framework-dependent on this PC, or publishable self-contained ~65 MB for other PCs). Trade-off: Windows-only, ~80–100 MB RAM. |
| **2. Go or Rust + WebView2** | Single tiny native `.exe` (~4–8 MB) hosting WebView2 with zero runtime requirement on any Windows 10/11 PC. | Smallest cross-machine binary, but neither Go, Rust, nor MSVC/C++ toolchains are installed on this machine — requires installing new compilers before building. |
| **3. Pure C# (.NET 10) WPF Native** | 100% XAML native UI without WebView2. | Lowest RAM (~40 MB) and fast startup, but harder to express web-native `ui-ux-pro-max` styling/animations cleanly and requires extra audio DSP libraries for pitch-preserved slow `0.75x` MP3 playback. |

**Decision:** The user selected **Approach 1 (C# .NET 10 + WebView2)**.

---

## 5. Data Model & On-Disk Layout

Everything resides inside the project folder (`e:\PROJECTS\LearnEnglish`):

```text
e:\PROJECTS\LearnEnglish\
├── LearnEnglish.cmd                  # Zero-install launcher at project root (opens app\LearnEnglish.exe)
├── app\                              # Published portable build (non-single-file: zero %TEMP% extraction)
│   ├── LearnEnglish.exe
│   └── ... (companion DLLs + wwwroot)
├── src\                              # C# (.NET 10) + WebView2 frontend source
│   └── LearnEnglish\
│       ├── LearnEnglish.csproj
│       ├── ... (C# host, services, bridge)
│       └── wwwroot\                  # Vanilla HTML/CSS/ES-module UI (ui-ux-pro-max)
├── data\
│   ├── stages\
│   │   ├── stage-01.md               # Imported from vietdm/learn-english (day-01.md)
│   │   ├── ...
│   │   ├── stage-30.md               # Imported from vietdm/learn-english (day-30.md)
│   │   └── stage-31.md               # User-created or AI-added stages (auto-discovered)
│   ├── audio\
│   │   └── <voice-id>\               # e.g., en-US-AndrewNeural\
│   │       └── <sha256-16>.mp3       # Content-addressed MP3 keyed by normalized English text
│   ├── progress.json                 # Stage unlocks, completions, active Smartcard state, weak words, settings
│   └── webview2\                     # WebView2 browser profile/cache (kept strictly inside project)
└── docs\
    └── superpowers\
        └── specs\
```

### 5.1 Stage Markdown Format (`data/stages/stage-XX.md`)
Matches `vietdm/learn-english` so existing lessons import verbatim and AI tools (or the in-app Stage Manager) can read/write them cleanly:

```markdown
# Giai đoạn 01 — Sinh hoạt buổi sáng
<!-- category: Đời sống -->

| # | Từ hoặc cụm từ | IPA (Anh–Mỹ) | Nghĩa tiếng Việt | Ví dụ tiếng Anh và bản dịch |
| ---: | --- | --- | --- | --- |
| 1 | **wake up** | /weɪk ʌp/ | dậy, tỉnh giấc | I wake up at six.<br> *Tôi thức giấc lúc sáu giờ.* |
...

## Câu mẫu

> I snoozed my alarm and got dressed in a hurry.
>
> Tôi bấm hoãn báo thức rồi vội mặc quần áo.

## Thực hành

Kể lại các việc bạn thường làm từ khi thức dậy đến khi ra khỏi nhà. Hãy nói hoặc viết 2–3 câu tiếng Anh và dùng ít nhất 3 mục trong bảng.

> Describe your morning routine.
```

- **Stage numbering:** Filename `stage-<NN>.md` (zero-padded 2+ digits, sorted numerically). Legacy `day-<NN>.md` files are also readable if manually dropped into `data/stages/`.
- **Category metadata:** Optional HTML comment `<!-- category: ... -->`. Default inference if absent: stages 1–20 → `Đời sống`, 21–30 → `Công nghệ`, 31+ → `Tự thêm`.
- **Word identity:** Stable ID per entry derived from stage number + normalized English term (plus index fallback if duplicate), so reordering or editing a sentence preserves progress cleanly.
- **Atomic writes:** Every save to `stage-XX.md` or `progress.json` writes to a temporary file in the **same directory** and atomically replaces the target file to prevent corruption on unexpected close.

### 5.2 Content-Addressed Audio Cache (`data/audio/<voice>/<hash>.mp3`)
- Filename hash = first 16 hex chars of SHA-256 of `trimmed, single-spaced English text`.
- **Why content-addressed:**
  - Editing a word or example sentence automatically maps to a new hash and triggers fresh MP3 generation—never plays stale audio.
  - Identical words/phrases across stages reuse the same MP3 cleanly without duplication.
  - Incremental batch generation automatically skips any hash that already exists on disk.
- Default voice: `en-US-AndrewNeural` (natural, clear American English matching CMU/Cambridge US IPA). User may switch voice (e.g., `en-US-AriaNeural`) in settings; audio stays cleanly separated per voice subfolder.

### 5.3 Progress & Settings (`data/progress.json`)
Stores:
- `unlockedStageNumber` (int, starts at `1`)
- `completedStages`: map of `stageNumber -> { completedAt, reviewCount }`
- `smartcardSessions`: map of `"<stageNumber>:<direction>"` (e.g., `"1:vi-to-en"`, `"1:en-to-vi"`) -> `{ queueWordIds, cleanMasteredWordIds, dirtyWordIds, currentWordId }` so each direction preserves independent in-progress state when toggling direction mid-session or closing the app. If a stage's words are edited in Stage Manager, the session reconciles added/removed word IDs cleanly.
- `weakWords`: map of `wordKey -> { stageNumber, term, missCount, lastMissedAt }`
- `settings`: `{ theme: "light" | "dark", playbackRate: 1.0 | 0.75, voice: "en-US-AndrewNeural", autoplayPauseMs: 1500, smartcardDirection: "vi-to-en" | "en-to-vi", shuffleSmartcard: true }`

---

## 6. Core User Flows & Features

### 6.1 Navigation & Stage Progression
- **Left Sidebar (collapsible on narrow windows):**
  - App header + Theme toggle (Light/Dark) + quick stats (e.g., `Đã xong 3 / 30 giai đoạn · 60 / 600 từ`).
  - Top view switcher:
    1. **Lộ trình học** (Stages list)
    2. **Từ hay quên** (badge with count of weak words)
    3. **Quản lý Giai đoạn** (Stage & Vocabulary Manager)
  - Stage list shows stage number, title, category chip, and status icon:
    - **Hoàn thành:** Checkmark (clickable anytime to review or re-study).
    - **Đang học (Unlocked frontier):** Active teal highlight.
    - **Chưa mở khóa:** Lock icon (muted, non-studyable; clicking shows a concise inline hint explaining the previous stage must be completed first).

### 6.2 Mode 1: Chế độ Đầy đủ (Full Study Mode)
- Header bar: Stage title, category badge, mode segmented switch (`Đầy đủ` | `Smartcard`), speed toggle (`1.0x` | `0.75x`), and **Nghe liên tiếp (Auto-play / Shadowing)** control (`Play/Pause`, highlights active word and scrolls smoothly into view, reads Word → brief pause → Example Sentence → brief pause → next word).
- Vocabulary list: Clean cards/rows showing:
  - Index (`01`–`20`), **Term/Phrase** + Play Word button, prominent **IPA** (`/ˈ.../`), **Vietnamese meaning**.
  - **Example sentence (EN)** + Play Sentence button, and italic **Vietnamese translation**.
  - Subtle indicator if a word is currently in `Từ hay quên` or missing MP3 (falls back to Windows TTS with a small tooltip).
- Bottom section of stage:
  - **Câu mẫu** card (English sentence + Play audio button + Vietnamese translation).
  - **Thực hành** card (Vietnamese instruction + English prompt).

### 6.3 Mode 2: Chế độ Smartcard
- Header bar:
  - Direction toggle: **Việt → Anh** (default) | **Anh → Việt**.
    - **Unlock & switching rule (Design call):** Achieving `N / N` clean passes (no Hint) in **either** direction (`Việt → Anh` OR `Anh → Việt`) enables **"Hoàn thành Giai đoạn"** (does not require completing both directions). Toggling direction mid-session switches to that direction's own independent saved session (`stageNumber:direction`) without erasing the other direction's progress.
  - Order toggle: **Xáo trộn** (default) | **Theo thứ tự**.
  - Clean mastery progress bar: `Đã nhớ sạch: X / N từ` (plus count remaining in queue).
  - **"Hoàn thành Giai đoạn"** primary CTA button:
    - **Disabled** while `cleanMastered < N` (with tooltip showing remaining count).
    - **Enabled & highlighted** (warm accent orange `#EA580C`) as soon as `cleanMastered == N` (every word in the stage passed without using Hint in this run).
    - Clicking **"Hoàn thành Giai đoạn"** marks the stage complete, unlocks `stage + 1` (if present), and transitions directly to `stage + 1` (or displays a stage-complete summary if already at the last stage).
    - When re-studying an already-completed stage, the button reads **"Hoàn thành lượt ôn tập"** (still gated on `N / N` clean passes) and increments `reviewCount`.
- Card behavior by direction:
  - **Việt → Anh:**
    - Prompt displays Vietnamese meaning (plus optional toggle to show/hide category or example hint).
    - Single focused text input to type the English term/phrase.
    - Answer matching: trim, case-insensitive, collapse multiple spaces, ignore trivial leading/trailing punctuation (`.,!?;:`).
    - On **Correct (without Hint):** green confirmation flash, shows IPA + auto-plays pronunciation (toggleable) + displays example sentence; adds word to `cleanMastered` and advances on `Enter`.
    - On **Wrong:** red shake/feedback, shows user input vs correct English term + IPA + plays pronunciation; adds word to `Weak Words` and pushes it to the back of the queue (at least 2 cards later if queue has >2 items so recall is real).
  - **Anh → Việt:**
    - Prompt displays English term + IPA + Play voice button.
    - User types Vietnamese meaning (optional — may also recall mentally and press `Enter`) to reveal the full reference Vietnamese meaning + example sentence.
    - Displays fuzzy keyword match feedback if the user typed an answer, alongside two clear self-confirm buttons: **"Đã nhớ" (`1` / `Enter`)** and **"Chưa nhớ" (`2`)**.
    - Choosing **"Đã nhớ"** (without Hint) marks the word clean-mastered; choosing **"Chưa nhớ"** adds it to `Weak Words` and re-queues it.
- **2-Step Hint (`Gợi ý` button / `F1` / `Alt+H`):**
  - Step 1: Gentle cue — for VI→EN shows first letter + word pattern (e.g. `w _ _ _   u _`) + IPA; for EN→VI plays audio + shows the English example sentence for context.
  - Step 2: Reveals the full answer + plays audio.
  - **Strict rule:** Pressing Hint even once marks the current attempt as hinted — the word is recorded in `Weak Words` and **re-queued to the back of the session** (cannot count toward clean `N/N` until recalled cleanly without Hint later in the session).
- **Keyboard Shortcuts (Smartcard):**
  - `Enter`: Check answer / Reveal / Advance to next card
  - `Ctrl+Space`: Replay current word pronunciation (in VI→EN only active after answer/hint is shown so it doesn't spoil, or always active in EN→VI)
  - `F1` or `Alt+H`: Trigger Hint (Step 1 → Step 2)
  - `1` / `2`: In EN→VI reveal state, confirm `Đã nhớ` / `Chưa nhớ`
  - `Ctrl+1` / `Ctrl+2`: Switch between Full Study and Smartcard modes

### 6.4 Từ hay quên (Weak Words Review)
- Aggregates all words recorded as missed or hinted across all unlocked/completed stages, sorted by highest miss count / most recent.
- Allows:
  - Quick scannable list with Stage badge, IPA, meaning, example sentence, and audio playback.
  - **"Ôn tập bằng Smartcard"** session over all weak words (same 2-direction & Hint rules).
  - **Graduation rule (Design call):** A word is removed from `Weak Words` only when recalled cleanly on its **first attempt** of a session (zero Hint, zero miss in that session — works both inside `Từ hay quên` Smartcard and during a normal Stage Smartcard review). If missed or hinted during the session, it still loops back in the current queue for practice, but stays in `Weak Words` for future review. The user can also manually dismiss any word in the `Từ hay quên` list.

### 6.5 Quản lý Giai đoạn (Stage & Vocabulary Manager)
- Dedicated view accessible anytime from the sidebar so the user can author/maintain content offline without rebuilding the app.
- **Stage list & CRUD:**
  - Lists all stages (`01` .. `30`, `31+`) with word count, category, and audio readiness indicator (e.g., `41/41 audio` or `Thiếu 4 audio`).
  - **Thêm Giai đoạn mới:** Auto-assigns next stage number (`31`, `32`, ...), inputs for Title, Category (`Đời sống` / `Công nghệ` / custom), optional `Câu mẫu` (EN + VI), and `Thực hành` (instruction + prompt).
  - **Chỉnh sửa / Xóa Giai đoạn:** Edit stage metadata; deleting a stage requires explicit confirmation and only deletes its `stage-XX.md` inside `data/stages/` (re-adjusting `unlockedStageNumber` safely if needed).
- **Vocabulary CRUD inside a Stage:**
  - Add / Edit / Delete individual word entries: `Từ hoặc cụm từ`, `IPA (Anh–Mỹ)`, `Nghĩa tiếng Việt`, `Câu ví dụ (EN)`, `Bản dịch câu ví dụ (VI)`.
  - **Dán nhanh Markdown (Bulk Import Helper):** Paste a Markdown table (same format generated by Gemini / `vietdm/learn-english`) into a modal/textarea → preview parsed rows → confirm to append/replace words in the stage in one click.
- **Automatic Audio Generation on Submit:**
  - Submitting a new/edited word, bulk import, or stage immediately writes `data/stages/stage-XX.md` to disk (100% offline-safe), then automatically invokes the built-in C# Edge Neural TTS generator for any new or changed English texts (word, example sentence, sample sentence) whose hash MP3 does not yet exist in `data/audio/<voice>/`.
  - Non-blocking live progress toast/bar in the UI (e.g., `Đang tạo audio: 12 / 40...` → `Đã tạo xong 40 file audio`).
  - If offline or network fails during submit: text changes remain safely saved; toast clearly informs the user that audio generation will retry when online, and the stage shows a 1-click **"Tạo audio còn thiếu"** button (plus Windows TTS fallback remains active immediately).

---

## 7. Voice & Audio Architecture

1. **Primary playback (Offline MP3):**
   - WebView2 maps `https://app.local/audio/` directly to `<ProjectRoot>/data/audio/` via `SetVirtualHostNameToFolderMapping`.
   - Frontend plays MP3s using HTML5 `Audio` with `audio.preservesPitch = true` and `audio.playbackRate = 1.0 | 0.75`.
2. **Built-in C# Edge Neural TTS Generator:**
   - Pure C# client (no Python, no Node, no external binaries) connecting to Microsoft Edge Read Aloud WebSocket endpoint using `en-US-AndrewNeural` (or user-selected `en-US` Neural voice) and saving returned MP3 bytes directly to `data/audio/<voice>/<hash>.mp3`.
   - Supports bounded concurrency (e.g., 4 concurrent requests with polite retry/backoff) so initial generation of all 30 stages (~1,230 clips) completes in ~1–2 minutes and single-word submit takes < 1 second.
   - Exposes both an in-app bridge command (triggered automatically on Stage Manager submit) and a CLI flag (`LearnEnglish.exe --generate-audio`) used during project setup to populate the initial 30 stages' audio.
3. **Fallback playback & Voice Switching (Design call — Always-available Offline Playback):**
   - Ordinary audio playback **never triggers network calls** (strict offline study boundary).
   - Audio resolution chain for a requested English text:
     1. Cached MP3 for the currently selected voice (`data/audio/<selected-voice>/<hash>.mp3`).
     2. If missing and selected voice differs from default, cached MP3 for the default voice (`data/audio/en-US-AndrewNeural/<hash>.mp3`).
     3. Offline `window.speechSynthesis` (`en-US`, honoring `0.75x / 1.0x` rate) as final fallback, with a subtle indicator that Neural MP3 has not been generated yet.
   - Switching voice in Settings does **not** automatically kick off a 1,230-clip download; instead, the user can explicitly generate missing audio per stage in Stage Manager (`"Tạo audio còn thiếu"`) or trigger a full-voice generation button in Settings when desired.

---

## 8. UI/UX Design System (`ui-ux-pro-max`)

Grounded in the `ui-ux-pro-max` adult study workspace design system (Flat/Minimalist, Light & Dark modes, WCAG AA ≥ 4.5:1 text contrast):

- **Color Tokens:**
  - **Light Mode:** Background `#F8FAFC`, Sidebar `#F0FDFA`, Card `#FFFFFF`, Foreground `#0F172A`, Muted `#475569`, Border `#CBD5E1`, Primary `#0D9488` (Teal), Primary Hover `#0F766E`, Accent/CTA `#EA580C` (Warm Orange), Success `#16A34A`, Error `#DC2626`.
  - **Dark Mode:** Background `#0F172A`, Sidebar `#111827`, Card `#1E293B`, Foreground `#F1F5F9`, Muted `#94A3B8`, Border `#334155`, Primary `#2DD4BF`, Primary Hover `#14B8A6`, Accent/CTA `#FB923C`, Success `#22C55E`, Error `#F87171`.
- **Typography (100% Offline Windows System Stack):**
  - Primary UI & Vietnamese text: `"Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif`.
  - IPA phonetic display: `"Segoe UI", "Lucida Sans Unicode", sans-serif` at crisp `1rem`–`1.15rem` with gentle letter-spacing and subtle pill badge styling so stress marks (`ˈ`, `ˌ`) and vowels (`ɚ`, `ɝ`, `ɹ`, `θ`) are effortlessly readable.
- **Visual & Accessibility Discipline:**
  - Inline SVG icons only (Lucide/Heroicons style); **no emojis as UI icons**.
  - Visible keyboard focus rings (`--color-ring`) on all interactive controls.
  - Smooth 150–200ms state transitions; honors `prefers-reduced-motion`.
  - Desktop-first responsive layout (minimum window `960×640`, scales cleanly up to 1440p/4K).

---

## 9. What's Left to the Builder

The builder has full freedom to decide:
- Exact C# namespace, project layout, and WinForms vs WPF outer window shell for hosting `WebView2` (whichever is lightest and cleanest on `.NET 10` WindowsDesktop).
- Exact JSON RPC message envelope over `window.chrome.webview.postMessage` / `WebMessageReceived`.
- Exact Markdown parser/serializer implementation and edge-case normalization rules (as long as all 30 imported files from `vietdm/learn-english` round-trip cleanly without data loss).
- Exact Edge Neural TTS WebSocket handshake/token headers and retry/backoff parameters (with automated verification against live generation of a sample clip).
- Unit & integration test layout (testing Markdown round-trip, path-containment guard, Smartcard queue/hint/unlock logic, and progress persistence).
- Exact publish script producing the portable `LearnEnglish.exe` inside the project root.
