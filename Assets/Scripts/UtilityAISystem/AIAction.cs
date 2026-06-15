using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// AI 动作抽象基类
    /// 
    /// 核心职责：
    ///   1. 绑定评分因子（Consideration），决定该动作的效用分
    ///   2. 定义动作的执行逻辑（Execute）
    ///   3. 指定目标筛选标签（targetTag）
    ///   4. 提供可选的生命周期初始化钩子
    /// 
    /// 设计模式：ScriptableObject + 模板方法
    ///   - SO 保证数据驱动、编辑器友好、跨实例复用
    ///   - virtual/abstract 分离通用流程与具体实现
    /// </summary>
    public abstract class AIAction : ScriptableObject
    {
        [Tooltip("目标对象的 Tag，用于 Context 中筛选候选目标")]
        public string targetTag;

        [Tooltip("评估该动作效用分的考量因素")]
        public Consideration consideration;

        /// <summary>
        /// 可选的初始化钩子
        /// 
        /// 调用时机：通常在 Brain 首次加载 Action 列表时调用一次
        /// 用途：缓存引用、预分配缓冲区、验证配置合法性
        /// 
        /// ⚠️ 注意：SO 是共享资产，此处不应存储任何运行时实例状态
        /// 所有 per-agent 状态应存入 Context
        /// </summary>
        public virtual void Initialize(Context context)
        {
            // Optional initialization logic
        }

        /// <summary>
        /// 计算该动作在当前上下文下的效用分
        /// 
        /// ⚠️ 当前设计限制：仅支持单一 Consideration
        /// 实际项目中一个 Action 通常需要多个因子组合评分
        /// （如"攻击"需同时考虑距离、血量、弹药）
        /// </summary>
        public float CalculateUtility(Context context) 
            => consideration.Evaluate(context);

        /// <summary>
        /// 执行动作的具体逻辑
        /// 由子类实现：移动、攻击、使用物品等
        /// </summary>
        public abstract void Execute(Context context);
    }
}