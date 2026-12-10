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
if __name__ == "__main__":
    try:
        if sys.argv[1] == "translate": translate()
        elif sys.argv[1] == "voice": voice()
        else: raise ValueError("operation")
    except Exception:
        print("Local provider failed: check installed dependencies, models and microphone.", file=sys.stderr)
        sys.exit(1)
