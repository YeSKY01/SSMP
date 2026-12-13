using UnityEngine;

namespace SSMP.Animation.Effects;

/// <summary>Invalidates delayed death visuals when a remote player leaves or its pooled object is reused.</summary>
internal sealed class RemoteDeathState : MonoBehaviour {
    private uint _generation;

    internal uint Begin() => ++_generation;

    internal bool IsCurrent(uint generation) => _generation == generation && gameObject.activeInHierarchy;

    private void OnDisable() {
        ++_generation;
    }
}
