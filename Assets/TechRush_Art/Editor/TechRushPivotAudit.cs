using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushPivotAudit {
 const string W=@"D:\techrush\ArtPipeline\";
 const string Root="Assets/TechRush_Art";
 static TechRushPivotAudit(){EditorApplication.update+=Check;}
 static void Check(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"pivot_audit.request"))return;
  File.Delete(W+"pivot_audit.request");
  var lines=new List<string>();
  lines.Add("PivotMode="+Tools.pivotMode+" Rotation="+Tools.pivotRotation);
  lines.Add("Selected="+string.Join(",",Selection.gameObjects.Select(x=>x.name)));
  foreach(var path in Directory.GetFiles(Root+"/Prefabs","asset_*.prefab").OrderBy(x=>x)){
   try{
    var go=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
    var root=go.transform;
    Vector3 min=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue),max=-min;
    Vector3 allmin=min,allmax=max;
    int used=0,total=0;
    foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true)){
     var m=mf.sharedMesh;
     var v=m.vertices; var tr=m.triangles;
     var mx=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
     foreach(var p in v){var q=mx.MultiplyPoint3x4(p);allmin=Vector3.Min(allmin,q);allmax=Vector3.Max(allmax,q);}
     foreach(int i in tr.Distinct()){var q=mx.MultiplyPoint3x4(v[i]);min=Vector3.Min(min,q);max=Vector3.Max(max,q);used++;}
     total+=v.Length;
    }
    var off=new Vector3((min.x+max.x)/2,min.y,(min.z+max.z)/2);
    lines.Add(go.name+" root="+root.localPosition.ToString("F6")+" scale="+root.localScale.ToString("F6")+" offset="+off.ToString("F6")+" min="+min.ToString("F6")+" max="+max.ToString("F6")+" allmin="+allmin.ToString("F6")+" used="+used+"/"+total+" transforms="+go.GetComponentsInChildren<Transform>(true).Length);
   }catch(Exception e){lines.Add("ERROR "+path+" "+e);}
  }
  var sc=SceneManager.GetActiveScene();
  foreach(var t in sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))){
   if(!t.name.StartsWith("asset_"))continue;
   lines.Add("INSTANCE "+t.name+" pos="+t.position.ToString("F5")+" scale="+t.localScale.ToString("F5")+" parent="+(t.parent?t.parent.name:"none"));
  }
  Tools.pivotMode=PivotMode.Pivot;
  lines.Add("NEW PivotMode="+Tools.pivotMode);
  File.WriteAllLines(W+"pivot_audit.txt",lines);
 }
}
