using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 待机/空闲动作（Idle Action）
    /// 
    /// 核心逻辑：当所有高优先级动作（攻击、逃跑、拾取等）的效用分均低于此动作时，
    /// AI 将执行此动作进入待机状态。它是防止 AI 陷入"决策真空"的安全网。
    /// 
    /// 设计约定：
    /// - 必须搭配低值 ConstantConsideration（如 0.05~0.1）使用
    /// - Execute 应为纯停止语义，不应包含移动或状态修改逻辑
    /// - 作为 ScriptableObject，禁止在此类中存储任何 per-agent 运行时状态
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Actions/IdleAction")]
    public class IdleAIAction : AIAction
    {
        /// <summary>
        /// 执行待机动作
        /// 
        /// 调用时机：每帧决策循环中，当本动作赢得最高效用分时被 Brain 调用
        /// 
        /// ⚠️ 当前实现分析：
        ///   context.agent.SetDestination(context.agent.transform.position)
        ///   
        ///   这行代码的意图是"让 Agent 停在原地"，但实际语义是
        ///   "将导航目标设为当前位置"。这两者在导航系统中并不等价：
        ///   
        ///   1. SetDestination 会触发路径计算管线，即使起点=终点，
        ///      NavMeshAgent 仍可能执行一次完整的路径查询（取决于实现）
        ///   2. 不同导航中间件对"零长度路径"的处理不一致：
        ///      - Unity NavMeshAgent: 可能产生微小抖动或瞬间完成但不重置动画
        ///      - A* Pathfinding Project: 可能返回空路径并触发 OnPathFailed 回调
        ///      - 自定义导航: 行为完全不可预测
        ///   3. 每帧重复调用 SetDestination（如果 Brain 每帧都重新选择 Idle）
        ///      会导致不必要的 CPU 开销
        /// </summary>
        public override void Execute(Context context)
        {
            // 将导航目标设为自身位置，意图表达"停止移动"
            context.agent.SetDestination(context.agent.transform.position);
        }
    }
}