using System;
using System.Collections;
using Celeste;
using Microsoft.Xna.Framework;
using MonoMod.Utils;

namespace Celeste.Mod.Idline;

public static class StIdle {
    internal static bool IsIdle(this Player self) => self.Speed.Length() < 0.1f &&
        Input.MoveX.Value == 0 &&
        Input.MoveY.Value == 0 &&
        Input.Aim.Value == Vector2.Zero &&
        !Input.Dash.Check && !Input.Grab.Check &&
        !Input.Jump.Check && !Input.CrouchDash.Check &&
        !Input.Talk.Check;
        
    internal static void OnBegin(Player player) {
        player.DummyAutoAnimate = false;
        player.DummyGravity = false;
    }

    internal static IEnumerator Coroutine(Player player) {
        yield return null;
        DynamicData levelData = DynamicData.For(player.level);
        
        IdlineModule.Session.CurrentlyIdle = true;
        IdlineModule.Session.HasIdled = true;
        player.StateMachine.Locked = true;
        Audio.Play("event:/char/madeline/campfire_sit", player.Position);
        Logger.Log(nameof(Idline), "Sleeping...");

        yield return player.Sprite.PlayRoutine("sleep", true);
        Logger.Log(nameof(Idline), "Waiting for !IsIdle...");
        while (player.IsIdle()) yield return null;

        Logger.Log(nameof(Idline), "Waking up...");
        yield return player.Sprite.PlayRoutine("wakeUp", true);
        Logger.Log(nameof(Idline), "Waiting 0.2 seconds...");
        yield return 0.2f;
        Logger.Log(nameof(Idline), "Unlocking state machine...");
        player.StateMachine.Locked = false;
        player.StateMachine.State = Player.StNormal;
    }

    internal static void OnEnd(Player player) {
        IdlineModule.Session.CurrentlyIdle = false;
    }

    internal static int OnUpdate(Player player) => player.GetStIdle();
}