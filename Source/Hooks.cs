using System;
using System.Diagnostics;
using System.Reflection;
using Celeste;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using Monocle;
using MonoMod;
using MonoMod.Cil;
using MonoMod.Utils;

namespace Celeste.Mod.Idline;

public static class Hooks {
    [OnLoad] internal static void LoadHooks() {
        Everest.Events.Player.OnRegisterStates += OnEverestRegisterStates;
        On.Celeste.Player.NormalBegin += OnPlayerNormalBegin;
        On.Celeste.Player.NormalUpdate += OnPlayerNormalUpdate;
        On.Celeste.Player.NormalEnd += OnPlayerNormalEnd;
        IL.Celeste.Player.Update += ILPlayerUpdate;
        IL.Celeste.SpeedrunTimerDisplay.DrawTime += ILSpeedrunTimerDisplayDrawTime;
        On.Celeste.Level.UpdateTime += OnLevelUpdateTime;
    }

    [OnUnload] internal static void UnloadHooks() {
        Everest.Events.Player.OnRegisterStates -= OnEverestRegisterStates;
        On.Celeste.Player.NormalBegin -= OnPlayerNormalBegin;
        On.Celeste.Player.NormalUpdate -= OnPlayerNormalUpdate;
        On.Celeste.Player.NormalEnd -= OnPlayerNormalEnd;
        IL.Celeste.Player.Update -= ILPlayerUpdate;
        IL.Celeste.SpeedrunTimerDisplay.DrawTime -= ILSpeedrunTimerDisplayDrawTime;
        On.Celeste.Level.UpdateTime -= OnLevelUpdateTime;
    }

    internal static int GetStIdle(this Player self) {
        var comp = self.Get<StIdleComponent>();
        if (comp is null)
            self.Add(comp = new StIdleComponent(self.AddState("Idle", StIdle.OnUpdate, StIdle.Coroutine, null, StIdle.OnEnd)));
        return comp.Value;
    }

    private static void OnEverestRegisterStates(Player self) {
        if (self.Get<StIdleComponent>() is null)
            self.Add(new StIdleComponent(self.AddState("Idle", StIdle.OnUpdate, StIdle.Coroutine, null, StIdle.OnEnd)));
    }
    
    private static readonly Stopwatch IdleStopwatch = Stopwatch.StartNew();

    public static bool WantsIdle =>
        IdleStopwatch.Elapsed.Minutes >= IdlineModule.Settings.IdleTime ||
        IdlineModule.Settings.ForceIdle.Pressed;

    private static void OnPlayerNormalBegin(On.Celeste.Player.orig_NormalBegin orig, Player self) {
        orig(self);
        IdleStopwatch.Restart();
    }

    private static void OnPlayerNormalEnd(On.Celeste.Player.orig_NormalEnd orig, Player self) {
        orig(self);
        IdleStopwatch.Restart();
    }

    private static int OnPlayerNormalUpdate(On.Celeste.Player.orig_NormalUpdate orig, Player self) {
        var res = orig(self);
        if (res != Player.StNormal) return res;
        if (!self.IsIdle()) IdleStopwatch.Restart();
        if (!WantsIdle) return res;
        IdlineModule.Settings.ForceIdle.ConsumePress();
        return self.GetStIdle();
    }

    private static void ILPlayerUpdate(ILContext il) {
        ILCursor cur = new(il);
        cur.EmitLdarg0();
        static bool CheckState(Player self) => self.StateMachine.State == self.GetStIdle();
        cur.EmitDelegate(CheckState);
        ILLabel label = cur.DefineLabel();
        cur.EmitBrfalse(label);
        cur.EmitLdarg0();
        cur.EmitCall(typeof(Entity).GetMethod("Update", BindingFlags.Public | BindingFlags.Instance)!);
        cur.EmitRet();
        cur.MarkLabel(label);
    }

    internal static Color NewPrimaryTimerColor = Calc.HexToColor("ffd0f7");
    internal static Color NewSecondaryTimerColor = Calc.HexToColor("fbbdf0");

    private static void ILSpeedrunTimerDisplayDrawTime(ILContext il) {
        SpeedrunTimerDisplay _;
        ILCursor cur = new(il);
        if (!cur.TryGotoNext(MoveType.After, instr => instr.MatchLdarg3()))
            throw new InvalidOperationException("Failed to hook speedrun timer display color for idling.");

        static bool ShouldChangeTimerColor() => IdlineModule.Session.HasIdled;

        ILLabel afterMultiply = cur.DefineLabel();

        cur.EmitDelegate(ShouldChangeTimerColor);
        cur.EmitBrfalse(afterMultiply);

        cur.EmitLdsfld(typeof(Hooks).GetField("NewPrimaryTimerColor", BindingFlags.Static | BindingFlags.NonPublic)!);
        cur.Emit(OpCodes.Ldarg, 6);
        cur.Emit(OpCodes.Call, typeof(Color).GetMethod("op_Multiply")!);
        cur.Emit(OpCodes.Stloc, 5);
        
        cur.EmitLdsfld(typeof(Hooks).GetField("NewSecondaryTimerColor", BindingFlags.Static | BindingFlags.NonPublic)!);
        cur.Emit(OpCodes.Ldarg, 6);
        cur.Emit(OpCodes.Call, typeof(Color).GetMethod("op_Multiply")!);
        cur.Emit(OpCodes.Stloc, 6);

        cur.MarkLabel(afterMultiply);
    }
    
    private static void OnLevelUpdateTime(On.Celeste.Level.orig_UpdateTime orig, Level self) {
        if (!self.TimerStarted) IdlineModule.Session.HasIdled = false;
        if (!IdlineModule.Session.CurrentlyIdle) orig(self);
    }
    
    [Tracked]
    private class StIdleComponent(int value): Component(false, false) {
        internal readonly int Value = value;
    }
}