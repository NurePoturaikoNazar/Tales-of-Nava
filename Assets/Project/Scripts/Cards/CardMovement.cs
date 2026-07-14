using UnityEngine;
using UnityEngine.EventSystems;

public class CardMovement : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    
    private RectTransform _rectTransform;
    private Canvas _canvas;
    private Vector2 _originalLocalPointerPosition;
    private Vector3 _originalPanelLocalPositon;
    private Vector3 _originalScale;
    private int currentState = 0;
    private Quaternion originalRotation;
    private Vector3 originalPosition;



    [SerializeField] private float selectScale = 1.1f;
    [SerializeField] private Vector2 cardPlay;
    [SerializeField] private Vector3 playPosition;
    [SerializeField] private GameObject glowEffect;
    [SerializeField] private GameObject playArrow;
    [SerializeField] private float lerpFactor = 0.1f;

    void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
        _originalScale = _rectTransform.localScale;
        originalRotation = _rectTransform.localRotation;
        originalPosition = _rectTransform.localPosition;
    }

    void Update()
    {
        switch (currentState)
        {
            case 1:
                HandleHoverState();
                break;
            case 2:
                HandleDragState();
                if (!Input.GetMouseButton(0))
                {
                    TransitionToState0();
                }
                break;
            case 3:
                HandlePlayState();
                break;
        }
    }

    private void TransitionToState0()
    {
        Debug.Log("Using method TransitionToState0. => State 0");
        currentState = 0;
        _rectTransform.localScale = _originalScale;
        _rectTransform.localRotation = originalRotation;
        _rectTransform.localPosition = originalPosition;

        //disable play arrow and glow
        glowEffect.SetActive(false);
        playArrow.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log("Pointer Entered");
        if (currentState == 0)
        {
            originalPosition = _rectTransform.localPosition;
            originalRotation = _rectTransform.localRotation;
            _originalScale = _rectTransform.localScale;

            Debug.Log("Pointer Entered. State 0 => State 1");
            currentState = 1;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log("Pointer Exit. State: " + currentState);
        if (currentState == 1)
        {
            Debug.Log("Pointer Exit. State 1 => State 0");
            TransitionToState0();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Debug.Log("Pointer Down" + currentState);
        if (currentState == 1)
        {
            Debug.Log("Start dragging. State 1 => State 2");
            currentState = 2;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out _originalLocalPointerPosition);

            _originalPanelLocalPositon = _rectTransform.localPosition;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        
        Debug.Log("Dragging. State: " + currentState);

        if (currentState != 2) return;
        Vector2 localPointerPosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out localPointerPosition))
        {
            _rectTransform.position = Vector3.Lerp(_rectTransform.position, Input.mousePosition, lerpFactor);
            
            Debug.Log("Card Pos: " + _rectTransform.localPosition);

            if (!(_rectTransform.localPosition.y > cardPlay.y)) return;
            
            Debug.Log("Above play position. State 2 => State 3");
            
            currentState = 3;
            playArrow.SetActive(true);
            _rectTransform.localPosition = Vector3.Lerp(_rectTransform.position, playPosition, lerpFactor);
        }
    }

    private void HandleHoverState()
    {
        glowEffect.SetActive(true);
        _rectTransform.localScale = _originalScale * selectScale;
    }

    private void HandleDragState()
    {
        _rectTransform.localRotation = Quaternion.identity;
    }

    private void HandlePlayState()
    {
        _rectTransform.localPosition = playPosition;
        _rectTransform.localRotation = Quaternion.identity;

        if (Input.mousePosition.y < cardPlay.y)
        {
            Debug.Log("Restoring to drag state 3 => 2");
            currentState = 2;
            playArrow.SetActive(false);
        }
    }
}
