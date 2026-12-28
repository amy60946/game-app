using System;
using System.Collections;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Adım adım yürüyen bir sahneyi (coroutine) hataya karşı korur (28 Aralık 2026): sahne yarıda hata verirse yalnız o sahne biter ve
    /// <c>fail</c> çalışır. Korumasız sahnede "sahne sürüyor" işareti açık kalıyor, ada dokunuşa kapanıyordu.
    /// İç içe sahneler de korunur; bekleme nesneleri (süre, kare sonu) olduğu gibi dışarı verilir.
    /// </summary>
    public static class Guarded
    {
        public static IEnumerator Run(IEnumerator body, Action<Exception> fail)
        {
            var stack = new Stack<IEnumerator>(); if (body != null) stack.Push(body);
            while (stack.Count > 0)
            {
                object wait = null; Exception error = null; var step = false;
                try { step = stack.Peek().MoveNext(); if (step) wait = stack.Peek().Current; }
                catch (Exception e) { error = e; }
                if (error != null) { fail?.Invoke(error); yield break; }
                if (!step) { stack.Pop(); continue; }
                if (wait is IEnumerator inner) stack.Push(inner); else yield return wait;
            }
        }
    }
}
