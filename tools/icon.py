from PIL import Image,ImageDraw
i=Image.new('RGBA',(256,256));d=ImageDraw.Draw(i)
d.rounded_rectangle((0,0,255,255),58,'#151720')
d.rounded_rectangle((40,46,216,170),19,'#a39aff')
d.rounded_rectangle((54,60,202,156),9,'#151720')
d.rounded_rectangle((83,190,173,204),7,'#a39aff')
d.polygon([(119,80),(159,80),(159,118),(139,138),(90,138),(105,121),(131,121),(141,111),(141,97),(105,97)],fill='#83f5cf')
i.save('src/dock.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
