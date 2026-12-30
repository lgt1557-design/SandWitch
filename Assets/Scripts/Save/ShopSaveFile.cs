using System;
using System.IO;
using System.Text;
using UnityEngine;

// 가게의 진행 상태를 파일 하나에 쓰고 읽는다. 폴더를 받으므로 시험할 때는 다른 폴더를 준다.
// 읽을 수 없는 파일은 지우거나 덮어쓰지 않고, 이름 뒤에 .broken-시각을 붙여 남긴다. 더 새 게임이 쓴 파일은 옮기지도 않고 그대로 둔다.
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

    public bool Exists => File.Exists(path) || File.Exists(backupPath);

    // 세이브를 고르는 화면이 미리 본다. Load와 달리 파일을 옮기지 않는다. 읽을 수 없으면 null.
    // newer: 더 새 게임이 쓴 저장이라 못 읽는다. 그때는 옛 백업도 보여 주지 않는다.
    public ShopProgress Peek(out bool newer)
    {
        newer = false;
        foreach (string file in new[] { path, backupPath })
        {
            try
            {
                ShopSaveData data = File.Exists(file) ? Parse(File.ReadAllText(file)) : null;
                newer = data != null && data.IsNewer;
                if (newer)
                    return null;
                if (data != null && data.IsReadable)
                    return new ShopProgress(data);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[가게] 저장을 미리 보지 못함: {e.Message}");
            }
        }
        return null;
    }

    // 칸을 비운다. 게임에서는 사라지지만, 파일은 이름 뒤에 .deleted-시각을 붙여 남긴다. 실패하면 false.
    public bool TryDelete()
    {
        try
        {
            // 백업부터: 하다가 막혀도 원래 저장은 남는다
            foreach (string file in new[] { backupPath, path })
                if (File.Exists(file))
                    File.Move(file, $"{file}.deleted-{DateTime.Now:yyyyMMdd-HHmmss-fff}");
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"[가게] 저장을 지우지 못함: {e.Message}");
            return false;
        }
    }

    // 저장이 없거나 백업까지 깨졌으면 null. 그때는 부르는 쪽이 새로 시작한다.
    // damaged: 원래 파일이 깨졌거나 사라졌다. (null이 아니면 백업에서 되살린 것)
    // 다른 프로그램이 파일을 잡고 있는 것은 깨진 것이 아니므로, 새로 시작하지 않고 IOException을 그대로 낸다.
    // 더 새 게임이 쓴 저장이면 NewerSaveException을 낸다. TrySave는 그 위에 쓰지 않고 실패한다.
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
        if (data != null && data.IsNewer)
            throw new NewerSaveException(file);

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

// 더 새 게임이 쓴 저장이라 읽을 수도, 덮어쓸 수도 없다
public class NewerSaveException : IOException
{
    public NewerSaveException(string file) : base($"더 새 버전의 게임이 쓴 저장이다: {file}") { }
}
