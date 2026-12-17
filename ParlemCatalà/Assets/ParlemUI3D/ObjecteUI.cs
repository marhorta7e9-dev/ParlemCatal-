using UnityEngine;
using UnityEngine.Events;
namespace Parlem.UI3D
{
    public class ObjecteUI : MonoBehaviour
    {
        [Tooltip("word, receptes, reposicio, aula, guia, estri0..4, prestatge0..2 o scan")]
        public string action="word";
        [Tooltip("Índice de la palabra en Contingut.json. Solo para word.")]
        public int word=6;
        public Transform anchor;
        public Vector3 offset=Vector3.up;
        public float range=3.5f;
        public Renderer[] parts;
        public Material grey;
        public UnityEvent onRestored=new UnityEvent();
        Material[][] original;
        bool? learned;
        public Vector3 Point=>anchor?anchor.position:transform.TransformPoint(offset);
        public void SetLearned(bool value)
        {
            if(action!="word" || learned==value)return;
            if(parts==null || parts.Length==0) parts=GetComponentsInChildren<Renderer>(true);
            if(original==null)
            {
                original=new Material[parts.Length][];
                for(int i=0;i<parts.Length;i++) if(parts[i]) original[i]=parts[i].sharedMaterials;
            }
            for(int i=0;i<parts.Length;i++)
            {
                if(!parts[i] || original[i]==null)continue;
                if(value)parts[i].sharedMaterials=original[i];
                else if(grey)
                {
                    var ms=(Material[])original[i].Clone();
                    for(int j=0;j<ms.Length;j++)ms[j]=grey;
                    parts[i].sharedMaterials=ms;
                }
            }
            if(value && learned==false)onRestored.Invoke();
            learned=value;
        }
    }
}
