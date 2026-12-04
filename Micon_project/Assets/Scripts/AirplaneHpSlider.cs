using UnityEngine;
using UnityEngine.UI;

public class AirplaneHpSlider : MonoBehaviour
{
    //==================================================
    // UI
    //==================================================

    [Header("UI")]

    [SerializeField]
    private Slider hpSlider;

    [SerializeField]
    private Image fillImage;

    [SerializeField]
    private RawImage airplaneRawImage;

    //==================================================
    // Fill colors
    //==================================================

    [Header("Fill Colors")]

    [SerializeField]
    private Color normalColor =
        Color.green;

    [SerializeField]
    private Color cautionColor =
        Color.yellow;

    [SerializeField]
    private Color dangerColor =
        Color.red;

    //==================================================
    // Airplane images
    //==================================================

    [Header("Airplane Images")]

    [SerializeField]
    private Texture normalTexture;

    [SerializeField]
    private Texture cautionTexture;

    [SerializeField]
    private Texture dangerTexture;

    //==================================================
    // Damage effects
    //==================================================

    [Header("Damage Effects")]

    [SerializeField]
    private GameObject smokeEffect;

    [SerializeField]
    private GameObject fireEffect;

    //==================================================
    // Damage vibration
    //==================================================

    [Header("Damage Vibration")]

    [SerializeField,
     Tooltip("HPが減少したときの振動を管理するradarコンポーネント")]
    private radar radarScript;

    //==================================================
    // Game manager
    //==================================================

    [Header("Game Manager")]

    [SerializeField]
    private GameManager gameManager;

    //==================================================
    // HP
    //==================================================

    [Header("HP Settings")]

    [SerializeField, Min(1)]
    private int hp_max = 1000;

    [SerializeField, Min(0)]
    private int hp_min = 0;

    [SerializeField, Min(0)]
    private int hp_danger_threshold = 200;

    [SerializeField, Min(0)]
    private int hp_caution_threshold = 500;

    private int hp_now = 1000;

    //==================================================
    // Start
    //==================================================

    private void Start()
    {
        // 現在HP・Sliderの初期化より先に機体性能を適用する。
        AirplanePerformance performance = AirplaneSelection.GetSelectedPerformance();
        hp_max = performance.MaxHp;
        hp_min = 0;
        hp_caution_threshold = Mathf.RoundToInt(hp_max * 0.5f);
        hp_danger_threshold = Mathf.RoundToInt(hp_max * 0.2f);

        /*
         * 最大HPより最小HPが大きくならないようにする。
         */
        hp_max =
            Mathf.Max(
                1,
                hp_max
            );

        hp_min =
            Mathf.Clamp(
                hp_min,
                0,
                hp_max
            );

        hp_caution_threshold =
            Mathf.Clamp(
                hp_caution_threshold,
                hp_min,
                hp_max
            );

        hp_danger_threshold =
            Mathf.Clamp(
                hp_danger_threshold,
                hp_min,
                hp_caution_threshold
            );

        hp_now = hp_max;

        if (hpSlider == null)
        {
            hpSlider =
                GetComponent<Slider>();
        }

        if (hpSlider != null)
        {
            hpSlider.minValue =
                hp_min;

            hpSlider.maxValue =
                hp_max;
        }
        else
        {
            Debug.LogError(
                "AirplaneHpSliderにSliderが" +
                "設定されていません。",
                this
            );
        }

        /*
         * 最初はエフェクトを非表示にする。
         */
        if (smokeEffect != null)
        {
            smokeEffect.SetActive(
                false
            );
        }

        if (fireEffect != null)
        {
            fireEffect.SetActive(
                false
            );
        }

        if (radarScript == null)
        {
            Debug.LogWarning(
                "AirplaneHpSliderのRadar Scriptが" +
                "設定されていません。" +
                " HPが減少しても振動できません。",
                this
            );
        }

        if (gameManager == null)
        {
            Debug.LogWarning(
                "AirplaneHpSliderのGame Managerが" +
                "設定されていません。",
                this
            );
        }

        UpdateHpUI();
    }

    //==================================================
    // HP UI
    //==================================================

