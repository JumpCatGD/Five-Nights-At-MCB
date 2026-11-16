using UnityEngine;

public class ApproachHints : MonoBehaviour
{
    [SerializeField] private ApproachController approaches;

    [Tooltip("Спрайт тени. На сцене должен быть выключен (SetActive = false)")]
    [SerializeField] private GameObject shadow;

    [Tooltip("Необязательно: звук шагов")]
    [SerializeField] private AudioSource steps;

    [SerializeField] private float hintDuration = 1.5f;

    private float hideTimer;

    private void OnEnable()
    {
        if (approaches != null) approaches.TeacherNearApproach += OnTeacherNear;
    }

    private void OnDisable()
    {
        if (approaches != null) approaches.TeacherNearApproach -= OnTeacherNear;
    }

    private void Update()
    {
        if (hideTimer <= 0f) return;

        hideTimer -= Time.deltaTime;
        if (hideTimer <= 0f && shadow != null)
            shadow.SetActive(false);
    }

    private void OnTeacherNear(Teacher teacher, Location where)
    {
        if (steps != null) steps.Play();

        if (shadow != null)
        {
            shadow.transform.position = where.PresenceAnchor.position;
            shadow.SetActive(true);
        }

        hideTimer = hintDuration;
    }
}