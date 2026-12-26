using System;
using UnityEngine;
using UnityEngine.UI;

// 벌레 하나의 그림 한 장과, 거기서 어느 칸을 꺼내 어디에 놓나. 주문서의 벌레(TicketBugView)와 마녀 모자의 벌레(TalkBugs)가 함께 쓴다.
// 그림은 Docs/Art/모델/만들기/벌레/make_bugs.py가 만든다.
[Serializable]
public class BugLook
{
    public Texture2D sheet;
    [Tooltip("그림 한 칸에 담긴 모형의 넓이")] public float span = 2.9f;
    [Tooltip("몸 가운데가 칸 가운데보다 얼마나 위인가 (모형 크기로)")] public float middle;
    [Header("키를 가릴 때 (한 마리)")]
    public float keySize = 62f;
    [Header("끝의 두 자리를 가릴 때")]
    public float tailSize = 66f;
    [Tooltip("마리마다 앉은 각도. 개수가 곧 몇 마리인가")] public float[] tailAngles = { 7f, -9f };

    // 그림 한 장의 칸: 가로 6, 세로 5. 0~15 앉아서 꼼지락, 16~19 날갯짓, 20~25 내려앉기, 26~29 놀라기
    private const int Columns = 6, Rows = 5;
    private const int IdleCells = 16, FlyCell = 16, FlyCells = 4, LandCell = 20, LandCells = 6, StartleCell = 26, StartleCells = 4;
    private const float Rate = 30f;       // 1초에 넘기는 칸
    private const float IdleRate = 15f;

    // index: 몇 번째 마리인가. 여럿이 같은 때에 꼼지락거리지 않게 한다
    public static int Sitting(float seconds, int index) => ((int)(seconds * IdleRate) + index * 5) % IdleCells;
    public static int Flying(float seconds) => FlyCell + (int)(seconds * Rate) % FlyCells;
    public static int Landing(float seconds) => LandCell + Mathf.Min(LandCells - 1, (int)(seconds * Rate));

    public static int Startled(float seconds)
    {
        int frame = (int)(seconds * Rate);
        return frame < StartleCells ? StartleCell + frame : FlyCell + frame % FlyCells;
    }

    // at: 몸 가운데가 올 자리, size: 모형의 1이 몇 픽셀인가
    public void Place(RawImage body, int cell, Vector2 at, float size, float angle, float alpha)
    {
        body.texture = sheet;
        body.uvRect = CellRect(cell, Columns, Rows);
        body.color = new Color(1f, 1f, 1f, alpha);
        RectTransform rect = body.rectTransform;
        rect.sizeDelta = Vector2.one * (span * size);
        Quaternion turn = Quaternion.Euler(0f, 0f, angle);
        rect.localRotation = turn;
        rect.anchoredPosition = at - (Vector2)(turn * new Vector3(0f, middle * size, 0f));
    }

    // 왼쪽 위부터 세는 칸의 자리
    public static Rect CellRect(int cell, int columns, int rows) =>
        new Rect((float)(cell % columns) / columns, 1f - (cell / columns + 1f) / rows, 1f / columns, 1f / rows);
}
