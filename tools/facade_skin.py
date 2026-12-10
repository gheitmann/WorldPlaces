"""Replace the text-only webcam list (id 50) with a facadeview.

Catavolt's review: a listcontrol cannot show webcam thumbnails and left/right
must stay free for skin navigation. The original plugin skin used a facadeview
with thumbnailpanel, filmstrip and coverflow, each bound to <onleft>2</onleft>.
"""
import pathlib
import re

FACADE = """    <control>
      <description>webcam facade</description>
      <type>facadeview</type>
      <id>50</id>
      <control>
        <description>Thumbnail panel</description>
        <type>thumbnailpanel</type>
        <id>50</id>
        <posX>80</posX>
        <posY>120</posY>
        <width>400</width>
        <height>700</height>
        <itemWidth>190</itemWidth>
        <itemHeight>158</itemHeight>
        <thumbWidth>180</thumbWidth>
        <thumbHeight>120</thumbHeight>
        <textureWidth>180</textureWidth>
        <textureHeight>120</textureHeight>
        <thumbPosX>5</thumbPosX>
        <thumbPosY>4</thumbPosY>
        <keepaspectratio>yes</keepaspectratio>
        <font>font12</font>
        <font2>font10</font2>
        <font3>font10</font3>
        <textXOff>5</textXOff>
        <textYOff>126</textYOff>
        <textcolor>ffffffff</textcolor>
        <selectedColor>ffffffff</selectedColor>
        <dimColor>80ffffff</dimColor>
        <unfocusedAlpha>200</unfocusedAlpha>
        <enableFocusZoom>yes</enableFocusZoom>
        <zoomXPixels>12</zoomXPixels>
        <zoomYPixels>12</zoomYPixels>
        <showScrollbar>yes</showScrollbar>
        <scrollbarWidth>18</scrollbarWidth>
        <scrollbarHeight>680</scrollbarHeight>
        <onleft>2</onleft>
        <onright>2</onright>
        <onup>2</onup>
        <ondown>2</ondown>
      </control>
      <control>
        <description>Filmstrip view</description>
        <type>filmstrip</type>
        <id>50</id>
        <posX>80</posX>
        <posY>120</posY>
        <width>400</width>
        <height>700</height>
        <itemWidth>190</itemWidth>
        <itemHeight>158</itemHeight>
        <thumbWidth>180</thumbWidth>
        <thumbHeight>120</thumbHeight>
        <textureWidth>180</textureWidth>
        <textureHeight>120</textureHeight>
        <thumbPosX>5</thumbPosX>
        <thumbPosY>4</thumbPosY>
        <keepaspectratio>yes</keepaspectratio>
        <thumbVAlign>middle</thumbVAlign>
        <font>font12</font>
        <font2>font10</font2>
        <font3>font10</font3>
        <showFrame>no</showFrame>
        <showFolder>no</showFolder>
        <showBackGround>no</showBackGround>
        <enableFocusZoom>yes</enableFocusZoom>
        <scrollOffset>2</scrollOffset>
        <showScrollbar>yes</showScrollbar>
        <scrollbarHeight>680</scrollbarHeight>
        <onleft>2</onleft>
        <onright>2</onright>
        <onup>2</onup>
        <ondown>2</ondown>
      </control>
      <control>
        <description>Cover flow view</description>
        <type>coverflow</type>
        <id>50</id>
        <posX>80</posX>
        <posY>120</posY>
        <width>400</width>
        <height>700</height>
        <cardWidth>280</cardWidth>
        <cardHeight>158</cardHeight>
        <angle>55</angle>
        <sideShift>40</sideShift>
        <sideGap>18</sideGap>
        <sideDepth>160</sideDepth>
        <offsetY>0</offsetY>
        <selectedOffsetY>-20</selectedOffsetY>
        <speed>8</speed>
        <spinSpeed>8</spinSpeed>
        <font1>font12</font1>
        <font2>font10</font2>
        <label1>#selecteditem</label1>
        <label2>#selecteditem2</label2>
        <keepaspectratio>yes</keepaspectratio>
        <unfocusedAlpha>180</unfocusedAlpha>
        <textColor>FFFFFFFF</textColor>
        <selectedColor>FFFFFFFF</selectedColor>
        <shadowDistance>1</shadowDistance>
        <showBackground>no</showBackground>
        <showScrollbar>yes</showScrollbar>
        <scrollbarHeight>680</scrollbarHeight>
        <onleft>2</onleft>
        <onright>2</onright>
        <onup>2</onup>
        <ondown>2</ondown>
      </control>
    </control>
"""


def main():
    root = pathlib.Path(__file__).resolve().parents[1]
    pattern = re.compile(r'    <control>\s*<description>webcam list</description>.*?</control>\n', re.S)
    for skin in sorted(pathlib.Path(root / "Skins").glob("*/WorldPlaces.xml")):
        text = skin.read_text(encoding="utf-8-sig")
        if "<type>facadeview</type>" in text and 'webcam facade' in text:
            print("skip (already facade):", skin)
            continue
        new_text, count = pattern.subn(FACADE, text)
        if count != 1:
            print("SKIP (pattern count %d): %s" % (count, skin))
            continue
        skin.write_text(new_text, encoding="utf-8")
        print("patched:", skin)


if __name__ == "__main__":
    main()
