from pathlib import Path
from PIL import Image, ImageDraw
root=Path(__file__).resolve().parents[1]
src=Image.open(root/'Assets/Image/DAWIcons/SampleSettingsIcons/Channel_Settings_Window_NEW.png').convert('RGBA')
im=src.copy()
d=ImageDraw.Draw(im)
d.rectangle((16,35,504,330),fill='#272a2f')
def panel(x,y,r,b):
    d.rectangle((x,y,r,b),fill='#08090a')
    d.rectangle((x+1,y+1,r,b),fill='#3c4149')
    d.rectangle((x+1,y+1,r-1,b-1),fill='#1b1d20')
panel(16,36,186,119)
panel(194,36,504,119)
for bounds in [(24,50,69,97),(74,50,119,97),(124,50,180,97)]:
    panel(*bounds)
    x,y,r,b=bounds
    d.rectangle((x+3,y+3,r-3,b-3),fill='#121315')
im.paste(src.crop((16,126,504,281)),(16,126))
# Keep the original display border. Align the axes with its grid.
d.line((28,145,28,265),fill='#2b5434')
d.line((28,265,489,265),fill='#2b5434')
for x in range(77,444,61):
    d.line((x,262,x,265),fill='#406349')
for y in (152,177,202,227,252):
    d.line((28,y,31,y),fill='#406349')
panel(25,102,179,116)
panel(16,286,504,330)
for bounds in [(22,290,96,326),(102,290,176,326)]:
    panel(*bounds)
    x,y,r,b=bounds
    d.rectangle((x+3,y+3,r-3,b-3),fill='#121315')
chip=Image.open(root/'Design/Decay_Refs/03_Oxidized_Chip.png').convert('RGBA')
im.alpha_composite(chip,(467,296))
im.save(root/'Assets/Resources/DAW/Envelope/PanelClean.png')
