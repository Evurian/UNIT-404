using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;

namespace Unit404.Integrante4.Tests
{
    public class NarrativeTests
    {
        [Test]
        public void Achievements_FirstFlightOnlyOnLevelOne()
        {
            Assert.Contains("Primer vuelo", Achievements.Evaluate(1, 60, 0, 8, 0f).ToList());
            Assert.IsFalse(Achievements.Evaluate(2, 60, 0, 8, 0f).Contains("Primer vuelo"));
        }

        [Test]
        public void Achievements_PerfectScoreCollectorAndAdministrator()
        {
            var got = Achievements.Evaluate(2, 100, 8, 8, 10f).ToList();
            CollectionAssert.AreEquivalent(new[] { "Sin un rasguño", "Coleccionista", "Administrador" }, got);
        }

        [Test]
        public void Achievements_NoneWhenNothingEarned()
        {
            Assert.IsEmpty(Achievements.Evaluate(3, 80, 7, 8, 9.9f));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void AdaDialogue_HasStartCheckpointAndEndLinePerLevel(int level)
        {
            Assert.IsNotEmpty(AdaDialogue.Start(level));
            Assert.IsNotEmpty(AdaDialogue.CheckpointHint(level, 1));
            Assert.IsNotEmpty(AdaDialogue.CheckpointHint(level, 2));
            Assert.IsNotEmpty(AdaDialogue.End(level));
        }

        // ODD S68: pressing T at checkpoint N shows the hint for the next stretch.
        [TestCase(1, 1, "Ada: Sube la escalinata del zigurat; el viento empuja de lado.")]
        [TestCase(1, 2, "Ada: Vence al guardián del zigurat y sube al templo superior.")]
        [TestCase(2, 1, "Ada: Cruza la sala de columnas; las antorchas queman al tocarlas.")]
        [TestCase(2, 2, "Ada: Apofis espera en la cámara del Duat. Después, el santuario.")]
        [TestCase(3, 1, "Ada: Sube la ladera esquivando las rocas y las columnas que caen.")]
        [TestCase(3, 2, "Ada: Cronos guarda el templo en ruinas. Después, el altar.")]
        [TestCase(4, 1, "Ada: Recorre el adarve y esquiva las carretas.")]
        [TestCase(4, 2, "Ada: Chiyou espera en el tramo ancho; la torre del estandarte está detrás.")]
        public void AdaDialogue_CheckpointHint_NamesTheNextStretch(int level, int checkpoint, string expected)
        {
            Assert.AreEqual(expected, AdaDialogue.CheckpointHint(level, checkpoint));
        }

        [Test]
        public void AdaDialogue_UnknownLevelFallsBackToGenericLine()
        {
            Assert.IsNotEmpty(AdaDialogue.Start(99));
        }

        [Test]
        public void LevelSummary_ShowsScoreGlyphsFuelAndAchievements()
        {
            string text = LevelSummary.Format(80, 6, 8, 12f, new[] { "Primer vuelo" });
            StringAssert.Contains("Puntaje: 80%", text);
            StringAssert.Contains("Glifos: 6/8", text);
            StringAssert.Contains("Combustible: 12", text);
            StringAssert.Contains("Primer vuelo", text);
        }

        [Test]
        public void StoryScripts_CarryTheFarewellPhrases()
        {
            CollectionAssert.Contains(StoryScripts.Epilogue, "El siguiente capítulo lo escribes tú");
            CollectionAssert.Contains(StoryScripts.Farewell, "Ada: Gracias por recordar.");
            Assert.IsNotEmpty(StoryScripts.Intro);
            Assert.IsNotEmpty(StoryScripts.Credits);
        }
    }
}
