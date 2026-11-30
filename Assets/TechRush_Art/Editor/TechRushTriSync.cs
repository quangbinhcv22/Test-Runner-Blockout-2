using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushTriSync {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 [Serializable] public class A {public string id;public int faces,nontri,tris;public float[] export_bounds;}
 [Serializable] public class Report {public string status;public A[] assets;}
 static TechRushTriSync(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"tri_sync.request"))return;
 File.Delete(W+"tri_sync.request");
 var log=new List<string>();
 try{
 var a=JsonUtility.FromJson<Report>(File.ReadAllText(W+"tri_export_report.json"));
 if(a.status!="ok"||a.assets.Length!=43)throw new Exception("Invalid report");
 var sc=SceneManager.GetActiveScene();
 var instances=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject&&(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)??"").StartsWith(P+"Prefabs/asset_")).ToArray();
 var before=instances.Select(t=>t.localToWorldMatrix).ToArray();
 foreach(var x in a.assets){
  string mp=P+"Meshes/model_"+x.id+".fbx",pp=P+"Prefabs/asset_"+x.id+".prefab";
  AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
  var p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mf=p.GetComponent<MeshFilter>();var m=mf.sharedMesh;
  if(m==null||AssetDatabase.GetAssetPath(m)!=mp){
   var mesh=AssetDatabase.LoadAssetAtPath<GameObject>(mp).GetComponentInChildren<MeshFilter>().sharedMesh;
   var root=PrefabUtility.LoadPrefabContents(pp);
   try{root.GetComponent<MeshFilter>().sharedMesh=mesh;PrefabUtility.SaveAsPrefabAsset(root,pp);}finally{PrefabUtility.UnloadPrefabContents(root);}
   p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);m=p.GetComponent<MeshFilter>().sharedMesh;
  }
  var b=m.bounds;var e=x.export_bounds;var mat=p.GetComponent<MeshRenderer>().sharedMaterial;
  var exp=new Vector3((e[3]-e[0])/100,(e[4]-e[1])/100,(e[5]-e[2])/100);
  var tol=Mathf.Max(.0002f,exp.magnitude*.00001f);
  if((b.size-exp).magnitude>tol||Mathf.Abs(b.min.y)>tol||Mathf.Abs(b.center.x)>tol||Mathf.Abs(b.center.z)>tol||mat==null||mat.shader.name!="Unlit/Texture"||mat.mainTexture==null)throw new Exception("Bounds or material mismatch "+x.id);
  var tris=m.triangles.Length/3;
  log.Add("OK "+x.id+" MayaFaces="+x.faces+" UnityTriangles="+tris+" delta="+(tris-x.faces)+" vertices="+m.vertexCount+" bounds="+b.size.ToString("F5")+" shader="+mat.shader.name);
 }
 for(int i=0;i<instances.Length;i++)if(instances[i].localToWorldMatrix!=before[i])throw new Exception("Instance transform changed "+instances[i].name);
 AssetDatabase.SaveAssets();
 log.Add("SUCCESS assets="+a.assets.Length+" instances unchanged="+instances.Length+" scene="+sc.path+" dirty="+sc.isDirty);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"tri_sync_report.txt",log);
 }
}
