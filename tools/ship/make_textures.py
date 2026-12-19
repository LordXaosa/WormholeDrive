"""Decodes the game's light armour colour and normal maps (BC-compressed DDS) to PNGs for the browser preview.
    python make_textures.py <out folder>"""
import os, sys
from PIL import Image
SKIN = "C:/Program Files (x86)/Steam/steamapps/common/SpaceEngineers2/GameData/Vanilla/Content/ArmorSkins/LightArmor/Standard/V1/LightArmor_Standard_V1_"
out = sys.argv[1]
os.makedirs(out, exist_ok=True)
Image.open(SKIN + "cm.dds").convert("RGB").resize((2048, 1024), Image.LANCZOS).save(os.path.join(out, "armor.png"), optimize=True)
Image.open(SKIN + "nr.dds").convert("RGB").resize((2048, 1024), Image.LANCZOS).save(os.path.join(out, "armor_nr.png"), optimize=True)
print("ok", os.listdir(out))
