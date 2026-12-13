using SSMP.Internals;
using UnityEngine;

namespace SSMP.Animation.Effects;

/// <summary>
/// Seafarer follow-up attacks use separate prefabs rather than the ordinary config slots.
/// Body movement and the hooked target remain the sender's game logic.
/// </summary>
internal sealed class SeafarerSlash(string objectName) : SlashBase {
    public override void Play(GameObject playerObject, CrestType crestType, byte[]? effectInfo) {
        Play(playerObject, crestType, effectInfo, SlashType.Normal);
    }

    protected override NailAttackBase? GetNailAttackBase(SlashType type, CrestType crestType,
        bool isInBeastRageMode, HeroController.ConfigGroup configGroup, HeroController.ConfigGroup? overrideGroup) {
        return GetNailSlashInCrestObjectFromName(configGroup, objectName);
    }
}
