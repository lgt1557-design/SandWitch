using UnityEditor;
using UnityEngine;

// 씬에 넣는 메뉴들(...Setup)이 함께 쓰는 도우미. 게임에는 들어가지 않는다.
public static class SetupLink
{
    // 부품의 칸에 다른 물건을 잇는다. 되돌리기에도 남는다
    public static void Link(Object target, params (string field, Object value)[] links)
    {
        using var edit = new SerializedObject(target);
        foreach ((string field, Object value) in links)
            edit.FindProperty(field).objectReferenceValue = value;
        edit.ApplyModifiedProperties();
    }
}
