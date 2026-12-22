using System;

namespace Pofi.Logic.Services
{
    /// <summary>
    /// Sunucu isteğinin belirteci yalnız kendi oturumundan gelir: oturum değiştiyse (çıkış, başka çocuk) istek hiç gönderilmez,
    /// çağrı <see cref="OperationCanceledException"/> ile kesilir. Böylece geç kalan bir senkron yeni oturumun belirteciyle gitmez.
    /// </summary>
    public static class SessionToken
    {
        public static Func<string> Bind(Func<bool> stillOwner, Func<string> token)
        {
            if (stillOwner == null) throw new ArgumentNullException(nameof(stillOwner));
            if (token == null) throw new ArgumentNullException(nameof(token));
            return () =>
            {
                if (!stillOwner()) throw new OperationCanceledException("oturum değişti");
                return token();
            };
        }
    }
}
