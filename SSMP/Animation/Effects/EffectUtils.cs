using HutongGames.PlayMaker.Actions;
using SSMP.Util;
using UnityEngine;
using Logger = SSMP.Logging.Logger;
using Object = UnityEngine.Object;

namespace SSMP.Animation.Effects;

internal static class EffectUtils {
    /// <summary>Copies checked visual children without firing camera, freeze or gameplay callbacks.</summary>
    internal static GameObject SpawnRemoteVisual(GameObject source, Transform parent, float lifetime) {
        var staging = new GameObject("Remote Visual Setup");
        staging.SetActive(false);
        staging.transform.SetParentReset(parent);
        var copy = Object.Instantiate(source, staging.transform);
        foreach (var animator in copy.GetComponentsInChildren<Animator>(true)) {
            animator.fireEvents = false;
        }
        foreach (var component in copy.GetComponentsInChildren<MonoBehaviour>(true)) {
            if (component is CameraShakeOnEnable or CameraControlAnimationEvents or FreezeMomentOnEnable
                or PlayMakerFSM or DamageHero or DamageEnemies or NoiseMaker) {
                Object.DestroyImmediate(component);
            }
        }
        copy.transform.SetParent(parent, false);
        copy.SetActive(true);
        copy.DestroyAfterTime(lifetime);
        Object.Destroy(staging);
        return copy;
    }
    /// <summary>
    /// Removes the AutoRecycleSelf component from a specified GameObject, ensuring that any active timers and
    /// subscriptions are stopped before removal.
    /// </summary>
    /// <param name="obj">The GameObject from which to remove the AutoRecycleSelf from.</param>
    public static void SafelyRemoveAutoRecycle(GameObject obj) {
        var recycler = obj.GetComponent<AutoRecycleSelf>();
        if (recycler != null) {
            // Stop listeners before destroying
            AutoRecycleSelf.activeRecyclers.Remove(recycler);
            recycler.recycleTimerRunning = false;
            recycler.subbed = false;

            Object.Destroy(recycler);
        }
    }

    /// <summary>
    /// Instantiates an object from the global pool at the specified location
    /// </summary>
    /// <param name="spawner">The spawner responsible for providing the global pool object.</param>
    /// <param name="spawnLocation">The location where the object will be spawned.</param>
    /// <param name="destroyAfterDelay">The duration, in seconds, after which the spawned object will be destroyed.</param>
    /// <param name="keepParent">Whether to keep the parent or unparent the new object</param>
    /// <returns>A newly spawned GameObject from the global pool.</returns>
    public static GameObject? SpawnGlobalPoolObject(SpawnObjectFromGlobalPool? spawner, Transform spawnLocation, float destroyAfterDelay, bool keepParent = false) {
        if (spawner == null) {
            Logger.Warn("Unable to find global pool object");
            return null;
        }

        return SpawnGlobalPoolObject(spawner.gameObject.Value, spawnLocation, destroyAfterDelay, keepParent);
    }

    /// <inheritdoc cref="SpawnGlobalPoolObject(SpawnObjectFromGlobalPool?, Transform, float, bool)" path="/summary" />
    /// <param name="globalObj">The GameObject to spawn</param>
    /// <param name="spawnLocation">The location where the object will be spawned.</param>
    /// <param name="destroyAfterDelay">The duration, in seconds, after which the spawned object will be destroyed.</param>
    /// <param name="keepParent">Whether to keep the parent or unparent the new object</param>
    /// <returns>A newly spawned GameObject from the global pool.</returns>
    public static GameObject? SpawnGlobalPoolObject(GameObject? globalObj, Transform spawnLocation, float destroyAfterDelay, bool keepParent = false) {
        if (globalObj == null) {
            Logger.Warn("Unable to find global pool object");
            return null;
        }

        // Regardless of if the parent is kept, the object needs to be moved outside
        // of the HideAndDontSave flag, which can be done by moving to the other object's scene.
        var newObj = Object.Instantiate(globalObj, spawnLocation);
        if (newObj == null) {
            Logger.Warn($"Unable to spawn global pool object {globalObj.name}");
            return null;
        }

        // Now it can be orphaned if needed.
        if (!keepParent) {
            newObj.transform.SetParent(null);
            newObj.transform.position = spawnLocation.position;
        } else {
            newObj.transform.localPosition = Vector3.zero;
        }

        newObj.SetActive(true);

        SafelyRemoveAutoRecycle(newObj);

        if (destroyAfterDelay > 0) {
            newObj.DestroyAfterTime(destroyAfterDelay);
        }

        return newObj;
    }
}
