using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 曲线考量因素（Curve Consideration）
    /// 
    /// 核心职责：
    ///   将 Context 中的原始数值通过 AnimationCurve 映射为 [0,1] 效用分。
    ///   这是 Utility AI 中表达"非线性偏好"的标准方式。
    /// 
    /// 典型用途：
    ///   - 距离越近攻击欲望越强（反比曲线）
    ///   - 血量低于 30% 时逃跑欲望急剧上升（S型/阶梯曲线）
    ///   - 弹药在 20%-80% 之间时无所谓，两端敏感（U型曲线）
    /// 
    /// 设计约定：
    ///   - 输出始终钳制在 [0,1]，保证多因子聚合时不会溢出
    ///   - contextKey 为字符串键，要求 Context.GetData<T> 支持类型安全读取
    ///   - Reset() 提供合理的默认曲线，新建资产即可用
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Considerations/CurveConsideration")]
    public class CurveConsideration : Consideration
    {
        [Tooltip("效用响应曲线，X轴为输入值，Y轴为效用分 [0,1]")]
        public AnimationCurve curve;

        [Tooltip("Context 中数据源的键名")]
        public string contextKey;

        /// <summary>
        /// 评估当前上下文下的效用分
        /// 
        /// 执行流程：
        ///   1. 从 Context 中按 key 读取原始浮点值
        ///   2. 将原始值作为 X 坐标查询 AnimationCurve
        ///   3. 将曲线输出钳制到 [0,1] 后返回
        /// 
        /// ⚠️ 性能特征：
        ///   AnimationCurve.Evaluate 内部执行二分查找 + 三次插值，
        ///   时间复杂度 O(log n)，n 为关键帧数量。
        ///   对于 ≤10 个关键帧的典型配置，单次调用约 50-100ns，
        ///   在每帧数十次评估的场景下完全可接受。
        /// </summary>
        public override float Evaluate(Context context)
        {
            // 从上下文中获取原始输入值
            float inputValue = context.GetData<float>(contextKey);

            // 通过曲线映射得到原始效用分
            float utility = curve.Evaluate(inputValue);

            // ✅ 防御性钳制：AnimationCurve 在关键帧范围外可能 extrapolate 出超范围值
            // 即使曲线编辑器中看起来 Y 值都在 [0,1]，切线过冲仍可能导致瞬时超限
            return Mathf.Clamp01(utility);
        }

        /// <summary>
        /// Unity 编辑器回调：资产首次创建或点击 Reset 时调用
        /// 
        /// 提供一条"线性衰减"默认曲线：
        ///   X=0 → Y=1（输入最小时效用最高）
        ///   X=1 → Y=0（输入最大时效用最低）
        /// 
        /// 这条默认曲线适用于最常见的"距离越近越好"场景，
        /// 确保新建资产后无需立即配置即可参与调试。
        /// </summary>
        private void Reset()
        {
            curve = new AnimationCurve(
                new Keyframe(0f, 1f),   // At normalized distance 0, utility is 1
                new Keyframe(1f, 0f)    // At normalized distance 1, utility is 0
            );
        }
    }
}