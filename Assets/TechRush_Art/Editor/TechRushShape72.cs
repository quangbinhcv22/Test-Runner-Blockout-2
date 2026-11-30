using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushShape72 {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 static TechRushShape72(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"shape72.request"))return;
 File.Delete(W+"shape72.request");
 var log=new List<string>();
 try{
 var sc=SceneManager.GetActiveScene();
 string mp=P+"Meshes/model_72.fbx",pp=P+"Prefabs/asset_72.prefab";
 var ts=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)==t.gameObject&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==pp).ToArray();
 var pos=ts.Select(t=>t.localPosition).ToArray();var rot=ts.Select(t=>t.localRotation).ToArray();var scales=ts.Select(t=>t.localScale).ToArray();
 string dest=Path.GetFullPath(mp);
 string backup=Path.Combine(W,"Shape72Backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
 Directory.CreateDirectory(backup);File.Copy(dest,Path.Combine(backup,"model_72.fbx"));File.Copy(dest+".meta",Path.Combine(backup,"model_72.fbx.meta"));File.Copy(pp,Path.Combine(backup,"asset_72.prefab"));
 File.Copy(W+"model_72_shape_updated.fbx",dest,true);
 AssetDatabase.ImportAsset(mp,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 var p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);
 var mf=p.GetComponent<MeshFilter>();
 var m=mf.sharedMesh;
 if(m==null||AssetDatabase.GetAssetPath(m)!=mp)throw new Exception("Prefab mesh not linked");
 var mat=p.GetComponent<MeshRenderer>().sharedMaterial;
 if(mat==null||mat.mainTexture==null||mat.shader.name!="Unlit/Texture"||mat.name!="material_72"||mat.mainTexture.name!="texture_72")throw new Exception("Material mismatch");
 for(int i=0;i<ts.Length;i++){
 var t=ts[i];
 if(t.localPosition!=pos[i]||t.localRotation!=rot[i]||t.localScale!=scales[i])throw new Exception("Transform changed "+t.name);
 var mesh=t.GetComponent<MeshFilter>().sharedMesh;
 if(mesh!=m)throw new Exception("Instance mesh mismatch "+t.name);
 log.Add("INSTANCE "+t.name+" pos="+t.position.ToString("F6")+" rot="+t.localEulerAngles.ToString("F6")+" scale="+t.localScale.ToString("F6"));
 }
 log.Add("OK mesh="+m.name+" bounds="+m.bounds+" material="+mat.name+" texture="+mat.mainTexture.name+" instances="+ts.Length+" sceneDirty="+sc.isDirty+" backup="+backup);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"shape72_report.txt",log);
 }
}
