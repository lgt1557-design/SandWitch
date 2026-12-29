using System;
using System.IO;
using System.Text;
using UnityEngine;

// 가게의 진행 상태를 파일 하나에 쓰고 읽는다. 폴더를 받으므로 시험할 때는 다른 폴더를 준다.
// 읽을 수 없는 파일은 지우거나 덮어쓰지 않고, 이름 뒤에 .broken-시각을 붙여 남긴다.
public class ShopSaveFile
{
    private const string FileName = "shop-save.json";

    private readonly string folder;
    private readonly string path;
    private readonly string backupPath;   // 바로 앞의 저장
    private readonly string tempPath;     // 쓰는 중인 파일. 다 쓴 뒤에 path와 바꾼다

    public ShopSaveFile(string folder)
    {
        this.folder = folder;
        path = Path.Combine(folder, FileName);
        backupPath = path + ".backup";
        tempPath = path + ".temp";
    }

    // 저장이 없거나 백업까지 깨졌으면 null. 그때는 부르는 쪽이 새로 시작한다.
    // damaged: 원래 파일이 깨졌거나 사라졌다. (null이 아니면 백업에서 되살린 것)
    // 다른 프로그램이 파일을 잡고 있는 것은 깨진 것이 아니므로, 새로 시작하지 않고 IOException을 그대로 낸다.
    public ShopProgress Load(out bool damaged)
    {
        damaged = false;
        ShopSaveData data = Read(path, ref damaged);
        if (data == null)
        {
            data = Read(backupPath, ref damaged);
            damaged |= data != null;
        }
        return data != null ? new ShopProgress(data) : null;
    }

    // 실패하면 false와 이유. 그때도 앞의 저장은 남아 있다.
    public bool TrySave(ShopProgress progress, out string error)
    {
        try
        {
            Directory.CreateDirectory(folder);
            WriteToDisk(tempPath, JsonUtility.ToJson(progress.ToSaveData(), true));

            // 깨진 파일이 멀쩡한 백업을 밀어내지 않게, 지금 파일이 읽힐 때만 백업으로 보낸다.
            bool damaged = false;
            if (Read(path, ref damaged) != null)
                File.Replace(tempPath, path, backupPath);
            else
                File.Move(tempPath, path);

            error = null;
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            error = e.Message;
            return false;
        }
    }

    // 없으면 null. 읽을 수 없으면 다른 이름으로 옮겨 두고 null.
    private static ShopSaveData Read(string file, ref bool damaged)
    {
        if (!File.Exists(file))
            return null;

        ShopSaveData data = Parse(File.ReadAllText(file));
        if (data != null && data.IsReadable)
            return data;

        damaged = true;
        File.Move(file, $"{file}.broken-{DateTime.Now:yyyyMMdd-HHmmss-fff}");
        return null;
    }

    private static ShopSaveData Parse(string json)
    {
        try
        {
            return JsonUtility.FromJson<ShopSaveData>(json);
        }
        catch (ArgumentException)   // JsonUtility는 JSON이 아니면 이 예외를 낸다
        {
            return null;
        }
    }

    // 바꿔치기한 뒤에 전원이 꺼져도 빈 파일이 남지 않게, 디스크에 다 적힐 때까지 기다린다.
    private static void WriteToDisk(string file, string text)
    {
        byte[] bytes = new UTF8Encoding(false).GetBytes(text);
        using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
    }
}
