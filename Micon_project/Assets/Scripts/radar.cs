using UnityEngine;
using UnityEngine.Serialization;

public class radar : MonoBehaviour
{
    private const int MatrixSize = 16;
    private const int LastObstacleRow = 12;

    private const int RadarWordCount = 8;
    private const int TransmitWordCount = 9;

    //==================================================
    // Radar target
    //==================================================

    [Header("Radar Target")]

    [SerializeField, Tooltip("操作する飛行機のTransform")]
    private Transform airplane;

    [SerializeField, Tooltip("障害物に設定されているTag")]
    private string obstacleTag = "Stone";

    //==================================================
    // Horizontal radar range
    //==================================================

    [Header("Horizontal Radar Range")]

    [SerializeField, Min(0.01f),
     Tooltip("左右方向のレーダー検出範囲")]
    private float radarHorizontalRange = 30f;

    [SerializeField, Min(0.01f),
     Tooltip("前方方向のレーダー検出範囲")]
    private float radarRange = 200f;

    //==================================================
    // Radar direction
    //==================================================

    [Header("Radar Direction")]

    [SerializeField,
     Tooltip("飛行機モデルの正面が+Z方向でない場合の補正角度")]
    private float forwardAngleOffset = 0f;

    [SerializeField,
     Tooltip("LEDマトリクスの左右が逆の場合に有効にする")]
    private bool mirrorHorizontal = false;

    /*
     * ゲーム開始時に保存したレーダーの前方向。
     *
     * 飛行機がゲーム中にY軸回転しても、
     * この方向は変更しない。
     */
    private Vector3 fixedRadarForward =
        Vector3.forward;

    private bool hasFixedRadarForward = false;

    [Header("Airplane Heading Display")]

    [SerializeField, Range(0.1f, 179f)]
    [Tooltip("正面の2点表示から斜め前の1点表示へ切り替える角度（度）")]
    private float headingFrontThreshold = 15f;

    [SerializeField, Range(0.1f, 179f)]
    [Tooltip("斜め前から横向き表示へ切り替える角度。正面の閾値以上に設定する（度）")]
    private float headingSideThreshold = 45f;

    [SerializeField, Range(0.1f, 180f)]
    [Tooltip("横向きから後ろ寄り表示へ切り替える角度。横向きの閾値以上に設定する（度）")]
    private float headingRearThreshold = 90f;

    //==================================================
    // Vertical approach
    //==================================================

    [Header("Vertical Approach")]

    [SerializeField,
     Tooltip("海水面オブジェクト。TransformのY座標を海水面として使用する")]
    private Transform seaSurface;

    [SerializeField, Min(0.01f),
     Tooltip("上下方向の接近を検知し始める距離")]
    private float verticalApproachRange = 20f;

    [SerializeField, Min(0.01f),
     Tooltip("上下方向の判定対象にする障害物の水平方向距離")]
    private float verticalObstacleHorizontalRange = 10f;

    //==================================================
    // Damage vibration
    //==================================================

    [Header("Damage Vibration")]

    /*
     * 以前のcollisionVibrationHoldSecondsの
     * Inspector設定値を引き継ぐ。
     */
    [FormerlySerializedAs("collisionVibrationHoldSeconds")]
    [SerializeField, Min(0f),
     Tooltip("HPが減少した後に最大振動を維持する秒数。レーダー送信間隔以上に設定する")]
    private float damageVibrationHoldSeconds = 1.5f;

    //==================================================
    // Radar data
    //==================================================

    /*
     * radarData[行, 列]
     *
     * 0～12行目：障害物
     * 13～15行目：自機と向き表示
     */
    private readonly int[,] radarData =
        new int[MatrixSize, MatrixSize];

    /*
     * 上下接近LEDへ送信する値。
     * それぞれ0～255。
     */
    private int lowerApproachValue = 0;
    private int upperApproachValue = 0;

    /*
     * 振動モーターへ送る値。
     *
     * 通常時：0
     * HP減少後：255
     */
    private int damageVibrationValue = 0;

    /*
     * この時刻までは、
     * HP減少による最大振動を出す。
     */
    private float damageVibrationUntilTime = -1f;

    private bool tagErrorDisplayed = false;

    //==================================================
    // Start
    //==================================================

