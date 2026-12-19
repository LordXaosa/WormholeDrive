"""Writes the source of the WormholeDrive content project (definitions, texts, icon, survival unlock), ready for Keen's builder.

    python make_content.py <output folder>

The plugin's own component is not in these sources: Keen's builder can't load plugin types. build_content.sh adds it
between the builder's two passes (add_plugin_parts.py).

The block is the jump drive Keen modelled for Space Engineers 2 and never used (GameData/Vanilla/Content/Blocks/JumpDrive/750):
its body, damaged and broken models, its four spinning rotors and its icon all come from the game and its Mod SDK.
"""
import json, os, shutil, subprocess, sys, uuid

HERE = os.path.dirname(os.path.abspath(__file__))
SDK = r"C:/Program Files (x86)/Steam/steamapps/common/Space Engineers 2 - Mod SDK"
PROJECT_ID = "5b0f1c52-7d7e-4a55-9b0b-6a9a3f5d1e01"  # also the id the shaders are read under (WormholeShaders.Project)
VANILLA = "56dacb76-e25e-468a-9432-21964a9a0569"
GRAVITY_SUBCATEGORY = "846e15ed-ed42-4761-a810-6dafb4dc696a"  # G menu, Movement: where the gravity generator is
INITIAL_UNLOCK = "c7b8e669-e76b-4edb-aa18-8067d0340b96"
EN_US = "f59b9226-51d4-4fe7-9479-dfd24c60a387"
NS = uuid.UUID("6c0f3d52-7d0e-4d0f-9a51-5e2f1c9b7a10")
G = lambda name: str(uuid.uuid5(NS, name))
B = {"System.Runtime": "1.0.0.0", "VRage": "4.1.1.97"}
BG = {"Game2": "4.1.1.97", **B}

out = sys.argv[1]
assets = os.path.join(out, "Assets")
if os.path.exists(out):
    shutil.rmtree(out)


def write(path, value):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(value if isinstance(value, str) else json.dumps(value, indent=2))


def meta(path, asset_id, items=()):
    write(path + ".meta", {"$Bundles": B, "$Type": "VRage:Keen.VRage.ContentPipeline.Metafiles.MetaData", "$Value": {"AssetID": asset_id, "InternalItems": list(items)}})


def in_set(name):
    return {"$Type": "VRage:Keen.VRage.ContentPipeline.Definitions.DefinitionSetItem", "DefinitionSetName": name}


write(os.path.join(out, "WormholeDrive.vrgproj"), {"$Bundles": B, "$Type": "VRage:Keen.VRage.Core.Project.VRageProjectData", "$Value": {
    "Name": "WormholeDrive", "Version": "1.0.0.0", "Type": "DLC",
    "ProjectID": {"Guid": PROJECT_ID, "ModId": None, "ServiceId": ""}, "ModSetup": None,
    "ProjectDependencies": [{"Guid": VANILLA, "ModId": None, "ServiceId": ""}],
    "ProjectDirectories": [], "UsedBuildStream": "", "DefinitionSetNames": ["World", "Core"],
    "GameExecutable": "", "GameExecutableSearchPaths": [], "ReferencedAssemblies": [],
    "ReferencedAssembliesSearchPaths": [],
    "EditorExtensionAssemblies": [], "EditorExtensionAssembliesSearchPaths": [], "SkipContentMounting": False, "EnableIgnoreProcessingErrorFlags": False}})
os.makedirs(os.path.join(out, "Content"), exist_ok=True)
meta(assets, G("Assets"), [in_set("World")])
meta(os.path.join(out, "Content"), G("Content"))
for folder, items in (("Blocks", ()), ("Blocks/WormholeDrive", ()), ("Overrides", ()), ("Texts", (in_set("Core"),))):
    os.makedirs(os.path.join(assets, folder), exist_ok=True)
    meta(os.path.join(assets, folder), G("folder:" + folder), items)

icon = os.path.join(assets, "Blocks", "WormholeDrive", "WormholeDrive_Icon.png")
shutil.copyfile(os.path.join(SDK, "GameData/Vanilla/Assets/Blocks/JumpDrive/750/Model/Icon/JumpDriveIcon.png"), icon)
meta(icon, G("icon"))

subprocess.run([sys.executable, os.path.join(HERE, "block_defs.py"), os.path.join(assets, "Blocks", "WormholeDrive"), G("icon"), GRAVITY_SUBCATEGORY], check=True)

kinds = [G("WormholeDrive_BlockKind"), G("WormholeStation_BlockKind")]
write(os.path.join(assets, "Overrides", "InitialUnlock.partialdef"), {"$Bundles": BG, "$Type": "VRage:Keen.VRage.ContentPipeline.Definitions.PartialDefinitionDiff", "$Value": {
    "BaseDefinition": INITIAL_UNLOCK, "PartialDefinitionKind": "Override",
    "Manipulator": {"BlockKinds": {"$DeltaEncoded": True, "Removed": [], "Added": kinds}},
    "DefinitionType": "Game2:Keen.Game2.Simulation.GameSystems.Progression.ProgressionInitialUnlockConfiguration", "PriorityOverride": False}})
meta(os.path.join(assets, "Overrides", "InitialUnlock.partialdef"), G("unlock"))

texts = os.path.join(assets, "Texts", "WormholeDrive.loc-texts")
write(texts, {"WormholeDrive": "Wormhole Jump Drive",
              "WormholeDriveSmall": "Wormhole Jump Drive (small)",
              "WormholeDriveStation": "Wormhole Station Drive",
              "WormholeStation": "Wormhole Station Drive",
              "WormholeDriveDescription": "Opens a wormhole 100 m ahead, through which the ship jumps. Afterwards its core is hot and has to be cooled: with hydrogen from the ship's tanks, or with ice from a container that touches the drive. Only one works on a ship. The small one is for smaller ships and shorter jumps.",
              "WormholeStationDescription": "Holds a gate open to the wormhole drive of another station of yours, for as long as both have the power."})
meta(texts, G("texts"))
write(os.path.join(assets, "Texts", "en-US_WormholeDrive.def"), {"$Bundles": B, "$Type": "VRage:Keen.VRage.Library.Localization.CultureInfoAssetDefinitionObjectBuilder", "$Value": {
    "Guid": G("culture"), "CultureId": EN_US, "Resources": [{"Key": G("texts-resource"), "Value": {"ContentId": "WormholeDriveTexts", "Asset": "{G}" + G("texts")}}]}})
meta(os.path.join(assets, "Texts", "en-US_WormholeDrive.def"), G("culture"))
print("content source written to", out)
