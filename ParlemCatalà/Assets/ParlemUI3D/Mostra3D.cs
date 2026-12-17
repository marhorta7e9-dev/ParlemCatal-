using UnityEngine;
namespace Parlem.UI3D
{
    // Solo en la escena de prueba. Los prefabs de nivel no arrastran esta cámara.
    public class Mostra3D : MonoBehaviour
    {
        [System.Serializable] public class View {public string id;public Vector3 eye,aim; public float fov;}
        public Camera cam;
        public Transform player;
        public Transform[] zones;
        public View[] views;
        public InterficieParlem ui;
        Vector3 start=new Vector3(-1.07f,0,-2.77f);
        Vector3 pos;
        Vector2 last;
        float angle;
        View selected;
        void Awake(){pos=start;ui.player=player;ui.sceneCamera=cam;ui.sample=this;}
        public void ResetView(){pos=start;angle=0;}
        public void Show(string id,int item)
        {
            selected=System.Array.Find(views,v=>v.id==id);
            if(selected==null)return;
            string name3D=id=="Portada"?"Poble":id;
            foreach(var zone in zones)
            {
                zone.gameObject.SetActive(zone.name==name3D);
                if(zone.name!=name3D)continue;
                foreach(Transform t in zone)
                    if(t.name.StartsWith("Article"))t.gameObject.SetActive(t.name=="Article"+item);
            }
            Apply();
        }
        void Apply()
        {
            var eye=selected.eye;
            var aim=selected.aim;
            if(selected.id=="Poble")
            {
                var q=Quaternion.Euler(0,angle,0);
                player.SetPositionAndRotation(pos,q);
                eye=pos+q*(eye-start);
                aim=pos+q*(aim-start);
            }
            if(selected.id=="Portada")player.SetPositionAndRotation(new Vector3(.62f,0,-2.82f),Quaternion.Euler(0,29,0));
            cam.fieldOfView=selected.fov;
            cam.transform.position=eye;
            cam.transform.LookAt(aim);
        }
        void LateUpdate()
        {
            if(ui.Page=="poble" && selected!=null)
            {
                if(Tecles.Drag)angle+=(Tecles.Pos.x-last.x)*.18f*ui.Sensitivity;
                var dir=new Vector3((Tecles.KeyDown("D",true)?1:0)-(Tecles.KeyDown("A",true)?1:0),0,(Tecles.KeyDown("W",true)?1:0)-(Tecles.KeyDown("S",true)?1:0));
                pos+=Quaternion.Euler(0,angle,0)*dir.normalized*(Time.deltaTime*3);
                pos.x=Mathf.Clamp(pos.x,-2.61f,2.78f);pos.z=Mathf.Clamp(pos.z,-4.87f,4.76f);
                Apply();
            }
            last=Tecles.Pos;
        }
    }
}
