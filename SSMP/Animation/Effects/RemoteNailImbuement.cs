using UnityEngine;
using SSMP.Util;
using Object = UnityEngine.Object;

namespace SSMP.Animation.Effects;

/// <summary>
/// Applies the sender's element to copied attacks without consulting the observer's equipment.
/// Configure while the attack hierarchy is inactive, before any local OnEnable handlers can run.
/// </summary>
internal sealed class RemoteNailImbuement : MonoBehaviour {
    private NailElements _element;
    private SpriteRenderer[] _sprites = [];
    private tk2dSprite[] _tkSprites = [];
    private DamageEnemies[] _damagers = [];
    private GameObject[] _activateObjects = [];
    private NailElements _requiredElement;
    private bool _selectObjects;

    internal static void ConfigureCharged(GameObject root, NailElements element) {
        foreach (var source in root.GetComponentsInChildren<HeroNailImbuementEffect>(true)) {
            var remote = source.gameObject.AddComponent<RemoteNailImbuement>();
            remote._element = element;
            remote._activateObjects = source.activateObjects;
            remote._requiredElement = source.nailElement;
            remote._selectObjects = true;
            Object.DestroyImmediate(source);
        }
        foreach (var source in root.GetComponentsInChildren<HeroExtraNailSlash>(true)) {
            var remote = source.gameObject.AddComponent<RemoteNailImbuement>();
            remote._element = element;
            remote._sprites = source.tintSprites;
            remote._tkSprites = source.tintTk2dSprites;
            remote._damagers = source.GetComponentsInChildren<DamageEnemies>(true);
            Object.DestroyImmediate(source);
        }
    }

    internal static void ConfigureSlash(GameObject root, NailAttackBase source, NailElements element) {
        var config = HeroController.instance.NailImbuement.GetConfig(element);
        var sprite = root.GetComponent<tk2dSprite>();
        if (sprite != null) {
            sprite.color = config != null ? config.NailTintColor : Color.white;
        }
        SetDamagers(root.GetComponentsInChildren<DamageEnemies>(true), element, config);
        if (source.imbuedSlashAnim != null) {
            var mesh = source.imbuedSlashAnim.GetComponent<MeshRenderer>();
            mesh.enabled = config != null;
            if (config != null) {
                source.imbuedSlashAnim.GetComponent<tk2dSprite>().color = config.NailTintColor;
                source.imbuedSlashAnim.Play(source.imbuedSlashAnimName);
            }
        }
        if (config == null) {
            return;
        }
        if (config.SlashEffect != null) {
            var effect = Object.Instantiate(config.SlashEffect, root.transform);
            effect.transform.localPosition = Vector3.zero;
            effect.transform.localScale = Vector3.one;
            var direction = source.EnemyDamager.direction;
            effect.transform.localEulerAngles = DirectionUtils.GetCardinalDirection(direction) switch {
                1 => new Vector3(0, 0, -90),
                3 => new Vector3(0, 0, 45),
                _ => Vector3.zero
            };
            effect.SetActive(true);
        }
        config.ExtraSlashAudio.SpawnAndPlayOneShot(root.transform.position);
    }

    private void OnEnable() {
        if (_selectObjects) {
            foreach (var obj in _activateObjects) {
                if (obj != null) {
                    obj.SetActive(_element == _requiredElement);
                }
            }
            return;
        }
        var config = HeroController.instance.NailImbuement.GetConfig(_element);
        var color = config != null ? config.NailTintColor : Color.white;
        foreach (var sprite in _sprites) {
            if (sprite != null) {
                sprite.color = color;
            }
        }
        foreach (var sprite in _tkSprites) {
            if (sprite != null) {
                sprite.color = color;
            }
        }
        SetDamagers(_damagers, _element, config);
    }

    private static void SetDamagers(DamageEnemies[] damagers, NailElements element, NailImbuementConfig? config) {
        foreach (var damager in damagers) {
            if (damager != null) {
                damager.NailElement = element;
                damager.NailImbuement = config;
            }
        }
    }
}
