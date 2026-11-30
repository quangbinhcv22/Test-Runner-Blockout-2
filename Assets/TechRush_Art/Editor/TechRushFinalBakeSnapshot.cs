using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushFinalBakeSnapshot{
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 static TechRushFinalBakeSnapshot(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"finalbake_snapshot.request"))return;
 File.Delete(W+"finalbake_snapshot.request");
 var log=new List<string>();
 try{
 Directory.CreateDirectory(W+"FinalBakeSnapshot");
 foreach(var path in Directory.GetFiles(P+"Prefabs","asset_*.prefab")){
 var pp=path.Replace('\\','/');var id=Path.GetFileNameWithoutExtension(pp).Substring(6);
 var p=AssetDatabase.LoadAssetAtPath<GameObject>(pp);var mf=p.GetComponent<MeshFilter>();var m=mf.sharedMesh;var mat=p.GetComponent<MeshRenderer>().sharedMaterial;
 if(m==null||mat==null||mat.mainTexture==null)throw new Exception("Missing mesh/material "+id);
 var vs=m.vertices;
 using(var f=new BinaryWriter(File.Create(W+"FinalBakeSnapshot/"+id+".bin"))){f.Write(vs.Length);f.Write(m.triangles.Length/3);foreach(var v in vs){f.Write(v.x);f.Write(v.y);f.Write(v.z);}}
 log.Add("OK "+id+" tris="+m.triangles.Length/3+" size="+m.bounds.size.ToString("F6")+" mat="+mat.name+" tex="+mat.mainTexture.name);
 }
 log.Add("SUCCESS "+log.Count);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"finalbake_snapshot_report.txt",log);
 }
}
