using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class Airplane : MonoBehaviour
{
    //==================================================
    // Movement control mode
    //==================================================

    /// <summary>
    /// 飛行機の位置を変更する方法。
    /// </summary>
    private enum MovementControlMode
    {
        [InspectorName("Transform制御（従来方式）")]
        Transform,

        [InspectorName("Rigidbody制御（推奨）")]
        Rigidbody
    }

    [Header("Movement Control")]

    [SerializeField,
     Tooltip(
         "Transform制御：従来どおりUpdateでtransform.positionを変更する\n" +
         "Rigidbody制御：FixedUpdateでRigidbody.MovePositionを使用する"
     )]
    private MovementControlMode movementControlMode =
        MovementControlMode.Rigidbody;

    [SerializeField,
     Tooltip("位置と回転の制御に使用するRigidbody")]
    private Rigidbody airplaneRigidbody;


    //==================================================
    // Rotation
    //==================================================

    private float rotation_x;
    private float rotation_y;
    private float rotation_z;


    //==================================================
    // Movement
    //==================================================

    private float move_x;
    private float move_y;
    private float move_z;

    [Header("Movement Speed")]

    [SerializeField,
     Tooltip("X軸回転をY方向移動へ変換するときの倍率")]
    private float move_x_adjustment = 0.3f;

    [SerializeField,
     Tooltip("Y軸回転をX方向移動へ変換するときの倍率")]
    private float move_y_adjustment = 0.3f;

    [SerializeField,
     Tooltip("Z軸回転をZ方向移動へ変換するときの倍率")]
    private float move_z_adjustment = 0f;


    [Header("Movement Threshold")]

    [SerializeField, Min(0f),
     Tooltip("X軸回転による移動を開始する角度")]
    private float rotation_x_move_threshold = 1f;

    [SerializeField, Min(0f),
     Tooltip("Y軸回転による移動を開始する角度")]
    private float rotation_y_move_threshold = 1f;

    [SerializeField, Min(0f),
     Tooltip("Z軸回転による移動を開始する角度")]
    private float rotation_z_move_threshold = 1f;


    //==================================================
    // HP
    //==================================================

    [Header("HP")]

    [SerializeField,
     Tooltip("飛行機のHPを管理するAirplaneHpSlider")]
    private AirplaneHpSlider airplaneHpSlider;


    //==================================================
    // Awake
    //==================================================

    private void Awake()
    {
        /*
         * Inspectorで未設定の場合は、
         * 同じGameObjectにあるRigidbodyを取得する。
         */
        if (airplaneRigidbody == null)
        {
            airplaneRigidbody =
                GetComponent<Rigidbody>();
        }

        if (airplaneRigidbody == null)
        {
            Debug.LogError(
                "AirplaneにはRigidbodyが必要です。",
                this
            );

            enabled = false;
            return;
        }

        /*
         * ControlFromSensor側でもInterpolateを設定しているが、
         * Airplane側でも同じ設定にしておく。
         */
        airplaneRigidbody.interpolation =
            RigidbodyInterpolation.Interpolate;
    }


    //==================================================
    // Start
    //==================================================

    private void Start()
    {
        rotation_x = 0f;
        rotation_y = 0f;
        rotation_z = 0f;

        move_x = 0f;
        move_y = 0f;
        move_z = 0f;

        if (airplaneHpSlider == null)
        {
            Debug.LogWarning(
                "AirplaneのAirplane HP Sliderが" +
                "設定されていません。",
                this
            );
        }

        Debug.Log(
            "飛行機の移動制御方式: " +
            movementControlMode,
            this
        );
    }


    //==================================================
    // Update
    //==================================================

    private void Update()
    {
        /*
         * 現在の飛行機の回転角度を取得する。
         */
        SetMyRotation();

        /*
         * 現在の回転角度から移動量を計算する。
         *
         * Transform制御とRigidbody制御のどちらでも、
         * 移動量の計算方法は同じ。
         */
        CalculateMovement();

        /*
         * Transform制御の場合は、
         * 従来どおりUpdate内で移動する。
         */
        if (
            movementControlMode ==
            MovementControlMode.Transform
        )
        {
            MoveByTransform();
        }
    }


    //==================================================
    // FixedUpdate
    //==================================================

    private void FixedUpdate()
    {
        /*
         * Rigidbody制御の場合だけ、
         * 物理更新のタイミングで位置を変更する。
         */
        if (
            movementControlMode !=
            MovementControlMode.Rigidbody
        )
        {
            return;
        }

        MoveByRigidbody();
    }


    //==================================================
    // Trigger
    //==================================================

    /// <summary>
    /// 飛行機がTriggerへ侵入したときの処理。
    /// </summary>
    private void OnTriggerEnter(
        Collider other
    )
    {
        if (other == null)
        {
            return;
        }

        Debug.Log(
            "Triggerに入りました: " +
            other.gameObject.name,
            this
        );

        /*
         * 接触したCollider自身から
         * Stoneを取得する。
         */
        Stone stone =
            other.GetComponent<Stone>();

        /*
         * ColliderがStone本体の子オブジェクトに
         * 付いている場合は、親から取得する。
         */
        if (stone == null)
        {
            stone =
                other.GetComponentInParent<Stone>();
        }

        /*
         * Stoneではないオブジェクトとの接触なら、
         * これ以降の処理は行わない。
         */
        if (stone == null)
        {
            return;
        }

        /*
         * 岩に設定されている
         * ダメージ量を取得する。
         */
        int damage =
            stone.GetDamage();

        /*
         * HPを減少させる。
         *
         * HP減少時の振動通知は、
         * AirplaneHpSlider.Damage()の中で行う。
         */
        if (airplaneHpSlider != null)
        {
            airplaneHpSlider.Damage(
                damage
            );
        }
        else
        {
            Debug.LogWarning(
                "Airplane HP Sliderが設定されていないため、" +
                "HPを減少できません。",
                this
            );
        }

        Debug.Log(
            $"岩に衝突しました。" +
            $" ダメージ: {damage}",
            this
        );

        /*
         * 衝突した岩を削除する。
         */
        Destroy(
            stone.gameObject
        );
    }


    //==================================================
    // Rotation
    //==================================================

    /// <summary>
    /// 現在の飛行機の回転角度を取得する。
    /// </summary>
    private void SetMyRotation()
    {
        Quaternion currentRotation;

        /*
         * Rigidbody制御時は、
         * Rigidbodyが保持している物理上の回転を取得する。
         *
         * Transform制御時は、
         * 従来どおりTransformの回転を取得する。
         */
        if (
            movementControlMode ==
                MovementControlMode.Rigidbody &&
            airplaneRigidbody != null
        )
        {
            currentRotation =
                airplaneRigidbody.rotation;
        }
        else
        {
            currentRotation =
                transform.rotation;
        }

        Vector3 rotation =
            currentRotation.eulerAngles;

        rotation_x =
            Mathf.DeltaAngle(
                0f,
                rotation.x
            );

        rotation_y =
            Mathf.DeltaAngle(
                0f,
                rotation.y
            );

        rotation_z =
            Mathf.DeltaAngle(
                0f,
                rotation.z
            );
    }


    //==================================================
    // Movement calculation
    //==================================================

    /// <summary>
    /// 現在の回転角度から、
    /// X・Y・Z方向の移動量を計算する。
    /// </summary>
    private void CalculateMovement()
    {
        /*
         * X軸回転によって、
         * 飛行機をY軸方向へ移動させる。
         */
        if (
            Mathf.Abs(rotation_x) >
            rotation_x_move_threshold
        )
        {
            move_y =
                rotation_x *
                move_x_adjustment *
                -1f;
        }
        else
        {
            move_y = 0f;
        }

        /*
         * Y軸回転によって、
         * 飛行機をX軸方向へ移動させる。
         */
        if (
            Mathf.Abs(rotation_y) >
            rotation_y_move_threshold
        )
        {
            move_x =
                rotation_y *
                move_y_adjustment;
        }
        else
        {
            move_x = 0f;
        }

        /*
         * 現在はZ軸回転によるZ方向移動を
         * 使用していないため0にする。
         */
        move_z = 0f;

        /*
         * Z軸回転による移動を使用する場合は、
         * 上のmove_z = 0fを削除して、
         * 次の処理を有効にする。
         */
        /*
        if (
            Mathf.Abs(rotation_z) >
            rotation_z_move_threshold
        )
        {
            move_z =
                rotation_z *
                move_z_adjustment;
        }
        else
        {
            move_z = 0f;
        }
        */
    }


    //==================================================
    // Transform movement
    //==================================================

    /// <summary>
    /// 従来方式でTransformの位置を直接変更する。
    /// </summary>
    private void MoveByTransform()
    {
        Vector3 move =
            new Vector3(
                move_x,
                move_y,
                move_z
            );

        transform.position +=
            move *
            Time.deltaTime;
    }


    //==================================================
    // Rigidbody movement
    //==================================================

    /// <summary>
    /// Rigidbody.MovePositionを使用して位置を変更する。
    /// </summary>
    private void MoveByRigidbody()
    {
        if (airplaneRigidbody == null)
        {
            return;
        }

        Vector3 move =
            new Vector3(
                move_x,
                move_y,
                move_z
            );

        Vector3 nextPosition =
            airplaneRigidbody.position +
            move *
            Time.fixedDeltaTime;

        airplaneRigidbody.MovePosition(
            nextPosition
        );
    }


    //==================================================
    // Public methods
    //==================================================

    /// <summary>
    /// 現在Transform制御かどうかを取得する。
    /// </summary>
    public bool IsTransformControl()
    {
        return
            movementControlMode ==
            MovementControlMode.Transform;
    }

    /// <summary>
    /// 現在Rigidbody制御かどうかを取得する。
    /// </summary>
    public bool IsRigidbodyControl()
    {
        return
            movementControlMode ==
            MovementControlMode.Rigidbody;
    }
}