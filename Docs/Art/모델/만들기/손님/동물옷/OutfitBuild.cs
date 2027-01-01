// 고른 옷의 Unity 설정(재질, 프리팹)을 만들고 확인 그림을 찍은 코드. 게임에는 들어가지 않는다. 지금 다람쥐와 두더지의 프리팹에서 표정과 앉는 자리 값을 그대로 가져온다
// 임시 프로젝트에 Characters/Guests, ToonCharacter 셰이더, Assets/Settings, GuestFigure.cs를 .meta와 함께 복사하고, 새 FBX와 색 그림을 Guests에 넣은 뒤
// Unity.exe -batchmode -quit -projectPath 임시프로젝트 -executeMethod OutfitBuild.Run
using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class OutfitBuild {
  const string D="Assets/_Project/Art/Characters/Guests/";
  static readonly (string kind,string look)[] New={("Squirrel","Apron"),("Squirrel","Knit"),("Mole","Miner"),("Mole","Coat")};
  static void Log(string s)=>Debug.Log("CHK "+s);
  static T Load<T>(string f) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(D+f);
  static Material Mat(string n)=>Load<Material>($"Materials/M_Guest_{n}.mat");
  static Material Body(string kind,string file,string tex){ var m=new Material(Mat(kind+"_Body_1")); m.SetTexture("_BaseMap",Load<Texture2D>($"T_Guest_{tex}.png")); AssetDatabase.CreateAsset(m,$"{D}Materials/M_Guest_{file}.mat"); return m; }
  static SerializedProperty P(SerializedObject o,string n)=>o.FindProperty(n);
  public static void Run(){ PlayerSettings.colorSpace=ColorSpace.Linear;
    foreach(var k in new[]{"Squirrel","Mole"}){     // 색만 바꾼 옷: 지금 모델의 clothes 셋
      var all=new[]{Mat(k+"_Body_1"),Body(k,k+"_Body_2",k+"_Color_2"),Body(k,k+"_Body_3",k+"_Color_3")}; var root=PrefabUtility.LoadPrefabContents($"{D}Guest_{k}.prefab"); var so=new SerializedObject(root.GetComponent<GuestFigure>()); var c=P(so,"clothes"); c.arraySize=3; for(int i=0;i<3;i++) c.GetArrayElementAtIndex(i).objectReferenceValue=all[i]; so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(root,$"{D}Guest_{k}.prefab"); PrefabUtility.UnloadPrefabContents(root); }
    foreach(var (k,l) in New){                      // 모양까지 바꾼 옷: 새 모델과 프리팹. 얼굴 재질은 지금 것을 함께 쓴다
      var w=k+"_"+l; var body=Body(k,w+"_Body_1",w+"_Color_1"); var im=(ModelImporter)AssetImporter.GetAtPath($"{D}Char_Guest_{w}.fbx"); im.animationType=ModelImporterAnimationType.Generic; im.importAnimation=im.importCameras=im.importLights=false;
      im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Body"),body); im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Face"),Mat(k+"_Face")); im.SaveAndReimport();
      var go=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"Char_Guest_{w}.fbx")); go.name="Guest_"+w; var old=Load<GameObject>($"Guest_{k}.prefab"); go.transform.localScale=old.transform.localScale;
      if(!go.TryGetComponent(out Animator an)) an=go.AddComponent<Animator>(); an.runtimeAnimatorController=Load<RuntimeAnimatorController>("AC_Guest.controller"); an.applyRootMotion=false;
      var f=go.AddComponent<GuestFigure>(); var so=new SerializedObject(f); var from=new SerializedObject(old.GetComponent<GuestFigure>()); foreach(var n in new[]{"normal","happy","angry","eat","sitFrom","strideSpeed","maxStride"}) so.CopyFromSerializedProperty(P(from,n));
      P(so,"moves").objectReferenceValue=an; P(so,"body").objectReferenceValue=go.GetComponentInChildren<SkinnedMeshRenderer>(); so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(go,$"{D}Guest_{w}.prefab"); Object.DestroyImmediate(go); }
    AssetDatabase.SaveAssets(); Check(); }
  static void Check(){
    var clips=AssetDatabase.LoadAllAssetsAtPath(D+"Char_Guest_Farmer.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
    foreach(var w in new[]{"Squirrel","Mole"}.Concat(New.Select(n=>n.kind+"_"+n.look))){ var p=Load<GameObject>($"Guest_{w}.prefab"); var g=p.GetComponent<GuestFigure>(); var r=p.GetComponentInChildren<SkinnedMeshRenderer>(); int miss=0,all=0; foreach(var c in clips.Values) foreach(var b in AnimationUtility.GetCurveBindings(c)){ all++; if(AnimationUtility.GetAnimatedObject(p,b)==null) miss++; }
      AssetDatabase.TryGetGUIDAndLocalFileIdentifier(g,out var guid,out long id); var so=new SerializedObject(g); var nul=new[]{"moves","body","normal","happy","angry","eat"}.Where(n=>P(so,n).objectReferenceValue==null);
      Log($"{w} fileID {id} guid {guid} 삼각형 {r.sharedMesh.triangles.Length/3} 크기 {r.bounds.size} 배율 {p.transform.localScale} 재질 {string.Join(",",r.sharedMaterials.Select(m=>m.name+":"+m.mainTexture?.name))} 옷 {P(so,"clothes").arraySize} 빈칸 [{string.Join(",",nul)}] 곡선 {all} 못찾음 {miss} sitFrom {g.SitFrom}"); }
    Shot(clips); }
  static void Shot(Dictionary<string,AnimationClip> clips){
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); var l=new GameObject("L").AddComponent<Light>(); l.type=LightType.Directional; l.transform.rotation=Quaternion.Euler(50,-30,0); RenderSettings.sun=l;
    var g=GameObject.CreatePrimitive(PrimitiveType.Plane); g.transform.localScale=Vector3.one*5; g.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.8f,.65f,.45f)}; var made=new List<GameObject>();
    void Put(string w,int wear,float x,float z,string clip,float t,GuestFigure.Mood mood=GuestFigure.Mood.Normal,float turn=165){ var o=Object.Instantiate(Load<GameObject>($"Guest_{w}.prefab")); made.Add(o); clips[clip].SampleAnimation(o,clips[clip].length*t); o.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,turn,0)); var f=o.GetComponent<GuestFigure>(); f.Wear(wear); f.Show(mood); }
    var cam=new GameObject("C").AddComponent<Camera>(); cam.fieldOfView=35; cam.clearFlags=CameraClearFlags.SolidColor;
    void Snap(string name,Vector3 at,float pitch,float far){ cam.transform.rotation=Quaternion.Euler(pitch,0,0); cam.transform.position=at-cam.transform.forward*far; var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4}; cam.targetTexture=rt; for(int k=0;k<3;k++) cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1920,1080,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes(name+".png",t.EncodeToPNG()); foreach(var o in made) Object.DestroyImmediate(o); made.Clear(); Log("shot "+name); }
    string[] ks={"Squirrel","Mole"}; for(int j=0;j<2;j++) for(int i=0;i<5;i++){ var k=ks[j]; Put(i<3?k:k+"_"+New[j*2+i-3].look,i,(i-2)*1.45f,1.3f-j*2.2f,"Idle",0); }
    Snap("옷",new Vector3(0,.7f,.2f),58,10);
    var acts=new[]{"SitDown","SitIdle","SitEat","StandUp","Walk","Angry"}; foreach(var (k,lk) in New){ for(int a=0;a<6;a++) for(int i=0;i<6;i++) Put(k+"_"+lk,0,(i-2.5f)*1.6f+(a%2)*4.8f*0,(2.5f-a)*2.0f,acts[a],i/6f,a==2?GuestFigure.Mood.Eat:a==5?GuestFigure.Mood.Angry:GuestFigure.Mood.Normal,140); Snap("동작_"+k+"_"+lk,new Vector3(0,.7f,0),50,19); }
  }
}
