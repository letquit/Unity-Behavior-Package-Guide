using System;
using System.Collections.Generic;
using UnityEngine;

namespace UtilityAI
{
    /// <summary>
    /// AI 感知传感器
    /// 
    /// 核心职责：
    ///   1. 通过物理 Trigger 实时维护检测范围内的有效目标列表
    ///   2. 按 Tag 过滤目标，排除无关物体
    ///   3. 提供 O(n) 的最近目标查询接口
    /// </summary>
    [RequireComponent(typeof(SphereCollider))] // 确保挂载时自动添加球形碰撞体
    public class Sensor : MonoBehaviour
    {
        // === 配置参数 ===

        [Tooltip("检测半径，会自动同步到 SphereCollider")]
        public float detectionRadius = 10f;

        [Tooltip("需要感知的目标 Tag 列表，支持多类型目标")]
        public List<string> targetTags = new();

        // === 内部状态 ===

        /// <summary>
        /// 已检测到的目标缓存列表
        /// 预分配容量 10，减少初期动态扩容产生的 GC
        /// ⚠️ 注意：List.Remove() 是 O(n) 操作，高频进出场景可能有性能问题
        /// </summary>
        private readonly List<Transform> detectedObjects = new(10);

        private SphereCollider sphereCollider;

        private void Start()
        {
            // 初始化物理触发器
            sphereCollider = GetComponent<SphereCollider>();
            sphereCollider.isTrigger = true;           // 必须设为 Trigger，否则产生物理碰撞而非触发事件
            sphereCollider.radius = detectionRadius;   // 将配置半径同步到物理组件

            // ✅ 关键设计：启动时主动扫描一次
            // OnTriggerEnter 只在"进入"瞬间触发，如果 AI 生成时周围已有目标，
            // 不会收到 Enter 回调。手动 OverlapSphere 填补了这个盲区
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRadius);
            foreach (var c in colliders)
            {
                ProcessTrigger(c, transform => detectedObjects.Add(transform));
            }
        }

        /// <summary>
        /// 有物体进入检测范围时触发
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            ProcessTrigger(other, transform => detectedObjects.Add(transform));
        }

        /// <summary>
        /// 有物体离开检测范围时触发
        /// </summary>
        private void OnTriggerExit(Collider other)
        {
            ProcessTrigger(other, transform => detectedObjects.Remove(transform));
        }

        /// <summary>
        /// 统一的触发器处理管道
        /// 
        /// 设计意图：将 Tag 过滤逻辑集中管理，避免在 Enter/Exit/Start 三处重复编写
        /// </summary>
        /// <param name="other">触发事件的碰撞体</param>
        /// <param name="action">通过过滤后执行的操作（Add 或 Remove）</param>
        private void ProcessTrigger(Collider other, Action<Transform> action)
        {
            // 快速排除未标记物体，避免无意义的 Tag 遍历
            if (other.CompareTag("Untagged")) return;

            // 检查是否匹配任一目标 Tag
            foreach (string t in targetTags)
            {
                if (other.CompareTag(t))
                {
                    action(other.transform);
                    return; // ✅ 匹配成功后立即返回，避免同一物体被重复添加
                }
            }
        }

        /// <summary>
        /// 获取指定 Tag 的最近目标
        /// 
        /// 时间复杂度: O(n)，n = detectedObjects.Count
        /// 由于 n 通常很小（< 20），线性扫描比空间分区结构更快
        /// </summary>
        /// <param name="tag">目标 Tag</param>
        /// <returns>最近目标的 Transform，无匹配时返回 null</returns>
        public Transform GetClosestTarget(string tag)
        {
            if (detectedObjects.Count == 0) return null;

            Transform closestTarget = null;
            float closestDistanceSqr = Mathf.Infinity; // 使用平方距离，避免开方运算
            Vector3 currentPosition = transform.position;

            foreach (Transform potentialTarget in detectedObjects)
            {
                // 仅对匹配 Tag 的目标计算距离
                if (potentialTarget.CompareTag(tag))
                {
                    Vector3 directionToTarget = potentialTarget.position - currentPosition;
                    float dSqrToTarget = directionToTarget.sqrMagnitude; // ✅ 平方距离比较，零开销
                    
                    if (dSqrToTarget < closestDistanceSqr)
                    {
                        closestDistanceSqr = dSqrToTarget;
                        closestTarget = potentialTarget;
                    }
                }
            }
            return closestTarget;
        }
    }
}