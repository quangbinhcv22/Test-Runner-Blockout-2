using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad] public static class TechRushNewAudit {
 const string W=@"D:\techrush\ArtPipeline\";
 static int[] ids={64,65,69,70,71,72,73,74};
 static TechRushNewAudit(){EditorApplication.update+=Run;}
 [System.Serializable] public class Entry {public string id,name,parent;public Vector3 pos,scale,rot,size;public bool picking,hidden,renderer;public int layer; }
 [System.Serializable] public class Report {public string scene;public Entry[] entries;}
 static void Run(){
 if(!File.Exists(W+"new_audit.request")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
 File.Delete(W+"new_audit.request");
 var sc=SceneManager.GetActiveScene();var list=new List<Entry>();
 foreach(var t in sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))){
 var p=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
 if(!ids.Any(i=>p=="Assets/TechRush_Art/Prefabs/asset_"+i+".prefab")||PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)!=t.gameObject)continue;
 var m=t.GetComponent<MeshFilter>(); var r=t.GetComponent<Renderer>();
 list.Add(new Entry{id=Path.GetFileNameWithoutExtension(p).Substring(6),name=t.name,parent=t.parent?t.parent.name:"",pos=t.localPosition,scale=t.localScale,rot=t.localEulerAngles,size=m&&m.sharedMesh?m.sharedMesh.bounds.size:Vector3.zero,picking=SceneVisibilityManager.instance.IsPickingDisabled(t.gameObject),hidden=SceneVisibilityManager.instance.IsHidden(t.gameObject),renderer=r&&r.enabled,layer=t.gameObject.layer});
 }
 File.WriteAllText(W+"new_audit.json",JsonUtility.ToJson(new Report{scene=sc.path,entries=list.ToArray()},true));
 }
}