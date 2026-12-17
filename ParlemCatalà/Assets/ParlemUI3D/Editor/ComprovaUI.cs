using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Parlem.UI3D.Editor
{
    static class ComprovaUI
    {
        [MenuItem("Tools/Parlem Catala/Comprobar escena activa")]
        public static void Check()
        {
            var scene=SceneManager.GetActiveScene();
            var roots=scene.GetRootGameObjects();
            var issues=new List<string>();
            var blocs=roots.SelectMany(r=>r.GetComponentsInChildren<BlocUI>(true)).ToArray();
            var managers=roots.SelectMany(r=>r.GetComponentsInChildren<InterficieParlem>(true)).ToArray();
            bool demo=roots.Any(r=>r.GetComponent<Mostra3D>()!=null);
            if(managers.Length!=1)issues.Add("Coloca una sola instancia de UI_Comuna.");
            if(blocs.Length!=(demo?6:2))issues.Add(demo?"Se esperan 6 prefabs de UI.":"Revisa que estén el prefab de nivel y UI_Comuna.");
            if(roots.Sum(r=>r.GetComponentsInChildren<EventSystem>().Count(es=>es.isActiveAndEnabled))!=1)
                issues.Add("Revisa el número de EventSystem activos.");
            if(roots.Sum(r=>r.GetComponentsInChildren<AudioListener>().Count(l=>l.isActiveAndEnabled))!=1)
                issues.Add("Se espera un AudioListener activo.");
            var ids=new HashSet<string>();
            foreach(var bloc in blocs)
            {
                if(!bloc.GetComponent<GraphicRaycaster>())issues.Add(bloc.name+" necesita GraphicRaycaster.");
                foreach(var panel in bloc.panels)
                {
                    if(!ids.Add(panel.id))issues.Add("Panel duplicado "+panel.id);
                    if(!panel.root||panel.actions.Length!=panel.buttons.Length||panel.buttons.Any(b=>!b))issues.Add("Faltan enlaces en "+panel.id);
                }
            }
            if(demo&&ids.Count!=28)issues.Add("Faltan paneles de la muestra.");
            foreach(var m in managers)
            {
                if(!m.content||m.icons.Length==0||m.sounds.Length==0)issues.Add("Revisa los recursos de UI_Comuna.");
                if(!demo)
                {
                    if(!m.sceneCamera&&!Camera.main)issues.Add("Asigna Scene Camera o etiqueta una cámara como MainCamera.");
                    if(ids.Contains("poble")&&!m.player)issues.Add("Asigna el personaje a Player para medir la distancia.");
                }
            }
            if(issues.Count==0)Debug.Log("Parlem Català · "+scene.name+" · "+ids.Count+" paneles. Referencias básicas correctas.");
            else Debug.LogWarning("Parlem Català · "+scene.name+"\n"+string.Join("\n",issues));
        }
    }
}
