using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Parlem.UI3D
{
    public partial class InterficieParlem
    {
        readonly List<Question> round=new List<Question>();
        readonly HashSet<Question> usedQuestions=new HashSet<Question>();
        readonly List<int> tokens=new List<int>();
        bool answered,practice,used,doublePoints;
        int qIndex,score,correct,streak,cards,pick;
        float remaining,elapsed;
        Question Q=>round[qIndex];
        bool IsQuestion()=>page=="imatges"||page=="fitxes"||page=="opcionsAula";
        void BeginRound(bool training)
        {
            practice=training;qIndex=score=correct=streak=cards=0;elapsed=0;
            round.Clear();usedQuestions.Clear();
            foreach(string type in new[]{"imatges","fitxes","opcionsAula","buit"})
                round.AddRange(data.questions.Where(x=>x.type==type).OrderBy(_=>Random.value).Take(type=="buit"?1:3));
            var images=round.Take(3).ToArray();
            var phrases=round.Skip(3).Take(3).ToArray();
            var corrections=round.Skip(6).Take(3).ToArray();
            var fill=round[9];
            round.Clear();
            for(int i=0;i<3;i++){round.Add(images[i]);round.Add(phrases[i]);round.Add(corrections[i]);if(i==0)round.Add(fill);}
            foreach(var q in round)usedQuestions.Add(q);
            NextQuestion();
        }
        void NextQuestion(){Show(Q.type=="buit"?"opcionsAula":Q.type);}
        void Status()
        {
            SetText("question","Pregunta "+(qIndex+1)+" / 10");
            SetText("score",practice?correct+" encerts":score+" punts");
            SetText("streak","Ratxa "+streak+" / 3");SetText("wild","× "+cards);
        }
        void Tick()
        {
            SetText("time",practice?"Lliure":Mathf.CeilToInt(remaining)+" s");
            Bar("timebar",remaining/20f,894);Tint("timebar",remaining<5?"#ff8b67":"#ffd451");
        }
        void RenderQuestion()
        {
            answered=used=doublePoints=false;remaining=20;pick=-1;tokens.Clear();
            Status();Tick();
            SetText("nextLabel","Comprova");SetText("built","Tria les fitxes en ordre.");
            Help(page=="fitxes"?"Ordena les fitxes i confirma.":"Tria una resposta.");
            SetText("phrase",page=="imatges"?Q.phrase:"«"+Q.phrase+"»");
            SetText("title",Q.type=="buit"?"Completa la frase":"Tria la frase correcta");
            for(int i=0;i<Q.answers.Length;i++)
            {
                if(page=="fitxes"){SetText("tile"+i,Q.answers[i]);Allow("token"+i,true);}
                else
                {
                    if(page=="imatges")Icon("pic"+i,Q.answers[i]);else SetText("answer"+i,Q.answers[i]);
                    Allow("pick"+i,true);Tint("choice"+i,"#fff9e9");
                }
            }
        }
        void ValidateAnswer(bool timeout)
        {
            if(answered)return;
            bool tiles=page=="fitxes";
            if(!timeout&&(tiles?tokens.Count!=Q.answers.Length:pick<0)){Feedback("Completa la resposta.",false);return;}
            answered=true;
            bool ok=!timeout&&(tiles?string.Join(" ",tokens.Select(i=>Q.answers[i]))+"."==Q.phrase:pick==Q.correct);
            if(ok)
            {
                correct++;streak++;elapsed+=20-remaining;
                int points=(100+Mathf.CeilToInt(remaining*2.5f))*(doublePoints?2:1);
                score+=points;
                if(Q.word>=0)Learn(Q.word);
                string msg=practice?"Molt bé!":"Molt bé!  +"+points+" punts";
                if(streak==3){cards++;streak=0;msg+="  ·  +1 comodí";}
                Feedback(msg,true);
            }
            else
            {
                streak=0;
                string solution=tiles||page=="imatges"?Q.phrase:Q.answers[Q.correct];
                Feedback((timeout?"Temps esgotat. ":"Solució · ")+solution,false);
            }
            if(!tiles)
            {
                if(pick>=0)Tint("choice"+pick,"#ffc5b0");
                Tint("choice"+Q.correct,"#98eab8");
            }
            Status();SetText("nextLabel",qIndex==9?"Resultats":"Següent");
        }
        void SchoolAction(string a,int digit)
        {
            if(a=="comenca"||a=="practica"){BeginRound(a=="practica");return;}
            if(page=="comodins"&&a.StartsWith("ajuda"))
            {
                Back();
                if(cards==0||used||answered)return;
                if(digit==3)
                {
                    var q=data.questions.Where(v=>!usedQuestions.Contains(v)).OrderBy(v=>Random.value).FirstOrDefault();
                    if(q==null){Help("No queden preguntes noves.");return;}
                    round[qIndex]=q;usedQuestions.Add(q);NextQuestion();
                    Help("Pregunta canviada.");
                }
                else if(digit==2){doublePoints=true;Help("Aquesta pregunta val el doble.");}
                else
                {
                    foreach(int i in Enumerable.Range(0,4).Where(i=>i!=Q.correct&&i!=pick).OrderBy(i=>Random.value).Take(digit+1))
                        Allow("pick"+i,false);
                    Help(digit==0?"Hem descartat una opció.":"Queden dues opcions.");
                }
                cards--;used=true;Status();return;
            }
            if(!IsQuestion()||round.Count==0)return;
            if(a=="next")
            {
                if(!answered)ValidateAnswer(false);
                else if(++qIndex==10)Show(practice?"practicat":"ranking");
                else NextQuestion();
                return;
            }
            if(answered)return;
            if(a=="comodi")
            {
                if(cards==0||used)Help(used?"Ja has fet servir un comodí.":"Calen 3 encerts consecutius.");
                else Open("comodins");
            }
            if(a.StartsWith("pick"))
            {
                pick=digit;
                for(int i=0;i<4;i++)Tint("choice"+i,i==pick?"#ffd451":"#fff9e9");
                Help("Confirma la resposta.");
            }
            if(a.StartsWith("token")||a=="neteja")
            {
                if(a=="neteja")tokens.Clear();else if(!tokens.Contains(digit))tokens.Add(digit);
                for(int i=0;i<5;i++)Allow("token"+i,!tokens.Contains(i));
                SetText("built",tokens.Count==0?"Tria les fitxes en ordre.":string.Join(" ",tokens.Select(i=>Q.answers[i])));
            }
        }
        class Competitor{public string who;public int points,hits;public float time;}
        void Ranking()
        {
            var results=new List<Competitor>{new Competitor{who="Tu",points=score,hits=correct,time=elapsed}};
            foreach(string name in new[]{"Ona","Pau","Mar","Nil"})
            {
                var bot=new Competitor{who=name};
                for(int i=0;i<10;i++)if(Random.value<.58f)
                {
                    float t=Random.Range(3f,17f);
                    bot.hits++;bot.time+=t;bot.points+=100+Mathf.CeilToInt((20-t)*2.5f);
                }
                results.Add(bot);
            }
            results=results.OrderByDescending(x=>x.points).ThenByDescending(x=>x.hits).ThenBy(x=>x.time).ToList();
            for(int i=0;i<5;i++)
            {
                SetText("who"+i,results[i].who);SetText("points"+i,results[i].points+" punts");
                Tint("row"+i,results[i].who=="Tu"?"#ffd451":"#d4f1e4");
            }
            save.record=Mathf.Max(save.record,score);
            bool win=results[0].who=="Tu";
            if(win){MarkCompleted(2);Sound("festa");}else Store();
            SetText("report",correct+" / 10  ·  "+(win?"Primer lloc!":"Torna-ho a provar!")+"  ·  Rècord "+save.record);
        }
    }
}
