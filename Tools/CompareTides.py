"""Combine four Unity turntables with genuine start bytes and final stats."""
from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[1]
logs = root / "Logs"
text = (logs / "LineageFour.log").read_text(encoding="utf8", errors="replace")
titles = ["贴地奔跑", "腾跃追光", "点按喂养", "跟随事件"]
seeds = re.findall(r"^Lineage pilot=(\d+) start=(\S+)", text, re.M)
pilots = ["5", "6", "7", "8"]
if [p for p, _ in seeds] != pilots or len(set(s for _, s in seeds)) != 1:
    raise ValueError("Expected identical initial genes for pilots 5–8")
rows = re.findall(r"^Journey pilot=(\d+) .*?molts=6 .*?armor=(\d+) wing=(\d+) pulse=(\d+)", text, re.M)
if [r[0] for r in rows] != pilots or "Exiting batchmode successfully" not in text:
    raise ValueError("Incomplete run. Check Logs/LineageFour.log")


def label(value, x, y, color, size):
    return (r"drawtext=fontfile='C\:/Windows/Fonts/msyhbd.ttc':text='"
            f"{value}':fontsize={size}:fontcolor={color}:x={x}:y={y}")


inputs, graph = [], []
for i, (pilot, armor, wing, pulse) in enumerate(rows):
    folder = logs / ("Lineage" + pilot)
    if any(not (folder / f"turn-{n:03d}.jpg").is_file() for n in range(288)):
        raise FileNotFoundError(folder)
    inputs.extend(["-framerate", "24", "-i", str(folder / "turn-%03d.jpg")])
    stats = f"护甲 {armor}    翼力 {wing}    脉冲 {pulse}"
    title = label(titles[i], 20, 12, "0xffdfa0", 24)
    subtitle = label(stats, "w-text_w-21", 17, "0xacede9", 18)
    graph.append(f"[{i}:v]crop=512:288:224:198,scale=640:360:flags=lanczos,setsar=1,"
                 f"drawbox=x=0:y=0:w=iw:h=49:color=0x081426@0.90:t=fill,{title},{subtitle}[c{i}]")
graph.append("[c0][c1][c2][c3]xstack=inputs=4:layout=0_0|640_0|0_360|640_360,"
             "drawbox=x=638:y=0:w=4:h=ih:color=0x081426:t=fill,"
             "drawbox=x=0:y=358:w=iw:h=4:color=0x081426:t=fill[v]")
dest = logs / "Tide-Four.mp4"
subprocess.run(["ffmpeg", "-v", "error", "-y", *inputs,
                "-ss", "22", "-t", "12", "-i", str(root / "Assets/Reef/Nursery.wav"),
                "-filter_complex", ";".join(graph), "-map", "[v]", "-map", "4:a",
                "-af", "afade=t=in:d=0.3,afade=t=out:st=10.6:d=1.4",
                "-c:v", "libx264", "-crf", "16", "-preset", "fast", "-pix_fmt", "yuv420p",
                "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", str(dest)], check=True)
print(dest)
