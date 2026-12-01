using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
[InitializeOnLoad]
public static class TechRushCleanMesh1201 {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 [Serializable] public class A {public string id; public int triangles,uvs,vertices; public float[] bounds_cm;}
 [Serializable] public class R {public string status;public A[] assets;}
 static TechRushCleanMesh1201(){EditorApplication.update+=Check;}
 static string Hash(string f){using(var h=SHA256.Create())using(var s=File.OpenRead(f))return Convert.ToBase64String(h.ComputeHash(s));}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"clean1201.request"))return;
 File.Delete(W+"clean1201.request");
 var log=new List<string>();try{Run(log);}catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"clean1201_report.txt",log);
 }
 static void Run(List<string> log){
 var r=JsonUtility.FromJson<R>(File.ReadAllText(W+"clean1201_export.json"));
 if(r.status!="ok"||r.assets.Length!=79)throw new Exception("Invalid export");
 var sc=SceneManager.GetActiveScene();
 var transforms=sc.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).ToArray();
 var positions=transforms.Select(x=>x.localPosition).ToArray();var rotations=transforms.Select(x=>x.localRotation).ToArray();var scales=transforms.Select(x=>x.localScale).ToArray();
 var mats=Directory.GetFiles(P+"Materials").Concat(Directory.GetFiles(P+"Textures")).ToDictionary(x=>x,Hash);
 var backup=Path.Combine(W,"CleanMesh1201Backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(backup);
 var files=new Dictionary<string,string>();var oldTris=new Dictionary<string,int>();
 foreach(var a in r.assets){
 string mp=P+"Meshes/model_"+a.id+".fbx",pp=P+"Prefabs/asset_"+a.id+".prefab";
 var pf=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mesh=pf.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 oldTris[a.id]=mesh.triangles.Length/3;
 foreach(var f in new[]{mp,mp+".meta",pp,pp+".meta"}){var b=Path.Combine(backup,Path.GetFileName(f));File.Copy(f,b);files.Add(f,b);}
 if(!File.Exists(W+"CleanMesh1201/model_"+a.id+".fbx"))throw new Exception("Missing "+a.id);
 }
 File.WriteAllText(W+"clean1201_backup.txt",backup);
 try{
 AssetDatabase.StartAssetEditing();
 try{foreach(var a in r.assets)File.Copy(W+"CleanMesh1201/model_"+a.id+".fbx",P+"Meshes/model_"+a.id+".fbx",true);}
 finally{AssetDatabase.StopAssetEditing();}
 foreach(var a in r.assets){
 string mp=P+"Meshes/model_"+a.id+".fbx",pp=P+"Prefabs/asset_"+a.id+".prefab";
 AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 var pf=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mf=pf.GetComponentInChildren<MeshFilter>(true);var mesh=mf.sharedMesh;
 if(mesh==null||AssetDatabase.GetAssetPath(mesh)!=mp){
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(mp);var src=model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 var root=PrefabUtility.LoadPrefabContents(pp);
 try{root.GetComponentInChildren<MeshFilter>(true).sharedMesh=src;PrefabUtility.SaveAsPrefabAsset(root,pp);}finally{PrefabUtility.UnloadPrefabContents(root);}
 pf=AssetDatabase.LoadAssetAtPath<GameObject>(pp);mesh=pf.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 }
 var mat=pf.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
 if(mesh==null||mat==null||mat.mainTexture==null||mat.name!="material_"+a.id||mat.mainTexture.name!="texture_"+a.id)throw new Exception("Mesh/material link "+a.id);
 var b=a.bounds_cm;var mn=new Vector3(-b[3],b[1],b[2])/100;var mx=new Vector3(-b[0],b[4],b[5])/100;
 var tol=Mathf.Max(.002f,(mx-mn).magnitude*.001f);
 if((mesh.bounds.min-mn).magnitude>tol||(mesh.bounds.max-mx).magnitude>tol)throw new Exception("Bounds mismatch "+a.id+" expected "+mn+" "+mx+" got "+mesh.bounds);
 int tris=mesh.triangles.Length/3;
 if(tris>a.triangles||tris<=0)throw new Exception("Triangle mismatch "+a.id+" "+tris+"/"+a.triangles);
 if(mesh.uv.Length==0)throw new Exception("UV missing "+a.id);
 log.Add("OK "+a.id+" old="+oldTris[a.id]+" new="+tris+" maya="+a.triangles+" delta="+(a.triangles-tris));
 File.WriteAllLines(W+"clean1201_import_progress.txt",log);
 }
 for(int i=0;i<transforms.Length;i++){var t=transforms[i];if(t==null||t.localPosition!=positions[i]||t.localRotation!=rotations[i]||t.localScale!=scales[i])throw new Exception("Scene transform changed");}
 foreach(var kv in mats)if(Hash(kv.Key)!=kv.Value)throw new Exception("Material/texture modified "+kv.Key);
 AssetDatabase.SaveAssets();
 log.Add("SUCCESS assets="+r.assets.Length+" transforms="+transforms.Length+" unchanged texture/material files="+mats.Count+" backup="+backup);
 }catch{
 foreach(var kv in files)File.Copy(kv.Value,kv.Key,true);
 AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);log.Add("ROLLED BACK "+backup);throw;
 }
 }
}
