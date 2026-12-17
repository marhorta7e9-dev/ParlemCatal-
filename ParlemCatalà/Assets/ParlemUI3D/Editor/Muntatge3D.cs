using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace Parlem.UI3D.Editor
{
    static class Muntatge3D
    {
#pragma warning disable 0649
        [Serializable]class Shape{public float[] v,n;public int[] ix;}
        [Serializable]class Part{public int id;public float[] m;public string c;}
        [Serializable]class Group{public string scene,name,action;public int word;public float[] point;public float radius;public Part[] parts;}
        [Serializable]class Shot{public string id;public float[] eye,aim;public float fov;}
        [Serializable]class Plan{public Group[] groups;public Shape[] defs;public Shot[] cameras;}
#pragma warning restore 0649
        static Vector3 V(float[] xyz,int i=0)=>new Vector3(xyz[i],xyz[i+1],xyz[i+2]);
        static Vector3 Flip(Vector3 value)=>new Vector3(value.x,value.y,-value.z);
        static Color Hex(string code){Color color;ColorUtility.TryParseHtmlString(code,out color);return color;}
        public static Mostra3D Create(string folder)
        {
            var data=JsonUtility.FromJson<Plan>(File.ReadAllText("Assets/ParlemUI3D/Editor/Mostra.json"));
            var root=new GameObject("MOSTRA_3D");
            var demo=root.AddComponent<Mostra3D>();
            var cam=new GameObject("Camera_Mostra",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            cam.transform.SetParent(root.transform,false);
            cam.tag="MainCamera";cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Hex("#83dcff");cam.nearClipPlane=.055f;cam.farClipPlane=125f;
            demo.cam=cam;
            demo.views=data.cameras.Select(c=>new Mostra3D.View{id=c.id,eye=Flip(V(c.eye)),aim=Flip(V(c.aim)),fov=c.fov}).ToArray();
            var light=new GameObject("Sol",typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(root.transform,false);
            light.type=LightType.Directional;light.shadows=LightShadows.Soft;light.shadowStrength=.6f;
            light.color=Hex("#fff0d6");light.intensity=1.13f;
            light.transform.rotation=Quaternion.LookRotation(new Vector3(5.3f,-12f,5.6f));
            RenderSettings.sun=light;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=Hex("#b5bccb");
            RenderSettings.fog=true;RenderSettings.fogColor=Hex("#fffcf1");
            RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.022f;
            var zones=new Dictionary<string,Transform>();
            var paints=new Dictionary<string,Material>();
            string shaderId=GraphicsSettings.currentRenderPipeline==null?"Standard":
                GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("HDRenderPipeline")?"HDRP/Lit":"Universal Render Pipeline/Lit";
            var shader=Shader.Find(shaderId);
            if(!shader)shader=Shader.Find("Standard");
            if(!shader)throw new InvalidOperationException("Selecciona un shader Lit del proyecto en Muntatge3D.");
            AssetDatabase.CreateFolder(folder,"Mostra");
            foreach(string code in data.groups.SelectMany(g=>g.parts).Select(p=>p.c).Concat(new[]{"#a5a9b5"}).Distinct())
            {
                var m=new Material(shader){name="Color_"+code.Substring(1)};
                m.color=Hex(code);
                if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.1f);
                if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.1f);
                AssetDatabase.CreateAsset(m,folder+"/Mostra/"+m.name+".mat");
                paints.Add(code,m);
            }
            int serial=0;
            foreach(var group in data.groups)
            {
                if(!zones.ContainsKey(group.scene))
                {
                    var z=new GameObject(group.scene).transform;
                    z.SetParent(root.transform,false);zones[group.scene]=z;
                }
                var item=new GameObject(group.name,typeof(MeshFilter),typeof(MeshRenderer));
                item.transform.SetParent(zones[group.scene],false);
                var mesh=new Mesh{name="Geo_"+(serial++),indexFormat=IndexFormat.UInt32};
                var verts=new List<Vector3>();var normals=new List<Vector3>();
                var faces=new List<List<int>>();
                var mats=new List<Material>();
                foreach(var byColor in group.parts.GroupBy(p=>p.c))
                {
                    mats.Add(paints[byColor.Key]);
                    var indices=new List<int>();faces.Add(indices);
                    foreach(var part in byColor)
                    {
                        var shape=data.defs[part.id];int start=verts.Count;
                        var m=new Matrix4x4();for(int i=0;i<16;i++)m[i]=part.m[i];
                        var norm=m.inverse.transpose;
                        for(int i=0;i<shape.v.Length;i+=3)
                        {
                            verts.Add(Flip(m.MultiplyPoint3x4(V(shape.v,i))));
                            normals.Add(Flip(norm.MultiplyVector(V(shape.n,i))).normalized);
                        }
                        bool swap=m.determinant>0;
                        for(int i=0;i<shape.ix.Length;i+=3)
                        {
                            int a=start+shape.ix[i],b=start+shape.ix[i+(swap?2:1)],c=start+shape.ix[i+(swap?1:2)];
                            indices.Add(a);indices.Add(b);indices.Add(c);
                            if(part.id>=7){indices.Add(a);indices.Add(c);indices.Add(b);}
                        }
                    }
                }
                mesh.SetVertices(verts);mesh.SetNormals(normals);mesh.subMeshCount=faces.Count;
                for(int i=0;i<faces.Count;i++)mesh.SetTriangles(faces[i],i,false);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,folder+"/Mostra/"+mesh.name+".asset");
                item.GetComponent<MeshFilter>().sharedMesh=mesh;
                item.GetComponent<MeshRenderer>().sharedMaterials=mats.ToArray();
                if(group.name=="Avatar")demo.player=item.transform;
                if(!string.IsNullOrEmpty(group.action))
                {
                    item.AddComponent<MeshCollider>().sharedMesh=mesh;
                    var obj=item.AddComponent<ObjecteUI>();
                    obj.action=group.action;obj.word=group.word;obj.range=group.radius;
                    obj.offset=Flip(V(group.point));obj.grey=paints["#a5a9b5"];
                }
            }
            demo.zones=zones.Values.ToArray();
            demo.Show("Portada",0);
            return demo;
        }
    }
}
