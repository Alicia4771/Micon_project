using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Goal Mode")]
    [SerializeField] private bool goalMode = false;
    [SerializeField, Min(0.1f)] private float goalDurationSeconds = 100f;
    private bool isFinished;
    private UnityEngine.UI.Slider goalProgressSlider;
    public static bool LastWasGoal { get; private set; }
    public static bool LastWasClear { get; private set; }

    private void InitializeGoalUI()
    {
        LastWasGoal = goalMode;
        LastWasClear = false;
        goalDurationSeconds = Mathf.Max(0.1f, goalDurationSeconds);
        if (!goalMode) return;
        Canvas canvas = scoreText != null ? scoreText.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("Goal UI requires a Canvas", this); return; }
        if (scoreText != null) scoreText.gameObject.SetActive(false);
        GameObject root = new GameObject("GoalProgressSlider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
        RectTransform rect = root.GetComponent<RectTransform>();
        // スコア領域と同じ右上に置き、Canvas端から余白を確保する。
        // 元テキストの中央基準座標・親のスケールは引き継がない。
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-30f, -65f);
        rect.sizeDelta = new Vector2(240f, 22f);
        CreateGoalImage("Background", rect, new Color(0.08f, 0.12f, 0.18f, 0.9f));
        UnityEngine.UI.Image fill = CreateGoalImage("Fill", rect, new Color(0.15f, 0.85f, 0.55f));
        goalProgressSlider = root.GetComponent<UnityEngine.UI.Slider>();
        goalProgressSlider.interactable = false;
        goalProgressSlider.transition = UnityEngine.UI.Selectable.Transition.None;
        goalProgressSlider.fillRect = fill.rectTransform;
        goalProgressSlider.minValue = 0f;
        goalProgressSlider.maxValue = 1f;
        goalProgressSlider.value = 0f;
        CreateGoalLabel(rect, "Start", false);
        CreateGoalLabel(rect, "Goal", true);
    }

    private void CreateGoalLabel(RectTransform parent, string text, bool rightAligned)
    {
        GameObject labelObject = new GameObject(text + "Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(parent, false);
        Vector2 anchor = new Vector2(rightAligned ? 1f : 0f, 1f);
        labelRect.anchorMin = anchor;
        labelRect.anchorMax = anchor;
        labelRect.pivot = new Vector2(anchor.x, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 6f);
        labelRect.sizeDelta = new Vector2(100f, 30f);
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        if (scoreText != null) label.font = scoreText.font;
        label.text = text;
        label.fontSize = 20f;
        label.alignment = rightAligned ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
        label.raycastTarget = false;
    }

    private UnityEngine.UI.Image CreateGoalImage(string objectName, RectTransform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        UnityEngine.UI.Image image = imageObject.GetComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    //==================================================
    // Communication
    //==================================================

    [Header("Communication")]

    [SerializeField]
    private SensorReceiver sensorReceiver;

    [SerializeField]
    private radar radar;


    //==================================================
    // Radar function
    //==================================================

    [Header("Radar Function")]

    [SerializeField,
     Tooltip(
         "オン：UnityからArduinoへレーダーデータを送信する\n" +
         "オフ：UnityからArduinoへは送信せず、" +
         "ArduinoからUnityへの受信だけを行う"
     )]
    private bool radar_enabled = true;

    /*
     * 前フレームのレーダー機能の状態。
     *
     * 再生中にInspectorから切り替えたことを
     * 検出するために使用する。
     */
    private bool previous_radar_enabled;


    //==================================================
    // Radar send
    //==================================================

    [Header("Radar Send Settings")]

    [SerializeField, Min(0.01f)]
    [Tooltip("レーダー情報をArduinoへ送信する間隔（秒）")]
    private float radar_send_interval = 1f;

    private float radar_send_time_count = 0f;


    //==================================================
    // Stone
    //==================================================

    [Header("Stone Prefabs")]

    [SerializeField]
    private GameObject[] stonePrefabs;


    //==================================================
    // Score
    //==================================================

    [Header("Score UI")]

    [SerializeField]
    private TextMeshProUGUI scoreText;


    //==================================================
    // Spawn timing
    //==================================================

    [Header("Spawn Timing")]

    [SerializeField]
    private float spawn_timing_early = 6f;

    [SerializeField]
    private float spawn_timing_late = 10f;

    [SerializeField]
    private float spawn_timing_update = 30f;

    [SerializeField]
    private float spawn_timing_short_ratio = 0.85f;


    //==================================================
    // Spawn range
    //==================================================

    [Header("Stone Spawn Range")]

    [SerializeField]
    private float spawn_range_x_min = -26f;

    [SerializeField]
    private float spawn_range_x_max = 26f;

    [SerializeField]
    private float spawn_range_y_min = 0f;

    [SerializeField]
    private float spawn_range_y_max = 20f;

    [SerializeField]
    private float spawn_range_z_min = 200f;

    [SerializeField]
    private float spawn_range_z_max = 250f;


    //==================================================
    // Time
    //==================================================

    private float time_count = 0f;

    private float next_spawn_time = 0f;

    private float next_timing_update_time = 0f;


    //==================================================
    // Start
    //==================================================

    private void Start()
    {
        isFinished = false;
        InitializeGoalUI();
        time_count = 0f;

        radar_send_time_count = 0f;

        /*
         * Inspectorで設定されている
         * レーダー機能の初期状態を保存する。
         */
        previous_radar_enabled =
            radar_enabled;

        /*
         * 送信間隔に0以下が設定されていた場合は、
         * 1秒へ戻す。
         */
        if (radar_send_interval <= 0f)
        {
            radar_send_interval = 1f;
        }

        DataManager.Initialize();

        SpawnStone();

        ScheduleNextSpawn();

        next_timing_update_time =
            spawn_timing_update;

        UpdateScoreText();

        if (sensorReceiver == null)
        {
            Debug.LogWarning(
                "GameManagerのSensor Receiverが" +
                "設定されていません。",
                this
            );
        }

        /*
         * レーダー機能がオンの場合だけ、
         * radar参照が設定されているか確認する。
         */
        if (
            radar_enabled &&
            radar == null
        )
        {
            Debug.LogWarning(
                "GameManagerのRadarが" +
                "設定されていません。",
                this
            );
        }

        if (radar_enabled)
        {
            Debug.Log(
                "レーダー機能はオンです。",
                this
            );
        }
        else
        {
            Debug.Log(
                "レーダー機能はオフです。" +
                " ArduinoからUnityへの受信だけを行います。",
                this
            );
        }
    }


    //==================================================
    // Update
    //==================================================

    private void Update()
    {
        if (isFinished) return;

        time_count +=
            Time.deltaTime;

        /*
         * 一定時間ごとに、
         * 岩の生成間隔を短くする。
         */
        if (
            time_count >=
            next_timing_update_time
        )
        {
            ShortenSpawnTiming();

            next_timing_update_time +=
                spawn_timing_update;
        }

        /*
         * 次の生成時刻になったら
         * 岩を生成する。
         */
        if (time_count >= next_spawn_time)
        {
            SpawnStone();

            ScheduleNextSpawn();
        }

        /*
         * レーダー機能のオン・オフに関係なく、
         * ArduinoからUnityへのセンサーデータ受信は継続する。
         */
        ReceiveSensorData();

        /*
         * 現在の仕様では
         * 毎フレーム1点加算する。
         */
        if (!goalMode) DataManager.AddScore(1);

        /*
         * レーダー機能がオンの場合だけ、
         * UnityからArduinoへレーダーデータを送信する。
         */
        UpdateRadarCommunication();

        // センサ値デバッグ表示
        // DataManager.DispSensorData();

        UpdateScoreText();
        if (goalMode && time_count >= goalDurationSeconds)
        {
            CompleteGame(true);
        }
    }


    //==================================================
    // Sensor receive
    //==================================================

    /// <summary>
    /// 新しく受信した正常なセンサーデータを
    /// DataManagerへ保存する。
    ///
    /// レーダー機能がオフでも、
    /// この受信処理は継続する。
    /// </summary>
    private void ReceiveSensorData()
    {
        if (sensorReceiver == null)
        {
            return;
        }

        /*
         * 前回の取得後に、
         * 新しい正常なデータを受信した場合だけ
         * trueになる。
         */
        bool hasNewData =
            sensorReceiver.TryGetSensorData(
                out string receivedSensorData
            );

        if (!hasNewData)
        {
            return;
        }

        /*
         * SensorReceiver側ですでに、
         * 個数と数値形式を確認済み。
         */
        DataManager.SetSensorValue(
            receivedSensorData
        );
    }


    //==================================================
    // Radar communication control
    //==================================================

    /// <summary>
    /// InspectorのRadar Enabled設定に従って、
    /// UnityからArduinoへのレーダーデータ送信を制御する。
    /// </summary>
    private void UpdateRadarCommunication()
    {
        /*
         * 再生中にInspectorから
         * レーダー機能が切り替えられた場合。
         */
        if (
            radar_enabled !=
            previous_radar_enabled
        )
        {
            /*
             * 再びオンにしたとき、
             * オフだった時間を送信タイマーへ持ち越さない。
             */
            radar_send_time_count = 0f;

            if (radar_enabled)
            {
                Debug.Log(
                    "レーダー機能をオンにしました。" +
                    " UnityからArduinoへの送信を再開します。",
                    this
                );

                if (radar == null)
                {
                    Debug.LogWarning(
                        "GameManagerのRadarが" +
                        "設定されていません。",
                        this
                    );
                }
            }
            else
            {
                Debug.Log(
                    "レーダー機能をオフにしました。" +
                    " UnityからArduinoへは送信せず、" +
                    "ArduinoからUnityへの受信だけを継続します。",
                    this
                );
            }

            previous_radar_enabled =
                radar_enabled;
        }

        /*
         * レーダー機能がオフの場合は、
         * UnityからArduinoへ何も送信しない。
         */
        if (!radar_enabled)
        {
            radar_send_time_count = 0f;

            return;
        }

        /*
         * レーダー送信用タイマーを進める。
         */
        radar_send_time_count +=
            Time.deltaTime;

        /*
         * Inspectorで設定した秒数ごとに、
         * レーダー情報をArduinoへ送信する。
         */
        if (
            radar_send_time_count >=
            radar_send_interval
        )
        {
            /*
             * 0へ戻すのではなく間隔分を引くことで、
             * フレーム時間による誤差の蓄積を抑える。
             */
            radar_send_time_count -=
                radar_send_interval;

            SendRadarData();
        }
    }


    //==================================================
    // Radar send
    //==================================================

    /// <summary>
    /// レーダー情報と接近・振動情報を
    /// Arduinoへ送信する。
    /// </summary>
    private void SendRadarData()
    {
        /*
         * このメソッドが直接呼ばれた場合にも、
         * レーダー機能がオフなら送信しない。
         */
        if (!radar_enabled)
        {
            return;
        }

        if (radar == null)
        {
            Debug.LogWarning(
                "GameManagerのRadarが" +
                "設定されていません。",
                this
            );

            return;
        }

        if (sensorReceiver == null)
        {
            Debug.LogWarning(
                "GameManagerのSensor Receiverが" +
                "設定されていません。",
                this
            );

            return;
        }

        /*
         * radar.csから9個のuintを取得する。
         *
         * packedRadarData[0]～[7]
         *     16×16のレーダーデータ
         *
         * packedRadarData[8]
         *     bit 0～7   ：下側接近度
         *     bit 8～15  ：上側接近度
         *     bit 16～23 ：HP減少時の振動強度
         */
        uint[] packedRadarData =
            radar.GetRadarData();

        if (packedRadarData == null)
        {
            Debug.LogWarning(
                "レーダーデータがnullです。",
                this
            );

            return;
        }

        if (packedRadarData.Length != 9)
        {
            Debug.LogWarning(
                "レーダーデータは9個必要です。" +
                $"現在は{packedRadarData.Length}個です。",
                this
            );

            return;
        }

        /*
         * 9個のuintをCSV形式へ変換する。
         *
         * 例：
         * 0,32,0,0,0,0,25165824,0,16744575
         */
        string radarCsv =
            string.Join(
                ",",
                packedRadarData
            );

        /*
         * 改行付きでArduinoへ送信する。
         *
         * SensorReceiver内部のwriteLockObjにより、
         * Unity側で複数の送信処理が同時に
         * 実行されることを防いでいる。
         */
        bool sendResult =
            sensorReceiver.SendToArduino(
                radarCsv
            );

        if (!sendResult)
        {
            Debug.LogWarning(
                "レーダーデータの送信に失敗しました。",
                this
            );
        }
    }


    //==================================================
    // Radar setting access
    //==================================================

    /// <summary>
    /// レーダー機能をオン・オフする。
    /// Inspector以外のスクリプトやUIから
    /// 切り替える場合にも使用できる。
    /// </summary>
    public void SetRadarEnabled(
        bool enabledValue
    )
    {
        radar_enabled =
            enabledValue;
    }

    /// <summary>
    /// 現在レーダー機能がオンかどうかを取得する。
    /// </summary>
    public bool IsRadarEnabled()
    {
        return radar_enabled;
    }


    //==================================================
    // Score
    //==================================================

    /// <summary>
    /// スコア表示を更新する。
    /// </summary>
    private void UpdateScoreText()
    {
        if (goalMode)
        {
            if (goalProgressSlider != null)
                goalProgressSlider.SetValueWithoutNotify(Mathf.Clamp01(time_count / goalDurationSeconds));
            return;
        }

        if (scoreText == null)
        {
            return;
        }

        scoreText.text =
            DataManager
                .GetScore()
                .ToString();
    }


    //==================================================
    // Spawn timing
    //==================================================

    /// <summary>
    /// 次に岩を生成する時刻を決定する。
    /// </summary>
    private void ScheduleNextSpawn()
    {
        /*
         * 最小値と最大値が逆になった場合にも
         * Random.Rangeが正しく使えるようにする。
         */
        float early =
            Mathf.Min(
                spawn_timing_early,
                spawn_timing_late
            );

        float late =
            Mathf.Max(
                spawn_timing_early,
                spawn_timing_late
            );

        float randomTiming =
            Random.Range(
                early,
                late
            );

        next_spawn_time =
            time_count +
            randomTiming;
    }

    /// <summary>
    /// 岩の生成間隔を短縮する。
    /// </summary>
    private void ShortenSpawnTiming()
    {
        spawn_timing_short_ratio =
            Mathf.Clamp(
                spawn_timing_short_ratio,
                0.01f,
                1f
            );

        spawn_timing_early *=
            spawn_timing_short_ratio;

        spawn_timing_late *=
            spawn_timing_short_ratio;

        Debug.Log(
            "スポーン間隔を短縮: " +
            spawn_timing_early +
            " ～ " +
            spawn_timing_late,
            this
        );
    }


    //==================================================
    // Stone spawn
    //==================================================

    /// <summary>
    /// 岩をランダムな位置へ生成する。
    /// </summary>
    private bool SpawnStone()
    {
        if (
            stonePrefabs == null ||
            stonePrefabs.Length == 0
        )
        {
            Debug.LogWarning(
                "岩のプレハブが設定されていません。",
                this
            );

            return false;
        }

        int randomIndex =
            Random.Range(
                0,
                stonePrefabs.Length
            );

        GameObject selectedStone =
            stonePrefabs[randomIndex];

        if (selectedStone == null)
        {
            Debug.LogWarning(
                "選ばれた岩プレハブがnullです。",
                this
            );

            return false;
        }

        float x =
            Random.Range(
                Mathf.Min(
                    spawn_range_x_min,
                    spawn_range_x_max
                ),
                Mathf.Max(
                    spawn_range_x_min,
                    spawn_range_x_max
                )
            );

        float y =
            Random.Range(
                Mathf.Min(
                    spawn_range_y_min,
                    spawn_range_y_max
                ),
                Mathf.Max(
                    spawn_range_y_min,
                    spawn_range_y_max
                )
            );

        float z =
            Random.Range(
                Mathf.Min(
                    spawn_range_z_min,
                    spawn_range_z_max
                ),
                Mathf.Max(
                    spawn_range_z_min,
                    spawn_range_z_max
                )
            );

        Vector3 spawnPosition =
            new Vector3(
                x,
                y,
                z
            );

        Instantiate(
            selectedStone,
            spawnPosition,
            Quaternion.identity
        );

        return true;
    }


    //==================================================
    // Scene
    //==================================================

    /// <summary>
    /// リザルト画面へ移動する。
    /// </summary>
    public void FinishGame()
    {
        CompleteGame(false);
    }

    private void CompleteGame(bool cleared)
    {
        if (isFinished) return;
        isFinished = true;
        LastWasClear = goalMode && cleared;
        SceneManager.LoadScene(
            "ResultScene"
        );
    }
}
