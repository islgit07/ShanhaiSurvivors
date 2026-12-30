using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private int _libraryIndex;

    private void DrawLibrary()
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(0, 34, 1280, 58), "山海图鉴", _headingStyle);
        GUI.Label(new Rect(0, 90, 1280, 28), "记录十类山海异兽，按解锁波次排列。", _bodyStyle);
        DrawPanel(new Rect(90, 140, 430, 500), Color.white);
        DrawPanel(new Rect(555, 140, 635, 500), Color.white);
        for (int i = 0; i < MonsterCodex.All.Count; i++)
        {
            MonsterCodexEntry entry = MonsterCodex.All[i];
            bool selected = i == _libraryIndex;
            if (InkButton(new Rect(115, 160 + i * 44, 380, 36),
                $"{entry.FirstWave:00}　{(selected ? "◆ " : "")}{entry.Name}")) _libraryIndex = i;
        }
        MonsterCodexEntry current = MonsterCodex.All[Mathf.Clamp(_libraryIndex, 0, MonsterCodex.All.Count - 1)];
        GUI.Label(new Rect(590, 180, 560, 56), current.Name, _titleStyle);
        GUI.Label(new Rect(590, 260, 560, 30), $"出典　{current.Source}", _leftStyle);
        GUI.Label(new Rect(590, 315, 560, 72), $"机制　{current.Mechanic}", _leftStyle);
        GUI.Label(new Rect(590, 410, 560, 30), $"解锁　{current.FirstWave} 波", _leftStyle);
        DrawPanel(new Rect(590, 475, 56, 56), current.Tint);
        GUI.Label(new Rect(660, 488, 460, 28), "图鉴只读，不改变战斗数值。", _smallStyle);
        if (InkButton(new Rect(565, 655, 150, 42), "返回主页")) _screen = Screen.Menu;
    }
}