    private void Start()
    {
        InitializeFixedRadarDirection();

        UpdateRadarData();
    }

    //==================================================
    // Fixed radar direction
    //==================================================

    /// <summary>
    /// ゲーム開始時の飛行機の前方向を、
    /// レーダーの固定方向として保存する。
    /// </summary>
    private void InitializeFixedRadarDirection()
    {
        if (airplane == null)
        {
            return;
        }

        /*
         * ゲーム開始時の飛行機の向きを取得する。
         *
         * forwardAngleOffsetもここで一度だけ反映する。
         */
        Vector3 initialForward =
            Quaternion.AngleAxis(
                forwardAngleOffset,
                Vector3.up
            ) * airplane.forward;

        /*
         * X、Z平面上のレーダーなので、
         * Y成分は使用しない。
         */
        initialForward.y = 0f;

        if (initialForward.sqrMagnitude < 0.0001f)
        {
            fixedRadarForward =
                Vector3.forward;
        }
        else
        {
            fixedRadarForward =
                initialForward.normalized;
        }

        hasFixedRadarForward = true;
    }

    //==================================================
    // Radar update
    //==================================================

    /// <summary>
    /// レーダー、上下接近情報、振動情報を更新する。
    /// </summary>
    private void UpdateRadarData()
    {
        ClearRadar();
        DrawAirplane();

        lowerApproachValue = 0;
        upperApproachValue = 0;

        /*
         * 振動モーターは通常時には停止させる。
         *
         * この後、HP減少後の保持時間内である場合だけ
         * 255へ変更する。
         */
        damageVibrationValue = 0;

        if (airplane == null)
        {
            Debug.LogWarning(
                "radarのAirplaneに飛行機のTransformを設定してください。",
                this
            );

            return;
        }

        float safeHorizontalRange =
            Mathf.Max(
                0.01f,
                radarHorizontalRange
            );

        float safeForwardRange =
            Mathf.Max(
                0.01f,
                radarRange
            );

        float safeVerticalRange =
            Mathf.Max(
                0.01f,
                verticalApproachRange
            );

        float safeVerticalHorizontalRange =
            Mathf.Max(
                0.01f,
                verticalObstacleHorizontalRange
            );

        /*
         * 海水面への接近度を
         * 下側LEDの値へ反映する。
         */
        UpdateSeaSurfaceApproach(
            safeVerticalRange
        );

        /*
         * レーダーの固定方向がまだ保存されていない場合は、
         * ここで保存を試みる。
         */
        if (!hasFixedRadarForward)
        {
            InitializeFixedRadarDirection();
        }

        if (!hasFixedRadarForward)
        {
            return;
        }

        /*
         * ゲーム開始時に保存した方向を使用する。
         *
         * airplane.forwardを毎回参照しないため、
         * 飛行機がY軸回転してもレーダーは回転しない。
         */
        Vector3 forward =
            fixedRadarForward;

        Vector3 right =
            Vector3.Cross(
                Vector3.up,
                forward
            ).normalized;

        GameObject[] obstacles;

        try
        {
            obstacles =
                GameObject.FindGameObjectsWithTag(
                    obstacleTag
                );
        }
        catch (UnityException)
        {
            if (!tagErrorDisplayed)
            {
                Debug.LogError(
                    $"Tag「{obstacleTag}」が登録されていません。",
                    this
                );

                tagErrorDisplayed = true;
            }

            return;
        }

        foreach (GameObject obstacle in obstacles)
        {
            if (obstacle == null)
            {
                continue;
            }

            Vector3 difference3D =
                obstacle.transform.position -
                airplane.position;

            /*
             * 飛行機の近くを上下方向に通る障害物だけ、
             * 上側・下側LEDの対象にする。
             */
            float horizontalDistance =
                new Vector2(
                    difference3D.x,
                    difference3D.z
                ).magnitude;

            if (
                horizontalDistance <=
                safeVerticalHorizontalRange
            )
            {
                Collider obstacleCollider =
                    obstacle.GetComponentInChildren<Collider>();

                float obstacleTopY =
                    obstacle.transform.position.y;

                float obstacleBottomY =
                    obstacle.transform.position.y;

                /*
                 * Colliderがある場合は、
                 * 障害物の中心ではなく上端・下端を使う。
                 */
                if (obstacleCollider != null)
                {
                    obstacleTopY =
                        obstacleCollider.bounds.max.y;

                    obstacleBottomY =
                        obstacleCollider.bounds.min.y;
                }

                float airplaneY =
                    airplane.position.y;

                //==================================================
                // 上側を独立して判定
                //==================================================

                /*
                 * 障害物の上端が飛行機より上にある場合は、
                 * 上側に障害物が存在する。
                 */
                if (obstacleTopY > airplaneY)
                {
                    /*
                     * 障害物全体が上にある場合：
                     * 飛行機から障害物の下端までの距離。
                     *
                     * 障害物が飛行機の高さまで重なっている場合：
                     * 距離を0として最大値255にする。
                     */
                    float upperDistance =
                        Mathf.Max(
                            0f,
                            obstacleBottomY -
                            airplaneY
                        );

                    int upperValue =
                        DistanceToBrightness(
                            upperDistance,
                            safeVerticalRange
                        );

                    upperApproachValue =
                        Mathf.Max(
                            upperApproachValue,
                            upperValue
                        );
                }

                //==================================================
                // 下側を独立して判定
                //==================================================

                /*
                 * 障害物の下端が飛行機より下にある場合は、
                 * 下側に障害物が存在する。
                 */
                if (obstacleBottomY < airplaneY)
                {
                    /*
                     * 障害物全体が下にある場合：
                     * 障害物の上端から飛行機までの距離。
                     *
                     * 障害物が飛行機の高さまで重なっている場合：
                     * 距離を0として最大値255にする。
                     */
                    float lowerDistance =
                        Mathf.Max(
                            0f,
                            airplaneY -
                            obstacleTopY
                        );

                    int lowerValue =
                        DistanceToBrightness(
                            lowerDistance,
                            safeVerticalRange
                        );

                    lowerApproachValue =
                        Mathf.Max(
                            lowerApproachValue,
                            lowerValue
                        );
                }
            }

            /*
             * X、Z平面レーダーへ障害物を追加する。
             */
            AddObstacleToHorizontalRadar(
                difference3D,
                forward,
                right,
                safeHorizontalRange,
                safeForwardRange
            );
        }

        //==================================================
        // HP減少時だけ振動
        //==================================================

        /*
         * AirplaneHpSliderからHP減少通知を受けた後だけ、
         * 指定した秒数の間、最大振動値255を送信する。
         *
         * 障害物へ近づいただけでは振動しない。
         */
        if (Time.time <= damageVibrationUntilTime)
        {
            damageVibrationValue = 255;
        }

        lowerApproachValue =
            Mathf.Clamp(
                lowerApproachValue,
                0,
                255
            );

        upperApproachValue =
            Mathf.Clamp(
                upperApproachValue,
                0,
                255
            );

        damageVibrationValue =
            Mathf.Clamp(
                damageVibrationValue,
                0,
                255
            );
    }

