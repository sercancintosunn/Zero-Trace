using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Düğüm bulmacasındaki bir kare: fare basılınca çizime başlar, basılıyken üstünden geçilince hattı uzatır.</summary>
public class NodeLinkCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler
{
    private NodeLinkPuzzle puzzle;
    private Vector2Int cell;

    public void Init(NodeLinkPuzzle owner, Vector2Int coordinates)
    {
        puzzle = owner;
        cell = coordinates;
    }

    public void OnPointerDown(PointerEventData eventData) => puzzle.BeginPath(cell);

    public void OnPointerEnter(PointerEventData eventData)
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed) puzzle.ExtendPath(cell);
    }
}
