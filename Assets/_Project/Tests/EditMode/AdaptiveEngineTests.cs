using KirazBahcesi.Core;
using KirazBahcesi.Models;
using NUnit.Framework;

namespace KirazBahcesi.Tests
{
    public class AdaptiveEngineTests
    {
        private AdaptiveEngine _engine;
        private ChildProfile _profile;
        private MathProblem _sampleProblem;

        [SetUp]
        public void SetUp()
        {
            _engine = new AdaptiveEngine();
            _profile = ChildProfile.CreateDefault("Test Çocuk", 7, CurriculumLevel.Grade1_TYMM);
            _sampleProblem = new MathProblem
            {
                Topic = TopicArea.TenFrameCrate,
                Kind = ProblemKind.TenFrameSubitise,
                OperandA = 7,
                TargetAnswer = 7
            };
        }

        [Test]
        public void TwoConsecutiveCorrect_FadesScaffoldUpByOneStep()
        {
            var r1 = _engine.RecordAttempt(_profile, _sampleProblem, true);
            Assert.IsFalse(r1.ScaffoldFadedUp);
            Assert.AreEqual(ScaffoldLevel.FullConcrete, r1.NewScaffold);

            var r2 = _engine.RecordAttempt(_profile, _sampleProblem, true);
            Assert.IsTrue(r2.ScaffoldFadedUp);
            Assert.AreEqual(ScaffoldLevel.StructuredFiveTen, r2.NewScaffold);
        }

        [Test]
        public void Mistake_TriggersWorkedExampleAndCalmRetry_WithoutPunishingScaffold()
        {
            // Önce 1 kademe ilerlet
            _engine.RecordAttempt(_profile, _sampleProblem, true);
            _engine.RecordAttempt(_profile, _sampleProblem, true);

            var wrong = _engine.RecordAttempt(_profile, _sampleProblem, false);
            Assert.IsFalse(wrong.IsCorrect);
            Assert.IsTrue(wrong.ShouldPlayWorkedExample);
            Assert.IsTrue(wrong.AllowCalmRetry);
            Assert.AreEqual(ScaffoldLevel.StructuredFiveTen, wrong.NewScaffold);
        }

        [Test]
        public void ChildCanStepDownVisualSupport_WithoutPenalty()
        {
            _engine.RecordAttempt(_profile, _sampleProblem, true);
            _engine.RecordAttempt(_profile, _sampleProblem, true);
            Assert.AreEqual(ScaffoldLevel.StructuredFiveTen, _profile.GetOrCreateMastery(TopicArea.TenFrameCrate).CurrentScaffold);

            var stepped = _engine.RequestMoreVisualSupport(_profile, TopicArea.TenFrameCrate);
            Assert.AreEqual(ScaffoldLevel.FullConcrete, stepped);
        }

        [Test]
        public void Grade2Plus_ConsistentLevel0BasicSupport_TriggersNonDiagnosticTeacherNote()
        {
            var grade2Profile = ChildProfile.CreateDefault("Ece", 8, CurriculumLevel.Grade2_TYMM);
            bool triggeredBefore = _engine.ShouldShowGentleTeacherNote(grade2Profile, out _);
            Assert.IsFalse(triggeredBefore);

            for (int i = 0; i < AdaptiveEngine.BasicSupportNoteThreshold; i++)
            {
                // Hata / temel destek kullanımını simüle et (Level 0'da kalır)
                _engine.RecordAttempt(grade2Profile, _sampleProblem, false);
            }

            bool triggeredAfter = _engine.ShouldShowGentleTeacherNote(grade2Profile, out string note);
            Assert.IsTrue(triggeredAfter);
            StringAssert.Contains("tanı değildir", note);
        }

        [Test]
        public void Grade1_NeverTriggersGrade2TeacherNote()
        {
            for (int i = 0; i < 10; i++)
                _engine.RecordAttempt(_profile, _sampleProblem, false);

            Assert.IsFalse(_engine.ShouldShowGentleTeacherNote(_profile, out _));
        }
    }
}
