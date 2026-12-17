using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Parlem.UI3D
{
    public partial class InterficieParlem
    {
        bool InReach(ObjecteUI item)
        {
            if(!item||!item.gameObject.activeInHierarchy||!sceneCamera)return false;
            var delta=item.Point-(player?player.position:sceneCamera.transform.position);
            delta.y=0;
            return delta.sqrMagnitude<=item.range*item.range;
        }
        public void Use(ObjecteUI item)
        {
            if(!item||!item.gameObject.activeInHierarchy)return;
            if(page=="poble")
            {
                if(item.action=="word")
                {
                    if(!InReach(item)||item.word<0||item.word>=data.words.Length)return;
                    targetWord=item.word;Show("dictat");return;
                }
                if(item.action=="receptes"||item.action=="reposicio"||item.action=="aula"||item.action=="guia")Act(item.action);
            }
            else if((page=="cuina"&&item.action.StartsWith("estri"))||
                    (page=="reposicio"&&item.action.StartsWith("prestatge"))||
                    (page=="caixa"&&item.action=="scan"))Act(item.action);
        }
        void Place(string key,Vector3 position)
        {
            var target=Find<RectTransform>(key);
            if(!target)return;
            var screen=sceneCamera.WorldToScreenPoint(position);
            bool visible=screen.z>0&&screen.y>45&&screen.y<Screen.height-36&&screen.x>32&&screen.x<Screen.width-32;
            target.gameObject.SetActive(visible);
            Vector2 point;
            if(visible&&RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)target.parent,screen,null,out point))
                target.anchoredPosition=point;
        }
        void UpdatePins()
        {
            focus=null;float best=float.MaxValue;
            
            for(int i=0;i<3;i++)Visible("gate"+i,false);
            if(!sceneCamera)return;
            foreach(var item in objects)
            {
                if(!item||!item.gameObject.activeInHierarchy)continue;
                int door=Array.IndexOf(levels,item.action)-2;
                if(door>=0)Place("gate"+door,item.Point);
                if(!InReach(item))continue;
                Vector3 v=sceneCamera.WorldToViewportPoint(item.Point);
                if(v.z<=0||v.x<.025f||v.x>.975f||v.y<.064f||v.y>.94f)continue;
                float d=Vector2.Distance(new Vector2(v.x,v.y),new Vector2(.5f,.5f));
                if(d<best){best=d;focus=item;}
            }
            if(!focus){Visible("pin",false);Visible("interaction",false);return;}
            Visible("interaction",true);
            if(focus.action=="word")
            {
                int i=focus.word;
                if(i<0||i>=save.found.Length)return;
                Place("pin",focus.Point);Icon("statusIcon",save.found[i]?"check":"sparks");
                SetText("prompt",save.found[i]?"Repassa":"Descobreix");
            }
            else {Visible("pin",false);SetText("prompt",focus.action=="guia"?"Parla amb el guia":"Entra");}
        }
        void LateUpdate()
        {
            if(page=="poble")UpdatePins();
        }
        void Update()
        {
            if(string.IsNullOrEmpty(page)||lastChange==Time.frameCount)return;
            if(sample)
            {
                for(int i=0;i<5;i++)if(Tecles.KeyDown("F"+(i+1)))
                {stock=0;sample.ResetView();Show(levels[i]);return;}
            }
            if(Tecles.KeyDown("Escape")){Back();return;}
            if(toastEnd>0&&Time.unscaledTime>=toastEnd){Visible("save",false);if(page==basis)toastEnd=0;}
            if(Tecles.KeyDown("Tab"))
            {
                if(page=="diccionari"){Back();return;}
                if(page=="poble"||page=="receptes"||page=="cuina"||page=="reposicio"||page=="aula"){Open("diccionari");return;}
                if(page=="caixa"&&scanned){var f=Find<InputField>("producte");(f.isFocused?Find<InputField>("preu"):f).ActivateInputField();return;}
            }
            if(page=="poble"&&Tecles.KeyDown("E")){Use(focus);return;}
            if((page=="dictat"||page=="caixa")&&Tecles.KeyDown("Enter"))
            {
                if(page=="dictat")Act("validarBanc");
                else if(scanned&&string.IsNullOrEmpty(Find<InputField>("preu").text))Find<InputField>("preu").ActivateInputField();
                else Act("venda");
                return;
            }
            if(IsQuestion()&&!answered&&!practice&&round.Count>0)
            {
                remaining=Mathf.Max(0,remaining-Time.unscaledDeltaTime);
                Tick();if(remaining<=0)ValidateAnswer(true);
            }
            if(Tecles.Click&&sceneCamera&&(page=="poble"||page=="caixa"||page=="cuina"||page=="reposicio"))
            {
                var events=EventSystem.current;
                if(events!=null)
                {
                    var results=new System.Collections.Generic.List<RaycastResult>();
                    var p=new PointerEventData(events){position=Tecles.Pos};
                    events.RaycastAll(p,results);
                    if(results.Exists(hit=>hit.module is GraphicRaycaster))return;
                }
                RaycastHit hit3D;
                Vector2 mouse=Cursor.lockState==CursorLockMode.Locked?new Vector2(Screen.width/2f,Screen.height/2f):Tecles.Pos;
                int samples=page=="cuina"?9:1;
                for(int i=0;i<samples;i++)
                {
                    float angle=i*Mathf.PI/4f;
                    Vector2 offset=i==0?Vector2.zero:new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*Screen.height*.022f;
                    if(!Physics.Raycast(sceneCamera.ScreenPointToRay(mouse+offset),out hit3D,50f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))continue;
                    var item=hit3D.collider.GetComponentInParent<ObjecteUI>();
                    if(item){Use(item);break;}
                }
            }
        }
    }
}
