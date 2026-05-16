using UnityEngine;

public class PlayerStateMachine : StateManager<PlayerStateMachine.PlayerState>
{
    public enum PlayerState
    {
        Idle,
        Walk,
        Run
    }

    void Awake()
    {
        CurrentState = States[PlayerState.Idle];
    }
}
