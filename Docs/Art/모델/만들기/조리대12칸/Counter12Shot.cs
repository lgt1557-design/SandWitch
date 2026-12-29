// 12칸 조리대가 Unity에서 어떻게 보이고 통이 뒤집힐 때 걸리는지 찍는 코드. 게임에는 들어가지 않는다. 임시 프로젝트의 Assets/Editor에 넣고 -executeMethod Counter12Shot.Run
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Collections.Generic;
public static class Counter12Shot {
  const string P="Assets/_Project/Art/Props/"; const string Keys="QWERASDFZXCV";
  static T L<T>(string p) where T:Object => AssetDatabase.LoadAssetAtPath<T>(P+p);
  public static void Run(){
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var l=new GameObject("Sun").AddComponent<Light>(); l.type=LightType.Directional; l.shadows=LightShadows.None; l.transform.rotation=Quaternion.Euler(65,20,0);
    var cam=new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.79f,.6f,.37f); cam.fieldOfView=37.6f; cam.aspect=4f/9f;
    var root=(GameObject)Object.Instantiate(L<Object>("Counter_Vegetable/Prop_Counter_Vegetable.fbx")); var bins=new List<Transform>(); int k=0; var parts=root.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name);
    var body=parts["Body"]; var mesh=AssetDatabase.LoadAllAssetsAtPath(P+"Counter_12/Prop_Counter12.fbx").OfType<Mesh>().Single(); var mat=L<Material>("Counter_12/M_Counter12.mat");
    Debug.Log($"CHK 모형 {mesh.name} {mesh.bounds.min:F3} {mesh.bounds.max:F3} 면 {mesh.triangles.Length/3} 재질 {mat.shader.name} {mat.mainTexture.name}{mat.mainTexture.width} Body {body.localPosition:F3} {body.localEulerAngles} {body.localScale}");
    foreach(var t in parts.Values.OrderBy(t=>t.name)) if(t.name.StartsWith("Bin_")){ string key=t.name.Split('_').Last(); parts.TryGetValue("Lid_veg_"+key,out var lid); parts.TryGetValue("Food_veg_"+key,out var food); bool on=key.Length==1&&Keys.Contains(key);
      t.GetComponent<MeshFilter>().sharedMesh=L<Mesh>($"Counter_Ink/Counter_Ink_Bin{k%3}.asset"); t.GetComponent<MeshRenderer>().sharedMaterial=L<Material>("Counter_Ink/M_CounterInk_Tray.mat");
      if(lid){ lid.GetComponent<MeshFilter>().sharedMesh=L<Mesh>($"Counter_Ink/Counter_Ink_Lid{k%3}.asset"); lid.GetComponent<MeshRenderer>().sharedMaterial=L<Material>("Counter_Ink/M_CounterInk_Lid.mat"); lid.SetParent(t,true); } if(food) food.SetParent(t,true); k++;
      if(on){ bins.Add(t); if(key=="Q"||key=="V") Debug.Log($"CHK 통 {key} {t.localPosition:F4}"); } else t.gameObject.SetActive(false); }
    var rest=bins.ToDictionary(b=>b,b=>b.localRotation); var off=root.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Bin_")&&!bins.Contains(t)).ToList();
    var rt=new RenderTexture(480,1080,32){antiAliasing=4}; var outp=new Texture2D(480*6,1080,TextureFormat.RGB24,false); cam.targetTexture=rt;
    void Snap(int i,float a){ foreach(var b in bins) b.localRotation=Quaternion.AngleAxis(a,Vector3.right)*rest[b]; cam.Render(); cam.Render(); RenderTexture.active=rt; outp.ReadPixels(new Rect(0,0,480,1080),480*i,0); }
    float[] turn={0,45,85,-85,-45,12};
    // 지금: Lunch 씬의 기울기와 카메라
    var bf=body.GetComponent<MeshFilter>(); var br=body.GetComponent<MeshRenderer>(); bf.sharedMesh=L<Mesh>("Counter_Ink/Counter_Ink_Body.asset"); br.sharedMaterials=new[]{L<Material>("Counter_Ink/M_CounterInk_Frame.mat"),L<Material>("Counter_Ink/M_CounterInk_Board.mat"),L<Material>("Counter_Ink/M_CounterInk_Inside.mat")};
    off.ForEach(t=>t.gameObject.SetActive(true)); root.transform.rotation=new Quaternion(.12186935f,0,0,.99254614f); cam.transform.SetPositionAndRotation(new Vector3(.77f,2.7315f,3.809f),new Quaternion(0,.9864293f,-.16418684f,0));
    for(int i=0;i<6;i++) Snap(i,turn[i]); outp.Apply(); File.WriteAllBytes("c12_now.png",outp.EncodeToPNG());
    // 새 몸통: 기울기 0
    bf.sharedMesh=mesh; br.sharedMaterials=new[]{mat}; off.ForEach(t=>t.gameObject.SetActive(false)); root.transform.rotation=Quaternion.identity; cam.transform.SetPositionAndRotation(new Vector3(.807f,3.539f,3.069f),Quaternion.Euler(33,180,0));
    for(int i=0;i<6;i++) Snap(i,turn[i]); outp.Apply(); File.WriteAllBytes("c12_new.png",outp.EncodeToPNG()); Debug.Log("CHK done"); } }
