using UnityEngine;
using UnityEngine.EventSystems;

namespace TorreDeGambiarra
{
    internal sealed class TowerPointer : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public TowerGame Game { get; set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Game.TouchDown(eventData);
        }

        public void OnDrag(PointerEventData eventData) => Game.TouchMove(eventData);
        public void OnPointerUp(PointerEventData eventData) => Game.TouchUp(eventData);
    }
}
