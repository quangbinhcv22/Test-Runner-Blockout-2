using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushSignSync {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 static int[] edit={23,26,29,31,32,33,34}, retire={35,36,37,38,56};
 [Serializable] class Entry {public int id,triangles;public float[] bounds_cm;}
 [Serializable] class Report {public string status;public Entry[] assets;}
 static TechRushSignSync(){EditorApplication.update+=Check;}
 static string MP(int i)=>P+"Meshes/model_"+i+".fbx";
 static string TP(int i)=>P+"Textures/texture_"+i+".png";
 static string MA(int i)=>P+"Materials/material_"+i+".mat";
 static string PP(int i)=>P+"Prefabs/asset_"+i+".prefab";
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"signsync.request"))return;
 File.Delete(W+"signsync.request");var log=new List<string>();
 try{Run(log);}catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"signsync_report.txt",log);
 }
 static void Run(List<string> log){
 var qa=JsonUtility.FromJson<Report>(File.ReadAllText(W+"SignsStage/maya_qa.json"));
 if(qa.status!="ok"||qa.assets.Length!=7)throw new Exception("Invalid Maya stage");
 var retired=new HashSet<string>(retire.SelectMany(i=>new[]{MP(i),TP(i),MA(i),PP(i)}));
 var active=SceneManager.GetActiveScene();
 if(active.name!="Test")throw new Exception("Active scene is not Test");
 var roots=active.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var remove=roots.Where(t=>retire.Any(i=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==PP(i))&&PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject).Select(t=>t.gameObject).ToArray();
 // Any references in other saved assets are blockers, not silently deleted.
 foreach(var a in AssetDatabase.GetAllAssetPaths().Where(a=>a.StartsWith("Assets/")&&!retired.Contains(a)&&a!=active.path&&(a.EndsWith(".unity")||a.EndsWith(".prefab")||a.EndsWith(".asset")||a.EndsWith(".mat")||a.EndsWith(".controller")))){
 var deps=AssetDatabase.GetDependencies(a,false).Where(retired.Contains).ToArray();
 if(deps.Length>0)throw new Exception("External references "+a+" "+string.Join(",",deps));
 }
 var removeSet=new HashSet<Transform>(remove.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)));
 var kept=roots.Where(t=>!removeSet.Contains(t)).ToArray();var matrices=kept.Select(t=>t.localToWorldMatrix).ToArray();
 foreach(var t in kept){
 var mf=t.GetComponent<MeshFilter>();if(mf&&mf.sharedMesh&&retired.Contains(AssetDatabase.GetAssetPath(mf.sharedMesh)))throw new Exception("Retired loose mesh "+t.name);
 var r=t.GetComponent<Renderer>();if(r&&r.sharedMaterials.Any(m=>m&&retired.Contains(AssetDatabase.GetAssetPath(m))))throw new Exception("Retired loose material "+t.name);
 }
 string backup=W+"SignsUnityBackup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");Directory.CreateDirectory(backup);
 var copies=new Dictionary<string,string>();
 foreach(var f in edit.SelectMany(i=>new[]{MP(i),TP(i),MA(i),PP(i)}).Concat(retired).Distinct().SelectMany(f=>new[]{f,f+".meta"})){
 string b=Path.Combine(backup,Path.GetFileName(f));File.Copy(f,b);copies[f]=b;
 }
 // Save user's current scene before removing the obsolete instances, then back it up.
 if(active.isDirty&&!EditorSceneManager.SaveScene(active))throw new Exception("Could not save current Test scene");
 File.Copy(active.path,Path.Combine(backup,"Test.unity"));
 File.WriteAllText(W+"signsync_backup.txt",backup);
 int undo=Undo.GetCurrentGroup();Undo.IncrementCurrentGroup();undo=Undo.GetCurrentGroup();
 try{
 foreach(var a in qa.assets){
 int i=a.id;var old=AssetDatabase.LoadAssetAtPath<GameObject>(PP(i));var oldMesh=old.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 var oldBounds=oldMesh.bounds;var ti=(TextureImporter)AssetImporter.GetAtPath(TP(i));var oldSettings=ti.GetDefaultPlatformTextureSettings();
 File.Copy(W+"SignsStage/model_"+i+".fbx",MP(i),true);AssetDatabase.ImportAsset(MP(i),ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 if(i!=23){File.Copy(W+"SignsStage/texture_"+i+".png",TP(i),true);AssetDatabase.ImportAsset(TP(i),ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);}
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(MP(i));var mesh=model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 if(!mesh||mesh.triangles.Length/3!=a.triangles||mesh.uv.Length==0)throw new Exception("Mesh verification "+i);
 var b=a.bounds_cm;var mn=new Vector3(-b[3],b[1],b[2])/100;var mx=new Vector3(-b[0],b[4],b[5])/100;
 if((mesh.bounds.min-mn).magnitude>.002f||(mesh.bounds.max-mx).magnitude>.002f)throw new Exception("Bounds mismatch "+i+" "+mesh.bounds);
 var pf=AssetDatabase.LoadAssetAtPath<GameObject>(PP(i));var mf=pf.GetComponentInChildren<MeshFilter>(true);
 if(mf.sharedMesh!=mesh){
 var root=PrefabUtility.LoadPrefabContents(PP(i));try{root.GetComponentInChildren<MeshFilter>(true).sharedMesh=mesh;if(!PrefabUtility.SaveAsPrefabAsset(root,PP(i)))throw new Exception("Prefab save "+i);}finally{PrefabUtility.UnloadPrefabContents(root);}
 }
 pf=AssetDatabase.LoadAssetAtPath<GameObject>(PP(i));var mat=pf.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
 var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(TP(i));var newSettings=((TextureImporter)AssetImporter.GetAtPath(TP(i))).GetDefaultPlatformTextureSettings();
 if(pf.GetComponentInChildren<MeshFilter>(true).sharedMesh!=mesh||!mat||mat.mainTexture!=tx||mat.shader.name!="Unlit/Texture"||oldSettings.maxTextureSize!=newSettings.maxTextureSize||oldSettings.crunchedCompression!=newSettings.crunchedCompression)throw new Exception("Link or importer verification "+i);
 foreach(var t in kept.Where(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==PP(i))){
 var sm=t.GetComponent<MeshFilter>();if(sm&&sm.sharedMesh!=mesh)throw new Exception("Instance mesh mismatch "+t.name);
 }
 log.Add("OK "+i+" triangles="+a.triangles+" oldBounds="+oldBounds+" newBounds="+mesh.bounds+" maxSize="+newSettings.maxTextureSize+" crunch="+newSettings.crunchedCompression);
 }
 // Remove obsolete prefab instances from Test only; verify all remaining transforms.
 foreach(var g in remove){log.Add("REMOVE_INSTANCE "+g.name+" "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g));Undo.DestroyObjectImmediate(g);}
 for(int j=0;j<kept.Length;j++)if(kept[j]==null||kept[j].localToWorldMatrix!=matrices[j])throw new Exception("Existing transform changed");
 EditorSceneManager.MarkSceneDirty(active);if(!EditorSceneManager.SaveScene(active))throw new Exception("Scene save failed");
 var remaining=AssetDatabase.GetDependencies(active.path,false).Where(retired.Contains).ToArray();
 if(remaining.Length>0)throw new Exception("Remaining scene refs "+string.Join(",",remaining));
 foreach(var i in retire)foreach(var path in new[]{PP(i),MA(i),MP(i),TP(i)})if(!AssetDatabase.DeleteAsset(path))throw new Exception("Delete failed "+path);
 AssetDatabase.SaveAssets();log.Add("SUCCESS updated=7 retired=5 removedInstances="+remove.Length+" preservedTransforms="+kept.Length+" backup="+backup);
 }catch{
 Undo.RevertAllDownToGroup(undo);
 foreach(var kv in copies)File.Copy(kv.Value,kv.Key,true);
 AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
 EditorSceneManager.OpenScene(active.path,OpenSceneMode.Single); // restore scene from explicit pre-deletion backup
 File.Copy(Path.Combine(backup,"Test.unity"),active.path,true);AssetDatabase.ImportAsset(active.path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);EditorSceneManager.OpenScene(active.path,OpenSceneMode.Single);
 log.Add("ROLLED BACK "+backup);throw;
 }
 }
}
