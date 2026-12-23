"""Build a layered 520x340 concept using the project's ChannelSettings frame."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import struct
import sys

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'Assets/Image/DAWIcons/SampleSettingsIcons'
OUT = Path(__file__).resolve().parent
SIZE = (520, 340)
original = Image.open(SRC / 'Channel_Settings_Window_NEW.png').convert('RGBA')
empty = lambda: Image.new('RGBA', SIZE)
def crop_layer(im, bounds):
    out = empty()
    out.paste(im.crop(bounds), bounds[:2])
    return out
def box(im, bounds, color):
    ImageDraw.Draw(im).rectangle(bounds, fill=color)
def panel(bounds):
    x,y,r,b = bounds
    im = empty()
    box(im,(x,y,r,b),'#08090a')
    box(im,(x+1,y+1,r,b),'#3c4149')
    box(im,(x+1,y+1,r-1,b-1),'#1b1d20')
    return im
fontpath = ROOT / 'Assets/Fonts/Pixelify/static/PixelifySans-Regular.ttf'
def lettering(text, x, y, w, h, color):
    im = empty()
    font = ImageFont.truetype(str(fontpath), 24)
    bb = font.getbbox(text)
    tmp = Image.new('L',(bb[2]-bb[0]+2,bb[3]-bb[1]+2))
    ImageDraw.Draw(tmp).text((1-bb[0],1-bb[1]),text,font=font,fill=255)
    tmp = tmp.resize((w,h),Image.Resampling.NEAREST).point(lambda p: 255 if p>100 else 0)
    ink = Image.new('RGBA',tmp.size,color)
    im.paste(ink,(x,y),tmp)
    return im
def merge(*layers):
    out=empty()
    for layer in layers: out=Image.alpha_composite(out,layer)
    return out
def button(bounds, text, active=False):
    x,y,r,b=bounds
    im=panel(bounds)
    box(im,(x+3,y+3,r-3,b-3),'#121315')
    tw=min(r-x-10,len(text)*8)
    return merge(im,lettering(text,(x+r-tw)//2,(y+b-13)//2,tw,13,
                              '#10ed4b' if active else '#c1cdd5'))

# Keep every original outer frame pixel, including the close button and screws.
frame=original.copy()
box(frame,(16,35,504,330),'#272a2f')
title=lettering('SAMPLE ENVELOPE',28,8,150,13,'#10ed4b')
headpanel=merge(panel((16,36,186,119)),panel((194,36,504,119)))
tab_vol=button((22,51,70,102),'VOL',True)
tab_pan=button((74,51,122,102),'PAN')
tab_pitch=button((126,51,180,102),'PITCH')
headlabels=lettering('ON',83,108,18,8,'#10ed4b')
status=empty()
box(status,(72,107,79,115),'#08090a')
box(status,(74,109,77,113),'#10ed4b')

# Use the actual waveform display, preserving its exact border and grid.
grid=crop_layer(original,(16,126,504,281))
for x,y in [(85,165),(342,220)]:
    box(grid,(x,y,x,y),original.getpixel((20,130)))
curve=empty()
d=ImageDraw.Draw(curve)
pts=[(27,267),(92,147),(161,186),(345,186),(457,268),(493,268)]
d.line(pts,fill='#10ed4b',width=2)
for x,y in pts[1:-1]:
    box(curve,(x-3,y-3,x+3,y+3),'#08090a')
    box(curve,(x-2,y-2,x+2,y+2),'#10ed4b')
graphlabels=merge(lettering('A',40,259,8,12,'#c1cdd5'),
                  lettering('D',139,259,8,12,'#c1cdd5'),
                  lettering('S',267,259,8,12,'#c1cdd5'),
                  lettering('R',412,259,8,12,'#c1cdd5'))

footer=panel((16,286,504,330))
mode=merge(button((22,290,96,326),'FULL',True),
           button((102,290,176,326),'GATE'))
# Match the original ChannelSettings knob size, spacing and indicator.
knob_layers=[]
indicator=Image.open(SRC/'btn_Knob_48_Indicator.png').convert('RGBA')
for cx,name in [(234,'ATT'),(311,'DEC'),(388,'SUS'),(465,'REL')]:
    knobs=empty()
    circle=original.crop((cx-24,41,cx+24,89))
    knobs.paste(circle,(cx-24,41))
    knobs.alpha_composite(indicator,(cx-24,41))
    label=lettering(name,cx-15,94,30,14,'#c1cdd5')
    knob_layers.extend([(name+' label',label),(name+' dial',knobs)])
footer=merge(footer,panel((184,286,504,330)))
footer=merge(footer,lettering('PLAYBACK / SAMPLE LENGTH',199,295,205,12,'#c1cdd5'),
             lettering('DSP 01',438,303,51,12,'#10ed4b'))

# PSD layer records, including Photoshop section dividers for real folders.
groups=[
 ('Window chrome',[('Title',title)]),
 ('Source selector',[('Status label',headlabels),('LED',status),('VOL',tab_vol),('PAN',tab_pan),('PITCH',tab_pitch)]),
 ('ADSR dials',knob_layers),
 ('Envelope display',[('Stage labels',graphlabels),('Curve and handles',curve),('Original display frame',grid)]),
 ('Playback',[('FULL and GATE',mode),('Panel',footer)]),
 ('Base',[('Control panels',headpanel),('Original window frame',frame)])
]

# Optional second pass. Keep the original concept available alongside it.
if '--instrument' in sys.argv or '--decay' in sys.argv or '--wave' in sys.argv:
    identification=merge(lettering('DSP 01 / ENV',309,9,91,11,'#89969e'),
                         lettering('01',444,9,15,11,'#10ed4b'))
    # A small custom signal mark in the title strip.
    mark=empty()
    md=ImageDraw.Draw(mark)
    md.line([(411,15),(415,15),(415,11),(419,11),(419,18),
             (423,18),(423,13),(427,13),(427,15),(431,15)],
            fill='#10ed4b',width=1)
    # Scope graduations sit just inside the original display border.
    scale=empty()
    sd=ImageDraw.Draw(scale)
    for x in range(28,497,8):
        major=(x-28)%40==0
        sd.line((x,129,x,134 if major else 131),
                fill='#45634a' if major else '#294332')
    # A compact green signal indicator and a pixel mascot in the footer.
    signature=empty()
    box(signature,(415,292,497,324),'#1b1d20')
    box(signature,(416,293,496,323),'#121315')
    face=['00111100','01111110','11011011','11111111',
          '01100110','00111100','00101000']
    for yy,row in enumerate(face):
        for xx,p in enumerate(row):
            if p=='1':
                box(signature,(420+xx*3,298+yy*3,422+xx*3,300+yy*3),'#10ed4b')
    signature=merge(signature,lettering('DSP',451,299,36,10,'#c1cdd5'),
                    lettering('01',451,312,18,8,'#10ed4b'))
    if '--decay' in sys.argv or '--wave' in sys.argv:
        mark=empty()  # Keep the title lettering without the signal squiggle.
        signature=empty()
        box(signature,(415,292,497,324),'#1b1d20')
        box(signature,(416,293,496,323),'#121315')
        apple=Image.open(OUT/'Decay_Refs/01_Rotten_Apple.png').convert('RGBA')
        signature.alpha_composite(apple,(419,296))
        signature=merge(signature,lettering('DSP',451,299,36,10,'#c1cdd5'),
                        lettering('01',451,312,18,8,'#10ed4b'))
    if '--wave' in sys.argv:
        scale=empty()
        sd=ImageDraw.Draw(scale)
        for i in range(1,32):
            x=16+round(i*61/4)
            major=i%4==0
            sd.line((x,129,x,134 if major else 131),
                    fill='#45634a' if major else '#294332')
        identification=merge(lettering('ENV 01 / SMP',309,9,91,11,'#89969e'),
                             lettering('01',444,9,15,11,'#10ed4b'))
        signature=empty()
        box(signature,(415,292,497,324),'#1b1d20')
        box(signature,(416,293,496,323),'#121315')
        apple=Image.open(OUT/'Decay_Refs/01_Rotten_Apple.png').convert('RGBA')
        signature.alpha_composite(apple,(419,296))
        signature=merge(signature,lettering('ENV',451,299,36,10,'#c1cdd5'),
                        lettering('01',451,312,18,8,'#10ed4b'))
        axis=empty()
        # Small legends in unused display space, aligned to the native pixel grid.
        axis=merge(lettering('AMP',35,137,21,8,'#728976'),
                   lettering('TIME',464,251,28,8,'#728976'))
        scale_labels=empty()
        for x,s in [(77,'01'),(199,'02'),(321,'03'),(443,'04')]:
            scale_labels=merge(scale_labels,lettering(s,x,137,13,7,'#58735c'))
        groups.insert(0,('Wave display legends',[
            ('Amplitude and time',axis),('Time divisions',scale_labels)]))
    groups.insert(0,('Instrument markings',[
        ('Signal mark',mark),('Unit identification',identification),
        ('Scope graduations',scale),('Signal badge',signature)]))
def pack(fmt,*v): return struct.pack('>'+fmt,*v)
def pascal(s):
    b=s.encode('ascii')[:255]
    b=bytes([len(b)])+b
    return b+b'\0'*((-len(b))%4)
def tagged(key,data):
    return b'8BIM'+key+pack('I',len(data))+data+b'\0'*(len(data)%2)
records=[]
def record(name,im=None,section=None):
    if im is None or im.getbbox() is None:
        bounds=(0,0,0,0); chans=[]
    else:
        bounds=im.getbbox()
        tile=im.crop(bounds)
        chans=[(-1,tile.getchannel('A').tobytes())]
        chans += [(i,tile.getchannel(c).tobytes()) for i,c in enumerate('RGB')]
    x,y,r,b=bounds
    extra=pack('I',0)+pack('I',0)+pascal(name)
    if section is not None:
        extra+=tagged(b'lsct',pack('I',section)+(b'8BIMpass' if section==1 else b''))
    rec=pack('iiiiH',y,x,b,r,len(chans))
    for cid,data in chans: rec+=pack('hI',cid,len(data)+2)
    rec+=b'8BIM'+(b'pass' if section==1 else b'norm')+bytes([255,0,0,0])
    rec+=pack('I',len(extra))+extra
    records.append((rec,b''.join(pack('H',0)+data for _,data in chans)))
for name,layers in groups:
    record(name,section=1)
    for lname,im in layers: record(lname,im)
    record('</Layer group>',section=3)
layerinfo=pack('h',len(records))+b''.join(r for r,_ in records)+b''.join(c for _,c in records)
layerinfo+=b'\0'*(len(layerinfo)%2)
layersection=pack('I',len(layerinfo))+layerinfo+pack('I',0)
composite=empty()
for _,layers in reversed(groups):
    for _,im in reversed(layers): composite=Image.alpha_composite(composite,im)
rgb=Image.new('RGB',SIZE)
rgb.paste(composite,mask=composite.getchannel('A'))
header=b'8BPS'+pack('H',1)+b'\0'*6+pack('HIIHH',3,340,520,8,3)
merged=b''.join(rgb.getchannel(c).tobytes() for c in 'RGB')
psd=header+pack('I',0)+pack('I',0)+pack('I',len(layersection))+layersection+pack('H',0)+merged
suffix='_Wave' if '--wave' in sys.argv else '_Decay' if '--decay' in sys.argv else '_Instrument' if '--instrument' in sys.argv else ''
(OUT/('Channel_Envelope'+suffix+'_Layers.psd')).write_bytes(psd)
rgb.save(OUT/('Channel_Envelope'+suffix+'_Preview.png'))
