using System.Collections.Generic;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 최소 오브젝트 풀. Get/Return 모두 할당 없음(Stack 내부 배열 재사용).
    /// 풀이 비면 그때만 Instantiate 하고, 이후로는 계속 재사용된다.
    /// </summary>
    public class SimplePool<T> where T : Component
    {
        readonly T         _prefab;
        readonly Transform _parent;
        readonly Stack<T>  _idle;

        public int TotalCreated { get; private set; }

        public SimplePool(T prefab, Transform parent, int prewarm)
        {
            _prefab = prefab;
            _parent = parent;
            _idle   = new Stack<T>(Mathf.Max(4, prewarm));

            for (int i = 0; i < prewarm; i++)
            {
                T item = Create();
                item.gameObject.SetActive(false);
                _idle.Push(item);
            }
        }

        T Create()
        {
            TotalCreated++;
            T item = Object.Instantiate(_prefab, _parent);
            item.name = $"{_prefab.name}_{TotalCreated}";
            return item;
        }

        public T Get() => _idle.Count > 0 ? _idle.Pop() : Create();

        public void Return(T item)
        {
            if (item == null) return;
            _idle.Push(item);
        }

        /// <summary>
        /// 살아 있는 목록을 훑어 끝난 것을 되돌린다.
        ///
        /// 쓰는 쪽마다 같은 역순 루프를 복사해 갖고 있었다. 역순이어야 하는 이유가
        /// 눈에 안 띄어(중간을 지우면 앞쪽 인덱스가 밀린다) 옮겨 적다 틀리기 쉽다.
        /// </summary>
        public void ReclaimFinished(List<T> live, System.Func<T, bool> isFinished)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                T item = live[i];
                if (item == null) { live.RemoveAt(i); continue; }
                if (!isFinished(item)) continue;

                live.RemoveAt(i);
                Return(item);
            }
        }
    }
}
