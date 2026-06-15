using System.Collections.Generic;
using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 复合考量因素（Composite Consideration）
    /// 
    /// 核心职责：
    ///   将 List<Consideration> 中的多个子评分通过指定运算聚合为单一 [0,1] 效用分。
    ///   支持 Average / Multiply / Add / Subtract / Divide / Max / Min 七种运算模式。
    /// 
    /// 设计定位：
    ///   - 它是构建层次化效用函数的"胶水层"
    ///   - 使策划能在 Inspector 中自由组合基础曲线，表达复合条件
    ///   - 自身也是 Consideration 子类，支持无限嵌套（但建议不超过2层）
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Considerations/CompositeConsideration")]
    public class CompositeConsideration : Consideration
    {
        /// <summary>
        /// 聚合运算类型枚举
        /// 
        /// 语义映射：
        ///   Max      → 逻辑 OR（任一条件满足即可）
        ///   Multiply → 逻辑 AND（所有条件都必须满足，配合 allMustBeNonZero）
        ///   Average  → 综合权衡（多因子平衡评估）
        ///   Add      → 累加奖励（多个加分项叠加）
        ///   Min      → 瓶颈约束（取最短板）
        ///   Subtract → 惩罚扣减（慎用，可能产生负值）
        ///   Divide   → 比率调节（慎用，对输入顺序敏感）
        /// </summary>
        public enum OperationType { Average, Multiply, Add, Subtract, Divide, Max, Min }

        [Tooltip("若任一子项评估为0则立即短路返回0。适用于 Multiply/Min 的硬约束语义")]
        public bool allMustBeNonZero = true;

        [Tooltip("聚合运算方式，默认 Max 表示'任一子项高分即高分'")]
        public OperationType operation = OperationType.Max;

        [Tooltip("参与聚合的子考量因素列表，支持嵌套 CompositeConsideration")]
        public List<Consideration> considerations;

        /// <summary>
        /// 评估复合效用分
        /// 
        /// 执行流程：
        ///   1. 空列表防护 → 返回 0
        ///   2. 取首个元素作为初始 result
        ///   3. 从 i=1 开始遍历剩余元素，按 operation 逐步聚合
        ///   4. 每步检查 allMustBeNonZero 短路
        ///   5. 最终 Clamp01 保证输出契约
        /// 
        /// ⚠️ Average 运算注意：
        ///   当前使用增量平均 (result + value) / 2，
        ///   这在元素 >2 时不是真正的算术平均（早期元素权重被衰减），
        ///   但在 Utility AI 中常被有意用作"近期优先"的平滑策略。
        ///   若需严格算术平均，应改为累加后除以 Count。
        /// </summary>
        public override float Evaluate(Context context)
        {
            // ✅ 空列表防护：无子项时返回0，避免下游异常
            if (considerations == null || considerations.Count == 0) return 0f;

            // 以第一个子项的评估值作为聚合起点
            float result = considerations[0].Evaluate(context);

            // ✅ 首元素短路检查
            if (result == 0f && allMustBeNonZero) return 0f;
            
            // 💡 Suggestion: Only 2 Considerations per Composite
            // 嵌套过深会导致评分曲线不可预测且难以调试
            for (int i = 1; i < considerations.Count; i++)
            {
                float value = considerations[i].Evaluate(context);

                // ✅ 短路优化：allMustBeNonZero 模式下，任一零值立即终止
                // 这对 Multiply 尤为重要——避免后续无意义的乘法运算
                if (value == 0f && allMustBeNonZero) return 0f;

                switch (operation)
                {
                    case OperationType.Average:
                        // ⚠️ 增量平均：(a+b)/2 再与 c 平均 ≠ (a+b+c)/3
                        // 实际效果是越靠后的元素权重越大，类似指数移动平均
                        result = (result + value) / 2;
                        break;

                    case OperationType.Multiply:
                        // 乘法天然具有 AND 语义：任一因子趋近0则结果趋近0
                        result *= value;
                        break;

                    case OperationType.Add:
                        // 加法可能超出 [0,1]，依赖末尾 Clamp01 兜底
                        result += value;
                        break;

                    case OperationType.Subtract:
                        // ⚠️ 可能产生负值，Clamp01 会将其截断为0
                        result -= value;
                        break;

                    case OperationType.Divide:
                        // ✅ 除零防护：除数为0时保持原值不变
                        result = value != 0 ? result / value : result;
                        break;

                    case OperationType.Max:
                        // OR 语义：取最高分，忽略低分
                        result = Mathf.Max(result, value);
                        break;

                    case OperationType.Min:
                        // 瓶颈语义：取最低分，高分无意义
                        result = Mathf.Min(result, value);
                        break;
                }
            }

            // ✅ 输出钳制：Add/Subtract/Divide 可能超出 [0,1]
            // 这是复合运算对外的一致契约，保证下游聚合不会溢出
            return Mathf.Clamp01(result);
        }
    }
}