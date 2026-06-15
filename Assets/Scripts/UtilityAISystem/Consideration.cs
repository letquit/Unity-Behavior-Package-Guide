using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// 考量因素（Consideration / Scorer）抽象基类
    /// 
    /// 核心职责：
    ///   定义效用评分的统一接口，所有具体的评分逻辑（如距离、血量、威胁度）
    ///   都必须继承此类并实现 Evaluate 方法
    /// 
    /// 设计亮点：
    ///   - ScriptableObject: 纯数据资产，无运行时 Transform 开销
    ///     可在项目间复用，支持在 Inspector 中可视化配置响应曲线
    ///   - abstract: 强制子类实现评分逻辑，防止误用基类
    /// </summary>
    public abstract class Consideration : ScriptableObject
    {
        /// <summary>
        /// 评估当前上下文的效用分
        /// 
        /// ⚠️ 关键约定：
        ///   返回值应归一化到 [0, 1] 区间
        ///   0 = 完全不希望执行该动作
        ///   1 = 极度渴望执行该动作
        ///   
        /// ⚠️ 性能要求：
        ///   此方法每帧对每个 Action 都会被调用（N个Action × M个Consideration）
        ///   必须保持零 GC、无复杂计算、无物理查询
        ///   所有昂贵数据应由 Brain.UpdateContext() 预计算并存入 Context
        /// </summary>
        /// <param name="context">包含感知数据和自身状态的只读快照</param>
        /// <returns>[0, 1] 区间的效用分数</returns>
        public abstract float Evaluate(Context context);
    }
}