import cairocffi as cairo, math
S=256
surf=cairo.ImageSurface(cairo.FORMAT_ARGB32,S,S); c=cairo.Context(surf)
def rrect(x,y,w,h,r):
    c.new_sub_path(); c.arc(x+w-r,y+r,r,-math.pi/2,0); c.arc(x+w-r,y+h-r,r,0,math.pi/2)
    c.arc(x+r,y+h-r,r,math.pi/2,math.pi); c.arc(x+r,y+r,r,math.pi,1.5*math.pi); c.close_path()
# background: deep teal-to-black gradient, rounded
g=cairo.RadialGradient(128,110,10,128,128,190); g.add_color_stop_rgb(0,0.10,0.22,0.26); g.add_color_stop_rgb(1,0.02,0.03,0.05)
rrect(0,0,S,S,36); c.set_source(g); c.fill()
# 32:9 screen: 224 wide x 63 tall
W,H=224,63; X=(S-W)/2; Y=96
rrect(X,Y,W,H,7); c.set_source_rgb(0.05,0.08,0.10); c.fill_preserve()
c.set_source_rgb(0.92,0.93,0.95); c.set_line_width(4); c.stroke()
# old 16:9 area (dashed) in the middle: 112 wide
w169=H*16/9; x169=(S-w169)/2
c.set_dash([5,4]); c.set_line_width(2); c.set_source_rgba(0.6,0.75,0.8,0.8)
c.rectangle(x169,Y+6,w169,H-12); c.stroke(); c.set_dash([])
# outward arrows from the 16:9 box to the screen edges
def arrow(x0,x1,y):
    c.set_source_rgb(0.85,0.30,0.35); c.set_line_width(4); c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.move_to(x0,y); c.line_to(x1,y); c.stroke()
    d=1 if x1>x0 else -1
    c.move_to(x1+d*2,y); c.line_to(x1-d*9,y-7); c.line_to(x1-d*9,y+7); c.close_path(); c.fill()
yc=Y+H/2
arrow(x169-6,X+14,yc); arrow(x169+w169+6,X+W-14,yc)
# HUD hint at the far top-left corner: a spool + small mask drops
c.set_source_rgb(0.92,0.93,0.95)
c.arc(X+14,Y+13,5,0,2*math.pi); c.set_line_width(2.5); c.stroke()
for i in range(4):
    cx=X+26+i*8; cy=Y+13
    c.move_to(cx,cy-5); c.curve_to(cx+4,cy-1,cx+3,cy+4,cx,cy+5); c.curve_to(cx-3,cy+4,cx-4,cy-1,cx,cy-5); c.fill()
# ornate thread flourishes above and below the screen (needle & thread motif)
def flourish(y,flip):
    s=-1 if flip else 1
    c.set_source_rgb(0.92,0.93,0.95); c.set_line_width(2.5); c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.move_to(40,y); c.curve_to(80,y-14*s,100,y+10*s,128,y-6*s); c.curve_to(156,y+10*s,176,y-14*s,216,y); c.stroke()
    # needle in the middle
    c.set_line_width(2)
    c.move_to(128,y-6*s-12*s); c.line_to(128,y-6*s+10*s); c.stroke()
    c.arc(128,y-6*s-15*s,3,0,2*math.pi); c.stroke()
flourish(70,False); flourish(186,True)
surf.write_to_png("icon.png")
