using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushFinalBakeApply {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 [Serializable] public class Entry {public string id,name,path,objectId,parent;public Vector3 pos,localPos,scale,rot,worldPos;public Quaternion q;public Vector3 min,max;}
 [Serializable] public class Capture {public string scene;public bool dirty;public Entry[] entries;}
 [Serializable] public class PlanEntry {public string id;public Vector3 scale;public float yaw;public bool changed,shape_update;public float[] bounds_cm;public int triangles,old_triangles;}
 [Serializable] public class Plan {public string status;public PlanEntry[] assets;}
 static TechRushFinalBakeApply(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"finalbake_apply.request"))return;
 File.Delete(W+"finalbake_apply.request");
 var log=new List<string>();try{Apply(log);}catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"finalbake_apply_report.txt",log);
 }
 static Vector3[] OldVerts(string id,out int tris){
 using(var f=new BinaryReader(File.OpenRead(W+"FinalBakeSnapshot/"+id+".bin"))){
 var vs=new Vector3[f.ReadInt32()];tris=f.ReadInt32();for(int i=0;i<vs.Length;i++)vs[i]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());return vs;}
 }
 static float Match(Vector3[] expected,Vector3[] actual,float tol){
 var cells=new Dictionary<Vector3Int,List<Vector3>>();
 Func<Vector3,Vector3Int> cell=v=>new Vector3Int(Mathf.FloorToInt(v.x/tol),Mathf.FloorToInt(v.y/tol),Mathf.FloorToInt(v.z/tol));
 foreach(var v in actual){var k=cell(v);if(!cells.TryGetValue(k,out var list))cells[k]=list=new List<Vector3>();list.Add(v);}
 float worst=0;
 foreach(var v in expected){var k=cell(v);float best=float.PositiveInfinity;
 for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(cells.TryGetValue(k+new Vector3Int(x,y,z),out var list))foreach(var a in list)best=Mathf.Min(best,(v-a).sqrMagnitude);
 if(best>tol*tol)return float.PositiveInfinity;worst=Mathf.Max(worst,Mathf.Sqrt(best));}return worst;
 }
 static string MeshPath(string id){return P+"Meshes/model_"+id+".fbx";}
 static string PrefabPath(string id){return P+"Prefabs/asset_"+id+".prefab";}
 static void Apply(List<string> log){
 var cap=JsonUtility.FromJson<Capture>(File.ReadAllText(W+"finalbake_capture.json"));
 var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(W+"finalbake_plan.json"));
 if(plan.status!="ok"||plan.assets.Length!=32)throw new Exception("Unexpected plan");
 var sc=SceneManager.GetActiveScene();if(sc.path!=cap.scene)throw new Exception("Scene changed");
 var ts=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var instances=new List<KeyValuePair<Entry,Transform>>();
 foreach(var e in cap.entries){
 var matches=ts.Where(t=>t.name==e.name&&PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==e.path&&(t.localPosition-e.localPos).sqrMagnitude<1e-8f).ToArray();
 if(matches.Length!=1)throw new Exception("Instance match "+e.name+" "+matches.Length);
 var t=matches[0];if((t.localScale-e.scale).sqrMagnitude>1e-7f||Quaternion.Angle(t.localRotation,e.q)>0.03f)throw new Exception("Transform changed "+e.name);
 instances.Add(new KeyValuePair<Entry,Transform>(e,t));}
 string backup=Path.Combine(W,"FinalBakeUnityBackup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(backup);
 var files=new Dictionary<string,string>();
 foreach(var a in plan.assets){
 string mp=MeshPath(a.id),pp=PrefabPath(a.id);
 if(!File.Exists(W+"FinalBakeStage/model_"+a.id+".fbx"))throw new Exception("Missing staged mesh "+a.id);
 foreach(var f in new[]{mp,mp+".meta",pp,pp+".meta"}){
 string b=Path.Combine(backup,Path.GetFileName(f));File.Copy(f,b);files[f]=b;
 }
 }
 File.Copy(sc.path,Path.Combine(backup,"Test.unity"));
 File.WriteAllText(W+"finalbake_unity_backup.txt",backup);
 bool reset=false;
 try{
 foreach(var a in plan.assets)File.Copy(W+"FinalBakeStage/model_"+a.id+".fbx",MeshPath(a.id),true);
 foreach(var a in plan.assets){
 string mp=MeshPath(a.id),pp=PrefabPath(a.id);
 AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 var p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mf=p.GetComponent<MeshFilter>();var mesh=mf.sharedMesh;
 if(mesh==null||AssetDatabase.GetAssetPath(mesh)!=mp)throw new Exception("Mesh link mismatch "+a.id);
 var mat=p.GetComponent<MeshRenderer>().sharedMaterial;
 if(mat==null||mat.mainTexture==null||mat.name!="material_"+a.id||mat.mainTexture.name!="texture_"+a.id||mat.shader.name!="Unlit/Texture")throw new Exception("Bad material "+a.id);
 var b=mesh.bounds;var actual=mesh.vertices;int tris;var old=OldVerts(a.id,out tris);
 var tol=Mathf.Max(0.0005f,b.size.magnitude*.00015f);float err=0;
 if(!a.shape_update){
 var q=Quaternion.Euler(0,a.yaw,0);var expected=old.Select(v=>q*Vector3.Scale(v,a.scale)).ToArray();
 err=Mathf.Max(Match(expected,actual,tol),Match(actual,expected,tol));
 if(float.IsInfinity(err)||tris!=mesh.triangles.Length/3)throw new Exception("Geometry mismatch "+a.id+" err="+err+" triangles="+tris+"/"+mesh.triangles.Length/3);
 }else{
 var x=a.bounds_cm;var mn=new Vector3(-x[3],x[1],x[2])/100;var mx=new Vector3(-x[0],x[4],x[5])/100;
 if((b.min-mn).magnitude>tol||(b.max-mx).magnitude>tol||mesh.triangles.Length/3!=a.triangles)throw new Exception("Shape mismatch "+a.id+" "+b);
 }
 log.Add("VERIFIED "+a.id+" triangles="+mesh.triangles.Length/3+" err="+err+" bounds="+b.size.ToString("F6"));
 }
 reset=true;
 foreach(var pair in instances){
 var e=pair.Key;var t=pair.Value;var a=plan.assets.FirstOrDefault(x=>x.id==e.id);
 if(a!=null&&a.changed){
 Undo.RecordObject(t,"Bake asset transforms");t.localScale=Vector3.one;
 t.localRotation=e.q*Quaternion.Inverse(Quaternion.Euler(0,a.yaw,0));
 if(Quaternion.Angle(t.localRotation,Quaternion.identity)<0.03f)t.localRotation=Quaternion.identity;
 PrefabUtility.RecordPrefabInstancePropertyModifications(t);
 }
 if(t.localPosition!=e.localPos||t.position!=e.pos)throw new Exception("Position changed "+e.name);
 if(t.localScale!=Vector3.one)throw new Exception("Scale not normalized "+e.name);
 log.Add("INSTANCE "+e.name+" pos="+t.position.ToString("F6")+" scale="+t.localScale.ToString("F6")+" rot="+t.localEulerAngles.ToString("F6"));
 }
 EditorSceneManager.MarkSceneDirty(sc);if(!EditorSceneManager.SaveScene(sc))throw new Exception("Scene save failed");
 AssetDatabase.SaveAssets();log.Add("SUCCESS assets="+plan.assets.Length+" instances="+instances.Count+" backup="+backup);
 }catch{
 if(reset){foreach(var pair in instances){var t=pair.Value;var e=pair.Key;t.localScale=e.scale;t.localRotation=e.q;t.localPosition=e.localPos;PrefabUtility.RecordPrefabInstancePropertyModifications(t);}EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);}
 foreach(var kv in files)File.Copy(kv.Value,kv.Key,true);
 AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
 log.Add("ROLLED BACK "+backup);throw;
 }
 }
}
