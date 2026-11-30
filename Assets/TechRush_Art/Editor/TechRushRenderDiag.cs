using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushRenderDiag{
 const string W=@"D:\techrush\ArtPipeline\";
 static TechRushRenderDiag(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(W+"renderdiag.request"))return;
 File.Delete(W+"renderdiag.request");
 var log=new List<string>();
 try{
 var sc=SceneManager.GetActiveScene();
 foreach(SceneView v in SceneView.sceneViews)log.Add("VIEW "+v.cameraMode.name+" drawGizmos="+v.drawGizmos+" ortho="+v.orthographic+" sceneLighting="+v.sceneLighting);
 var rs=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
 foreach(var r in rs){
 var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)??"";
 if(path.StartsWith("Assets/TechRush_Art/"))continue;
 var t=r.transform; string n=t.name;while(t.parent){t=t.parent;n=t.name+"/"+n;}
 var mats=r.sharedMaterials.Select(m=>m==null?"NULL":m.name+" shader="+m.shader.name+" queue="+m.renderQueue+" tag="+m.GetTag("RenderType",false,"")+" blend="+(m.HasProperty("_Mode")?m.GetFloat("_Mode").ToString():"-")+" surface="+(m.HasProperty("_Surface")?m.GetFloat("_Surface").ToString():"-")+" color="+(m.HasProperty("_Color")?m.GetColor("_Color").ToString():"-")+" file="+AssetDatabase.GetAssetPath(m));
 log.Add("RENDER "+n+" enabled="+r.enabled+" active="+r.gameObject.activeInHierarchy+" bounds="+r.bounds+" prefab="+path+" mats="+string.Join(" | ",mats));
 }
 foreach(var t in sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))){
 if(t.GetComponent<Renderer>()!=null)continue;
 var comps=t.GetComponents<Component>().Where(c=>c!=null&&!(c is Transform)).Select(c=>c.GetType().Name).ToArray();
 if(comps.Any(n=>n.Contains("Collider")||n.Contains("Volume")||n.Contains("Gizmo")))log.Add("COMP "+t.name+" "+string.Join(",",comps)+" pos="+t.position);
 }
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"renderdiag.txt",log);
 }
}