    //==================================================
    // Sea-surface approach
    //==================================================

    /// <summary>
    /// 海水面への接近度を下側の値へ反映する。
    /// </summary>
    private void UpdateSeaSurfaceApproach(
        float safeVerticalRange
    )
    {
        if (seaSurface == null)
        {
            return;
        }

        /*
         * 飛行機が海水面より上にいる場合：
         * 正の距離になる。
         *
         * 海水面以下の場合：
         * 最大値255にする。
         */
        float seaSurfaceDistance =
            airplane.position.y -
            seaSurface.position.y;

        int seaSurfaceValue;

        if (seaSurfaceDistance <= 0f)
        {
            seaSurfaceValue = 255;
        }
        else
        {
            seaSurfaceValue =
                DistanceToBrightness(
                    seaSurfaceDistance,
                    safeVerticalRange
                );
        }

        lowerApproachValue =
            Mathf.Max(
                lowerApproachValue,
                seaSurfaceValue
            );
    }

    //==================================================
    // Horizontal radar
    //==================================================

    /// <summary>
    /// 障害物をX、Z平面レーダーへ追加する。
    /// </summary>
    private void AddObstacleToHorizontalRadar(
        Vector3 difference3D,
        Vector3 forward,
        Vector3 right,
        float safeHorizontalRange,
        float safeForwardRange
    )
    {
        Vector3 difference2D =
            new Vector3(
                difference3D.x,
                0f,
                difference3D.z
            );

        if (difference2D.sqrMagnitude < 0.0001f)
        {
            return;
        }

        float localRight =
            Vector3.Dot(
                difference2D,
                right
            );

        float localForward =
            Vector3.Dot(
                difference2D,
                forward
            );

        /*
         * 飛行機の後方にある障害物は表示しない。
         */
        if (localForward < 0f)
        {
            return;
        }

        if (localForward > safeForwardRange)
        {
            return;
        }

        if (
            Mathf.Abs(localRight) >
            safeHorizontalRange
        )
        {
            return;
        }

        float horizontalRatio =
            Mathf.InverseLerp(
                -safeHorizontalRange,
                safeHorizontalRange,
                localRight
            );

        int column =
            Mathf.RoundToInt(
                horizontalRatio *
                (MatrixSize - 1)
            );

        if (mirrorHorizontal)
        {
            column =
                MatrixSize - 1 - column;
        }

        float forwardRatio =
            Mathf.InverseLerp(
                0f,
                safeForwardRange,
                localForward
            );

        int row =
            Mathf.RoundToInt(
                (1f - forwardRatio) *
                LastObstacleRow
            );

        row =
            Mathf.Clamp(
                row,
                0,
                LastObstacleRow
            );

        column =
            Mathf.Clamp(
                column,
                0,
                MatrixSize - 1
            );

        radarData[row, column] = 1;
    }

