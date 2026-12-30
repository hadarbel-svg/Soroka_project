using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class GameChoicesTests
    {
        [Test]
        public void Start_IsBothMediumAndWhatFitsInACorridor()
        {
            SessionConfig config = new GameChoices().ToAutoConfig();
            Assert.AreEqual(SessionMode.Auto, config.mode);
            Assert.AreEqual(PlaySide.Both, config.side);
            Assert.AreEqual(Difficulty.Medium, config.difficulty);
            Assert.AreEqual(4, config.coinCount);
            Assert.AreEqual(2, config.virusCount);
            Assert.AreEqual(2, config.chairCount);
        }

        [Test]
        public void Counts_StayBetweenZeroAndTheMaximum()
        {
            var choices = new GameChoices();
            for (int i = 0; i < 20; i++)
            {
                choices.AddCoins(1);
                choices.AddChairs(-1);
            }
            Assert.AreEqual(GameChoices.MaxCount, choices.Coins);
            Assert.AreEqual(0, choices.Chairs);
            Assert.AreEqual(2, choices.Viruses);
        }

        [Test]
        public void CoinOrder_KeepsItsListWhileAnyOrderIsChosen()
        {
            var choices = new GameChoices();
            Assert.IsFalse(choices.CoinOrder.Matters);
            choices.MoveSizeUp(1);
            choices.SetOrderMatters(true);
            Assert.AreEqual("big>medium>small", choices.CoinOrder.ToLogText());

            choices.MoveSizeUp(2);
            choices.SetOrderMatters(false);
            Assert.AreEqual("any", choices.CoinOrder.ToLogText());
            choices.SetOrderMatters(true);
            Assert.AreEqual("big>small>medium", choices.CoinOrder.ToLogText());
        }

        [Test]
        public void AutoOrder_IsKeptForEachDifficulty()
        {
            var choices = new GameChoices();
            choices.MoveAutoSizeUp(1);
            Assert.AreEqual("medium>big", choices.ToAutoConfig().coinOrder.ToLogText());

            choices.Difficulty = Difficulty.Hard;
            Assert.AreEqual("big>medium>small", choices.AutoOrder.ToLogText());
            choices.MoveAutoSizeUp(2);
            choices.Difficulty = Difficulty.Easy;
            choices.MoveAutoSizeUp(1);
            Assert.AreEqual("any", choices.AutoOrder.ToLogText());

            choices.Difficulty = Difficulty.Hard;
            Assert.AreEqual("big>small>medium", choices.AutoOrder.ToLogText());
            choices.Reset();
            Assert.AreEqual("big>medium", choices.AutoOrder.ToLogText());
        }

        [Test]
        public void Reset_BringsEverythingBackToTheStart()
        {
            var choices = new GameChoices { Side = PlaySide.Left, Difficulty = Difficulty.Hard };
            choices.AddCoins(3);
            choices.SetOrderMatters(true);
            choices.MoveSizeUp(1);
            choices.Reset();

            Assert.AreEqual(PlaySide.Both, choices.Side);
            Assert.AreEqual(Difficulty.Medium, choices.Difficulty);
            Assert.AreEqual(4, choices.Coins);
            Assert.IsFalse(choices.CoinOrder.Matters);
            choices.SetOrderMatters(true);
            Assert.AreEqual("big>medium>small", choices.CoinOrder.ToLogText());
        }
    }
}
