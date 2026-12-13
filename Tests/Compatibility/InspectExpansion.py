"""Read-only target asset inventory. Requires UnityPy; writes metadata only, never game assets."""
import argparse
import hashlib
import json
from pathlib import Path
import warnings

import UnityPy

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("game_data", type=Path)
parser.add_argument("output", type=Path)
args = parser.parse_args()
UnityPy.config.FALLBACK_UNITY_VERSION = "6000.0.50f1"
warnings.filterwarnings("ignore", category=UserWarning)
root = args.game_data / "StreamingAssets/aa/StandaloneWindows64"
bundle_names = [
    "dataassets_assets_assets", "dataassetsmasterlists_assets_all.bundle", "globalsettings_assets_all.bundle",
    "heroloading_assets_all.bundle", "herodynamic_assets_all.bundle",
    "localpoolprefabspatch_assets_shared.bundle", "fsmtemplates_assets_shared.bundle",
    "94696d22b6ed0a74097d1bd58feb4dce_monoscripts.bundle",
]
env = UnityPy.load(*(str(root / name) for name in bundle_names))
objects = {(obj.assets_file.name, obj.path_id): obj for obj in env.objects}
scripts = {}
for obj in env.objects:
    if obj.type.name == "MonoScript":
        data = obj.read_typetree()
        scripts[obj.path_id] = data["m_ClassName"]


def data(obj):
    return obj.read_typetree()


def resolve(owner, pointer):
    file_name = owner.assets_file.name
    if pointer["m_FileID"]:
        file_name = owner.assets_file.externals[pointer["m_FileID"] - 1].path.rsplit("/", 1)[-1]
    return objects.get((file_name, pointer["m_PathID"]))


def components(obj):
    return [resolve(obj, c["component"]) for c in data(obj)["m_Component"]]


def children(obj):
    transform = next(c for c in components(obj) if c is not None and c.type.name == "Transform")
    return [resolve(t, data(t)["m_GameObject"]) for p in data(transform)["m_Children"] if (t := resolve(transform, p))]


def describe_tree(obj):
    return {"name": data(obj)["m_Name"], "components": [
        scripts.get(data(c).get("m_Script", {}).get("m_PathID"), c.type.name)
        for c in components(obj) if c is not None
    ], "children": [describe_tree(c) for c in children(obj)]}


monos = [(o, data(o)) for o in env.objects if o.type.name == "MonoBehaviour"]
hero, hero_data = next((o, d) for o, d in monos if "heroDeathSaltPrefab" in d)
crest_data = [(o, d) for o, d in monos if "heroConfig" in d]
crests = []
for obj, crest in crest_data:
    config_obj = resolve(obj, crest["heroConfig"])
    config = data(config_obj) if config_obj else None
    lib = resolve(config_obj, config["heroAnimOverrideLib"]) if config else None
    crests.append({"id": crest["m_Name"], "config": config["m_Name"] if config else "Default",
                   "clips": [c["name"] for c in data(lib)["clips"]] if lib else []})
assert {c["id"] for c in crests} == {
    "Hunter", "Hunter_v2", "Hunter_v3", "Reaper", "Wanderer", "Warrior", "Witch", "Toolmaster",
    "Spell", "Cursed", "Cloakless", "Seafarer", "Seafarer_v2",
}, "Target crest inventory changed; review mappings before accepting this target"
salt = resolve(hero, hero_data["heroDeathSaltPrefab"])
assert salt is not None and data(salt)["m_Name"] == "Hero_Salt_Death"
salt_tree = describe_tree(salt)
assert {"Hornet_Frost_Death", "Destroy Effects", "Particle_Crystal Slow (2)", "Particle_Crystal Slow (3)"} <= {
    c["name"] for c in salt_tree["children"]
}
seafarer_config = next(d for _, d in monos if d.get("m_Name") == "Seafarer" and "heroAnimOverrideLib" in d)
group = next(g for g in hero_data["configs"] if g["Config"]["m_PathID"] == 2525451035367610574)
seafarer_root = resolve(hero, group["ActiveRoot"])
seafarer_tree = describe_tree(seafarer_root)
assert {"Slash Tear", "AltSlash Tear", "Downstab", "Downstab Tear", "Dash Stab", "Dash Attack Tear"} <= {
    c["name"] for c in seafarer_tree["children"]
}
fsms = {}
for _, d in monos:
    if d.get("m_Name") in ["crest_attacks", "hornet_nail_arts", "hornet_bind"]:
        fsms[d["m_Name"]] = [{"state": s["name"], "actions": [n.rsplit(".", 1)[-1]
            for n, enabled in zip(s["actionData"]["actionNames"], s["actionData"]["actionEnabled"]) if enabled],
            "strings": [v["value"] for v in s["actionData"]["fsmStringParams"]]}
            for s in d["fsm"]["states"] if any(n in s["name"].lower() for n in ["sf", "seafarer", "tear", "salt"])]
report = {
    "assembly_sha256": hashlib.sha256((args.game_data / "Managed/Assembly-CSharp.dll").read_bytes()).hexdigest().upper(),
    "unity_parser_fallback": UnityPy.config.FALLBACK_UNITY_VERSION,
    "crests": crests, "salt_death": salt_tree, "seafarer_attacks": seafarer_tree, "fsms": fsms,
    "elements": [{"config": d["m_Name"], "nail_art_only": bool(d["OnlyAffectNailArts"]),
                  "slash_effect": bool(d["SlashEffect"]["m_PathID"])} for _, d in monos if "NailTintColor" in d],
    "tools": sorted(({'id': d['m_Name'], 'type': d['type']} for _, d in monos
                     if "isCounted" in d and "type" in d), key=lambda tool: tool['id']),
    "salt_death_fsm": [s for c in components(salt) if c is not None and 'fsm' in data(c)
                       for s in data(c)['fsm']['states']],
    "bay_scene_bundles": sorted(p.stem for p in (root / 'scenes_scenes_scenes').glob('bay*.bundle')),
    "scope": "Serialized metadata only; no Unity objects, gameplay, saves or game process executed.",
}
args.output.parent.mkdir(parents=True, exist_ok=True)
args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(f"PASS target asset inventory: {len(crests)} crests, {len(report['elements'])} element configs; {args.output}")