    //==================================================
    // Distance conversion
    //==================================================

    /// <summary>
    /// 距離を0～255の接近度へ変換する。
    ///
    /// 距離がrange以上：0
    /// 距離が0：255
    /// </summary>
    private int DistanceToBrightness(
        float distance,
        float range
    )
    {
        if (distance >= range)
        {
            return 0;
        }

        float ratio =
            1f - Mathf.Clamp01(
                distance / range
            );

        return Mathf.RoundToInt(
            ratio * 255f
        );
    }

    //==================================================
    // Matrix drawing
    //==================================================

    private void ClearRadar()
    {
        for (
            int row = 0;
            row < MatrixSize;
            row++
        )
        {
            for (
                int column = 0;
                column < MatrixSize;
                column++
            )
            {
                radarData[row, column] = 0;
            }
        }
    }

    private void DrawAirplane()
    {
        radarData[14, 7] = 1;
        radarData[14, 8] = 1;

        radarData[15, 7] = 1;
        radarData[15, 8] = 1;

        float headingAngle = 0f;

        if (airplane != null)
        {
            if (!hasFixedRadarForward)
            {
                InitializeFixedRadarDirection();
            }

            // 初期方向と同じモデル正面補正を適用し、水平面へ投影する。
            Vector3 currentForward =
                Quaternion.AngleAxis(forwardAngleOffset, Vector3.up) *
                airplane.forward;
            currentForward.y = 0f;

            if (hasFixedRadarForward && currentForward.sqrMagnitude > 0.0001f)
            {
                headingAngle = Vector3.SignedAngle(
                    fixedRadarForward,
                    currentForward.normalized,
                    Vector3.up
                );
            }
        }

        // 設定の順序が逆でも、判定の境界が逆転しないよう補正する。
        float frontThreshold = Mathf.Clamp(headingFrontThreshold, 0.1f, 179f);
        float sideThreshold = Mathf.Clamp(headingSideThreshold, frontThreshold, 179f);
        float rearThreshold = Mathf.Clamp(headingRearThreshold, sideThreshold, 180f);
        float absoluteAngle = Mathf.Abs(headingAngle);

        if (absoluteAngle < frontThreshold)
        {
            // 正面：②・③。
            SetHeadingPixel(13, 7);
            SetHeadingPixel(13, 8);
            return;
        }

        bool facingRight = headingAngle > 0f;
        int column = facingRight ? 9 : 6;

        if (absoluteAngle < sideThreshold)
        {
            // 左斜め前：①、右斜め前：④。
            SetHeadingPixel(13, column);
        }
        else if (absoluteAngle < rearThreshold)
        {
            // 左横：⑤、右横：⑥。
            SetHeadingPixel(14, column);
        }
        else
        {
            // 左後ろ寄り：⑦、右後ろ寄り：⑧。
            SetHeadingPixel(15, column);
        }
    }

