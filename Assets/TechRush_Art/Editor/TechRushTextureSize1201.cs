using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushTextureSize1201 {
 const string W=@"D:\techrush\ArtPipeline\";
 static TechRushTextureSize1201(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(W+"texsize1201.request"))return;
 File.Delete(W+"texsize1201.request");
 var log=new List<string>();
 try{
 var util=typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil");
 var methods=util.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
 log.Add(string.Join("\n",methods.Where(x=>x.Name.Contains("MemorySize")).Select(x=>x.ToString())));
 var storage=methods.FirstOrDefault(x=>x.Name=="GetStorageMemorySizeLong"&&x.GetParameters().Length==1)??methods.FirstOrDefault(x=>x.Name=="GetStorageMemorySize"&&x.GetParameters().Length==1);
 var runtime=methods.FirstOrDefault(x=>x.Name=="GetRuntimeMemorySizeLong"&&x.GetParameters().Length==1)??methods.FirstOrDefault(x=>x.Name=="GetRuntimeMemorySize"&&x.GetParameters().Length==1);
 long ss=0,rr=0,src=0;int count=0;
 foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/TechRush_Art/Textures"}).Select(AssetDatabase.GUIDToAssetPath).Distinct()){
 var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 if(t==null)continue;
 long a=Convert.ToInt64(storage.Invoke(null,new object[]{t}));
 long b=Convert.ToInt64(runtime.Invoke(null,new object[]{t}));
 long c=new FileInfo(path).Length;
 ss+=a;rr+=b;src+=c;count++;
 log.Add(path+" storage="+a+" runtime="+b+" source="+c+" "+t.width+"x"+t.height+" "+t.format+" mip="+t.mipmapCount);
 }
 log.Add("TOTAL count="+count+" storage="+ss+" runtime="+rr+" source="+src+" target="+EditorUserBuildSettings.activeBuildTarget);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"texsize1201_report.txt",log);
 }
}
