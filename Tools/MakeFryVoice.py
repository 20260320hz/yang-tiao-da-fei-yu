"""Generate cached, short Chinese character calls; the game plays WAVs offline.

Use the isolated voice environment, not the Unity runtime. No cloned speaker.
Requires edge-tts and ffmpeg. Existing clips are kept unless --force is used.
"""
import argparse
import asyncio
import hashlib
import json
import math
from pathlib import Path
import shutil
import struct
import subprocess
import wave

ROOT = Path(__file__).resolve().parents[1]
VOICE = "zh-CN-XiaoyiNeural"
LINES = {
    "Curious": ["嗯？", "咦？"],
    "Hello": ["你来啦。", "嗨。"],
    "Happy": ["嘿嘿。", "好耶！"],
    "Protest": ["哼！", "痒啦！"],
    "Hungry": ["饿了……", "想吃。"],
    "Sleepy": ["唔……", "困困。"],
    "Invite": ["陪我玩嘛。", "看我，看我！"],
    "Startled": ["诶？！", "哎呀！"],
    "Comfort": ["抱一下。", "再试一次嘛。"],
    "Victory": ["我厉害吧！", "赢啦！"],
    "Defeat": ["唔，没事。", "下次赢回来。"],
    "Think": ["让我想想。", "有办法啦。"],
}


def finish(raw, target):
    with wave.open(str(raw), "rb") as f:
        assert f.getnchannels() == 1 and f.getsampwidth() == 2
        rate = f.getframerate()
        frames = f.readframes(f.getnframes())
    values = list(struct.unpack("<" + "h" * (len(frames) // 2), frames))
    active = [i for i, v in enumerate(values) if abs(v) > 90]
    if not active:
        raise RuntimeError("Silent speech: " + str(raw))
    lo = max(0, active[0] - int(rate * .035))
    hi = min(len(values), active[-1] + int(rate * .09))
    values = values[lo:hi]
    rms = math.sqrt(sum(v*v for v in values) / len(values))
    peak = max(abs(v) for v in values)
    gain = min(3900 / max(rms, 1), 24500 / max(peak, 1), 3)
    fade = max(1, int(rate * .006))
    out = [round(v * gain * min(1, i/fade, (len(values)-1-i)/fade))
           for i, v in enumerate(values)]
    with wave.open(str(target), "wb") as f:
        f.setparams((1, 2, rate, 0, "NONE", ""))
        f.writeframes(struct.pack("<" + "h"*len(out), *out))
    return len(out) / rate


async def main(force):
    import edge_tts
    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        raise RuntimeError("ffmpeg is required")
    cache = ROOT / "Builds/Voice/Source"
    output = ROOT / "Assets/Reef/Voice"
    cache.mkdir(parents=True, exist_ok=True)
    output.mkdir(parents=True, exist_ok=True)
    records = []
    for cue, lines in LINES.items():
        for i, line in enumerate(lines):
            name = f"Fry{cue}{i}"
            mp3, raw, wav = cache/(name+".mp3"), cache/(name+".wav"), output/(name+".wav")
            if not mp3.exists() or force:
                await edge_tts.Communicate(line, VOICE, rate="+8%", pitch="+16Hz",
                                          connect_timeout=10, receive_timeout=25).save(str(mp3))
            if not wav.exists() or force:
                subprocess.run([ffmpeg, "-v", "error", "-y", "-i", str(mp3),
                                "-ac", "1", "-ar", "24000", str(raw)], check=True)
                finish(raw, wav)
            with wave.open(str(wav), "rb") as f:
                duration = f.getnframes() / f.getframerate()
            if not .15 <= duration <= 4:
                raise RuntimeError(f"Unexpected duration {name}: {duration}")
            records.append(dict(cue=cue, variant=i, text=line, file=wav.name,
                                seconds=round(duration, 3), sha256=hashlib.sha256(wav.read_bytes()).hexdigest()))
            print(f"{name}: {duration:.2f}s", flush=True)
    data = dict(provider="Microsoft Edge speech via edge-tts", voice=VOICE,
                library_version=edge_tts.__version__, rate="+8%", pitch="+16Hz",
                format="24kHz mono PCM16", runtime="offline prerecorded playback",
                cloned_voice=False, lines=records)
    (ROOT/"Tools/FryVoiceManifest.json").write_text(json.dumps(data, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")


if __name__ == "__main__":
    args = argparse.ArgumentParser()
    args.add_argument("--force", action="store_true")
    asyncio.run(main(args.parse_args().force))
