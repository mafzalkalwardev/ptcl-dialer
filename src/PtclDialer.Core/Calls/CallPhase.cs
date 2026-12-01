namespace PtclDialer.Core.Calls;

public enum CallPhase
{
    Idle,
    Dialing,
    Ringing,
    InCall,
    Incoming,
    Failed
}

public enum CallEndKind
{
    None,
    Local,
    Remote,
    Failed
}
