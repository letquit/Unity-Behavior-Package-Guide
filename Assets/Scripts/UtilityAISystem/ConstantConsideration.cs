using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 常量考量因素
    /// 
    /// 核心用途：
    ///   1. 作为 Action 的基础优先级/偏置值（Bias）
    ///   2. 在调试时临时替换动态 Consideration，隔离问题变量
    ///   3. 为纯数据驱动的 AI 配置提供静态权重锚点
    /// 
    /// 示例场景：
    ///   "Idle" 动作绑定 ConstantConsideration(0.1)
    ///   → 确保 Idle 永远有最低效用分，避免 AI 在无目标时完全停滞
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Considerations/Constant")]
    public class ConstantConsideration : Consideration
    {
        [Tooltip("固定效用分值，建议范围 [0, 1]")]
        [Range(0f, 1f)] // ✅ 编辑器层面约束，防止误配超范围值
        public float value;

        /// <summary>
        /// 忽略 context，直接返回预设常量
        /// 
        /// ⚡ 性能特征：零 GC、零分支、零内存访问
        /// 是所有 Consideration 中开销最小的实现
        /// </summary>
        public override float Evaluate(Context context) => value;
    }
}