using System;
using UnityEngine;
using UnityUtils; // 提供 InRangeOf / With(y:) 等 Transform/Vector3 扩展方法

namespace UtilityAI
{
    /// <summary>
    /// 范围检测考量因素（In-Range Consideration）
    /// 
    /// 核心职责：
    ///   1. 确保感知系统正在追踪指定 targetTag（懒注册）
    ///   2. 检查最近目标是否在 maxDistance + maxAngle 定义的扇形区域内
    ///   3. 若在范围内，将水平距离归一化后通过曲线映射为 [0,1] 效用分
    ///   4. 若不在范围内或无目标，直接返回 0
    /// 
    /// ⚠️ 架构注意：
    ///   Evaluate 中包含 sensor.targetTags.Add 副作用，
    ///   违反了"评估应为纯函数"的理想原则，但换取了配置便利性。
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Considerations/InRangeConsideration")]
    public class InRangeConsideration : Consideration
    {
        [Tooltip("最大有效距离（米），超出此距离效用为0")]
        public float maxDistance = 10f;

        [Tooltip("最大有效角度（度），以Agent正前方为轴线的扇形半角")]
        public float maxAngle = 360f;

        [Tooltip("感知系统中目标对象的Tag标识")]
        public string targetTag = "Target";

        [Tooltip("距离-效用响应曲线，X轴为归一化距离[0,1]，Y轴为效用分[0,1]")]
        public AnimationCurve curve;

        /// <summary>
        /// 评估当前上下文中"目标在范围内"的效用分
        /// 
        /// 执行流程：
        ///   懒注册Tag → 获取最近目标 → 范围布尔检测 → 距离归一化 → 曲线映射 → 钳制输出
        /// </summary>
        public override float Evaluate(Context context)
        {
            // ⚠️ 懒注册：确保 Sensor 正在追踪本 Consideration 所需的 Tag
            // 好处：新增 InRangeConsideration 资产时无需手动配置 Sensor
            // 代价：Evaluate 产生副作用；Contains+Add 每帧执行有 GC/性能开销
            if (!context.sensor.targetTags.Contains(targetTag))
            {
                context.sensor.targetTags.Add(targetTag);
            }

            // 从感知缓存中获取最近的匹配目标
            Transform targetTransform = context.sensor.GetClosestTarget(targetTag);

            // ✅ 无目标时直接返回0，不进入后续计算
            if (targetTransform == null) return 0f;

            Transform agentTransform = context.agent.transform;

            // ✅ 扇形范围布尔检测（距离 + 角度双重约束）
            // InRangeOf 是 UnityUtils 提供的扩展方法，内部通常包含：
            //   1. Vector3.Distance <= maxDistance
            //   2. Vector3.Angle(forward, directionToTarget) <= maxAngle / 2
            bool isInRange = agentTransform.InRangeOf(targetTransform, maxDistance, maxAngle);

            // ✅ 硬边界：超出范围直接归零，曲线不参与计算
            if (!isInRange) return 0f;

            // --- 以下为范围内的连续评分 ---

            Vector3 directionToTarget = targetTransform.position - agentTransform.position;

            // ✅ 忽略Y轴高度差，仅使用水平距离进行评分
            // 避免飞行单位或高低地形导致距离评分失真
            // With(y: 0) 是 Vector3 扩展方法，等价于 new Vector3(v.x, 0, v.z)
            float distanceToTarget = directionToTarget.With(y: 0).magnitude;

            // 将绝对距离归一化到 [0,1]，作为曲线的输入坐标
            // Clamp01 防止浮点误差导致曲线外推
            float normalizedDistance = Mathf.Clamp01(distanceToTarget / maxDistance);

            // 通过动画曲线将归一化距离映射为效用分
            float utility = curve.Evaluate(normalizedDistance);

            // ✅ 防御性钳制：曲线切线过冲可能产生超范围值
            return Mathf.Clamp01(utility);
        }

        /// <summary>
        /// Unity 编辑器回调：资产创建/Reset 时提供合理的默认曲线
        /// 默认行为：距离越近效用越高（线性衰减）
        /// </summary>
        private void Reset()
        {
            curve = new AnimationCurve(
                new Keyframe(0f, 1f),   // 距离=0 时效用最高
                new Keyframe(1f, 0f)    // 距离=maxDistance 时效用为0
            );
        }
    }
}