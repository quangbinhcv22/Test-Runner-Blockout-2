using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushBakeSync {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 [Serializable] public class Entry {public string id,name,path,objectId,parent;public Vector3 pos,localPos,scale,rot,worldPos;public Quaternion q;public Vector3 min,max;}
 [Serializable] public class Capture {public string scene;public bool dirty;public Entry[] entries;}
 [Serializable] public class PlanEntry {public string id; public Vector3 scale;public float yaw;}
 [Serializable] public class Plan {public PlanEntry[] assets;}
 static TechRushBakeSync(){EditorApplication.update+=Check;}
 static Capture Read(){return JsonUtility.FromJson<Capture>(File.ReadAllText(W+"bake_capture.json"));}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
 if(File.Exists(W+"bake_snapshot.request")){
  File.Delete(W+"bake_snapshot.request");
  try{
   Directory.CreateDirectory(W+"BakeVertexSnapshot");
   foreach(var e in Read().entries.GroupBy(e=>e.id).Select(g=>g.First())){
    var p=AssetDatabase.LoadAssetAtPath<GameObject>(e.path);var m=p.GetComponent<MeshFilter>().sharedMesh;
    using(var f=new BinaryWriter(File.Create(W+"BakeVertexSnapshot/"+e.id+".bin"))){var vs=m.vertices;f.Write(vs.Length);f.Write(m.triangles.Length/3);foreach(var v in vs){f.Write(v.x);f.Write(v.y);f.Write(v.z);}}
   }
   File.WriteAllText(W+"bake_snapshot.txt","OK");
  }catch(Exception e){File.WriteAllText(W+"bake_snapshot.txt","ERROR "+e);}
 }
 if(File.Exists(W+"bake_apply.request")){
  File.Delete(W+"bake_apply.request");
  var log=new List<string>();
  try{Apply(log);}catch(Exception e){log.Add("ERROR "+e);}
  File.WriteAllLines(W+"bake_apply_report.txt",log);
 }
 }
 static Vector3[] OldVerts(string id,out int tris){
 using(var f=new BinaryReader(File.OpenRead(W+"BakeVertexSnapshot/"+id+".bin"))){
 var vs=new Vector3[f.ReadInt32()];tris=f.ReadInt32();for(int i=0;i<vs.Length;i++)vs[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());return vs;}
 }
 static float Match(Vector3[] expected,Vector3[] actual,float tol){
  var cells=new Dictionary<Vector3Int,List<Vector3>>();
  Func<Vector3,Vector3Int> cell=v=>new Vector3Int(Mathf.FloorToInt(v.x/tol),Mathf.FloorToInt(v.y/tol),Mathf.FloorToInt(v.z/tol));
  foreach(var v in actual){var k=cell(v);if(!cells.TryGetValue(k,out var list))cells[k]=list=new List<Vector3>();list.Add(v);}
  float worst=0;
  foreach(var v in expected){var k=cell(v);float best=float.PositiveInfinity;
   for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(cells.TryGetValue(k+new Vector3Int(x,y,z),out var list))foreach(var a in list)best=Mathf.Min(best,(v-a).sqrMagnitude);
   if(best>tol*tol)return float.PositiveInfinity;
   worst=Mathf.Max(worst,Mathf.Sqrt(best));
  }return worst;
 }
 static void Apply(List<string> log){
 var cap=Read();var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(W+"bake_plan.json"));
 var sc=SceneManager.GetActiveScene();if(sc.path!=cap.scene)throw new Exception("Scene changed");
 var ts=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var instances=new List<KeyValuePair<Entry,Transform>>();
 foreach(var e in cap.entries){
  var matches=ts.Where(t=>t.name==e.name&&PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==e.path&&(t.localPosition-e.localPos).sqrMagnitude<1e-8f).ToArray();
  if(matches.Length!=1)throw new Exception("Instance match "+e.name+" "+matches.Length);
  var t=matches[0];if((t.localScale-e.scale).sqrMagnitude>1e-7f||Quaternion.Angle(t.localRotation,e.q)>0.03f)throw new Exception("Transform changed since capture "+e.name);
  instances.Add(new KeyValuePair<Entry,Transform>(e,t));
 }
 // Validate geometry and prefab links before resetting any transform.
 foreach(var a in plan.assets){
  string mp=P+"Meshes/model_"+a.id+".fbx",pp=P+"Prefabs/asset_"+a.id+".prefab";
  AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
  var p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mf=p.GetComponent<MeshFilter>();
  var mesh=mf.sharedMesh;
  if(mesh==null||AssetDatabase.GetAssetPath(mesh)!=mp){
   var src=AssetDatabase.LoadAssetAtPath<GameObject>(mp).GetComponentInChildren<MeshFilter>().sharedMesh;
   var root=PrefabUtility.LoadPrefabContents(pp);
   try{root.GetComponent<MeshFilter>().sharedMesh=src;PrefabUtility.SaveAsPrefabAsset(root,pp);}finally{PrefabUtility.UnloadPrefabContents(root);}
   p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);mesh=p.GetComponent<MeshFilter>().sharedMesh;
  }
  var m=p.GetComponent<MeshRenderer>().sharedMaterial;
  if(mesh==null||m==null||m.mainTexture==null||m.shader.name!="Unlit/Texture")throw new Exception("Bad prefab links "+a.id);
  int tris;var old=OldVerts(a.id,out tris);var q=Quaternion.Euler(0,a.yaw,0);
  var expected=old.Select(v=>q*Vector3.Scale(v,a.scale)).ToArray();var actual=mesh.vertices;
  var tol=Mathf.Max(0.0005f,mesh.bounds.size.magnitude*0.0015f);
  var err=Mathf.Max(Match(expected,actual,tol),Match(actual,expected,tol));
  if(float.IsInfinity(err)||tris!=mesh.triangles.Length/3||Mathf.Abs(mesh.bounds.min.y)>tol||Mathf.Abs(mesh.bounds.center.x)>tol||Mathf.Abs(mesh.bounds.center.z)>tol)
   throw new Exception("Geometry mismatch "+a.id+" error="+err+" tol="+tol+" triangles="+tris+"/"+mesh.triangles.Length/3+" bounds="+mesh.bounds);
  log.Add("VERIFIED "+a.id+" err="+err.ToString("G6")+" tol="+tol.ToString("G6")+" tris="+tris+" yaw="+a.yaw+" bounds="+mesh.bounds.size.ToString("F5"));
 }
 foreach(var pair in instances){
  var e=pair.Key;var t=pair.Value;var a=plan.assets.Single(x=>x.id==e.id);
  Undo.RecordObject(t,"Bake asset transforms");
  t.localScale=Vector3.one;
  t.localRotation=e.q*Quaternion.Inverse(Quaternion.Euler(0,a.yaw,0));
  if(Quaternion.Angle(t.localRotation,Quaternion.identity)<0.03f)t.localRotation=Quaternion.identity;
  PrefabUtility.RecordPrefabInstancePropertyModifications(t);
  if(t.localPosition!=e.localPos||t.position!=e.pos)throw new Exception("Position changed "+e.name);
  log.Add("INSTANCE "+e.name+" position="+t.position.ToString("F6")+" scale="+t.localScale.ToString("F6")+" rot="+t.localEulerAngles.ToString("F6"));
 }
 EditorSceneManager.MarkSceneDirty(sc);
 if(!EditorSceneManager.SaveScene(sc))throw new Exception("Save scene failed");
 AssetDatabase.SaveAssets();
 log.Add("SUCCESS assets="+plan.assets.Length+" instances="+instances.Count+" scene="+sc.path);
 }
}
