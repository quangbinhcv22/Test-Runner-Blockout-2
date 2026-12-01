using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
[InitializeOnLoad]
public static class TechRushRoadMeasure {
 const string W=@"D:\techrush\ArtPipeline\";
 static TechRushRoadMeasure(){EditorApplication.update+=Check;}
 static string F(float f){return f.ToString("R",CultureInfo.InvariantCulture);}
 static string V(Vector3 v){return F(v.x)+" "+F(v.y)+" "+F(v.z);}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(W+"roadmeasure.request"))return;
 File.Delete(W+"roadmeasure.request");
 var log=new List<string>();
 try{
 var root=Selection.activeGameObject;
 if(root==null||root.scene.name!="Test")throw new Exception("Select road root in Test");
 log.Add("ROOT "+root.name+" pos="+V(root.transform.position)+" rot="+V(root.transform.eulerAngles)+" scale="+V(root.transform.lossyScale));
 var meshes=root.GetComponentsInChildren<MeshFilter>(true);
 int offset=1;
 using(var o=new StreamWriter(W+"RoadOriginal.obj")){
 foreach(var mf in meshes){
 var r=mf.GetComponent<MeshRenderer>();var m=mf.sharedMesh;if(m==null)continue;
 var mat= root.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;
 var vs=m.vertices.Select(v=>mat.MultiplyPoint3x4(v)).ToArray();
 var mn=new Vector3(vs.Min(v=>v.x),vs.Min(v=>v.y),vs.Min(v=>v.z));var mx=new Vector3(vs.Max(v=>v.x),vs.Max(v=>v.y),vs.Max(v=>v.z));
 log.Add("MESH "+mf.name+" active="+mf.gameObject.activeInHierarchy+" min="+V(mn)+" max="+V(mx)+" mesh="+AssetDatabase.GetAssetPath(m)+" materials="+string.Join(";",r?r.sharedMaterials.Select(a=>a? a.name+"|"+(a.mainTexture?AssetDatabase.GetAssetPath(a.mainTexture):"none"):"null"):new string[0]));
 o.WriteLine("o "+mf.name.Replace(" ","_"));foreach(var v in vs)o.WriteLine("v "+V(new Vector3(-v.x,v.y,v.z)));
 var uv=m.uv;bool has=uv.Length==vs.Length;foreach(var v in vs.Select((v,i)=>has?uv[i]:Vector2.zero))o.WriteLine("vt "+F(v.x)+" "+F(v.y));
 var tr=m.triangles;for(int i=0;i<tr.Length;i+=3){var a=tr[i]+offset;var b=tr[i+1]+offset;var c=tr[i+2]+offset;o.WriteLine("f "+a+"/"+a+" "+c+"/"+c+" "+b+"/"+b);}
 offset+=vs.Length;
 }
 }
 log.Add("SUCCESS meshes="+meshes.Length);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"roadmeasure_report.txt",log);
 }
}
