using Denizinyeri.Menu;
using NUnit.Framework;

namespace Denizinyeri.Menu.Tests
{
    /// <summary>
    /// Ayarlarin kayit/okuma kurallari. Depo bellege alinir; testler oyuncunun
    /// gercek PlayerPrefs kaydina dokunmaz.
    /// </summary>
    public sealed class MenuSettingsTests
    {
        [SetUp]
        public void SetUp()
        {
            MenuSettings.Store = new MemoryMenuStore();
        }

        [TearDown]
        public void TearDown()
        {
            MenuSettings.Store = new MemoryMenuStore();
        }

        [Test]
        public void Defaults_AreUsedWhenNothingSaved()
        {
            Assert.AreEqual(MenuSettings.DefaultMasterVolume, MenuSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(MoveStyle.Both, MenuSettings.Move);
            Assert.AreEqual(TurnStyle.Snap, MenuSettings.Turn);
            Assert.AreEqual(MenuSettings.DefaultSnapTurnDegrees, MenuSettings.SnapTurnDegrees);
            Assert.AreEqual(ComfortVignette.Light, MenuSettings.Vignette);
            Assert.IsTrue(MenuSettings.Haptics);
        }

        [Test]
        public void Volume_IsClampedToUnitRange()
        {
            MenuSettings.MasterVolume = 4.2f;
            Assert.AreEqual(1f, MenuSettings.MasterVolume, 0.0001f);

            MenuSettings.MasterVolume = -3f;
            Assert.AreEqual(0f, MenuSettings.MasterVolume, 0.0001f);
        }

        [Test]
        public void HeightOffset_IsClampedToComfortRange()
        {
            MenuSettings.HeightOffset = 5f;
            Assert.AreEqual(MenuSettings.MaxHeightOffset, MenuSettings.HeightOffset, 0.0001f);

            MenuSettings.HeightOffset = -5f;
            Assert.AreEqual(MenuSettings.MinHeightOffset, MenuSettings.HeightOffset, 0.0001f);
        }

        [Test]
        public void SnapTurn_FallsBackWhenValueIsNotAnOption()
        {
            MenuSettings.SnapTurnDegrees = 37;
            Assert.AreEqual(MenuSettings.DefaultSnapTurnDegrees, MenuSettings.SnapTurnDegrees);

            MenuSettings.SnapTurnDegrees = 60;
            Assert.AreEqual(60, MenuSettings.SnapTurnDegrees);
        }

        [Test]
        public void CorruptEnumValue_FallsBackToDefault()
        {
            // Elle bozulmus ya da eski surumden kalmis bir kayit oyunu bozmamali.
            MenuSettings.Store.SetInt("Denizinyeri.Menu.Move", 99);
            Assert.AreEqual(MoveStyle.Both, MenuSettings.Move);
        }

        [Test]
        public void Changed_IsRaisedOnEveryWrite()
        {
            int calls = 0;
            void Handler() => calls++;

            MenuSettings.Changed += Handler;
            try
            {
                MenuSettings.MusicVolume = 0.3f;
                MenuSettings.Turn = TurnStyle.Smooth;
            }
            finally
            {
                MenuSettings.Changed -= Handler;
            }

            Assert.AreEqual(2, calls);
        }

        [Test]
        public void ResetToDefaults_ClearsEverySetting()
        {
            MenuSettings.MasterVolume = 0.1f;
            MenuSettings.Turn = TurnStyle.Smooth;
            MenuSettings.Level = Difficulty.Hard;

            MenuSettings.ResetToDefaults();

            Assert.AreEqual(MenuSettings.DefaultMasterVolume, MenuSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(TurnStyle.Snap, MenuSettings.Turn);
            Assert.AreEqual(Difficulty.Normal, MenuSettings.Level);
        }

        [Test]
        public void ThreeStarTarget_GetsHarderWithDifficulty()
        {
            Assert.Greater(MenuSettings.ThreeStarSeconds(Difficulty.Easy), MenuSettings.ThreeStarSeconds(Difficulty.Normal));
            Assert.Greater(MenuSettings.ThreeStarSeconds(Difficulty.Normal), MenuSettings.ThreeStarSeconds(Difficulty.Hard));
        }
    }
}
