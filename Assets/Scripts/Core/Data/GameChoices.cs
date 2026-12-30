using System.Collections.Generic;

namespace Soroka.Core
{
    /// <summary>
    /// What the clinician chose in the menus. It stays between rounds, until Reset (a new patient) or until the app closes.
    /// </summary>
    public sealed class GameChoices
    {
        public const int MaxCount = 10;
        public const int MaxCodeLength = 20;
        // What fits in a corridor of 2 by 6 metres, on every level.
        private const int StartCoins = 4;
        private const int StartViruses = 2;
        private const int StartChairs = 2;

        // Kept while "Any order" is chosen, so that "In order" brings the same list back.
        private CoinOrder orderList;
        private string patientCode;

        // Each level keeps its own order.
        private readonly Dictionary<Difficulty, CoinOrder> autoOrders = new Dictionary<Difficulty, CoinOrder>();

        /// <summary>Always in capitals, so p014 and P014 are the same patient. Empty: no code.</summary>
        public string PatientCode
        {
            get => patientCode;
            set => patientCode = SessionInfo.NormalizeId(value).ToUpperInvariant();
        }

        public PlaySide Side { get; set; }
        public Difficulty Difficulty { get; set; }
        public int Coins { get; private set; }
        public int Viruses { get; private set; }
        public int Chairs { get; private set; }

        /// <summary>For the "Build it yourself" menu. The automatic mode has AutoOrder.</summary>
        public CoinOrder CoinOrder { get; private set; }

        /// <summary>The coin order of the chosen difficulty.</summary>
        public CoinOrder AutoOrder => autoOrders.TryGetValue(Difficulty, out CoinOrder order) ? order : DifficultyRules.For(Difficulty).StartOrder;

        public GameChoices() => Reset();

        /// <summary>Everything as it is when the app opens.</summary>
        public void Reset()
        {
            PatientCode = "";
            Side = PlaySide.Both;
            Difficulty = Difficulty.Medium;
            Coins = StartCoins;
            Viruses = StartViruses;
            Chairs = StartChairs;
            autoOrders.Clear();
            CoinOrder = CoinOrder.Any;
            orderList = CoinOrder.BiggerFirst;
        }

        public void AddCoins(int change) => Coins = Limit(Coins + change);
        public void AddViruses(int change) => Viruses = Limit(Viruses + change);
        public void AddChairs(int change) => Chairs = Limit(Chairs + change);

        public void SetOrderMatters(bool matters) => CoinOrder = matters ? orderList : CoinOrder.Any;

        /// <summary>Moves a size one place earlier in the list. Does nothing while the order does not matter.</summary>
        public void MoveSizeUp(int row)
        {
            if (!CoinOrder.Matters) return;
            orderList = orderList.MoveUp(row);
            CoinOrder = orderList;
        }

        /// <summary>Moves a size one place earlier in the order of the chosen difficulty.</summary>
        public void MoveAutoSizeUp(int row) => autoOrders[Difficulty] = AutoOrder.MoveUp(row);

        public SessionConfig ToAutoConfig() => new SessionConfig
        {
            mode = SessionMode.Auto,
            side = Side,
            difficulty = Difficulty,
            coinOrder = AutoOrder,
            coinCount = Coins,
            virusCount = Viruses,
            chairCount = Chairs
        };

        private static int Limit(int count) => count < 0 ? 0 : count > MaxCount ? MaxCount : count;
    }
}
