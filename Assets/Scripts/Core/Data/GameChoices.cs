namespace Soroka.Core
{
    /// <summary>
    /// What the clinician chose in the menus. It stays between rounds, until Reset (a new patient) or until the app closes.
    /// </summary>
    public sealed class GameChoices
    {
        public const int MaxCount = 10;
        public const int MaxCodeLength = 20;
        private const int StartCount = 5;

        // Kept while "Any order" is chosen, so that "In order" brings the same list back.
        private CoinOrder orderList;
        private string patientCode;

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

        /// <summary>For the "Build it yourself" menu. In the automatic mode the difficulty decides the order.</summary>
        public CoinOrder CoinOrder { get; private set; }

        public GameChoices() => Reset();

        /// <summary>Everything as it is when the app opens.</summary>
        public void Reset()
        {
            PatientCode = "";
            Side = PlaySide.Both;
            Difficulty = Difficulty.Medium;
            Coins = Viruses = Chairs = StartCount;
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

        public SessionConfig ToAutoConfig() => new SessionConfig
        {
            mode = SessionMode.Auto,
            side = Side,
            difficulty = Difficulty,
            coinCount = Coins,
            virusCount = Viruses,
            chairCount = Chairs
        };

        private static int Limit(int count) => count < 0 ? 0 : count > MaxCount ? MaxCount : count;
    }
}
