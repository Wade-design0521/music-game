using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;
using UnityEngine;

public class SerialManager : MonoBehaviour
{
    [Header("Serial 設定")]
    public string portName = "COM9";   // Windows: COM3 / Mac: /dev/cu.usbmodem...
    public int baudRate = 9600;
    public string defaultButtonName = "BUTTON";

    // 單一按鍵舊相容機制（保留給你舊的腳本用）
    public static bool ButtonPressed = false;
    public static int Difficulty = 50;     // 0~100

    // 執行緒與序列埠控制
    private SerialPort _port;
    private Thread _readThread;
    private bool isRunning;

    // 單例模式 (Singleton)，供靜態方法存取
    private static SerialManager instance;

    // 多執行緒同步鎖
    private readonly object buttonStateLock = new object();

    // 存放按鍵狀態的字典
    private readonly Dictionary<string, bool> rawButtonStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> buttonStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> previousButtonStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

    void Awake()
    {
        // 初始化單例
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        try
        {
            _port = new SerialPort(portName, baudRate);
            _port.ReadTimeout = 100;
            _port.Open();
            
            isRunning = true;
            _readThread = new Thread(ReadLoop) { IsBackground = true };
            _readThread.Start();
            
            Debug.Log($"[Serial] 已連線 {portName}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Serial] 無法開啟 {portName}：{e.Message}");
        }
    }

    void Update()
    {
        // 1. 每幀開始時，將上一幀的「當前狀態」複製到「前一幀狀態」
        // 使用 lock 確保此時背景執行緒不會同時寫入 rawButtonStates
        lock (buttonStateLock)
        {
            foreach (var kvp in buttonStates)
            {
                previousButtonStates[kvp.Key] = kvp.Value;
            }

            // 2. 將背景執行緒最新收到的狀態，更新到這一幀的當前狀態
            foreach (var kvp in rawButtonStates)
            {
                buttonStates[kvp.Key] = kvp.Value;
            }
        }
    }

    void ReadLoop()
    {
        while (isRunning)
        {
            try
            {
                if (_port == null || !_port.IsOpen) continue;

                string line = _port.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                // 處理舊格式或新格式
                if (line.StartsWith("B:")) // 按鈕事件
                {
                    ButtonPressed = true;
                    
                    // 解析按鈕名稱與狀態，例如 "B:BUTTON_A,1" 或 "B:1"
                    string data = line.Substring(2);
                    
                    if (data.Contains(","))
                    {
                        // 新格式：B:按鈕名稱,狀態 (1為按下, 0為放開) -> 例如 B:START,1
                        string[] parts = data.Split(',');
                        string bName = parts[0].Trim();
                        bool bState = parts[1].Trim() == "1";

                        lock (buttonStateLock)
                        {
                            rawButtonStates[bName] = bState;
                        }
                    }
                    else
                    {
                        // 舊格式：B:難度數值 (相容你原本的寫法)
                        if (int.TryParse(data, out int d))
                            Difficulty = d;
                        
                        // 同時當作預設按鍵被按下
                        lock (buttonStateLock)
                        {
                            rawButtonStates[defaultButtonName] = true;
                        }
                    }
                }
                else if (line.StartsWith("D:")) // 難度更新
                {
                    if (int.TryParse(line.Substring(2), out int d))
                        Difficulty = d;
                }
            }
            catch (TimeoutException) { }
            catch (Exception e)
            {
                // 避免在非主執行緒頻繁呼叫 Unity API，但 LogWarning 在新版 Unity 是執行緒安全的
                Debug.LogWarning($"[Serial] 讀取錯誤：{e.Message}");
            }
        }
    }

    #region 公用靜態方法 (類 Unity Input API)

    public static bool GetButton(string buttonName = null)
    {
        if (instance == null) return false;
        string name = instance.ResolveButtonName(buttonName);
        return instance.GetButtonState(instance.buttonStates, name);
    }

    public static bool GetButtonDown(string buttonName = null)
    {
        if (instance == null) return false;
        string name = instance.ResolveButtonName(buttonName);
        
        bool previous = instance.GetButtonState(instance.previousButtonStates, name);
        bool current = instance.GetButtonState(instance.buttonStates, name);
        
        return !previous && current; // 上一幀沒按，這一幀有按 = 剛剛按下
    }

    public static bool GetButtonUp(string buttonName = null)
    {
        if (instance == null) return false;
        string name = instance.ResolveButtonName(buttonName);
        
        bool previous = instance.GetButtonState(instance.previousButtonStates, name);
        bool current = instance.GetButtonState(instance.buttonStates, name);
        
        return previous && !current; // 上一幀有按，這一幀沒按 = 剛剛放開
    }

    /// <summary>舊有的單次消耗機制</summary>
    public static bool ConsumePress()
    {
        if (!ButtonPressed) return false;
        ButtonPressed = false;
        
        // 順便把預設按鍵的 raw 狀態清除
        if (instance != null)
        {
            lock (instance.buttonStateLock)
            {
                instance.rawButtonStates[instance.defaultButtonName] = false;
            }
        }
        return true;
    }

    #endregion

    #region 私有輔助方法

    private string ResolveButtonName(string buttonName)
    {
        return string.IsNullOrEmpty(buttonName) ? defaultButtonName : buttonName;
    }

    private bool GetButtonState(Dictionary<string, bool> statesDic, string buttonName)
    {
        // 讀取時不需過度 lock 字典，因為 Update 已經在主執行緒同步好了
        if (statesDic.TryGetValue(buttonName, out bool state))
        {
            return state;
        }
        return false;
    }

    #endregion

    void OnDestroy()
    {
        isRunning = false;
        if (_readThread != null && _readThread.IsAlive)
        {
            _readThread.Join(300);
        }
        
        if (_port != null && _port.IsOpen)
        {
            _port.Close();
            _port.Dispose();
            Debug.Log("[Serial] 已關閉連線");
        }
    }
}