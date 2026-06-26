using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Celeste.Mod.Registry;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using MonoMod.ModInterop;

namespace Celeste.Mod.Idline;

public class IdlineModule : EverestModule {
    public static IdlineModule Instance { get; private set; } = null!;

    public override Type SettingsType => typeof(IdlineModuleSettings);
    public static IdlineModuleSettings Settings => (IdlineModuleSettings) Instance._Settings;

    public override Type SessionType => typeof(IdlineModuleSession);
    public static IdlineModuleSession Session => (IdlineModuleSession) Instance._Session;

    public IdlineModule() {
        Instance = this;
#if DEBUG
        // debug builds use verbose logging
        Logger.SetLogLevel(nameof(Idline), LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel(nameof(Idline), LogLevel.Info);
#endif
    }

    public override void Load() => LifecycleMethods.OnLoad();
    public override void Unload() => LifecycleMethods.OnUnload();
}