using UnityEngine;

public class PauseController : MonoBehaviour
{
    
    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            GameState currentgameState = GameStateManager.Instance.CurrentGameState;
            GameState newGameState = currentgameState ==  GameState.Gameplay ? GameState.Paused : GameState.Gameplay;

            GameStateManager.Instance.SetState(newGameState);
        }
    }
}