    private void SetHeadingPixel(int row, int column)
    {
        // 岩の表示と同じ左右反転設定を使用する。
        if (mirrorHorizontal)
        {
            column = MatrixSize - 1 - column;
        }

        radarData[row, column] = 1;
    }

    //==================================================
    // Damage vibration notification
    //==================================================

    /// <summary>
    /// 飛行機のHPが実際に減少したときに、
    /// AirplaneHpSliderから呼び出す。
    /// </summary>
    public void NotifyDamage()
    {
        /*
         * 振動時間が0の場合は振動させない。
         */
        if (damageVibrationHoldSeconds <= 0f)
        {
            damageVibrationUntilTime = -1f;
            damageVibrationValue = 0;

            return;
        }

        damageVibrationUntilTime =
            Time.time +
            damageVibrationHoldSeconds;

        /*
         * 次にGetRadarData()が呼ばれる前でも、
         * 現在の振動値を最大にしておく。
         */
        damageVibrationValue = 255;

        Debug.Log(
            "[VIBRATION] HP減少による振動を開始しました。" +
            $" HoldSeconds={damageVibrationHoldSeconds}",
            this
        );
    }

    //==================================================
    // Pack and get radar data
    //==================================================

    /// <summary>
    /// 8個のレーダー値と1個の接近・振動情報を返す。
    ///
    /// 戻り値：
    /// [0]～[7] レーダーデータ
    /// [8]      下側・上側・HP減少時の振動を圧縮した値
    /// </summary>
    public uint[] GetRadarData()
    {
        UpdateRadarData();

        uint[] packedData =
            new uint[TransmitWordCount];

        /*
         * 16×16のレーダーを8個のuintへ圧縮する。
         */
        for (
            int row = 0;
            row < MatrixSize;
            row++
        )
        {
            for (
                int column = 0;
                column < MatrixSize;
                column++
            )
            {
                int index =
                    row * MatrixSize +
                    column;

                int uintIndex =
                    index / 32;

                int bitIndex =
                    index % 32;

                if (radarData[row, column] == 1)
                {
                    packedData[uintIndex] |=
                        1u << bitIndex;
                }
            }
        }

        /*
         * 9個目へ3つの0～255を圧縮する。
         *
         * bit 0～7   ：下側接近度
         * bit 8～15  ：上側接近度
         * bit 16～23 ：HP減少時の振動強度
         */
        packedData[RadarWordCount] =
            PackApproachData(
                lowerApproachValue,
                upperApproachValue,
                damageVibrationValue
            );

        return packedData;
    }

    /// <summary>
    /// 3個の0～255を1個のuintへ圧縮する。
    /// </summary>
    private uint PackApproachData(
        int lowerValue,
        int upperValue,
        int vibrationValue
    )
    {
        uint lower =
            (uint)Mathf.Clamp(
                lowerValue,
                0,
                255
            );

        uint upper =
            (uint)Mathf.Clamp(
                upperValue,
                0,
                255
            );

        uint vibration =
            (uint)Mathf.Clamp(
                vibrationValue,
                0,
                255
            );

        return lower |
               (upper << 8) |
               (vibration << 16);
    }

    //==================================================
    // Getters
    //==================================================

    public int GetLowerApproachValue()
    {
        return lowerApproachValue;
    }

    public int GetUpperApproachValue()
    {
        return upperApproachValue;
    }

    public int GetDamageVibrationValue()
    {
        return damageVibrationValue;
    }

    /*
     * 以前のコードとの互換性を保つための取得メソッド。
     */
    public int GetObstacleApproachValue()
    {
        return damageVibrationValue;
    }

    public int[,] GetRadarMatrix()
    {
        UpdateRadarData();

        int[,] copiedData =
            new int[MatrixSize, MatrixSize];

        for (
            int row = 0;
            row < MatrixSize;
            row++
        )
        {
            for (
                int column = 0;
                column < MatrixSize;
                column++
            )
            {
                copiedData[row, column] =
                    radarData[row, column];
            }
        }

        return copiedData;
    }
}
