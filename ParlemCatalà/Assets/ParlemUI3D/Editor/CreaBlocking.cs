// Generador de uGUI para el editor. No modifica las escenas del juego.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Parlem.UI3D.Editor
{
    public static class CreaBlocking
    {
        const string Root = "Assets/ParlemUI3D/";
        const string Art = Root + "Art/";
        static readonly string[] Defaults = { "inici", "poble", "receptes", "reposicio", "aula" };
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static Font bold, black;
#pragma warning disable 0649
        [Serializable] class Model { public ScreenInfo[] screens; }
        [Serializable] class ScreenInfo { public string id, name, prefab, bg; public Node[] nodes; }
        [Serializable] class Node
        {
            public bool relief; public int parent, size, weight, r;
            public float x, y, w, h;
            public string type, name, img, key, color, action, str, align;
        }
#pragma warning restore 0649

        [MenuItem("Tools/Parlem Catala/Crear UI 3D")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Sal del modo Play antes de generar la maqueta.");
                return;
            }
            var model = JsonUtility.FromJson<Model>(File.ReadAllText(Root+"Editor/Pantalles.json"));
            if (model == null || model.screens == null || model.screens.Length != 28)
                throw new InvalidDataException("Comprueba Pantalles.json.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bold = Load<Font>(Root+"Tipus/Nunito700.ttf");
            black = Load<Font>(Root+"Tipus/Nunito900.ttf");
            PrepareSprites();
            string target = AssetDatabase.GenerateUniqueAssetPath(Root + "Generat");
            AssetDatabase.CreateFolder("Assets/ParlemUI3D", Path.GetFileName(target));
            AssetDatabase.CreateFolder(target, "Prefabs");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var demo=Muntatge3D.Create(target);
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var input = events.AddComponent<InputSystemUIInputModule>();
            if (input.actionsAsset == null) input.AssignDefaultActions();
#else
            events.AddComponent<StandaloneInputModule>();
#endif

            foreach(var collection in model.screens.GroupBy(s=>s.prefab))
            {
                var root = CanvasObject(collection.Key, collection.Key == "UI_Comuna" ? 100 : 10);
                var bloc=root.AddComponent<BlocUI>();
                bloc.first=collection.Select(s=>s.id).FirstOrDefault(id=>Defaults.Contains(id))??"";
                if(collection.Key=="UI_Comuna")
                {
                    var ui=root.AddComponent<InterficieParlem>();
                    ui.content=Load<TextAsset>(Root+"Contingut.json");
                    ui.icons=Sprites.Values.ToArray();
                    ui.sounds=AssetDatabase.FindAssets("t:AudioClip",new[]{Root+"Veus"})
                        .Select(guid=>Load<AudioClip>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
                }
                var views=new List<BlocUI.Panel>();
                foreach(var s in collection)
                {
                    var screen = Full(root.transform,s.name);
                    var items = new List<RectTransform>();
                    foreach(var node in s.nodes)
                    {
                        RectTransform parent = node.parent < 0 ? screen : items[node.parent];
                        var item = BuildNode(node,parent,s.id);
                        items.Add(item);
                    }
                    var buttons=screen.GetComponentsInChildren<Button>(true);
                    var actions=s.nodes.Where(v=>!string.IsNullOrEmpty(v.action)).Select(v=>v.action).ToArray();
                    if(buttons.Length!=actions.Length)throw new InvalidDataException("Revisa los botones de "+s.name);
                    views.Add(new BlocUI.Panel{id=s.id,root=screen.gameObject,buttons=buttons,actions=actions});
                    screen.gameObject.SetActive(Defaults.Contains(s.id));
                }
                bloc.panels=views.ToArray();
                string path=target+"/Prefabs/"+collection.Key+".prefab";
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
                if (prefab == null) throw new IOException("No se pudo guardar "+path);
                Object.DestroyImmediate(root);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                if(collection.Key=="UI_Comuna")demo.ui=instance.GetComponent<InterficieParlem>();
                if(collection.Key!="UI_Inici")
                    foreach(var p in instance.GetComponent<BlocUI>().panels)p.root.SetActive(false);
            }
            EditorUtility.SetDirty(demo);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene,target+"/UI_Mostra3D.unity"))
                throw new IOException("No se pudo guardar la escena de prueba.");
            AssetDatabase.SaveAssets();
            Selection.activeGameObject=demo.gameObject;
            Debug.Log("UI 3D creada en "+target+". En Play usa F1 a F5 para cambiar de destino.");
        }

        static T Load<T>(string path) where T : Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException("Falta el recurso "+path);
            return asset;
        }
        static void PrepareSprites()
        {
            Sprites.Clear();
            foreach(string file in Directory.GetFiles(Art,"*.png"))
            {
                string path=file.Replace('\\','/');
                string key=Path.GetFileNameWithoutExtension(path);
                var t=(TextureImporter)AssetImporter.GetAtPath(path);
                int r;
                if(!key.StartsWith("r",StringComparison.Ordinal) || !int.TryParse(key.Substring(1),out r)) r=0;
                var border=new Vector4(r,r,r,r);
                if (t.textureType!=TextureImporterType.Sprite || t.spriteImportMode!=SpriteImportMode.Single ||
                    t.spriteBorder!=border || t.mipmapEnabled || t.npotScale!=TextureImporterNPOTScale.None ||
                    t.textureCompression!=TextureImporterCompression.Uncompressed || t.spritePixelsPerUnit!=100)
                {
                    t.textureType=TextureImporterType.Sprite;
                    t.spriteImportMode=SpriteImportMode.Single;
                    t.spritePixelsPerUnit=100;
                    t.npotScale=TextureImporterNPOTScale.None;
                    t.spriteBorder=border;
                    t.mipmapEnabled=false;
                    t.alphaIsTransparency=true;
                    t.textureCompression=TextureImporterCompression.Uncompressed;
                    t.SaveAndReimport();
                }
                Sprites.Add(key,Load<Sprite>(path));
            }
        }
        static GameObject CanvasObject(string name,int order)
        {
            var o=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=o.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=order;
            var scaler=o.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            return o;
        }
        static RectTransform Full(Transform parent,string name)
        {
            var r=Area(parent,name,0,0,0,0);
            r.anchorMin=Vector2.zero;
            r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            return r;
        }
        static RectTransform Area(Transform parent,string name,float x,float y,float w,float h,float ax=.5f,float ay=.5f)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=new Vector2(ax,1-ay);
            r.pivot=new Vector2(.5f,.5f);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x+w/2-1280*ax,-y-h/2+720*ay);
            return r;
        }
        static Color Colour(string hex)
        {
            Color c;
            return !string.IsNullOrEmpty(hex)&&ColorUtility.TryParseHtmlString(hex,out c) ? c : Color.clear;
        }
        static Sprite Round(int radius)
        {
            if (radius<=0) return null;
            int[] sizes={3,6,9,12,16,20,24,28,32,36,40};
            int r=sizes.OrderBy(x=>Math.Abs(x-radius)).First();
            return Sprites["r"+r];
        }
        static Image Picture(RectTransform r,Color color,Sprite sprite,bool blocks,bool sliced=false)
        {
            var v=r.gameObject.AddComponent<Image>();
            v.sprite=sprite;
            v.color=color;
            v.raycastTarget=blocks;
            if (sprite && sliced) v.type=Image.Type.Sliced;
            return v;
        }
        static Text Label(RectTransform r,string text,int size,Color color,string align,int weight)
        {
            var label=r.gameObject.AddComponent<Text>();
            label.text=text;
            label.font=weight==700?bold:black;
            label.fontSize=size;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=Mathf.Max(11,size-5);
            label.resizeTextMaxSize=size;
            label.color=color;
            label.raycastTarget=false;
            label.supportRichText=false;
            label.horizontalOverflow=HorizontalWrapMode.Wrap;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            label.alignment=align=="left"?TextAnchor.MiddleLeft:align=="right"?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;
            return label;
        }
        static RectTransform BuildNode(Node v,RectTransform parent,string id)
        {
            bool top=v.parent<0,shield=v.name=="Bloqueig";
            float ax=0,ay=0;
            if (top)
            {
                ax=ay=.5f;
                if(v.name=="Estat" || v.name=="Progres"){ax=0;ay=0;}
                if(v.action=="pausa"||v.img=="map"||v.action=="objectius"&&v.y<100){ax=1;ay=0;}
                if(v.name=="DreceraDiccionari"){ax=0;ay=0;}
                if(v.name=="Ajuda" || v.name=="AvisDesament"){ax=1;ay=1;}
                if(v.name=="Interactuar" || v.name=="ParaulaNova") ay=1;
                if(v.name=="Ubicacio"){ax=0;ay=1;}
                if(v.name=="EntradaNova"){ax=0;ay=0;}
            }
            string name=string.IsNullOrEmpty(v.key)?v.name:v.key;
            var r=shield || (id=="inici" && v.img=="Portada")?Full(parent,name):Area(parent,name,v.x,v.y,v.w,v.h,ax,ay);
            if(!string.IsNullOrEmpty(v.key) && (v.key=="dicProgress" || v.key=="progress" || v.key.StartsWith("volume") || v.key=="timebar"))
            {
                r.pivot=new Vector2(0,.5f);
                r.anchoredPosition-=new Vector2(v.w/2f,0);
            }
            if(v.type=="text") Label(r,v.str,v.size,Colour(v.color),v.align,v.weight);
            else if(v.type=="art") Picture(r,Colour(v.color),Sprites[v.img],false);
            else if(v.type=="input")
            {
                var bg=Picture(r,Color.white,Round(16),true,true);
                var a=Full(r,"Text");
                var b=Full(r,"Pista");
                a.offsetMin=b.offsetMin=new Vector2(14,3);
                a.offsetMax=b.offsetMax=new Vector2(-14,-3);
                var content=Label(a,"",v.size,Colour(v.color),"left",700);
                var hint=Label(b,v.str,v.size,Colour("#68827c"),"left",700);
                var field=r.gameObject.AddComponent<InputField>();
                field.targetGraphic=bg;
                field.textComponent=content;
                field.placeholder=hint;
                field.lineType=InputField.LineType.SingleLine;
                field.characterLimit=40;
            }
            else
            {
                bool interact=!string.IsNullOrEmpty(v.action);
                if(!string.IsNullOrEmpty(v.color)||interact)
                {
                    var image=Picture(r,Colour(v.color),Round(v.r),interact||shield,true);
                    if(interact)
                    {
                        var btn=r.gameObject.AddComponent<Button>();
                        btn.targetGraphic=image;
                        r.gameObject.AddComponent<BotoUI>();
                        var nav=btn.navigation;
                        nav.mode=Navigation.Mode.None;
                        btn.navigation=nav;
                        var colors=btn.colors;
                        colors.highlightedColor=new Color(.9f,.96f,.96f);
                        colors.pressedColor=new Color(.74f,.85f,.85f);
                        btn.colors=colors;
                    }
                }
            }
            if(v.relief)
            {
                var shade=r.gameObject.AddComponent<Shadow>();
                shade.effectDistance=new Vector2(0,-5);
                shade.effectColor=new Color(.035f,.09f,.18f,.45f);
            }
            return r;
        }
    }

    [CustomEditor(typeof(Mostra3D))]
    public class PantallesInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var demo=(Mostra3D)target;
            if(!demo.ui)return;
            EditorGUILayout.HelpBox("Fuera de Play puedes inspeccionar cada panel. En Play usa F1 a F5 o los botones de la interfaz.",MessageType.Info);
            if(!Application.isPlaying)
            {
                var all=demo.ui.gameObject.scene.GetRootGameObjects().Select(r=>r.GetComponent<BlocUI>()).Where(b=>b!=null).ToArray();
                foreach(var bloc in all)
                {
                    EditorGUILayout.LabelField(bloc.name,EditorStyles.boldLabel);
                    foreach(var panel in bloc.panels)
                    {
                        if(!GUILayout.Button(panel.root.name))continue;
                        foreach(var p in all.SelectMany(b=>b.panels))p.root.SetActive(p==panel);
                        var first=bloc.first;
                        demo.Show(first=="inici"?"Portada":first=="receptes"?"Cuina":first=="aula"?"Escola":first=="reposicio"?(panel.id=="caixa"?"Caixa":"Botiga"):"Poble",0);
                        EditorSceneManager.MarkSceneDirty(demo.gameObject.scene);
                        SceneView.RepaintAll();
                    }
                }
            }
            DrawDefaultInspector();
        }
    }
}
