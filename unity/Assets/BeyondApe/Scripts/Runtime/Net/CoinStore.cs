using System.Threading.Tasks;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A shop that takes real money, such as the Meta one. It only opens its own till; the account server asks the shop whether the bill was paid and hands out the Coins.</summary>
    public interface ICoinShop
    {
        /// <summary>What a pack costs here, in the buyer's own money, or null while the shop has not answered.</summary>
        string Price(string pack);
        /// <summary>Why nothing can be bought right now, or null.</summary>
        string Trouble { get; }
        /// <summary>Goes through with it. Returns "" when the Coins are in the account, or what went wrong.</summary>
        Task<string> Buy(string pack);
    }

    /// <summary>The shop this copy of the game is connected to. Without one, no Coins can be bought.</summary>
    public static class CoinStore
    {
        /// <summary>Set by whatever connects a shop: MetaTill in a Quest build (Beyond Ape > Real Money Shop).</summary>
        public static ICoinShop Current { get; private set; }
        public static event System.Action Changed;
        public static void Connect(ICoinShop shop) { Current = shop; Changed?.Invoke(); }
        /// <summary>Prices or troubles of the shop have changed.</summary>
        public static void Tell() => Changed?.Invoke();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Current = null; Changed = null; }
    }
}
