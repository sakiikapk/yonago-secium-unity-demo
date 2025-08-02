using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using CesiumForUnity;
using System.Globalization;

public class UDPReceiver : MonoBehaviour
{
    [Tooltip("UDPメッセージを受信するポート番号")]
    public int listenPort = 12345;

    [Tooltip("シーン内のCesiumGeoreferenceコンポーネントをここにドラッグ＆ドロップしてください")]
    public CesiumGeoreference georeference;

    private readonly object _lockObject = new object();
    private bool newDataReceived = false;
    private double receivedLongitude;
    private double receivedLatitude;
    private double receivedHeight;
    private double receivedOrientation;

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isRunning = false;

    void Start()
    {
        if (georeference == null)
        {
            Debug.LogError("[エラー] CesiumGeoreferenceが設定されていません。Inspectorでコンポーネントを割り当ててください。");
            this.enabled = false;
            return;
        }
        StartReceiver();
    }

    void OnDestroy()
    {
        StopReceiver();
    }

    void OnApplicationQuit()
    {
        StopReceiver();
    }

    private void StartReceiver()
    {
        try
        {
            udpClient = new UdpClient(listenPort);
            receiveThread = new Thread(ReceiveData);
            isRunning = true;
            receiveThread.IsBackground = true;
            receiveThread.Start();
            Debug.Log($"[UDP] ポート {listenPort} で受信待機を開始しました。");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[UDPエラー] 初期化に失敗しました: {e.Message}");
        }
    }

    private void StopReceiver()
    {
        if (!isRunning) return;
        isRunning = false;

        udpClient?.Close();
        receiveThread?.Join(500);

        udpClient = null;
        receiveThread = null;
        Debug.Log("[UDP] クライアントを閉じ、リソースを解放しました。");
    }

    void Update()
    {
        lock (_lockObject)
        {
            if (newDataReceived)
            {
                Debug.Log($"[Cesium] 更新: Lat={receivedLatitude:F12}, Lon={receivedLongitude:F12}, Height={receivedHeight:F6}, Orientation={receivedOrientation:F6}");

                // CesiumGeoreferenceの緯度・経度・高さを更新
                georeference.latitude = receivedLatitude;
                georeference.longitude = receivedLongitude;
                georeference.height = receivedHeight; // ★ 高さを反映させる行を追加

                newDataReceived = false;
            }
        }
    }

    private void ReceiveData()
    {
        IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
        while (isRunning)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEP);
                string message = Encoding.UTF8.GetString(data);
                ParseMessage(message);
            }
            catch (SocketException)
            {
                break; // 正常な停止
            }
            catch (System.Exception e)
            {
                if (isRunning)
                {
                    Debug.LogError($"[UDPエラー] データ受信中にエラーが発生しました: {e.Message}");
                }
                break;
            }
        }
    }

    private void ParseMessage(string message)
    {
        string[] parts = message.Split(',');

        if (parts.Length >= 2)
        {
            if (double.TryParse(parts[0].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double lat) &&
                double.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double lon))
            {
                double height = 0.0;
                double orientation = 0.0;

                // 3番目の値（高さ）があればパース
                if (parts.Length >= 3)
                {
                    double.TryParse(parts[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out height);
                }

                // 4番目の値（向きなど）があればパース
                if (parts.Length >= 4)
                {
                    double.TryParse(parts[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out orientation);
                }

                lock (_lockObject)
                {
                    receivedLongitude = lon;
                    receivedLatitude = lat;
                    receivedHeight = height;
                    receivedOrientation = orientation;
                    newDataReceived = true;
                }
            }
            else
            {
                Debug.LogWarning($"[UDPパースエラー] 数値への変換に失敗しました。受信データ: '{message}'");
            }
        }
        else
        {
            Debug.LogWarning($"[UDPフォーマットエラー] 値が2つ未満です。受信データ: '{message}'");
        }
    }
}