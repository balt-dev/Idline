namespace Celeste.Mod.Idline;

public class IdlineModuleSession : EverestModuleSession {
    public bool HasIdled { get; internal set; } = false;
    public bool CurrentlyIdle { get; internal set; } = false;
}