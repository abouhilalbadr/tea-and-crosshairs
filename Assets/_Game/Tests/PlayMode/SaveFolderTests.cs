using System.IO;
using NUnit.Framework;
using SniperGame.Core;

namespace SniperGame.Tests
{
    /// <summary>Renaming the game moved its save folder: the old progress is copied over once, never over newer files.</summary>
    public class SaveFolderTests
    {
        string oldFolder, newFolder;

        [SetUp]
        public void MakeFolders()
        {
            string temp = Path.Combine(Path.GetTempPath(), "TeaSaveFolderTests");
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            oldFolder = Path.Combine(temp, "DefaultCompany", "sniper game");
            newFolder = Path.Combine(temp, "DefaultCompany", "Tea & Crosshairs");
            Directory.CreateDirectory(oldFolder);
        }

        [TearDown]
        public void RemoveFolders() => Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(oldFolder)), true);

        [Test]
        public void OldProgress_IsCopiedToTheNewFolder_AndKeptAsABackup()
        {
            File.WriteAllText(Path.Combine(oldFolder, "save.json"), "old save");
            File.WriteAllText(Path.Combine(oldFolder, "journal.json"), "old journal");

            SaveFolder.BringOverOldProgress(oldFolder, newFolder);

            Assert.AreEqual("old save", File.ReadAllText(Path.Combine(newFolder, "save.json")));
            Assert.AreEqual("old journal", File.ReadAllText(Path.Combine(newFolder, "journal.json")));
            Assert.IsFalse(File.Exists(Path.Combine(newFolder, "settings.json")), "Nothing to copy, nothing made up");
            Assert.IsTrue(File.Exists(Path.Combine(oldFolder, "save.json")), "The old files stay");
        }

        [Test]
        public void NewerProgress_IsNeverOverwritten()
        {
            File.WriteAllText(Path.Combine(oldFolder, "save.json"), "old save");
            Directory.CreateDirectory(newFolder);
            File.WriteAllText(Path.Combine(newFolder, "save.json"), "newer save");

            SaveFolder.BringOverOldProgress(oldFolder, newFolder);

            Assert.AreEqual("newer save", File.ReadAllText(Path.Combine(newFolder, "save.json")));
        }
    }
}
