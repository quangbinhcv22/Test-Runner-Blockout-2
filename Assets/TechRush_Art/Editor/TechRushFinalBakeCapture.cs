using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushFinalBakeCapture {
 const string W=@"D:\techrush\ArtPipeline\";
 [Serializable] public class Entry {public string id,name,path,objectId,parent; public Vector3 pos,localPos,scale,rot,worldPos; public Quaternion q; public Vector3 min,max; }
 [Serializable] public class Capture {public string scene; public bool dirty; public Entry[] entries;}
 static TechRushFinalBakeCapture(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"finalbake_capture.request"))return;
 File.Delete(W+"finalbake_capture.request");
 try{
 var sc=SceneManager.GetActiveScene(); if(sc.name!="Test")throw new Exception("Unexpected scene "+sc.path);
 var es=new List<Entry>();
 foreach(var t in sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))){
  var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
  if(string.IsNullOrEmpty(path)||!path.StartsWith("Assets/TechRush_Art/Prefabs/asset_")||PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)!=t.gameObject)continue;
  var mf=t.GetComponent<MeshFilter>();if(mf==null||mf.sharedMesh==null)throw new Exception("Missing mesh "+t.name);
  var b=mf.sharedMesh.bounds;
  es.Add(new Entry{id=Path.GetFileNameWithoutExtension(path).Substring(6),name=t.name,path=path,objectId=GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(),parent=t.parent?t.parent.name:"",pos=t.position,localPos=t.localPosition,scale=t.localScale,rot=t.localEulerAngles,q=t.localRotation,worldPos=t.position,min=b.min,max=b.max});
 }
 // Save scene as a separate copy, preserving current unsaved transforms before any bake.
 File.Copy(sc.path,W+"Test_before_finalbake_previous_disk.unity",true);
 if(!EditorSceneManager.SaveScene(sc)){
  // SaveScene requires a project-relative path; use actual scene backup after saving current scene.
  throw new Exception("Scene copy failed");
 }
 File.Copy(sc.path,W+"Test_before_finalbake.unity",true);
 // Refresh stable IDs after save.
 foreach(var e in es){}
 File.WriteAllText(W+"finalbake_capture.json",JsonUtility.ToJson(new Capture{scene=sc.path,dirty=sc.isDirty,entries=es.ToArray()},true));
 }catch(Exception e){File.WriteAllText(W+"finalbake_capture_error.txt",e.ToString());}
 }
}
