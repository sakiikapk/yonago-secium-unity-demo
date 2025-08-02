using UnityEngine;

public class VelocityMovement : MonoBehaviour
{
    // 1秒あたりの移動速度 (m/s)
    [SerializeField] private float _moveSpeed = 0.5f;

    private float _totalDistanceMovedCm = 0f; // 移動した合計距離（cm）
    private float _logTimer = 0f;             // ログ出力用のタイマー

    void Update()
    {
        // 移動量を保持するベクトル
        Vector3 movement = Vector3.zero;

        // 右コントローラーのAボタン(Button.One)が押されている間、上へ移動
        if (OVRInput.Get(OVRInput.Button.One))
        {
            movement = Vector3.up * _moveSpeed * Time.deltaTime;
        }
        // 右コントローラーのBボタン(Button.Two)が押されている間、下へ移動
        else if (OVRInput.Get(OVRInput.Button.Two))
        {
            movement = Vector3.down * _moveSpeed * Time.deltaTime;
        }

        // 1. 計算された移動量をオブジェクトの位置に加算する
        transform.position += movement;

        // 2. 移動があった場合のみ、移動距離を加算する
        if (movement != Vector3.zero)
        {
            // 移動量をcmに変換して合計に加算
            _totalDistanceMovedCm += movement.magnitude * 100f;
        }

        // 3. ログ出力のタイミングを計る
        _logTimer += Time.deltaTime;

        // 4. 前回のログ出力から1秒以上経過した場合
        if (_logTimer >= 1.0f)
        {
            // コンソールに合計移動距離(cm)を出力する
            Debug.Log("動いた合計距離: " + _totalDistanceMovedCm.ToString("F0") + "cm");

            // タイマーをリセット
            _logTimer -= 1.0f;
        }
    }
}