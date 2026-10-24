using UnityEngine;
using UnityEngine.EventSystems;

public class WASDCONTROLLER : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private RectTransform backgroundRect;
    private RectTransform handleRect;

    [HideInInspector] public Vector2 inputVector = Vector2.zero;
    private Canvas canvas;
    private Camera cam;

    private void Awake()
    {
        backgroundRect = GetComponent<RectTransform>();
        if (transform.childCount > 0)
        {
            handleRect = transform.GetChild(0).GetComponent<RectTransform>();
        }

        canvas = GetComponentInParent<Canvas>();
    }

    private void Start()
    {
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            cam = canvas.worldCamera;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (backgroundRect == null || handleRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            backgroundRect,
            eventData.position,
            cam,
            out Vector2 position
        );

        position.x = (position.x / backgroundRect.sizeDelta.x);
        position.y = (position.y / backgroundRect.sizeDelta.y);

        inputVector = new Vector2(position.x * 2f, position.y * 2f);
        inputVector = (inputVector.magnitude > 1f) ? inputVector.normalized : inputVector;

        handleRect.anchoredPosition = new Vector2(
            inputVector.x * (backgroundRect.sizeDelta.x / 2.5f),
            inputVector.y * (backgroundRect.sizeDelta.y / 2.5f)
        );
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        inputVector = Vector2.zero;
        if (handleRect != null)
        {
            handleRect.anchoredPosition = Vector2.zero;
        }
    }
}