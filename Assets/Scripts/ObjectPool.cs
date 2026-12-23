// 通用对象池：箭矢、敌人、掉落物、粒子等高频对象复用，保障 60FPS。
using System.Collections.Generic;
using UnityEngine;

namespace Scavenger
{
    public class ObjectPool<T> where T : Component
    {
        readonly Queue<T> free = new Queue<T>();
        readonly T prefab;
        readonly Transform parent;

        public ObjectPool(T prefab, int prewarm, Transform parent)
        {
            this.prefab = prefab;
            this.parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                var o = Object.Instantiate(prefab, parent);
                o.gameObject.SetActive(false);
                free.Enqueue(o);
            }
        }

        public T Get()
        {
            T o;
            if (free.Count > 0)
            {
                o = free.Dequeue();
            }
            else
            {
                o = Object.Instantiate(prefab, parent);
            }
            o.gameObject.SetActive(true);
            return o;
        }

        public void Release(T o)
        {
            if (o == null) return;
            o.gameObject.SetActive(false);
            free.Enqueue(o);
        }
    }
}
