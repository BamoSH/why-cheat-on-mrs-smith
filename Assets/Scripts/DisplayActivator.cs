using UnityEngine;

public class DisplayActivator : MonoBehaviour
{
    void Start()
    {
        // Display 0（主屏）游戏一启动就在跑了
        // 这里把 1 号及以后的显示器也点亮，每个会变成一个独立窗口
        for (int i = 1; i < Display.displays.Length; i++)
        {
            Display.displays[i].Activate();
        }
    }
}