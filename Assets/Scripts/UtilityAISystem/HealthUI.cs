// using Renge.PPB; // 第三方程序化进度条插件（已注释掉）
using UnityEngine;
using UnityEngine.UI;

namespace UtilityAI 
{
    /// <summary>
    /// 生命值调试 UI
    /// 
    /// 核心职责：
    ///   1. 提供按钮手动触发治疗/伤害，用于运行时测试 AI 行为切换
    ///   2. （预留）显示血量进度条，提供视觉反馈
    /// 
    /// ⚠️ 定位说明：这是一个纯调试/演示组件，不应包含游戏核心逻辑
    /// </summary>
    public class HealthUI : MonoBehaviour 
    {
        // [SerializeField] ProceduralProgressBar progressBar; // 程序化进度条（已禁用）

        [Tooltip("治疗按钮")]
        [SerializeField] Button healthButton;

        [Tooltip("伤害按钮")]
        [SerializeField] Button damageButton;

        [Tooltip("关联的生命值组件")]
        [SerializeField] Health health;

        void Start() 
        {
            // 绑定按钮点击事件
            // ⚠️ 注意：使用 lambda 闭包捕获常量 10
            // 如果后续需要动态调整数值，应改为序列化字段或读取配置
            healthButton.onClick.AddListener(() => Heal(10));
            damageButton.onClick.AddListener(() => TakeDamage(10));
        }
        
        void Update() 
        {
            // 每帧刷新进度条显示（已注释）
            // ⚠️ 性能警告：即使 progressBar 为 null，Update 仍会被 Unity 调用
            // 空 Update 方法会产生微小的调度开销，大量挂载时累积明显
            
            // if (progressBar) 
            // {
            //     progressBar.Value = health.Current / health.maxHealth;
            // }
        }
        
        /// <summary>
        /// 治疗代理方法：将 UI 操作转发给 Health 组件
        /// </summary>
        void Heal(float value) => health.Heal(value);

        /// <summary>
        /// 伤害代理方法：将 UI 操作转发给 Health 组件
        /// </summary>
        void TakeDamage(float damage) => health.TakeDamage(damage);
    }
}