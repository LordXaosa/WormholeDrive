node "$(dirname "$0")/build.js" "C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2" "$(dirname "$0")/preview.html"
mkdir -p "$(dirname "$0")/sounds" && cp "$(dirname "$0")/../../Sounds/"*.ogg "$(dirname "$0")/sounds/"
# The game's skybox, for this machine's preview only (never packaged).
SKY="C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2/GameData/Vanilla/Content/Environment/Skybox/Default/Starfield.dds"
mkdir -p "$(dirname "$0")/sky" && cp -u "$SKY" "$(dirname "$0")/sky/starfield.dds"
