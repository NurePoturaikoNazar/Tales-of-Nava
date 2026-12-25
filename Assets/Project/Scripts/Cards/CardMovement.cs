using System;
using DG.Tweening;
using Nava_sprint.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

/// Moves a card to its resting pose, lifts it on hover and lets the player drag it.
public class CardMovement : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    /// Releasing a dragged card reports the screen point.
    public event Action<Vector2> OnDropped;

    [SerializeField] private float hoverScale = 1.3f;
    [SerializeField] private float hoverLift = 60f;
    [SerializeField] private GameObject glowEffect;

    private Vector3 _position;
    private float _angle;
    private float _scale = 1f;
    private int _sibling;
    private bool _hovered;
    private bool _dragged;
    private bool _selected;

    public void SetGlow(bool on)
    {
        _selected = on;
        UpdateGlow();
    }

    public void MoveTo(Vector3 localPosition, float angle, float scale, float duration = 0.35f)
    {
        _position = localPosition;
        _angle = angle;
        _scale = scale;
        _sibling = transform.GetSiblingIndex();
        Settle(duration);
    }

    public void Shake()
    {
        transform.DOKill();
        transform.DOShakePosition(0.3f, new Vector3(12f, 0f), 25).SetLink(gameObject).OnComplete(() => Settle(0.15f));
    }

    private void Settle(float duration)
    {
        if (_dragged) return;
        transform.DOKill();
        transform.DOLocalMove(_hovered ? _position + Vector3.up * hoverLift : _position, duration).SetEase(Ease.OutCubic).SetLink(gameObject);
        transform.DOLocalRotate(new Vector3(0, 0, _hovered ? 0 : _angle), duration).SetLink(gameObject);
        transform.DOScale(_hovered ? _scale * hoverScale : _scale, duration).SetEase(Ease.OutCubic).SetLink(gameObject);
    }

    private void UpdateGlow() => glowEffect.SetActive(_selected || _hovered);

    // Cards on the field do not use hover and drag
    private void OnDisable()
    {
        _hovered = _dragged = false;
        UpdateGlow();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_dragged) return;
        _hovered = true;
        Sounds.Play(Sfx.CardHover);
        _sibling = transform.GetSiblingIndex();
        transform.SetAsLastSibling();
        UpdateGlow();
        Settle(0.15f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Closing the scene also sends this event, and a new tween then would outlive the scene
        if (!_hovered || _dragged || !gameObject.scene.isLoaded) return;
        _hovered = false;
        transform.SetSiblingIndex(_sibling);
        UpdateGlow();
        Settle(0.15f);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _dragged = true;
        Sounds.Play(Sfx.CardPick);
        transform.DOKill();
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one * _scale;
    }

    public void OnDrag(PointerEventData eventData) => transform.position = eventData.position;

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_dragged) return;
        _dragged = _hovered = false;
        transform.SetSiblingIndex(_sibling);
        UpdateGlow();
        Settle(0.25f);
        OnDropped?.Invoke(eventData.position);
    }
}
