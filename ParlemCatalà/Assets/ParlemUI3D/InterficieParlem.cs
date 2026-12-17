using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Parlem.UI3D
{
    // Punto de entrada. Una sola instancia de UI_Comuna en cada escena.
    public partial class InterficieParlem : MonoBehaviour
    {
        [Serializable] public class TextEvent:UnityEvent<string>{}
        [Serializable] public class BoolEvent:UnityEvent<bool>{}
        [Serializable] public class WordEvent:UnityEvent<int>{}
        [Serializable] public class Word{public string label,cat,icon;}
        [Serializable] public class Recipe{public string[] steps;public int[] items;}
        [Serializable] public class Question{public string type,phrase;public string[] answers;public int word,correct;}
        [Serializable] public class Data{public Word[] words;public Recipe[] recipes;public Question[] questions;}
        [Serializable] class SaveData
        {
            public bool[] found=new bool[12];
            public bool[] won=new bool[3];
            public bool started,finished;
            public int record;
            public string checkpoint="poble";
        }
        [Header("Integración 3D")]
        public Camera sceneCamera;
        public Transform player;
        public Behaviour[] movementScripts=new Behaviour[0];
        public bool freezeDuringPause=true,manageCursor=true,useSampleRules=true;
        [Tooltip("Menú, plaza, cocina, supermercado y escuela. Inclúyelos en Build Settings si quieres carga automática.")]
        public string[] sceneNames={"Menu","LV_HUB_00","LV_KIT_01","LV_SHOP_02","LV_SCH_03"};
        public string saveKey="ParlemUI3D.v2";
        public TextEvent actionPressed=new TextEvent(),levelRequested=new TextEvent(),panelChanged=new TextEvent();
        public BoolEvent inputBlocked=new BoolEvent(),pauseChanged=new BoolEvent();
        public WordEvent wordFound=new WordEvent();
        public TextAsset content;
        public Sprite[] icons;
        public AudioClip[] sounds;
        [NonSerialized]public Mostra3D sample;
        string Key=>saveKey+(sample?".Mostra":".Joc");
        readonly string[] levels={"inici","poble","receptes","reposicio","aula"};
        readonly Dictionary<string,BlocUI.Panel> pages=new Dictionary<string,BlocUI.Panel>();
        readonly Dictionary<string,Dictionary<string,Transform>> nodes=new Dictionary<string,Dictionary<string,Transform>>();
        
        readonly Stack<string> stack=new Stack<string>();
        readonly List<Behaviour> disabled=new List<Behaviour>();
        readonly int[] settings={40,95,65,50};
        AudioSource music,voice,effects;
        SaveData save;
        Data data;
        string page="",basis="",level="";
        bool frozen,blocking,ready;
        float oldTime;
        CursorLockMode oldLock;
        bool oldCursor;
        public string Page=>page;
        public bool Blocked=>blocking;
        public float Sensitivity=>.35f+settings[3]*.013f;
        int Found=>save.found.Count(f=>f);
        int targetWord=6,recipe,step,errors,stock,client;
        bool scanned,repeat;
        readonly int[] articles={9,10,0};
        ObjecteUI focus;
        List<ObjecteUI> objects=new List<ObjecteUI>();
        int lastChange;
        void Start()
        {
            oldCursor=Cursor.visible;oldLock=Cursor.lockState;ready=true;
            data=JsonUtility.FromJson<Data>(content.text);
            Load();
            if(!sceneCamera)sceneCamera=Camera.main;
            foreach(var bloc in FindObjectsOfType<BlocUI>())
            {
                if(bloc.gameObject.scene!=gameObject.scene)continue;
                foreach(var panel in bloc.panels)
                {
                    pages[panel.id]=panel;
                    var map=new Dictionary<string,Transform>();
                    foreach(var node in panel.root.GetComponentsInChildren<Transform>(true))
                        if(!map.ContainsKey(node.name))map.Add(node.name,node);
                    nodes[panel.id]=map;
                    for(int i=0;i<panel.buttons.Length;i++)
                    {
                        string id=panel.actions[i];var button=panel.buttons[i];
                        if(button)button.onClick.AddListener(()=>{if(panel.id==page)Act(id);});
                    }
                    panel.root.SetActive(false);
                }
            }
            music=Source();voice=Source();effects=Source();
            music.loop=true;music.clip=Clip("mar");SetLevels();
            if(music.clip)music.Play();
            RefreshObjects();
            string start=levels.FirstOrDefault(id=>pages.ContainsKey(id));
            if(start==null){Debug.LogError("Falta un prefab de nivel junto a UI_Comuna.");return;}
            if(start=="poble" && PlayerPrefs.GetInt(Key+".guia",0)==1)
            {PlayerPrefs.DeleteKey(Key+".guia");start="guia";}
            Show(start);
        }
        void Load()
        {
            try{save=JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key,""));}catch(Exception){save=null;}
            if(save==null||save.found==null||save.found.Length!=12||save.won==null||save.won.Length!=3)save=new SaveData();
            for(int i=0;i<4;i++)settings[i]=Mathf.Clamp(PlayerPrefs.GetInt(Key+".vol"+i,settings[i]),0,100);
        }
        void Store(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(save));PlayerPrefs.Save();}
        AudioSource Source(){var a=gameObject.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;return a;}
        AudioClip Clip(string id)=>Array.Find(sounds,m=>m && m.name==id);
        void SetLevels(){music.volume=settings[0]*.005f;voice.volume=settings[1]*.01f;effects.volume=settings[2]*.01f;}
        void Speak(string id){voice.Stop();voice.clip=Clip(id);if(voice.clip)voice.Play();}
        void Sound(string id){var c=Clip(id);if(c)effects.PlayOneShot(c);}
        T Find<T>(string key)where T:Component
        {
            Transform tr;
            return nodes[page].TryGetValue(key,out tr)?tr.GetComponent<T>():null;
        }
        static Color Col(string hex){Color c;ColorUtility.TryParseHtmlString(hex,out c);return c;}
        public void SetText(string key,string message){var t=Find<Text>(key);if(t)t.text=message;}
        void Tint(string key,string color){var img=Find<Image>(key);if(img)img.color=Col(color);}
        void Icon(string key,string id){var img=Find<Image>(key);if(img)img.sprite=Array.Find(icons,a=>a.name==id);}
        void Visible(string key,bool visible){var t=Find<Transform>(key);if(t)t.gameObject.SetActive(visible);}
        void Allow(string action,bool enabled)
        {
            var p=pages[page];
            for(int i=0;i<p.actions.Length;i++)if(p.actions[i]==action)p.buttons[i].interactable=enabled;
        }
        void Bar(string key,float amount,float full)
        {
            var img=Find<Image>(key);
            if(!img)return;
            img.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,full*Mathf.Clamp01(amount));
            img.enabled=amount>0;
        }
        public void Feedback(string text,bool ok)
        {
            var t=Find<Text>("feedback");
            if(t){t.text=text;t.color=Col(ok?"#076759":"#a83429");}
            Sound(ok?"be":"error");
        }
        void Help(string text){var t=Find<Text>("feedback");if(t){t.text=text;t.color=Col("#193353");}}
        public void Learn(int word)
        {
            if(word<0||word>=save.found.Length||save.found[word])return;
            save.found[word]=true;
            foreach(var o in objects)if(o&&o.word==word)o.SetLearned(true);
            Store();wordFound.Invoke(word);
        }
        public void MarkCompleted(int index)
        {
            if(index<0||index>=3)return;
            save.won[index]=true;Store();
        }
        public void RefreshObjects()
        {
            objects=FindObjectsOfType<ObjecteUI>(true).Where(o=>o.gameObject.scene==gameObject.scene).ToList();
            foreach(var o in objects)if(o.word>=0&&o.word<save.found.Length)o.SetLearned(save.found[o.word]);
        }
        void SetBlocking(bool value)
        {
            if(manageCursor){Cursor.visible=value||sample!=null;Cursor.lockState=value||sample!=null?CursorLockMode.None:CursorLockMode.Locked;}
            if(blocking==value)return;
            blocking=value;
            if(value){foreach(var x in movementScripts)if(x&&x.enabled&&x!=this){x.enabled=false;disabled.Add(x);}}
            else{foreach(var x in disabled)if(x)x.enabled=true;disabled.Clear();}
            inputBlocked.Invoke(value);
        }
        void Freeze(bool value)
        {
            if(value==frozen)return;
            frozen=value;
            if(freezeDuringPause){if(value){oldTime=Time.timeScale;Time.timeScale=0;}else Time.timeScale=oldTime;}
            pauseChanged.Invoke(value);
        }
        void OnDestroy()
        {
            if(!ready)return;
            Freeze(false);SetBlocking(false);
            if(manageCursor){Cursor.visible=oldCursor;Cursor.lockState=oldLock;}
        }
        void Enter(string id)
        {
            if(pages.ContainsKey(id)){Show(id);return;}
            int i=Array.IndexOf(levels,id=="guia"?"poble":id);
            if(i<0||i>=sceneNames.Length)return;
            string name=sceneNames[i];
            if(id=="guia")PlayerPrefs.SetInt(Key+".guia",1);
            if(!string.IsNullOrEmpty(name)&&Application.CanStreamedLevelBeLoaded(name))
            {
                Freeze(false);SceneManager.LoadScene(name);return;
            }
            levelRequested.Invoke(name);
            Debug.LogWarning("Conecta levelRequested o añade la escena a la lista de compilación: "+name);
        }
        public void Show(string id)
        {
            if(!pages.ContainsKey(id)){Enter(id);return;}
            foreach(var v in pages.Values)v.root.SetActive(v.id==id);
            stack.Clear();basis=page=id;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            level=pages[id].root.transform.parent.GetComponent<BlocUI>().first;
            if(id=="receptes")recipe=0;
            if(id=="reposicio"&&stock>=3)stock=0;
            Freeze(false);SetBlocking(id!="poble");
            voice.Stop();
            if(sample)
            {
                string zone=level=="inici"?"Portada":level=="poble"?"Poble":level=="receptes"?"Cuina":level=="aula"?"Escola":id=="caixa"||id=="fiBotiga"?"Caixa":"Botiga";
                sample.Show(zone,zone=="Caixa"?Mathf.Min(client+1,2):stock);
            }
            if(id==level&&level!="inici"){save.started=true;save.checkpoint=level;Store();}
            lastChange=Time.frameCount;
            Populate();
            panelChanged.Invoke(page);
            if(id=="poble"&&!save.finished&&Found==12&&save.won.All(x=>x))
            {save.finished=true;Store();Open("final");Sound("festa");}
        }
        public void Open(string id)
        {
            if(!pages.ContainsKey(id)||id==page)return;
            if(page!=basis)pages[page].root.SetActive(false);
            stack.Push(page);page=id;pages[page].root.SetActive(true);
            SetBlocking(true);if(id=="pausa")Freeze(true);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            Populate();panelChanged.Invoke(page);lastChange=Time.frameCount;
        }
        public void Back()
        {
            if(stack.Count>0)
            {
                pages[page].root.SetActive(false);
                if(page=="pausa")Freeze(false);
                page=stack.Pop();pages[page].root.SetActive(true);
                SetBlocking(page!="poble");panelChanged.Invoke(page);
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
                lastChange=Time.frameCount;
            }
            else if(page=="dictat"||page=="encert"||page=="guia")Show("poble");
            else if(page!="inici")Open("pausa");
        }
        void Populate()
        {
            if(page=="inici"){SetText("mainPlay",save.started?"Continua":"Juga");Allow("nova",save.started);}
            if(page=="poble")
            {
                SetText("count",Found+" / 12");Bar("progress",Found/12f,151);
                UpdatePins();
            }
            if(page=="objectius")
            {
                SetText("goalCount","Diccionari   "+Found+" / 12");
                for(int i=0;i<3;i++)SetText("goal"+i,save.won[i]?"Repeteix":"Entra");
            }
            if(page=="dictat")
            {
                var field=Find<InputField>("paraula");field.text="";field.ActivateInputField();
                Icon("objectIcon",data.words[targetWord].icon);
                Tint("objectIcon",save.found[targetWord]?"#ffffff":"#9ea4b7");
                Speak("mot"+targetWord);Help("Escriu el nom de l’objecte en català.");
            }
            if(page=="encert")
            {
                SetText("learned","Molt bé!  "+data.words[targetWord].label);
                Visible("EntradaNova",!repeat);Sound("be");
            }
            if(page=="receptes"){Allow("segona",save.won[0]);SetText("second",save.won[0]?"4 passos · Recepta nova":"Completa la primera recepta.");}
            if(page=="cuina"){step=errors=0;Step();Help("Tria l’objecte que et demana el xef.");}
            if(page=="fiCuina"){SetText("stat",errors==0?"4 passos sense errors!":"4 passos · Correccions: "+errors);Sound("festa");}
            if(page=="reposicio")
            {
                SetText("units","Reposició  "+stock+" / 3");Help("Tria el prestatge de l’article.");Speak("botiga");
            }
            if(page=="reposat")
            {
                int w=articles[stock];Icon("stockIcon",data.words[w].icon);SetText("stockName",data.words[w].label);
                SetText("stockDesc",stock==2?"Molt bé! Ja pots obrir la caixa.":"Correcte! Continua la reposició.");
                SetText("stockBtn",stock==2?"Ves a la caixa":"Següent article");Speak("mot"+w);
            }
            if(page=="caixa")
            {
                scanned=false;
                foreach(var f in pages[page].root.GetComponentsInChildren<InputField>(true)){f.text="";f.interactable=false;}
                SetText("client","Client  "+(client+1)+" / 2");SetText("request",client==0?"Un pa, si us plau.":"Una ampolla de llet, si us plau.");
                SetText("price",client==0?"1,20 €":"1,50 €");SetText("scanLabel","Escaneja");Speak(client==0?"compra":"compra2");Help("Escaneja el producte per començar.");
            }
            if(page=="fiBotiga")Sound("festa");
            if(page=="diccionari")
            {
                SetText("dicCount",Found+" / 12 paraules");Bar("dicProgress",Found/12f,895);
                for(int i=0;i<data.words.Length;i++)
                {
                    bool ok=save.found[i];
                    SetText("word"+i,ok?data.words[i].label:"Per descobrir");
                    Tint("entry"+i,ok?"#d4f1e4":"#eae7dd");Allow("mot"+i,ok);
                    Icon("icon"+i,ok?data.words[i].icon:"help");Tint("icon"+i,ok?"#ffffff":"#52697c");
                    Visible("speak"+i,ok);
                }
            }
            if(page=="pausa")SetText("exitLabel",level=="poble"?"Menú principal":"Torna a la plaça");
            if(page=="sortir")
            {
                SetText("explain",level=="poble"?"Es conservaran les paraules apreses.":"Hauràs de repetir l’activitat.\nConservaràs les paraules apreses.");
                SetText("exitButton",level=="poble"?"Ves al menú":"Surt a la plaça");
            }
            if(page=="opcions")Volumes();
            if(page=="comodins"){Allow("ajuda0",basis!="fitxes");Allow("ajuda1",basis!="fitxes");}
            if(IsQuestion()&&round.Count>0)RenderQuestion();
            if(page=="practicat")SetText("practiceScore",correct+" encerts de 10");
            if(page=="ranking")Ranking();
            var toast=Find<Transform>("save");if(toast){toast.gameObject.SetActive(true);toastEnd=Time.unscaledTime+2.25f;}
        }
        float toastEnd;
        void Volumes()
        {
            for(int i=0;i<4;i++){SetText("value"+i,settings[i]+"%");Bar("volume"+i,settings[i]/100f,177);}
            SetLevels();
        }
        void Step()
        {
            SetText("order",data.recipes[recipe].steps[step]);SetText("step","Pas "+(step+1)+" de 4");
            for(int i=0;i<4;i++)Tint("step"+i,i<=step?"#ffd451":"#fff9e9");
            Speak("pas"+(recipe*4+step));
        }
        public void Act(string a)
        {
            if(string.IsNullOrEmpty(a)||page=="")return;
            Sound("click");actionPressed.Invoke(a);
            if(a=="enrere"){Back();return;}
            if(a=="objecte"){Use(focus);return;}
            if(a=="continuar"){Enter(save.started?save.checkpoint:"guia");return;}
            if(a=="reinicia"){save=new SaveData();Store();RefreshObjects();if(sample)sample.ResetView();Enter("guia");return;}
            if(a=="surtJoc")
            {
                Store();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                return;
            }
            if(a=="exit"){Enter(level=="poble"?"inici":"poble");return;}
            if(a.StartsWith("mot")){Speak(a);return;}
            if(a=="veuBanc"){Speak("mot"+targetWord);return;}
            if(a=="veuClient"){Speak(client==0?"compra":"compra2");return;}
            if(a=="veuPoma"){Speak("mot"+articles[stock]);return;}
            if(a=="veuBotiga"){Speak("botiga");return;}
            if(a=="veuCuina"){Speak("pas"+(recipe*4+step));return;}
            int digit=a[a.Length-1]-'0';
            if(a.StartsWith("mes")||a.StartsWith("menys"))
            {
                settings[digit]=Mathf.Clamp(settings[digit]+(a.StartsWith("mes")?5:-5),0,100);
                PlayerPrefs.SetInt(Key+".vol"+digit,settings[digit]);PlayerPrefs.Save();
                Volumes();if(digit==1)Speak("mot9");return;
            }
            if(a=="opcions"||a=="pausa"||a=="diccionari"||a=="controls"||a=="sortir"||a=="nova"||a=="tancar"||a=="objectius"){Open(a);return;}
            if(a=="reposicio")stock=0;
            if(a=="guia"||levels.Contains(a)){Enter(a);return;}
            if(!useSampleRules&&!sample)return;
            if(a=="validarBanc")
            {
                var f=Find<InputField>("paraula");
                if(!string.Equals(f.text.Trim().Normalize(),data.words[targetWord].label.Normalize(),StringComparison.OrdinalIgnoreCase))
                {Feedback("Torna-ho a provar. Escolta la paraula.",false);f.ActivateInputField();return;}
                repeat=save.found[targetWord];Learn(targetWord);Show("encert");return;
            }
            if(a=="cuina"||a=="segona"){recipe=a=="segona"?1:0;Show("cuina");return;}
            if(a.StartsWith("estri")&&page=="cuina")
            {
                if(data.recipes[recipe].items[step]!=digit){errors++;Feedback("Encara no. Torna a escoltar el xef.",false);Speak("pas"+(recipe*4+step));return;}
                if(++step==4){Learn(7);Learn(8);Learn(2);if(recipe==1)Learn(10);MarkCompleted(0);Show("fiCuina");}
                else{Step();Feedback("Molt bé! Continua la recepta.",true);}
                return;
            }
            if(a.StartsWith("prestatge")&&page=="reposicio")
            {
                if(digit!=stock)Feedback("Aquí no hi va. Prova un altre prestatge.",false);
                else{Learn(articles[stock]);Show("reposat");}
                return;
            }
            if(a=="caixa"){if(++stock<3)Show("reposicio");else{client=0;Show("caixa");}return;}
            if(a=="scan"&&page=="caixa")
            {
                scanned=true;Find<InputField>("producte").interactable=Find<InputField>("preu").interactable=true;
                Find<InputField>("producte").ActivateInputField();SetText("scanLabel","Escanejat");Feedback("Escriu el nom i el preu.",true);return;
            }
            if(a=="venda")
            {
                string price=Find<InputField>("preu").text.Trim().Replace(',','.');
                string expected=client==0?"1.2":"1.5";
                if(!scanned)Feedback("Primer has d’escanejar el producte.",false);
                else if(Find<InputField>("producte").text.Trim().ToLowerInvariant()!=(client==0?"pa":"llet"))Feedback("Revisa el nom del producte.",false);
                else if(price!=expected&&price!=expected+"0")Feedback("Revisa el preu de l’etiqueta.",false);
                else if(++client<2)Show("caixa");
                else{MarkCompleted(1);Show("fiBotiga");}
                return;
            }
            SchoolAction(a,digit);
        }
    }
}
