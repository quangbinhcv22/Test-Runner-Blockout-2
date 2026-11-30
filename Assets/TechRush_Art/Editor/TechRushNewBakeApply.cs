using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad] public static class TechRushNewBakeApply {
 const string W=@"D:\techrush\ArtPipeline\";
 [System.Serializable] class Result {public string stage,error;public Item[] results;}
 [System.Serializable] class Item {public string id;public float[] size_m;}
 static TechRushNewBakeApply(){EditorApplication.update+=Run;}
 static void Run(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(W+"new_bake_apply.request")||!File.Exists(W+"new_bake_result.json"))return;
 File.Delete(W+"new_bake_apply.request");
 var log=new List<string>();
 try{
 var report=JsonUtility.FromJson<Result>(File.ReadAllText(W+"new_bake_result.json"));
 if(!string.IsNullOrEmpty(report.error)||report.results==null)throw new System.Exception(report.error);
 var cap=JsonUtility.FromJson<TechRushNewAudit.Report>(File.ReadAllText(W+"new_audit.json"));
 var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(sc.path!=cap.scene)throw new System.Exception("Scene changed");
 var all=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var targets=cap.entries.Select(e=>all.Single(t=>t.name==e.name&&t.localPosition==e.pos&&t.localScale==e.scale&&Quaternion.Angle(t.localRotation,Quaternion.Euler(e.rot))<0.01f)).ToArray();
 for(int j=0;j<cap.entries.Length;j++){
 var e=cap.entries[j];var t=targets[j];if(e.id=="72"){SceneVisibilityManager.instance.EnablePicking(t.gameObject,true);log.Add("Picking disabled after fix: "+SceneVisibilityManager.instance.IsPickingDisabled(t.gameObject));}
 var mp="Assets/TechRush_Art/Meshes/model_"+e.id+".fbx";var pp="Assets/TechRush_Art/Prefabs/asset_"+e.id+".prefab";
 File.Copy(mp,Path.Combine(report.stage,"original_"+e.id+".fbx"));File.Copy(pp,Path.Combine(report.stage,"original_"+e.id+".prefab"));
 }
 File.Copy(sc.path,Path.Combine(report.stage,"Test_before.unity"));
 for(int j=0;j<cap.entries.Length;j++){
 var e=cap.entries[j];var t=targets[j];var mp="Assets/TechRush_Art/Meshes/model_"+e.id+".fbx";var pp="Assets/TechRush_Art/Prefabs/asset_"+e.id+".prefab";
 var old=t.GetComponent<MeshFilter>().sharedMesh;var oldVerts=old.vertices;var expected=oldVerts.Select(v=>Quaternion.Euler(e.rot)*Vector3.Scale(v,e.scale)).ToArray();var tris=old.triangles.Length;
 File.Copy(Path.Combine(report.stage,"model_"+e.id+".fbx"),mp,true);
 AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 var mesh=AssetDatabase.LoadAssetAtPath<GameObject>(mp).GetComponentInChildren<MeshFilter>().sharedMesh;
 if(mesh==null||mesh.triangles.Length!=tris)throw new System.Exception("Triangles changed "+e.id);
 var eb=new Bounds(expected[0],Vector3.zero);foreach(var v in expected)eb.Encapsulate(v);
 if((mesh.bounds.size-eb.size).magnitude>0.025f|| (mesh.bounds.center-eb.center).magnitude>0.025f)throw new System.Exception("Bounds mismatch "+e.id+" "+mesh.bounds+" expected "+eb);
 var root=PrefabUtility.LoadPrefabContents(pp);
 try{root.GetComponent<MeshFilter>().sharedMesh=mesh;PrefabUtility.SaveAsPrefabAsset(root,pp);}finally{PrefabUtility.UnloadPrefabContents(root);}
 Undo.RecordObject(t,"Normalize new assets");t.localScale=Vector3.one;t.localRotation=Quaternion.identity;PrefabUtility.RecordPrefabInstancePropertyModifications(t);
 if(t.localPosition!=e.pos||t.GetComponent<MeshFilter>().sharedMesh!=mesh)throw new System.Exception("Instance link or position "+e.id);
 log.Add("OK "+e.id+" pos="+t.localPosition.ToString("F4")+" scale="+t.localScale+" rotation="+t.localEulerAngles+" bounds="+mesh.bounds.size.ToString("F4"));
 }
 EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);AssetDatabase.SaveAssets();SceneView.RepaintAll();log.Add("SUCCESS");
 }catch(System.Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"new_bake_unity_report.txt",log);
 }
}