using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushTextureOptimize1201 {
 const string W=@"D:\techrush\ArtPipeline\";
 const string Folder="Assets/TechRush_Art/Textures";
 static TechRushTextureOptimize1201(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"texture1201.request"))return;
 File.Delete(W+"texture1201.request");
 var log=new List<string>();
 try{Run(log);}catch(Exception e){log.Add("FATAL "+e);}
 File.WriteAllLines(W+"texture1201_report.txt",log);
 }
 static void Run(List<string> log){
 var sizes=new Dictionary<string,int>();
 Action<int,IEnumerable<int>> add=(size,ids)=>{foreach(var id in ids)sizes.Add(id.ToString(),size);};
 add(512,Enumerable.Range(1,12).Concat(new[]{46,49,52,69,70}));
 add(256,Enumerable.Range(15,11).Concat(Enumerable.Range(26,9)).Concat(new[]{39,41,42,48,50,51,53,54}));
 add(128,new[]{47});
 add(2048,new[]{57,58,59,60,61,62,63,64,65});
 add(1024,new[]{71,72,73,74});
 var paths=AssetDatabase.FindAssets("t:Texture2D",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p).StartsWith("texture_")).Distinct().OrderBy(p=>p).ToArray();
 if(paths.Length==0)throw new Exception("No textures found");
 var backup=Path.Combine(W,"Texture1201Backup_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
 Directory.CreateDirectory(backup);
 foreach(var path in paths)File.Copy(path+".meta",Path.Combine(backup,Path.GetFileName(path)+".meta"));
 File.WriteAllText(W+"texture1201_backup.txt",backup);
 log.Add("BACKUP "+backup+" textures="+paths.Length+" target="+EditorUserBuildSettings.activeBuildTarget);
 foreach(var path in paths){
 string id=Path.GetFileNameWithoutExtension(path).Substring(8);
 try{
 var t=(TextureImporter)AssetImporter.GetAtPath(path);
 var old=t.GetDefaultPlatformTextureSettings();
 int target=sizes.TryGetValue(id,out int req)?req:old.maxTextureSize;
 var n=t.GetDefaultPlatformTextureSettings();
 n.maxTextureSize=target;
 n.crunchedCompression=true;
 // Crunch requires a compressed texture; keep the existing quality.
 if(n.textureCompression==TextureImporterCompression.Uncompressed)n.textureCompression=TextureImporterCompression.Compressed;
 bool changed=old.maxTextureSize!=n.maxTextureSize||old.crunchedCompression!=n.crunchedCompression||old.textureCompression!=n.textureCompression;
 if(changed){t.SetPlatformTextureSettings(n);t.SaveAndReimport();}
 t=(TextureImporter)AssetImporter.GetAtPath(path);var a=t.GetDefaultPlatformTextureSettings();var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 if(a.maxTextureSize!=target||!a.crunchedCompression||tex==null)throw new Exception("Importer verification failed");
 var overrides=new List<string>();
 foreach(var platform in new[]{"Standalone","Android","iPhone","WebGL"}){
 var ps=t.GetPlatformTextureSettings(platform);if(ps.overridden)overrides.Add(platform+":"+ps.maxTextureSize+":"+ps.crunchedCompression);
 }
 log.Add("OK "+id+" old="+old.maxTextureSize+" max="+a.maxTextureSize+" oldCrunch="+old.crunchedCompression+" crunch="+a.crunchedCompression+" changed="+changed+" assigned="+sizes.ContainsKey(id)+" actual="+tex.width+"x"+tex.height+" format="+tex.format+" overrides="+string.Join(",",overrides));
 }catch(Exception e){log.Add("ERROR "+id+" "+e);}
 File.WriteAllLines(W+"texture1201_progress.txt",log);
 }
 AssetDatabase.SaveAssets();
 log.Add("TOTAL "+paths.Length+" OK "+log.Count(x=>x.StartsWith("OK "))+" ERROR "+log.Count(x=>x.StartsWith("ERROR ")));
 }
}
