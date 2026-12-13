using SSMP.Internals;
using SSMP.Util;
using UnityEngine;
using Logger = SSMP.Logging.Logger;

namespace SSMP.Animation.Effects;

/// <summary>Visual follow-up sent only after the game's pip-consumption method succeeds.</summary>
internal sealed class SeafarerHeavyTear : AnimationEffect {
    public override byte[] GetEffectInfo() {
        var clip = HeroController.instance.GetComponent<tk2dSpriteAnimator>().CurrentClip;
        return [(byte)(clip != null && clip.name.Contains("Alt") ? 1 : 0)];
    }

    public override void Play(GameObject playerObject, CrestType crestType, byte[]? effectInfo) {
        if (!AnimationUtil.GetConfigsFromCrestType(crestType, out var config, out _) || config?.ActiveRoot == null) {
            return;
        }
        var prefab = config.ActiveRoot.FindGameObjectInChildren("Slash Tear Heavy");
        if (prefab == null) {
            Logger.Warn("Could not find Seafarer heavy tear visual");
            return;
        }
        var effect = EffectUtils.SpawnRemoteVisual(prefab, playerObject.transform, 3f);
        effect.GetComponent<Animator>().Play(effectInfo is [1] ? "Alt" : "Regular", 0, 0);
    }
}
