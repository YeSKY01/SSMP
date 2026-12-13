using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using SSMP.Util;
using HutongGames.PlayMaker.Actions;
using UnityEngine.SceneManagement;
using Logger = SSMP.Logging.Logger;

namespace SSMP.Fsm;

/// <summary>
/// Class for patching functionality of PlayMaker FSMs.
/// </summary>
internal class FsmPatcher {
    private Hook? _boatPreloadHook;

    /// <summary>
    /// Registers the hooks necessary to patch.
    /// </summary>
    public void RegisterHooks() {
        // On.PlayMakerFSM.OnEnable += OnFsmEnable;
        var method = typeof(StartPreloadingScene).GetMethod(
            nameof(StartPreloadingScene.OnEnter),
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
            null, Type.EmptyTypes, null
        ) ?? throw new MissingMethodException(typeof(StartPreloadingScene).FullName, nameof(StartPreloadingScene.OnEnter));
        _boatPreloadHook ??= new Hook(method, OnStartPreloadingScene);
        Logger.Info("Installed Bay boat preload compatibility hook (StartPreloadingScene.OnEnter)");
    }

    /// <summary>
    /// Deregisters the hooks necessary to patch.
    /// </summary>
    public void DeregisterHooks() {
        // On.PlayMakerFSM.OnEnable -= OnFsmEnable;
        _boatPreloadHook?.Dispose();
        _boatPreloadHook = null;
    }

    /// <summary>
    /// The 1.1.33339 boat FSM preloads Single, then uses BeginSceneTransition (Additive).
    /// Correct only this known path before the operation starts; keep the original action and Finish call.
    /// </summary>
    private static void OnStartPreloadingScene(Action<StartPreloadingScene> orig, StartPreloadingScene self) {
        var mode = self.LoadMode?.Value;
        var owner = self.Fsm?.GameObject;
        var sourceScene = owner ? owner.scene.name : null;
        var targetScene = self.SceneName?.Value;
        if (mode is not LoadSceneMode loadMode || !ShouldUseAdditiveBoatPreload(
                sourceScene, targetScene, owner ? owner.name : null,
                self.Fsm?.Name, self.State?.Name, loadMode)) {
            orig(self);
            return;
        }

        Logger.Info($"Correcting Bay boat preload Single -> Additive: {sourceScene} -> {targetScene}");
        PreloadBoatAdditively(orig, self);
    }

    private static void PreloadBoatAdditively(Action<StartPreloadingScene> orig, StartPreloadingScene self) {
        // Pass Additive to the original SpawnPreloader without changing serialized FSM data or a shared variable.
        var configuredMode = self.LoadMode;
        self.LoadMode = new HutongGames.PlayMaker.FsmEnum {
            EnumType = typeof(LoadSceneMode),
            Value = LoadSceneMode.Additive,
        };
        try {
            orig(self);
        } finally {
            self.LoadMode = configuredMode;
        }
    }

    /// <summary>
    /// Match the inspected boat/shop return state, excluding Single cinematic loads such as the submarine.
    /// </summary>
    internal static bool ShouldUseAdditiveBoatPreload(
        string? sourceScene, string? targetScene, string? ownerName, string? fsmName, string? stateName,
        LoadSceneMode mode) {
        return mode == LoadSceneMode.Single
               && sourceScene?.StartsWith("Bay_", StringComparison.Ordinal) == true
               && targetScene?.StartsWith("Bay_", StringComparison.Ordinal) == true
               && (ownerName == "Bay Boatbug Boat" || ownerName == "Bay Boatbug Shop")
               && fsmName == "Control"
               && stateName == "Return Leave 2";
    }

