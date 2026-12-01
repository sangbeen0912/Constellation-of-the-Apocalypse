using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Apocalypse
{
    public sealed class EntranceSkipPointer:MonoBehaviour,IPointerClickHandler
    {
        public Action clicked;
        public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)clicked?.Invoke();}
    }
}
