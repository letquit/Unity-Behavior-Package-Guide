using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 移动到目标动作（Move To Target Action）
    /// 
    /// 核心职责：
    ///   1. 在初始化阶段向感知系统注册所需的 targetTag
    ///   2. 在执行阶段从感知缓存中获取最近目标并设置导航目的地
    /// 
    /// 设计亮点：
    ///   - Initialize/Execute 分离：感知订阅是一次性操作，导航是每帧操作
    ///   - 数据依赖自声明：targetTag 来自基类字段，无需外部额外配置感知过滤器
    ///   - 防御性空值检查：GetClosestTarget 返回 null 时静默跳过，不中断决策循环
    /// </summary>
    [CreateAssetMenu(menuName = "UtilityAI/Actions/MoveToTargetAction")]
    public class MoveToTargetAIAction : AIAction
    {
        /// <summary>
        /// 初始化钩子：注册感知需求
        /// 
        /// 调用时机：Brain 首次加载 Action 列表时，对每个 Action 调用一次
        /// 
        /// 核心语义：
        ///   "我需要感知系统持续追踪带有 {targetTag} 标签的对象"
        ///   
        /// ⚠️ 关键约束：
        ///   - 此方法在整个 Agent 生命周期内仅调用一次
        ///   - context.sensor.targetTags 是集合类型，Add 操作幂等（重复添加无害）
        ///   - 禁止在此处存储任何运行时状态（SO 共享契约）
        /// </summary>
        public override void Initialize(Context context)
        {
            // 将本动作关心的目标标签注册到感知系统的追踪列表中
            // 感知系统随后会在每帧扫描中过滤并缓存匹配该 Tag 的对象
            context.sensor.targetTags.Add(targetTag);
        }

        /// <summary>
        /// 执行移动逻辑
        /// 
        /// 调用时机：每帧决策循环中，当本动作赢得最高效用分时被 Brain 调用
        /// 
        /// 执行流程：
        ///   1. 从感知缓存中查询最近的匹配目标（O(1) 或 O(n)，取决于 Sensor 实现）
        ///   2. 若目标存在，设置 NavMeshAgent 目的地
        ///   3. 若目标不存在，静默返回（不报错、不切换状态）
        /// 
        /// ⚠️ 注意：
        ///   SetDestination 每帧调用是安全的——Unity NavMeshAgent 内部会检测
        ///   目的地变化量，仅在偏移超过阈值时才重新计算路径
        /// </summary>
        public override void Execute(Context context)
        {
            // 从感知系统的已缓存结果中获取最近目标
            // 这里读取的是上一帧感知扫描的结果，非实时射线检测
            var target = context.sensor.GetClosestTarget(targetTag);

            // ✅ 防御性空值处理：目标可能在本帧被销毁或离开感知范围
            // 静默返回而非抛异常，保证决策循环不被中断
            if (target == null) return;

            // 设置导航目的地，NavMeshAgent 内部自动处理路径规划与避障
            context.agent.SetDestination(target.position);
        }
    }
}