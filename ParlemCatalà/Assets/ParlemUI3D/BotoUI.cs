using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Parlem.UI3D
{
    public class BotoUI : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
    {
        float target=1;
        public void OnPointerEnter(PointerEventData e){if(GetComponent<Button>().IsInteractable())target=1.032f;}
        public void OnPointerExit(PointerEventData e){target=1;}
        public void OnPointerDown(PointerEventData e){if(GetComponent<Button>().IsInteractable())target=.961f;}
        public void OnPointerUp(PointerEventData e){target=1;}
        void OnDisable(){target=1;transform.localScale=Vector3.one;}
        void Update()
        {
            if(!Mathf.Approximately(transform.localScale.x,target))
                transform.localScale=Vector3.one*Mathf.MoveTowards(transform.localScale.x,target,Time.unscaledDeltaTime*.81f);
        }
    }
}
