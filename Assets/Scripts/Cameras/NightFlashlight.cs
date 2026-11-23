using UnityEngine;
using UnityEngine.InputSystem;

// Фонарик сцены Night: дырка в затемнении следует за курсором, пока зажата левая кнопка.
public class NightFlashlight : MonoBehaviour
{
    [SerializeField] private SpriteMask beam;
    [SerializeField] private SpriteRenderer darkness;
    [SerializeField] private Sprite beamSprite;
    [SerializeField] private Rect activationArea = new Rect(0.3f, 0.25f, 0.4f, 0.5f);

    private PlayerStatusStub player;

    private void Awake()
    {
        if (beam == null)
            beam = GetComponentInChildren<SpriteMask>(true);

        if (darkness == null)
        {
            GameObject darkObject = GameObject.Find("Darkness");
            if (darkObject != null)
                darkness = darkObject.GetComponent<SpriteRenderer>();
        }

        if (beam != null)
        {
            if (beamSprite != null)
                beam.sprite = beamSprite;

            beam.isCustomRangeActive = true;
            beam.backSortingLayerID = darkness != null ? darkness.sortingLayerID : beam.backSortingLayerID;
            beam.frontSortingLayerID = beam.backSortingLayerID;
            beam.backSortingOrder = -10;
            beam.frontSortingOrder = 10;
            beam.enabled = false;
        }
    }

    private void Update()
    {
        if (darkness == null || !darkness.gameObject.activeInHierarchy)
            return;

        bool on = (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
            && (BatteryEnergy.Instance == null || BatteryEnergy.Instance.HasPower)
            && FlashlightInput.IsHeldIn(activationArea, FlashlightInput.CenterArea);
        if (beam != null)
        {
            beam.enabled = on;
            if (on)
                AimAtCursor();
        }

        if (player == null)
            player = FindAnyObjectByType<PlayerStatusStub>();

        if (player != null)
            player.SetFlashlight(on);
    }

    private void AimAtCursor()
    {
        Camera camera = Camera.main;
        if (camera == null || beam == null || beam.sprite == null || Mouse.current == null)
            return;

        Vector3 world = camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        world.z = beam.transform.position.z;
        Vector3 center = beam.transform.TransformPoint(beam.sprite.bounds.center);
        center.z = world.z;
        beam.transform.position += world - center;
    }
}
