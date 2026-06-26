namespace Celeste.Mod.Idline;

public class IdlineModuleSettings : EverestModuleSettings {
    [SettingRange(1, 30, largeRange: true)]
    [SettingSubText("The amount of idle time it takes to enter the idle state, in minutes.")]
    public int IdleTime { get; set; } = 5;
    
    [SettingName("Force Idle")]
    [DefaultButtonBinding([], [])]
    public ButtonBinding ForceIdle { get; set; } = new();
}