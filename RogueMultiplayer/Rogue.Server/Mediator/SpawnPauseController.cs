namespace Rogue.Server.Mediator;

/// <summary>
/// Colleague: decides whether enemies may spawn. Spawning is paused while the
/// whole team is down, so players don't respawn into a full map.
/// </summary>
public class SpawnPauseController : TeamComponent
{
    public bool IsPaused { get; private set; }

    public void Pause() => IsPaused = true;

    public void Resume() => IsPaused = false;
}
