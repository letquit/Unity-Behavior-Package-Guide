using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityUtils; // 第三方工具库，提供 Preconditions 和 GetOrAdd 等扩展方法

namespace UtilityAI
{
    /// <summary>
    /// AI 决策上下文容器
    /// 
    /// 核心职责：
    ///   1. 聚合 AI 决策所需的所有依赖（Brain、Agent、Sensor、Target）
    ///   2. 提供类型安全的临时数据存取，避免 Scorers/Actions 之间的硬耦合
    ///   3. 作为单一参数传递给所有评分器和动作，简化接口签名
    /// </summary>
    public class Context
    {
        // === 核心组件引用 ===
        
        /// <summary>
        /// AI 大脑：负责协调感知、评估和动作执行的主控制器
        /// </summary>
        public Brain brain;
        
        /// <summary>
        /// 导航代理：提供移动能力、路径规划和速度控制
        /// 在构造函数中自动获取或创建，保证始终可用
        /// </summary>
        public NavMeshAgent agent;
        
        /// <summary>
        /// 当前关注目标：可能是敌人、资源点或巡逻节点
        /// ⚠️ 注意：此字段可能为 null，使用者需做空值检查
        /// </summary>
        public Transform target;
        
        /// <summary>
        /// 传感器：负责视野检测、距离测量、威胁评估等感知逻辑
        /// 同样在构造函数中自动获取或创建
        /// </summary>
        public Sensor sensor;

        // === 动态数据字典 ===
        
        /// <summary>
        /// 键值对数据存储：用于在 Scorers 和 Actions 之间传递临时计算结果
        /// 例如：Sensor 计算出 "distanceToTarget"，Scorer 直接读取而无需重复计算
        /// 
        /// ⚠️ 性能警告：Dictionary<string, object> 存在装箱/拆箱开销
        /// 高频调用场景建议改用固定结构体或 NativeContainer
        /// </summary>
        private readonly Dictionary<string, object> data = new();

        /// <summary>
        /// 构造函数：初始化上下文并绑定核心组件
        /// </summary>
        /// <param name="brain">所属的 AI 大脑实例，不可为空</param>
        public Context(Brain brain)
        {
            // 防御性编程：确保 brain 不为 null，失败时立即抛出明确异常
            // 比运行时 NullReferenceException 更容易定位问题
            Preconditions.CheckNotNull(brain, nameof(brain));

            this.brain = brain;
            
            // GetOrAdd<T>(): 如果 GameObject 上已有 NavMeshAgent 则返回现有实例，
            // 否则自动添加一个新的。避免手动检查和重复添加的样板代码
            this.agent = brain.gameObject.GetOrAdd<NavMeshAgent>();
            this.sensor = brain.gameObject.GetOrAdd<Sensor>();
        }
        
        /// <summary>
        /// 从上下文中获取指定类型的临时数据
        /// </summary>
        /// <typeparam name="T">期望的数据类型</typeparam>
        /// <param name="key">数据键名</param>
        /// <returns>找到且类型匹配时返回值，否则返回 default(T)</returns>
        /// 
        /// ⚠️ 注意：default(T) 对于引用类型是 null，对于数值类型是 0/false
        /// 无法区分"键不存在"和"值恰好是默认值"两种情况
        public T GetData<T>(string key) => 
            data.TryGetValue(key, out var value) ? (T)value : default;
        
        /// <summary>
        /// 向上下文中写入临时数据
        /// </summary>
        /// <param name="key">数据键名</param>
        /// <param name="value">数据值（会被装箱为 object）</param>
        public void SetData(string key, object value) => data[key] = value;
    }
}