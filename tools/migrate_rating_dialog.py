"""Move the rating dialog controls out of WorldPlaces.xml into a separate
dialog window layout (WorldPlacesRating.xml, window 79811).

Run once for the 2.1.38 layout change; the script is idempotent (skins that
already have WorldPlacesRating.xml are reported and left alone).
"""

import glob
import io
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

CONTROL_RE = re.compile(
    r'(?s)(?P<block>[ ]*<control>\r?\n[ ]*<description>(?:rating dialog [a-z]+|rating star \d)</description>.*?</control>\r?\n)'
)

OLD_COMMENT = '<!-- rating dialog overlay and restore button (since 2.1.27) -->'
NEW_COMMENT = '<!-- restore full list button (rating dialog moved to WorldPlacesRating.xml in 2.1.38) -->'

HEADER = (
    '<window>\r\n'
    '  <id>79811</id>\r\n'
    '  <defaultcontrol>60</defaultcontrol>\r\n'
    '  <allowoverlay>no</allowoverlay>\r\n'
    '  <controls>\r\n'
)

DWHD_BACKGROUND = (
    '    <control>\r\n'
    '      <description>rating dialog background base</description>\r\n'
    '      <type>image</type>\r\n'
    '      <id>0</id>\r\n'
    '      <posX>419</posX>\r\n'
    '      <posY>140</posY>\r\n'
    '      <width>1048</width>\r\n'
    '      <height>710</height>\r\n'
    '      <texture>black.png</texture>\r\n'
    '      <visible>string.equals(#WorldPlaces.RatingDialogActive,true)</visible>\r\n'
    '    </control>\r\n'
    '    <control>\r\n'
    '      <description>rating dialog background</description>\r\n'
    '      <type>image</type>\r\n'
    '      <id>1</id>\r\n'
    '      <posX>419</posX>\r\n'
    '      <posY>140</posY>\r\n'
    '      <width>1048</width>\r\n'
    '      <height>710</height>\r\n'
    '      <texture>context_background.png</texture>\r\n'
    '      <colordiffuse>ffffffff</colordiffuse>\r\n'
    '      <visible>string.equals(#WorldPlaces.RatingDialogActive,true)</visible>\r\n'
    '    </control>\r\n'
)


def migrate(path):
    with io.open(path, 'r', encoding='utf-8', newline='') as handle:
        text = handle.read()
    folder = os.path.dirname(path)
    target = os.path.join(folder, 'WorldPlacesRating.xml')
    if os.path.exists(target):
        print('skip (already migrated):', path)
        return False
    blocks = CONTROL_RE.findall(text)
    descriptions = re.findall(r'<description>([^<]+)</description>', '\n'.join(blocks))
    expected = [
        'rating dialog dim',
        'rating dialog heading',
        'rating star 1', 'rating star 2', 'rating star 3', 'rating star 4', 'rating star 5',
        'rating dialog list',
    ]
    if sorted(descriptions) != sorted(expected):
        raise SystemExit('unexpected rating controls in %s: %r' % (path, descriptions))
    rest = CONTROL_RE.sub('', text)
    if OLD_COMMENT in rest:
        rest = rest.replace(OLD_COMMENT, NEW_COMMENT)
    controls = ''.join(blocks)
    dwhd = os.path.basename(folder) == 'DefaultWideHD' or os.path.basename(os.path.dirname(folder)) == 'DefaultWideHD'
    if dwhd:
        # Between the dim layer (70) and the heading control: opaque panel so no
        # facade content shows through on DefaultWideHD.
        dim_end = controls.find('</control>\r\n') + len('</control>\r\n')
        controls = controls[:dim_end] + DWHD_BACKGROUND + controls[dim_end:]
    body = HEADER + controls + '  </controls>\r\n</window>\r\n'
    with io.open(target, 'w', encoding='utf-8', newline='') as handle:
        handle.write(body)
    with io.open(path, 'w', encoding='utf-8', newline='') as handle:
        handle.write(rest)
    print('migrated:', path, '->', target)
    return True


def main():
    paths = sorted(glob.glob(os.path.join(ROOT, 'Skins', '*', 'WorldPlaces.xml')))
    extra = os.path.join(ROOT, 'extras', 'DefaultWideHD', 'WorldPlaces.xml')
    if os.path.exists(extra):
        paths.append(extra)
    changed = 0
    for path in paths:
        if migrate(path):
            changed += 1
    print('files migrated:', changed, 'of', len(paths))


if __name__ == '__main__':
    main()
