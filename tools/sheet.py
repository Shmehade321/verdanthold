"""Contact sheet: sheet.py out.jpg cell cols files..."""
import sys; from PIL import Image,ImageDraw
out,cell,cols=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); fs=sys.argv[4:]
W=Image.new('RGB',(cell*cols,(cell+12)*((len(fs)+cols-1)//cols)),(90,60,120)); d=ImageDraw.Draw(W)
for i,f in enumerate(fs):
    im=Image.open(f).convert('RGBA'); im.thumbnail((cell,cell)); x,y=i%cols*cell,i//cols*(cell+12); W.paste(im,(x,y),im); n=f.replace('\\','/').split('/')[-1]
    d.text((x+2,y+cell),n[:26],fill='white')
W.save(out,quality=85)
