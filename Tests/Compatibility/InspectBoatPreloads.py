"""Inspect boat preload metadata read-only. Requires UnityPy 1.25.4; exports no game assets."""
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
root = args.game_data / "StreamingAssets/aa/StandaloneWindows64/scenes_scenes_scenes"
entries = []
for bundle in sorted(root.glob("bay*.bundle")):
    env = UnityPy.load(str(bundle))
    objects = {(o.assets_file.name, o.path_id): o for o in env.objects}
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        data = obj.read_typetree()
        fsm = data.get("fsm", {})
        for state in fsm.get("states", []):
            actions = state["actionData"]
            for index, name in enumerate(actions["actionNames"]):
                if name != "HutongGames.PlayMaker.Actions.StartPreloadingScene":
                    continue
                start = actions["actionStartIndex"][index]
                assert actions["paramName"][start:start + 2] == ["SceneName", "LoadMode"]
                mode = actions["fsmEnumParams"][actions["paramDataPos"][start + 1]]
                target = actions["fsmStringParams"][actions["paramDataPos"][start]]
                assert mode["enumName"] == "UnityEngine.SceneManagement.LoadSceneMode"
                owner = objects[(obj.assets_file.name, data["m_GameObject"]["m_PathID"])].read_typetree()["m_Name"]
                is_boat = (owner in ("Bay Boatbug Boat", "Bay Boatbug Shop")
                           and fsm["name"] == "Control" and state["name"] == "Return Leave 2")
                if is_boat:
                    assert mode["intValue"] == 0 and target["name"] == "Travel Scene"
                    transition = next(s for s in fsm["states"] if s["name"] == "Load Scene")
                    assert "HutongGames.PlayMaker.Actions.BeginSceneTransition" in transition["actionData"]["actionNames"]
                entries.append({"bundle": bundle.name, "owner": owner, "fsm": fsm["name"],
                                "state": state["name"], "mode": mode["intValue"],
                                "target": target["name"] if target["useVariable"] else target["value"],
                                "boat_fix_scope": is_boat, "enabled": bool(actions["actionEnabled"][index])})
boats = [e for e in entries if e["boat_fix_scope"]]
assert len(boats) == 13 and all(e["enabled"] for e in boats)
assert any(e["target"] == "Cinematic_Submarine_travel" and e["mode"] == 0 and not e["boat_fix_scope"] for e in entries)
report = {"game_assembly_sha256": hashlib.sha256((args.game_data / "Managed/Assembly-CSharp.dll").read_bytes()).hexdigest().upper(),
          "unity_parser_fallback": UnityPy.config.FALLBACK_UNITY_VERSION, "boat_mismatches": len(boats),
          "entries": entries, "scope": "Serialized metadata only; no game methods, native objects, saves or process executed."}
args.output.parent.mkdir(parents=True, exist_ok=True)
args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(f"PASS boat preload inventory: {len(boats)} Single/Additive mismatches; submarine Single excluded")
