using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Arayüz öğesinde sol ve sağ tıklamayı ayırt eden küçük yardımcı (true = sağ tık).</summary>
public class UiClickHandler : MonoBehaviour, IPointerClickHandler
{
    public System.Action<bool> onClick;

    public void OnPointerClick(PointerEventData e) => onClick?.Invoke(e.button == PointerEventData.InputButton.Right);
}
