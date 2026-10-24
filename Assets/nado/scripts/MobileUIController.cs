using UnityEngine;
using UnityEngine.EventSystems;

public class MobileUIController : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Joystick UI References")]
    public RectTransform joystickBackground;
    public RectTransform joystickHandle;

    [Header("Touch Look Area")]
    [HideInInspector] public int activeJoystickFingerId = -1;
    private Vector2 lastTouchPosition;

    [HideInInspector] public Vector2 moveInput = Vector2.zero;
    [HideInInspector] public Vector2 lookInput = Vector2.zero;

    private float joystickRadius;

    void Start()
    {
        if (joystickBackground != null)
        {
            joystickRadius = joystickBackground.sizeDelta.x / 2f;
        }
    }

    void Update()
    {
        HandleCameraTouch();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (joystickBackground != null && RectTransformUtility.RectangleContainsScreenPoint(joystickBackground, eventData.position, eventData.pressEventCamera))
        {
            activeJoystickFingerId = eventData.pointerId;
            OnDrag(eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activeJoystickFingerId && activeJoystickFingerId != -1) return;

        if (joystickBackground != null && joystickHandle != null)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBackground, eventData.position, eventData.pressEventCamera, out Vector2 pos))
            {
                Vector2 clampedPos = Vector2.ClampMagnitude(pos, joystickRadius);
                joystickHandle.anchoredPosition = clampedPos;
                moveInput = clampedPos / joystickRadius;
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activeJoystickFingerId)
        {
            activeJoystickFingerId = -1;
            if (joystickHandle != null) joystickHandle.anchoredPosition = Vector2.zero;
            moveInput = Vector2.zero;
        }
    }

    private void HandleCameraTouch()
    {
        lookInput = Vector2.zero;

        if (!Application.isMobilePlatform)
        {
            if (Input.GetMouseButtonDown(1))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    lastTouchPosition = Input.mousePosition;
            }
            else if (Input.GetMouseButton(1))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    Vector2 currentMousePos = Input.mousePosition;
                    lookInput = currentMousePos - lastTouchPosition;
                    lastTouchPosition = currentMousePos;
                    return;
                }
            }
        }

        if (Input.touchCount == 0) return;

        float rightZoneThreshold = Screen.width * 0.45f;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.position.x < rightZoneThreshold) 
                continue;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId)) 
                continue;

            if (touch.phase == TouchPhase.Began)
            {
                lastTouchPosition = touch.position;
                break;
            }
            else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
            {
                lookInput = touch.position - lastTouchPosition;
                lastTouchPosition = touch.position;
                break;
            }
        }
    }
}