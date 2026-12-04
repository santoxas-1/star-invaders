using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SpaceInvaders.Models;
using SpaceInvaders.Services;

namespace SpaceInvaders.Tests
{
    [TestClass]
    public sealed class ClickSoundPackServiceTests
    {
        private const string SampleManifest = @"{
            ""version"": 1,
            ""packs"": [
                { ""id"": ""soft"", ""title"": ""Мягкий"", ""titleEn"": ""Soft"", ""file"": ""soft.wav"", ""bytes"": 7100 },
                { ""id"": ""deep"", ""title"": ""Глубокий"", ""titleEn"": ""Deep"", ""file"": ""deep.wav"", ""bytes"": 8864 }
            ]
        }";

        [TestMethod]
        public void ParseManifest_ReadsAllFields()
        {
            IReadOnlyList<ClickSoundPack> packs = ClickSoundPackService.ParseManifest(SampleManifest);

            Assert.AreEqual(2, packs.Count);
            Assert.AreEqual("soft", packs[0].Id);
            Assert.AreEqual("Мягкий", packs[0].Title);
            Assert.AreEqual("Soft", packs[0].TitleEn);
            Assert.AreEqual("soft.wav", packs[0].FileName);
            Assert.AreEqual(7100L, packs[0].Bytes);
            Assert.IsFalse(packs[0].IsBuiltIn);
        }

        [TestMethod]
        public void ParseManifest_SkipsBrokenEntriesAndBuiltIn()
        {
            const string json = @"{
                ""packs"": [
                    { ""id"": ""classic"", ""title"": ""Классический"", ""file"": ""classic.wav"" },
                    { ""id"": """", ""title"": ""Пусто"", ""file"": ""x.wav"" },
                    { ""id"": ""nofile"", ""title"": ""Без файла"" },
                    { ""id"": ""ok"", ""title"": ""Годится"", ""file"": ""ok.wav"" }
                ]
            }";

            IReadOnlyList<ClickSoundPack> packs = ClickSoundPackService.ParseManifest(json);

            Assert.AreEqual(1, packs.Count);
            Assert.AreEqual("ok", packs[0].Id);
        }

        [TestMethod]
        public void ParseManifest_ReturnsEmptyForGarbage()
        {
            Assert.AreEqual(0, ClickSoundPackService.ParseManifest(string.Empty).Count);
            Assert.AreEqual(0, ClickSoundPackService.ParseManifest("not a json").Count);
        }

        [TestMethod]
        public void DisplayTitle_SelectsLanguage()
        {
            var pack = new ClickSoundPack { Id = "soft", Title = "Мягкий", TitleEn = "Soft" };

            Assert.AreEqual("Мягкий", pack.DisplayTitle("ru"));
            Assert.AreEqual("Soft", pack.DisplayTitle("en"));
            Assert.AreEqual("Soft", pack.DisplayTitle("EN"));
        }

        [TestMethod]
        public void PackId_DefaultsToClassic()
        {
            ClickSoundSettings.ResetCache();

            Assert.AreEqual(ClickSoundPack.ClassicId, ClickSoundSettings.PackId);
        }

        [TestMethod]
        public void PackId_RejectsEmptyValue()
        {
            ClickSoundSettings.ResetCache();
            ClickSoundSettings.PackId = "   ";

            Assert.AreEqual(ClickSoundPack.ClassicId, ClickSoundSettings.PackId);
        }
    }
}