    /// <summary>
    /// Callback method for the PlayMakerFSM#OnEnable hook.
    /// </summary>
    /// <param name="orig">The original method.</param>
    /// <param name="self">The PlayMakerFSM instance that the hooked method was called on.</param>
    // private void OnFsmEnable(On.PlayMakerFSM.orig_OnEnable orig, PlayMakerFSM self) {
    //     orig(self);
    //
    //     // Check if it is a FSM for picking up shiny items
    //     if (self.name.Equals("Inspect Region") && self.Fsm.Name.Equals("inspect")) {
    //         // Find the action that checks whether the player enters the pickup area
    //         var triggerAction = self.GetFirstAction<Trigger2dEvent>("Out Of Range");
    //         if (triggerAction == null) {
    //             Logger.Warn("Could not patch inspect FSM, because trigger action does not exist");
    //             return;
    //         }
    //
    //         // Add a collide tag to the action to ensure it only triggers on the local player
    //         triggerAction.collideTag.Value = "Player";
    //         triggerAction.collideTag.UseVariable = false;
    //     }
    //     
    //     // Patch the break floor FSM to make sure the Hero Range is not checked so remote players can break the floor
    //     if (self.Fsm.Name.Equals("break_floor")) {
    //         var boolTestAction = self.GetAction<BoolTest>("Check If Nail", 0);
    //         if (boolTestAction != null) {
    //             self.RemoveAction("Check If Nail", 0);
    //         }
    //     }
    //
    //     // Patch Switch Control FSMs to ignore the range requirements to allow remote players from hitting them
    //     if (self.Fsm.Name.Equals("Switch Control")) {
    //         if (self.GetState("Range") != null) {
    //             self.RemoveFirstAction<BoolTest>("Range");
    //         }
    //
    //         if (self.GetState("Check If Nail") != null) {
    //             self.RemoveFirstAction<BoolTest>("Check If Nail");
    //         }
    //     }
    //
    //     // Patch the Mantis Throne Main to not rely on animation events from the local player in case another
    //     // player challenges the boss
    //     if (self.name.Equals("Mantis Lord Throne 2") && self.Fsm.Name.Equals("Mantis Throne Main")) {
    //         // Get the animation action for the animation clip that is played
    //         var animationAction = self.GetFirstAction<Tk2dPlayAnimation>("End Challenge");
    //
    //         // Get the game object for the animation and check if it is not null
    //         var go = self.Fsm.GetOwnerDefaultTarget(animationAction.gameObject);
    //         if (go == null) {
    //             return;
    //         }
    //
    //         // Get the animator from the game object, the clip from the action and its length
    //         var animator = go.GetComponent<tk2dSpriteAnimator>();
    //         var clip = animator.GetClipByName(animationAction.clipName.Value);
    //         var length = clip.Duration;
    //
    //         // Get the original watch animation action for the FSM event it sends
    //         var watchAnimationAction = self.GetFirstAction<Tk2dWatchAnimationEvents>("End Challenge");
    //         // If the action was already removed before (maybe because the OnEnable triggers multiple times)
    //         // we don't have to do anything anymore
    //         if (watchAnimationAction == null) {
    //             return;
    //         }
    //
    //         // Insert a wait action that takes exactly the duration of the animation and sends the original event
    //         // when it finishes
    //         self.InsertAction("End Challenge", new Wait {
    //             time = length,
    //             finishEvent = watchAnimationAction.animationCompleteEvent
    //         }, 2);
    //         
    //         // Remove the original watch animation action
    //         self.RemoveFirstAction<Tk2dWatchAnimationEvents>("End Challenge");
    //     }
    //
    //     // Patch the Toll Machine FSM to set the 'activated' bool earlier in the FSM so that it synchronises better
    //     if (self.name.StartsWith("Toll Gate Machine") && self.Fsm.Name.Equals("Toll Machine")) {
    //         var setBoolAction = self.GetFirstAction<SetBoolValue>("Open Gates");
    //         if (setBoolAction == null) {
    //             return;
    //         }
    //         
    //         self.InsertAction("Box Disappear Anim", setBoolAction, 0);
    //         self.RemoveFirstAction<SetBoolValue>("Open Gates");
    //     }
    //     
    //     // Patch the tutorial collapser FSMs to set the 'activated' bool earlier in the FSM so that it synchronises better
    //     if (self.name == "Collapser Tute 01" && self.Fsm.Name.Equals("collapse tute")) {
    //         var setBoolAction = self.GetFirstAction<SetBoolValue>("Break");
    //         if (setBoolAction == null) {
    //             return;
    //         }
    //         
    //         self.InsertAction("Crumble", setBoolAction, 0);
    //         self.RemoveFirstAction<SetBoolValue>("Break");
    //     }
    //     
    //     // Patch the collapser FSMs to set the 'activated' bool earlier in the FSM so that it synchronises better
    //     if (self.name.StartsWith("Collapser Small") && self.Fsm.Name.Equals("collapse small")) {
    //         var setBoolAction = self.GetFirstAction<SetBoolValue>("Break");
    //         if (setBoolAction == null) {
    //             return;
    //         }
    //         
    //         self.InsertAction("Split", setBoolAction, 0);
    //         self.RemoveFirstAction<SetBoolValue>("Break");
    //     }
    //     
    //     // Patch the 'Conversation Control' FSM of the Flower Quest end to set the player data bool earlier in the
    //     // FSM so that it synchronises better
    //     if (self.name.StartsWith("Inspect Region") && self.Fsm.Name.Equals("Conversation Control")) {
    //         var setPdBoolAction = self.GetFirstAction<SetPlayerDataBool>("Flowers");
    //         if (setPdBoolAction == null) {
    //             return;
    //         }
    //         
    //         self.InsertAction("Glow", setPdBoolAction, 0);
    //         self.RemoveFirstAction<SetPlayerDataBool>("Flowers");
    //     }
    //
    //     // Patch the 'Chest Control' FSM of the Geo chests object to ensure that they can be opened by remote players
    //     // by removing the range check on it
    //     if (self.name.StartsWith("Chest") && self.Fsm.Name.Equals("Chest Control")) {
    //         var boolTestAction = self.GetFirstAction<BoolTest>("Range?");
    //         if (boolTestAction == null) {
    //             Logger.Warn("Could not patch 'Chest Control' of 'Chest' object, action is missing");
    //             return;
    //         }
    //
    //         boolTestAction.isFalse = boolTestAction.isTrue;
    //     }
    //
    //     // Patch the 'Ascend' FSM of the Abyss Pit to give a bit more delay before it starts rising if certain triggers
    //     // have been hit. Otherwise, other players have no time to react.
    //     if (self.name == "Abyss Pit" && self.Fsm.Name == "Ascend") {
    //         var iTweenAction = self.GetFirstAction<iTweenMoveTo>("Ascend");
    //         iTweenAction.delay.Value = 2f;
    //     }
    // }
}
