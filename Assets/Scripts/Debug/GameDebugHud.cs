using UnityEngine;
using UnityEngine.InputSystem;

public class GameDebugHud : MonoBehaviour
{
    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || Keyboard.current == null) return;

        if (Keyboard.current.pKey.wasPressedThisFrame) gm.TogglePause();
        if (Keyboard.current.nKey.wasPressedThisFrame) gm.NextNight();
    }

    private void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        GUI.Label(new Rect(10, 10, 400, 20), $"Ќочь: {gm.NightNumber}");
        GUI.Label(new Rect(10, 30, 400, 20), $"¬рем€: {gm.GetClockText()}");
        GUI.Label(new Rect(10, 50, 400, 20), $"—осто€ние: {gm.State}");
        GUI.Label(new Rect(10, 70, 400, 20), "P Ч пауза, N Ч следующа€ ночь");
    }
}
