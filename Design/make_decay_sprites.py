"""Original pixel-art decorations inspired by the project's olive/red DAW icon."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT=Path(__file__).resolve().parent/'Decay_Refs'
OUT.mkdir(exist_ok=True)
P={'o':'#22251c','d':'#3e4326','g':'#667936','h':'#859548',
   'm':'#4c622d','r':'#762d26','s':'#4d211e','t':'#9a4930',
   'b':'#61432b','l':'#896038','p':'#a0a65a','k':'#242625',
   'v':'#46504a','z':'#68766b','c':'#89734a'}
def new():
    global im,d
    im=Image.new('RGBA',(24,24))
    d=ImageDraw.Draw(im)
def poly(points,c): d.polygon(points,fill=P[c])
def rect(bounds,c): d.rectangle(bounds,fill=P[c])
def dot(x,y,c): d.point((x,y),fill=P[c])
def save(name): im.save(OUT/(name+'.png'))

new()
# Rotten apple. The dark patches are bruises and cavities, with no face.
poly([(4,8),(7,5),(10,5),(12,6),(15,5),(19,7),(21,10),(21,16),
      (19,19),(16,21),(11,22),(7,20),(4,17),(3,12)],'o')
poly([(5,9),(8,6),(10,6),(12,7),(15,6),(18,8),(20,10),(20,16),
      (17,19),(13,20),(8,19),(5,16),(4,12)],'g')
poly([(5,10),(8,7),(11,7),(10,9),(7,10),(6,13),(5,14)],'h')
poly([(5,15),(8,16),(10,18),(14,17),(17,18),(20,14),(20,17),
      (17,20),(12,21),(8,19)],'r')
poly([(8,18),(12,19),(17,19),(15,21),(11,21)],'s')
poly([(14,8),(17,8),(19,10),(18,13),(16,14),(13,12),(12,10)],'d')
poly([(15,9),(17,9),(18,11),(16,13),(14,11)],'s')
rect((15,10,16,11),'r')
poly([(5,13),(7,14),(9,15),(12,15),(13,17),(10,18),(7,16)],'m')
rect((8,15,9,16),'d'); dot(7,11,'p')
poly([(10,6),(10,3),(12,1),(14,1),(12,4),(12,6)],'b')
dot(12,2,'l')
rect((18,17,19,18),'t'); dot(6,16,'t')
save('01_Rotten_Apple')

new()
# Corroded floppy disk with mold along its lower edge.
poly([(3,3),(18,3),(21,6),(21,20),(19,22),(3,22),(2,20),(2,5)],'o')
poly([(4,4),(17,4),(20,7),(20,19),(18,21),(4,21),(3,19),(3,6)],'v')
rect((6,4,16,10),'k'); rect((7,4,15,8),'z'); rect((12,4,14,8),'k')
rect((6,12,17,19),'k'); rect((7,13,16,18),'c')
rect((8,14,14,14),'b'); rect((8,16,13,16),'b')
poly([(3,17),(6,16),(8,18),(11,18),(13,20),(18,18),(20,18),
      (19,21),(4,21)],'m')
rect((4,18,6,19),'g'); dot(9,19,'h'); rect((17,19,18,20),'r')
save('02_Moldy_Floppy')

new()
# Oxidized integrated circuit, exposed pins and corrosion.
for y in (6,9,12,15,18):
    rect((2,y,5,y+1),'c'); rect((18,y,21,y+1),'c')
for x in (7,10,13,16):
    rect((x,2,x+1,5),'z'); rect((x,19,x+1,22),'c')
poly([(6,4),(17,4),(19,6),(19,18),(17,20),(5,20),(4,18),(4,6)],'o')
poly([(6,5),(17,5),(18,7),(18,17),(16,19),(6,19),(5,17),(5,7)],'k')
rect((7,7,16,16),'v'); rect((8,8,15,15),'k')
rect((9,9,12,9),'z'); rect((9,11,14,11),'z')
poly([(5,14),(8,13),(10,15),(13,15),(15,18),(17,18),(16,19),(6,19)],'m')
rect((7,15,8,17),'g'); dot(11,17,'h'); dot(17,8,'r')
save('03_Oxidized_Chip')

new()
# Cassette with cracked shell and leaking oxide.
poly([(3,5),(20,5),(22,7),(22,18),(20,20),(3,20),(1,18),(1,7)],'o')
poly([(3,6),(19,6),(21,8),(21,17),(19,19),(3,19),(2,17),(2,8)],'b')
rect((4,8,18,13),'k'); rect((5,9,17,12),'v')
for x in (7,15):
    d.ellipse((x-2,9,x+2,13),fill=P['c'])
    dot(x,11,'k')
poly([(6,19),(8,15),(16,15),(18,19)],'k')
poly([(8,18),(9,16),(15,16),(16,18)],'v')
poly([(17,6),(16,9),(19,11),(18,14),(21,16),(21,8),(19,6)],'m')
rect((19,10,20,12),'g'); dot(18,8,'h')
poly([(11,6),(10,8),(12,10),(11,13),(13,11),(12,8),(13,6)],'s')
save('04_Corroded_Tape')

# Reference sheet with nearest-neighbor enlargement and separate sprites.
sheet=Image.new('RGB',(480,156),'#272a2f')
sd=ImageDraw.Draw(sheet)
font=ImageFont.truetype(str(Path(__file__).resolve().parents[1]/
    'Assets/Fonts/Pixelify/static/PixelifySans-Regular.ttf'),13)
for i,p in enumerate(sorted(OUT.glob('0*.png'))):
    x=i*120
    sd.rectangle((x+3,3,x+116,120),fill='#121315',outline='#3c4149')
    pic=Image.open(p).resize((96,96),Image.Resampling.NEAREST)
    sheet.paste(pic,(x+12,14),pic)
    sd.text((x+7,127),p.stem[3:].replace('_',' ').upper(),font=font,fill='#c1cdd5')
sheet.save(OUT/'Reference_Sheet.png')
