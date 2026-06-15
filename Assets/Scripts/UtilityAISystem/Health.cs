using UnityEngine;

namespace UtilityAI 
{
    /// <summary>
    /// 生命值组件
    /// 
    /// 核心职责：
    ///   1. 管理实体的当前/最大生命值
    ///   2. 提供归一化血量接口，供 Utility AI 评分使用
    ///   3. 处理伤害与治疗的基础数值逻辑
    /// </summary>
    public class Health : MonoBehaviour 
    {
        // === 配置与状态 ===

        [Tooltip("最大生命值")]
        public float maxHealth = 100;

        /// <summary>
        /// 当前生命值
        /// ⚠️ 注意：字段名为大写 Current，不符合 C# 私有字段命名规范
        /// 且为 public 暴露，外部可直接绕过 Heal/TakeDamage 修改，破坏封装性
        /// </summary>
        public float Current;

        /// <summary>
        /// 归一化血量 [0, 1]
        /// 
        /// ✅ Utility AI 核心接口：
        /// 评分曲线（如 AnimationCurve、ResponseCurve）通常以 [0,1] 为输入域
        /// 例如：normalizedHealth=0.2 时，"SeekHealing" 动作的效用分可能为 0.9
        /// 
        /// ⚠️ 潜在风险：若 maxHealth 为 0，将产生除零异常（返回 Infinity/NaN）
        /// </summary>
        public float normalizedHealth => Current / maxHealth;

        void Start() 
        {
            // 初始化满血
            // ⚠️ 注意：如果外部在 Awake 中已读取 Current，此时值仍为 0
            Current = maxHealth;
        }
        
        /// <summary>
        /// 治疗：增加当前血量
        /// ⚠️ 缺少上限钳制：Current 可能超过 maxHealth
        /// </summary>
        public void Heal(float value) 
        {
            Current += value;
        }

        /// <summary>
        /// 受伤：扣除血量并检查死亡
        /// ⚠️ 缺少下限钳制：Current 可能变为负数
        /// </summary>
        public void TakeDamage(float damage) 
        {
            Current -= damage;

            // 死亡判定：仅在血量降至 0 及以下时触发一次
            // ⚠️ 隐患：若 TakeDamage 被连续调用，Die() 可能被重复执行
            if (Current <= 0) 
            {
                Die();
            }
        }

        /// <summary>
        /// 死亡处理
        /// 当前为空实现（Destroy 被注释），预留扩展点
        /// 实际项目中应包含：播放死亡动画、禁用碰撞体、通知 AI Brain 停止决策等
        /// </summary>
        void Die() 
        {
            // Destroy(gameObject);
        }
    }
}