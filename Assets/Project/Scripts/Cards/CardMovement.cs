using System;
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



    /// When set, releasing a dragged card reports the screen point instead of snapping to the play position.
    public event Action<Vector2> OnDropped;
    private bool _dragged;

    [SerializeField] private float selectScale = 1.1f;
    [SerializeField] private Vector2 cardPlay;
    [SerializeField] private Vector3 playPosition;
    [SerializeField] private GameObject glowEffect;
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
                    var dropped = _dragged;
                    TransitionToState0();
                    if (dropped) OnDropped?.Invoke(Input.mousePosition);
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
        _dragged = false;
        _rectTransform.localScale = _originalScale;
        _rectTransform.localRotation = originalRotation;
        _rectTransform.localPosition = originalPosition;

        //disable play arrow and glow
        glowEffect.SetActive(false);
    }

    public void SetGlow(bool on) => glowEffect.SetActive(on);

    // Moving to another container invalidates the remembered position
    private void OnTransformParentChanged()
    {
        if (_rectTransform == null || currentState == 0) return;
        currentState = 0;
        _dragged = false;
        _rectTransform.localScale = _originalScale;
        glowEffect.SetActive(false);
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
        
        if (currentState != 1) return;
        
        Debug.Log("Start dragging. State 1 => State 2");
        currentState = 2;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out _originalLocalPointerPosition);

        _originalPanelLocalPositon = _rectTransform.localPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Debug.Log("Dragging. State: " + currentState);

        if (currentState != 2) return;
        _dragged = true;
        if (OnDropped != null)
        {
            _rectTransform.position = eventData.position;
            return;
        }

        Vector2 localPointerPosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out localPointerPosition))
        {
            _rectTransform.position = Vector3.Lerp(_rectTransform.position, Input.mousePosition, lerpFactor);
            
            Debug.Log("Card Pos: " + _rectTransform.localPosition);

            if (!(_rectTransform.localPosition.y > cardPlay.y)) return;
            
            Debug.Log("Above play position. State 2 => State 3");
            
            currentState = 3;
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
        }
    }
}
