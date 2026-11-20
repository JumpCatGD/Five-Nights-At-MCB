using UnityEngine;

// Временная панель проверки ночи: где преподаватели и чем кончается скример.
public class Day2DebugHud : MonoBehaviour
{
    private void OnGUI()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        GUILayout.BeginArea(new Rect(10, 100, 460, 420));
        GUILayout.Label($"Ночь {gm.NightNumber}  {gm.GetClockText()}  {gm.State}");

        foreach (var teacher in FindObjectsByType<Teacher>(FindObjectsSortMode.None))
        {
            string where = teacher.Current == null ? "—" : teacher.Current.DisplayName;
            string sprite = "нет спрайта";
            var renderer = teacher.GetComponent<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
                sprite = renderer.enabled ? renderer.sprite.name : "скрыт (в пути)";
            GUILayout.Label($"{teacher.DisplayName}: {where}, {teacher.State}, {sprite}");
        }

        if (GUILayout.Button("Скример → Game Over"))
            gm.OnJumpscareFinished();

        if (GUILayout.Button("Повторить ночь"))
            gm.RetryNight();

        GUILayout.EndArea();
    }
}
