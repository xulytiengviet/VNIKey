"""Explicit, offline-only worker. Install dependencies/models separately.
No downloads, telemetry, temporary WAV files or text logging in this script.
Protocol: UTF-8 stdin/stdout; errors are generic on stderr.
"""
import os
import sys
sys.stdin.reconfigure(encoding='utf-8-sig')
sys.stdout.reconfigure(encoding='utf-8')
os.environ["HF_HUB_OFFLINE"] = "1"
os.environ["TRANSFORMERS_OFFLINE"] = "1"
os.environ["HF_HUB_DISABLE_TELEMETRY"] = "1"
os.environ["ARGOS_DEVICE_TYPE"] = "cpu"
def translate():
    import argostranslate.translate as at
    text = sys.stdin.read(16001)
    if not text.strip() or len(text) > 16000:
        raise ValueError("input")
    # Explicit direction: no unreliable detection of unaccented Vietnamese.
    source, target = sys.argv[2:4]
    if (source, target) not in {("vi", "en"), ("en", "vi")}:
        raise ValueError("direction")
    langs = {lang.code: lang for lang in at.get_installed_languages()}
    translation = langs[source].get_translation(langs[target])
    if translation is None:
        raise RuntimeError("model")
    print(translation.translate(text), end="")
def voice():
    import queue
    import numpy as np
    import sounddevice as sd
    from faster_whisper import WhisperModel
    from pathlib import Path
    model_dir = Path(os.environ["VNIKEY_ASR_MODEL"])
    if not model_dir.is_absolute() or not model_dir.is_dir():
        raise ValueError("local model")
    q = queue.Queue(maxsize=600)
    import threading
    stop = threading.Event()
    overflow = threading.Event()
    def callback(data, frames, time, status):
        try: q.put_nowait(data.copy())
        except queue.Full: overflow.set()
    def signal():
        sys.stdin.readline()
        stop.set()
    threading.Thread(target=signal, daemon=True).start()
    with sd.InputStream(samplerate=16000, channels=1, dtype="float32", blocksize=3200, callback=callback):
        stop.wait(120)
    if overflow.is_set(): raise RuntimeError("overflow")
    chunks = []
    while not q.empty(): chunks.append(q.get_nowait())
    if not chunks: raise ValueError("empty audio")
    audio = np.concatenate(chunks).ravel()
    model = WhisperModel(str(model_dir), device="cpu", compute_type="int8", local_files_only=True)
    segments, _ = model.transcribe(audio, language="vi", vad_filter=True, beam_size=3)
    print(" ".join(s.text.strip() for s in segments).strip(), end="")
def voice_live():
    language = sys.argv[2] if len(sys.argv) > 2 else "vi"
    if language not in {"vi", "en", "ja"}:
        raise ValueError("language")
    """Local chunked dictation. stdout emits UTF-8 final chunks, one per line."""
    import queue
    import threading
    import numpy as np
    import sounddevice as sd
    from pathlib import Path
    from faster_whisper import WhisperModel
    model_dir = Path(os.environ["VNIKEY_ASR_MODEL"])
    if not model_dir.is_absolute() or not model_dir.is_dir():
        raise ValueError("local model")
    stop = threading.Event()
    done = threading.Event()
    overflow = threading.Event()
    q = queue.Queue(maxsize=150)
    def signal():
        sys.stdin.readline()
        stop.set()
    threading.Thread(target=signal, daemon=True).start()
    model = WhisperModel(str(model_dir), device="cpu", compute_type="int8", local_files_only=True)
    if stop.is_set():
        return
    def callback(data, frames, clock, status):
        if status:
            overflow.set()
        try:
            q.put_nowait(data.copy())
        except queue.Full:
            overflow.set()
    def capture():
        try:
            with sd.InputStream(samplerate=16000, channels=1, dtype="float32", blocksize=3200, callback=callback):
                stop.wait(120)
        except Exception:
            overflow.set()
        finally:
            done.set()
    producer = threading.Thread(target=capture, daemon=True)
    producer.start()
    try:
        while not done.is_set() or not q.empty():
            if overflow.is_set():
                raise RuntimeError("capture overflow")
            chunks = []
            while len(chunks) < 20 and (not done.is_set() or not q.empty()):
                if overflow.is_set():
                    raise RuntimeError("capture overflow")
                try:
                    chunks.append(q.get(timeout=0.2))
                except queue.Empty:
                    continue
            if not chunks:
                continue
            audio = np.concatenate(chunks).ravel()
            if len(audio) < 1600 or float(np.sqrt(np.mean(audio * audio))) < 0.002:
                continue
            segments, _ = model.transcribe(audio, language=language, vad_filter=True, beam_size=1, condition_on_previous_text=False)
            text = " ".join(" ".join(s.text.split()) for s in segments).strip()
            if text:
                print(text, flush=True)
        if overflow.is_set():
            raise RuntimeError("capture overflow")
    finally:
        stop.set()
        producer.join(timeout=2)

if __name__ == "__main__":
    try:
        if sys.argv[1] == "translate": translate()
        elif sys.argv[1] == "voice": voice()
        elif sys.argv[1] == "voice-live": voice_live()
        else: raise ValueError("operation")
    except Exception:
        print("Local provider failed: check installed dependencies, models and microphone.", file=sys.stderr)
        sys.exit(1)