    /// <summary>
    /// 現在のHPに合わせて、
    /// UI、画像、エフェクトを更新する。
    /// </summary>
    private void UpdateHpUI()
    {
        if (hpSlider != null)
        {
            hpSlider.value =
                hp_now;
        }

        float hpRate =
            hp_max > 0
                ? (float)hp_now /
                  hp_max
                : 0f;

        float dangerRate =
            hp_max > 0
                ? (float)hp_danger_threshold /
                  hp_max
                : 0f;

        float cautionRate =
            hp_max > 0
                ? (float)hp_caution_threshold /
                  hp_max
                : 0f;

        if (hpRate <= dangerRate)
        {
            // 危険状態
            if (fillImage != null)
            {
                fillImage.color =
                    dangerColor;
            }

            if (
                airplaneRawImage != null &&
                dangerTexture != null
            )
            {
                airplaneRawImage.texture =
                    dangerTexture;
            }

            if (smokeEffect != null)
            {
                smokeEffect.SetActive(
                    true
                );
            }

            if (fireEffect != null)
            {
                fireEffect.SetActive(
                    true
                );
            }
        }
        else if (hpRate <= cautionRate)
        {
            // 注意状態
            if (fillImage != null)
            {
                fillImage.color =
                    cautionColor;
            }

            if (
                airplaneRawImage != null &&
                cautionTexture != null
            )
            {
                airplaneRawImage.texture =
                    cautionTexture;
            }

            if (smokeEffect != null)
            {
                smokeEffect.SetActive(
                    true
                );
            }

            if (fireEffect != null)
            {
                fireEffect.SetActive(
                    false
                );
            }
        }
        else
        {
            // 通常状態
            if (fillImage != null)
            {
                fillImage.color =
                    normalColor;
            }

            if (
                airplaneRawImage != null &&
                normalTexture != null
            )
            {
                airplaneRawImage.texture =
                    normalTexture;
            }

            if (smokeEffect != null)
            {
                smokeEffect.SetActive(
                    false
                );
            }

            if (fireEffect != null)
            {
                fireEffect.SetActive(
                    false
                );
            }
        }
    }

    //==================================================
    // Damage
    //==================================================

    /// <summary>
    /// 飛行機のHPを減少させる。
    ///
    /// HPが実際に減少した場合だけ、
    /// radarへ振動開始を通知する。
    /// </summary>
    public void Damage(
        int damage
    )
    {
        /*
         * 0以下のダメージでは、
         * HPも振動状態も変更しない。
         */
        if (damage <= 0)
        {
            return;
        }

        /*
         * HPがすでに最小値の場合は、
         * それ以上減少しないため振動もさせない。
         */
        if (hp_now <= hp_min)
        {
            return;
        }

        int previousHp =
            hp_now;

        hp_now -=
            damage;

        hp_now =
            Mathf.Clamp(
                hp_now,
                hp_min,
                hp_max
            );

        /*
         * HPが実際に減少した場合だけ、
         * 振動モーターの動作を通知する。
         */
        if (hp_now < previousHp)
        {
            if (radarScript != null)
            {
                radarScript.NotifyDamage();
            }
            else
            {
                Debug.LogWarning(
                    "AirplaneHpSliderのRadar Scriptが" +
                    "設定されていないため、" +
                    "HP減少時の振動を開始できません。",
                    this
                );
            }

            Debug.Log(
                $"HPが減少しました。" +
                $" HP: {previousHp} → {hp_now}" +
                $" Damage: {damage}",
                this
            );
        }

        UpdateHpUI();

        /*
         * HPが最小値になったら、
         * リザルト画面へ移動する。
         */
        if (hp_now <= hp_min)
        {
            if (gameManager != null)
            {
                gameManager.FinishGame();
            }
            else
            {
                Debug.LogWarning(
                    "Game Managerが設定されていないため、" +
                    "ゲーム終了処理を実行できません。",
                    this
                );
            }
        }
    }

    //==================================================
    // Heal
    //==================================================

    /// <summary>
    /// 飛行機のHPを回復する。
    /// 回復時には振動させない。
    /// </summary>
    public void Heal(
        int heal
    )
    {
        if (heal <= 0)
        {
            return;
        }

        hp_now +=
            heal;

        hp_now =
            Mathf.Clamp(
                hp_now,
                hp_min,
                hp_max
            );

        UpdateHpUI();
    }

    //==================================================
    // Getters
    //==================================================

    /// <summary>
    /// 現在のHPを取得する。
    /// </summary>
    public int GetCurrentHp()
    {
        return hp_now;
    }

    /// <summary>
    /// 最大HPを取得する。
    /// </summary>
    public int GetMaxHp()
    {
        return hp_max;
    }

    /// <summary>
    /// 最小HPを取得する。
    /// </summary>
    public int GetMinHp()
    {
        return hp_min;
    }
}
