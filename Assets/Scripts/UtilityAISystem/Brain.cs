using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace UtilityAI
{
    /// <summary>
    /// Utility AI 核心控制器（大脑）
    /// 
    /// RequireComponent: 确保挂载 Brain 时自动添加 NavMeshAgent 和 Sensor
    /// 避免运行时因缺少依赖组件而导致 NullReferenceException
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Sensor))]
    public class Brain : MonoBehaviour
    {
        // === 配置与状态 ===

        /// <summary>
        /// 候选动作列表：在 Inspector 中配置所有可能的 AI 行为
        /// ⚠️ 注意：List<AIAction> 在每帧 Update 中遍历会产生 GC 压力
        /// 生产环境建议改用数组 AIAction[] 或 NativeArray
        /// </summary>
        public List<AIAction> actions;

        /// <summary>
        /// 决策上下文：封装了 AI 感知、自身状态和临时数据
        /// 作为单一参数传递给所有 Action，实现评分器与执行器的解耦
        /// </summary>
        public Context context;

        /// <summary>
        /// 生命值组件引用：为效用评分提供健康状态数据源
        /// </summary>
        public Health health;
        
        private void Awake()
        {
            // 1. 初始化上下文，传入自身引用以绑定核心组件（Agent、Sensor等）
            context = new Context(this);

            // 2. 获取同物体上的 Health 组件
            health = GetComponent<Health>();
            
            // 3. 预初始化所有动作
            // Initialize 通常用于缓存组件引用、预分配内存等一次性操作
            // 避免在每帧 CalculateUtility 中重复执行昂贵的查找/分配
            foreach (var action in actions)
            {
                action.Initialize(context);
            }
        }

        private void Update()
        {
            // === 阶段 1: 刷新感知数据 ===
            // 将最新的自身/环境状态写入 Context，供所有动作评分使用
            UpdateContext();
            
            // === 阶段 2: 效用评估循环 ===
            AIAction bestAIAction = null;
            float highestUtility = float.MinValue; // 初始化为最小值，确保任何有效分数都能被选中

            // 线性扫描所有候选动作，找到效用分最高的那个
            // 时间复杂度: O(n)，n = 动作数量
            foreach (var action in actions)
            {
                float utility = action.CalculateUtility(context);
                
                // 严格大于比较：当多个动作分数相同时，优先选择列表中靠前的动作
                // 这提供了一种隐式的优先级机制（Inspector 中的排序即优先级）
                if (utility > highestUtility)
                {
                    highestUtility = utility;
                    bestAIAction = action;
                }
            }

            // === 阶段 3: 执行最优动作 ===
            if (bestAIAction != null)
            {
                bestAIAction.Execute(context);
            }
            // ⚠️ 注意：如果所有动作的效用分都 <= float.MinValue（例如全部返回负无穷），
            // bestAIAction 将为 null，AI 本帧不执行任何动作（空闲状态）
        }

        /// <summary>
        /// 每帧刷新上下文数据
        /// 
        /// 设计意图：将"数据采集"与"效用计算"分离
        /// Sensor 和 Health 等数据源只在这里读取一次，
        /// 多个 Scorer 共享同一份快照，避免重复计算和帧内数据不一致
        /// </summary>
        private void UpdateContext()
        {
            // normalizedHealth: 归一化血量 [0, 1]，便于不同 Scorer 统一使用
            context.SetData("health", health.normalizedHealth);
        }
    }
}