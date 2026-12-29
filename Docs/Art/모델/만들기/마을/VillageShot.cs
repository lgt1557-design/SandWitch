// 우물과 진열대가 Unity에서 어떻게 보이는지 찍는 코드. 게임에는 들어가지 않는다. 임시 프로젝트의 Assets/Editor에 넣고 -executeMethod VillageShot.Run
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class VillageShot {
  const string E="Assets/_Project/Art/Env/";
  static GameObject Put(string p,Vector3 at){ var g=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<Object>(E+p)); g.transform.position=at; foreach(var r in g.GetComponentsInChildren<Renderer>()) foreach(var m in r.sharedMaterials) Debug.Log($"CHK {p} {r.name} {r.bounds.min:F2} {r.bounds.max:F2} {m.name} {m.shader.name} {(m.mainTexture?m.mainTexture.name+m.mainTexture.width:"그림 없음")}"); return g; }
  public static void Run(){
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    var l=new GameObject("Sun").AddComponent<Light>(); l.type=LightType.Directional; l.shadows=LightShadows.None; l.transform.rotation=Quaternion.Euler(65,20,0);      // 지금 가게 씬의 빛
    var cam=new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.51f,.64f,.27f); cam.fieldOfView=35;
    Put("Village/Env_VillageGround.fbx",Vector3.zero); Put("Village/Prop_ShopFront.fbx",new Vector3(-4.2f,0,5)); Put("Village/Prop_Well.fbx",new Vector3(.4f,0,-.6f)); Put("Village/Prop_Stall.fbx",new Vector3(5.6f,0,4.2f)); Put("Shop/Prop_GuestTable.fbx",new Vector3(-8.5f,0,-1.5f)); Put("Shop/Prop_BreadShelf.fbx",new Vector3(9,0,-2.5f));      // 게임에 있는 가구와 나란히
    var rt=new RenderTexture(1920,1080,32){antiAliasing=4}; void Snap(string n,Vector3 p,Vector3 e){ cam.transform.SetPositionAndRotation(p,Quaternion.Euler(e)); cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt; var t=new Texture2D(1920,1080,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes(n+".png",t.EncodeToPNG()); }
    Snap("village_game",new Vector3(0,22.9f,-13),new Vector3(58,0,0)); Snap("village_near",new Vector3(1.6f,9,-8.6f),new Vector3(40,0,0)); Snap("village_front",new Vector3(-4.2f,7.6f,-6.4f),new Vector3(30,0,0)); Snap("village_floor",new Vector3(-3.6f,8.6f,-8.4f),new Vector3(52,14,0)); Debug.Log("CHK done"); } }
