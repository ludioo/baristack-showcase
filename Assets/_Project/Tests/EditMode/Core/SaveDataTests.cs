using Baristack.Core.Save;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class SaveDataTests
    {
        [Test]
        public void Win_UnlocksNextAndReplayKeepsBestValues()
        {
            var save = SaveData.CreateNew();
            save.RecordWin(1, 2, 7, 3);
            Assert.That(save.highestUnlockedLevel, Is.EqualTo(2));

            save.RecordWin(1, 3, 4, 3);
            save.RecordWin(1, 1, 9, 3);
            Assert.That(save.BestFor(1).bestStars, Is.EqualTo(3));
            Assert.That(save.BestFor(1).bestMoves, Is.EqualTo(4));
            Assert.That(save.totalLevelsCompleted, Is.EqualTo(1));
            Assert.That(save.highestUnlockedLevel, Is.EqualTo(2));

            save.RecordWin(2, 3, 5, 3);
            save.RecordWin(3, 3, 6, 3);
            Assert.That(save.highestUnlockedLevel, Is.EqualTo(3));
            Assert.That(save.totalLevelsCompleted, Is.EqualTo(3));
        }

        [Test]
        public void Migration_RecoversUnsupportedSchema()
        {
            var save = SaveData.CreateNew();
            save.schemaVersion = 42;
            var result = SaveMigration.Recover(save, out var recovered);

            Assert.That(recovered, Is.True);
            Assert.That(result.schemaVersion, Is.EqualTo(SaveData.CurrentSchema));
            Assert.That(result.highestUnlockedLevel, Is.EqualTo(1));
            Assert.That(result.settings.drinkSymbols, Is.True);
        }
    }
}
