using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>버튼에 마우스를 올리면 살짝 커지고, 누르면 눌리는 연출.</summary>
public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform target;   // 비워두면 자기 자신
    [SerializeField] private float hoverScale = 1.05f;
    [SerializeField] private float pressScale = 0.93f;
    [SerializeField] private float speed = 18f;

    private Selectable selectable;
    private bool hover, pressed;
    private Vector3 baseScale = Vector3.one;

    private void Awake()
    {
        if (target == null) target = (RectTransform)transform;
        baseScale = target.localScale;
        selectable = GetComponent<Selectable>();
    }

    private void OnDisable()
    {
        hover = pressed = false;
        if (target != null) target.localScale = baseScale;
    }

    private void Update()
    {
        bool interactable = selectable == null || selectable.IsInteractable();
        float s = 1f;
        if (interactable) s = pressed ? pressScale : (hover ? hoverScale : 1f);
        Vector3 goal = baseScale * s;
        target.localScale = Vector3.Lerp(target.localScale, goal, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }

    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
}
