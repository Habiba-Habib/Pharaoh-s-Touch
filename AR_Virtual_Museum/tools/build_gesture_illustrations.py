"""Build the original hand diagrams used by the Unity gesture guide."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "unity_museum/Virtual_Museum/Assets/Resources/GestureGuide"
S = 2
SIZE = (360, 420)
INK = (76, 44, 35, 255)
CREASE = (137, 76, 51, 255)
NAIL = (244, 187, 151, 255)


def curve(start, segments):
    points = [start]
    for a, b, end in segments:
        x, y = points[-1]
        for i in range(1, 19):
            t = i / 18
            points.append(((1-t)**3*x + 3*(1-t)**2*t*a[0] + 3*(1-t)*t*t*b[0] + t**3*end[0],
                           (1-t)**3*y + 3*(1-t)**2*t*a[1] + 3*(1-t)*t*t*b[1] + t**3*end[1]))
    return points


def render(pose, side):
    size = tuple(v*S for v in SIZE)
    image = Image.new("RGBA", size)

    def shape(start, segments):
        pts = [(int(x*S), int(y*S)) for x, y in curve(start, segments)]
        mask = Image.new("L", size)
        d = ImageDraw.Draw(mask)
        d.polygon(pts, fill=255)
        shade = Image.new("RGBA", size)
        sd = ImageDraw.Draw(shade)
        for x in range(size[0]):
            t = x / size[0]
            sd.line((x, 0, x, size[1]), fill=(int(249-47*t), int(191-53*t), int(143-47*t), 255))
        image.paste(shade, (0, 0), mask)
        ImageDraw.Draw(image).line(pts + [pts[0]], fill=INK, width=3*S, joint="curve")

    def line(start, segments, color=CREASE, width=2):
        pts = [(int(x*S), int(y*S)) for x, y in curve(start, segments)]
        ImageDraw.Draw(image).line(pts, fill=color, width=width*S, joint="curve")

    def nail(box):
        ImageDraw.Draw(image).rounded_rectangle(tuple(int(v*S) for v in box), radius=8*S,
                                                  fill=NAIL, outline=CREASE, width=2*S)

    def finger(x, y, w, h):
        shape((x, y+h), [((x-5,y+h*.5),(x-4,y+5),(x+w*.38,y)),
            ((x+w*.8,y-4),(x+w+3,y+5),(x+w,y+h*.45)),
            ((x+w,y+h*.75),(x+w-2,y+h),(x,y+h))])

    if side and pose == "pinch":
        shape((120,398), [((117,356),(91,323),(94,276)), ((93,226),(102,193),(119,165)),
            ((141,135),(179,102),(208,112)), ((243,119),(265,150),(271,181)),
            ((276,198),(263,206),(250,201)), ((234,197),(225,174),(210,160)),
            ((194,149),(181,159),(169,177)), ((154,199),(150,221),(155,242)),
            ((176,226),(209,212),(235,201)), ((249,196),(262,200),(265,212)),
            ((269,227),(257,236),(244,243)), ((220,257),(201,274),(188,293)),
            ((175,323),(180,363),(186,398))])
        nail((242,181,263,199))
        line((150,251), [((167,257),(183,264),(192,278))])
    elif side:
        shape((116,398), [((118,363),(90,315),(93,264)), ((90,211),(109,168),(145,151)),
            ((168,132),(196,130),(221,147)), ((251,160),(265,183),(263,208)),
            ((263,237),(249,270),(225,296)), ((196,322),(183,357),(184,398))])
        for y in (151,185,219):
            finger(166, y, 81, 38)
            line((184,y+20), [((199,y+15),(215,y+19),(224,y+25))])
        if pose in ("up", "down"):
            shape((108,235), [((97,207),(91,177),(95,150)), ((97,123),(107,96),(105,65)),
                ((104,42),(120,31),(136,39)), ((151,45),(151,62),(149,85)),
                ((144,116),(151,142),(159,159)), ((166,184),(151,219),(133,241))])
            nail((113,43,139,69))
        else:
            shape((105,237), [((109,211),(127,198),(151,195)), ((175,192),(207,201),(225,218)),
                ((237,231),(226,247),(210,246)), ((190,242),(171,237),(153,240)),
                ((135,246),(121,250),(105,237))])
    elif pose == "pinch":
        for x,y,w,h in ((163,78,36,110),(202,91,34,105),(238,117,29,90)):
            finger(x,y,w,h)
        shape((121,399), [((122,359),(89,320),(88,265)), ((84,223),(98,194),(124,179)),
            ((147,167),(186,177),(215,205)), ((241,231),(246,268),(223,303)),
            ((199,331),(186,361),(190,399))])
        shape((125,207), [((125,187),(127,168),(138,148)), ((150,126),(156,105),(148,93)),
            ((142,84),(127,101),(117,109)), ((104,116),(95,108),(101,96)),
            ((114,75),(137,51),(153,54)), ((177,57),(188,83),(184,109)),
            ((181,143),(165,173),(154,207))])
        shape((101,279), [((80,262),(57,238),(53,210)), ((49,179),(67,135),(96,105)),
            ((107,91),(125,91),(135,103)), ((145,116),(136,130),(125,143)),
            ((106,165),(103,185),(109,200)), ((118,216),(132,226),(140,239))])
        nail((106,100,128,120))
        line((113,272), [((144,262),(171,268),(187,286))])
    else:
        shape((119,400), [((122,357),(95,325),(86,277)), ((74,239),(82,191),(109,163)),
            ((136,137),(190,133),(224,149)), ((253,164),(270,196),(266,238)),
            ((268,286),(228,321),(195,351)), ((187,370),(191,387),(191,400))])
        for x,y,w,h in ((102,125,39,92),(141,112,40,102),(182,119,38,100),(221,137,33,86)):
            finger(x,y,w,h)
            line((x+6,y+40), [((x+14,y+35),(x+23,y+35),(x+w-5,y+40))])
        if pose in ("up", "down"):
            shape((94,245), [((78,225),(70,194),(69,167)), ((68,138),(78,106),(76,75)),
                ((73,49),(83,31),(103,32)), ((125,33),(132,51),(129,74)),
                ((125,109),(125,136),(138,159)), ((150,184),(134,227),(114,247))])
            nail((85,38,119,68))
        else:
            shape((90,228), [((100,205),(121,190),(145,186)), ((176,182),(215,194),(236,210)),
                ((253,224),(245,244),(228,247)), ((198,249),(170,234),(149,239)),
                ((127,247),(104,248),(90,228))])
            nail((212,210,235,234))
        line((123,288), [((148,279),(180,283),(199,296))])
    if pose == "down":
        image = image.transpose(Image.Transpose.ROTATE_180)
    if pose in ("up", "down"):
        d = ImageDraw.Draw(image)
        x, start, end = 32*S, 138*S, 48*S
        if pose == "down":
            start, end = size[1]-start, size[1]-end
        d.line((x, start, x, end), fill=(76, 203, 193, 255), width=5*S)
        sign = 1 if end > start else -1
        d.polygon([(x-10*S,end-sign*12*S),(x+10*S,end-sign*12*S),(x,end)],
                  fill=(76, 203, 193, 255))
    if pose == "pinch":
        d = ImageDraw.Draw(image)
        x, y = ((263, 207) if side else (110, 104))
        d.ellipse(((x-7)*S,(y-7)*S,(x+7)*S,(y+7)*S), fill=(76,203,193,255),
                  outline=(28,83,79,255), width=2*S)
    return image.resize(SIZE, Image.Resampling.LANCZOS)


ROOT.mkdir(parents=True, exist_ok=True)
for pose in ("pinch", "up", "down", "fist"):
    for view in ("front", "side"):
        render(pose, view == "side").save(ROOT / (pose + "_" + view + ".png"))
