from pathlib import Path
from PIL import Image, ImageDraw
canvas = Image.new('RGB', (480,300))
draw = ImageDraw.Draw(canvas)

# Pixel lettering, five columns by seven rows.
glyphs = {
    'A':'0E11111F111111','B':'1E11111E11111E','C':'0F10101010100F',
    'D':'1E11111111111E','E':'1F10101E10101F','F':'1F10101E101010',
    'G':'0F10101711110F','H':'1111111F111111','I':'1F04040404041F',
    'J':'0702020212120C','K':'11121418141211','L':'1010101010101F',
    'M':'111B1515111111','N':'11191513111111','O':'0E11111111110E',
    'P':'1E11111E101010','Q':'0E11111115120D','R':'1E11111E141211',
    'S':'0F10100E01011E','T':'1F040404040404','U':'1111111111110E',
    'V':'11111111110A04','W':'11111115151B11','X':'11110A040A1111',
    'Y':'11110A04040404','Z':'1F01020408101F',
    '0':'0E11131519110E','1':'040C040404040E','2':'0E11010204081F',
    '3':'1E01010E01011E','4':'02060A121F0202','5':'1F10101E01011E',
    '6':'0E10101E11110E','7':'1F010204080808','8':'0E11110E11110E',
    '9':'0E11110F01010E', '-':'0000001F000000', '.':'00000000000C0C',
    '/':'01010204081010', ':':'000C0C000C0C00', ' ':'00000000000000',
    '+':'0004041F040400', '[':'0E08080808080E', ']':'0E02020202020E'
}
parts = ['<svg xmlns="http://www.w3.org/2000/svg" width="960" height="600" viewBox="0 0 480 300" shape-rendering="crispEdges">']
def box(x,y,w,h,c):
    parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{c}"/>')
    if w > 0 and h > 0:
        draw.rectangle((x,y,x+w-1,y+h-1),fill=c)
def label(x,y,s,c,scale=1):
    for ch in s:
        rows = glyphs.get(ch,glyphs[' '])
        for row in range(7):
            bits = int(rows[row*2:row*2+2],16)
            for col in range(5):
                if bits & (1 << (4-col)):
                    box(x+col*scale,y+row*scale,scale,scale,c)
        x += 6*scale
def plate(x,y,w,h,face='#25292b'):
    box(x,y,w,h,'#101213')
    box(x+1,y+1,w-2,h-2,'#51595b')
    box(x+2,y+2,w-3,h-3,'#151819')
    box(x+3,y+3,w-6,h-6,face)
def inset(x,y,w,h):
    box(x,y,w,h,'#111415')
    box(x+1,y+1,w-2,h-2,'#444c4d')
    box(x+2,y+2,w-4,h-4,'#101715')
def screw(x,y):
    box(x,y,7,7,'#111314'); box(x+1,y+1,5,5,'#62696a')
    box(x+2,y+2,3,3,'#303638'); box(x+2,y+3,3,1,'#111314')
def led(x,y,on=True):
    box(x,y,7,7,'#101313'); box(x+1,y+1,5,5,'#334d2d' if on else '#303637')
    box(x+2,y+2,3,3,'#79e43f' if on else '#414748')
    if on: box(x+2,y+2,2,1,'#b4fa7a')
def button(x,y,w,h,s,active=False):
    plate(x,y,w,h,'#253727' if active else '#292e30')
    label(x+(w-len(s)*6)//2,y+(h-7)//2,s,'#79e43f' if active else '#a7b0aa')
box(0,0,480,300,'#151819')
plate(5,5,470,290,'#282d2f')
for x in (10,463):
    for y in (10,283): screw(x,y)
plate(21,12,438,27,'#1b2022')
label(31,20,'SMP LAB / ENVELOPE','#74e638',1)
label(276,21,'CH 01 / DSP 2.4','#8d9996')
button(408,16,44,19,'BACK')
plate(21,43,438,24)
label(30,51,'MOD SOURCE','#99a5a1')
button(104,46,48,18,'VOL',True)
button(155,46,48,18,'PAN')
button(206,46,48,18,'PITCH')
led(404,51); label(415,51,'ON','#9daa9d')
inset(21,72,438,130)
# Display grid and divisions.
for x in range(31,451,10): box(x,81,1,111,'#263b30')
for y in range(82,193,10): box(30,y,420,1,'#263b30')
for x in range(31,451,50): box(x,81,1,111,'#36533a')
box(31,191,419,1,'#527149')
label(35,76,'ENV / VOL','#7a9c74')
# Envelope with stepped transitions and control points.
points=[(34,190),(83,96),(141,119),(315,119),(420,189),(447,189)]
def line(x1,y1,x2,y2,c):
    n=max(abs(x2-x1),abs(y2-y1),1)
    for i in range(n+1):
        x=round(x1+(x2-x1)*i/n); y=round(y1+(y2-y1)*i/n)
        box(x,y,2,2,c)
for a,b in zip(points,points[1:]): line(*a,*b,'#75e339')
for x,y in points[1:-1]:
    box(x-3,y-3,7,7,'#111914'); box(x-2,y-2,5,5,'#7be43d')
for x,s in [(44,'A'),(107,'D'),(215,'S'),(368,'R')]:
    label(x,179,s,'#8baa7d')
plate(21,208,438,65)
def knob(cx,cy,angle):
    # Pixel-stepped dial with rim, shade and index.
    for dy in range(-13,14):
        for dx in range(-13,14):
            d=dx*dx+dy*dy
            if d<=169:
                c='#111415' if d>144 else ('#566061' if d>105 and dy<0 else '#1c2021' if d>105 else '#303638' if dx+dy<0 else '#25292b')
                box(cx+dx,cy+dy,1,1,c)
    import math
    r=math.radians(angle)
    line(cx+round(5*math.sin(r)),cy-round(5*math.cos(r)),cx+round(10*math.sin(r)),cy-round(10*math.cos(r)),'#8ce846')
for x,s,v,a in [(53,'ATT','012',-48),(122,'DEC','080',-10),(191,'SUS','075',35),(260,'REL','120',58)]:
    knob(x,232,a)
    label(x-9,248,s,'#a5afaa')
    label(x-9,258,v,'#73cf41')
inset(296,214,155,53)
label(304,220,'PLAY MODE','#9ea9a3')
button(304,231,65,21,'FULL',True)
button(374,231,69,21,'GATE')
label(306,256,'ONE SHOT / ENV','#708479')
# Footer and a tiny pixel skull mascot.
label(25,281,'CSL AUDIO / 2004','#75817b')
label(220,281,'HW EMULATION 01','#75817b')
skull=['00111100','01111110','11011011','11111111','01100110','00111100','00101000']
for yy,row in enumerate(skull):
    for xx,p in enumerate(row):
        if p=='1': box(437+xx*2,278+yy*2,2,2,'#79df42')
parts.append('</svg>')
Path(__file__).with_name('SampleEnvelope_Concept.svg').write_text(''.join(parts),encoding='utf-8')
canvas.resize((960,600),Image.Resampling.NEAREST).save(Path(__file__).with_name('SampleEnvelope_Concept.png'))
