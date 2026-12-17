"""Build local, fictional rival and fish dialogue strips. Run with python Tools/Trial.py."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

rows = [
    "迎战 GLM 大小姐", "迎战 OpenAI 大小姐", "迎战 Claude 大小姐",
    "电视已收好 · 点它看看", "日翼已收好 · 点它看看", "通关！点拳套看看",
    "再战 GLM 大小姐，咱不服", "再战 OpenAI 大小姐，加油",
    "再战 Claude 大小姐，就差一口气",
    "三关全胜！今天鱼说了算",
    "贪吃 · 戳两下脸，有吃的吗？",
    "撒娇 · 摸摸头，戳戳脸",
    "表演 · 敢戳我两下吗？",
    "害羞 · 不许戳脸……两下也不行",
    "点点她 · 给她打气", "再战满能量 · 这次换我来",
]

def strip(index, text):
    # Supersample just one tile. The empty border protects neighbouring mip levels.
    tile = Image.new("RGBA", (2048, 256))
    pen = ImageDraw.Draw(tile)
    font_path = "C:/Windows/Fonts/msyhbd.ttc"
    for size in range(116, 91, -2):
        font = ImageFont.truetype(font_path, size)
        box = pen.textbbox((0, 0), text, font=font)
        width = box[2] - box[0]
        if width <= 1716:
            break
    assert width <= 1716, text
    gold, blue = "#ffda84", "#78e3ff"
    main, other = (gold, blue) if 3 <= index <= 5 or index == 9 else (blue, gold)
    extent = width // 2 + 137
    left, right = 1024 - extent, 1024 + extent
    pen.rounded_rectangle((left, 17, right, 238), 106, fill="#041431ed", outline="#497794", width=4)
    pen.rounded_rectangle((left+10, 27, right-10, 228), 96, fill="#0c2140da", outline="#1d5076", width=3)
    for side in (-1, 1):
        x = 1024 + side * (extent - 107)
        pen.arc((x-104,24,x+104,232), -66 if side==1 else 114, 66 if side==1 else 246, main, 7)
        x += 21 * side
        pen.polygon([(x,80),(x+7,116),(x+30,128),(x+7,140),
                     (x,176),(x-7,140),(x-30,128),(x-7,116)], fill=other)
    x, y = 1024-(box[2]+box[0])//2, 128-(box[3]+box[1])//2
    pen.text((x,y+5), text, font=font, fill="#020917")
    pen.text((x,y), text, font=font, fill="#fff1c3" if main==gold else "#d9faff")
    return tile.resize((1024,128),Image.Resampling.LANCZOS)


if __name__ == "__main__":
    assert len(rows) == 16
    sheet = Image.new("RGBA",(1024,2048))
    for i, text in enumerate(rows):
        sheet.paste(strip(i,text),(0,i*128))
    sheet.save(Path(__file__).resolve().parents[1]/"Assets/Reef/FryTrial.png")
