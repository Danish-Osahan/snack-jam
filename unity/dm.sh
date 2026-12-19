#!/bin/zsh
# Design match: render level 21 from the canvas render's camera (PlayLevelTests.DesignMatch) and put it beside the
# render. Usage: unity/dm.sh path/to/world_new2.png  ->  unity/captures/design_compare.png. Unity editor must be closed.
cd "${0:A:h}"
U=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity
$U -batchmode -projectPath "$PWD/SnackJam" -runTests -testPlatform PlayMode -testFilter DesignMatch -testResults "$PWD/dm-results.xml" -logFile "$PWD/dm.log"
grep -o 'result="[A-Za-z]*"' dm-results.xml | head -1
python3 -I - "$1" <<'PY'
import sys; from PIL import Image
a=Image.open(sys.argv[1]).convert("RGB"); b=Image.open("captures/design_match.png").convert("RGB").resize(a.size)
c=Image.new("RGB",(a.width*2+10,a.height),"white"); c.paste(a,(0,0)); c.paste(b,(a.width+10,0)); c.save("captures/design_compare.png")
PY
