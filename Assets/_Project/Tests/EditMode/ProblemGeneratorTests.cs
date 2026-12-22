using System;
using KirazBahcesi.Models;
using NUnit.Framework;

namespace KirazBahcesi.Tests
{
    public class ProblemGeneratorTests
    {
        private Random _rng;

        [SetUp]
        public void SetUp()
        {
            _rng = new Random(42);
        }

        [Test]
        public void SakuranboAddition_SplitsCorrectlyToMakeTen()
        {
            for (int i = 0; i < 30; i++)
            {
                var p = ProblemGenerator.GenerateSakuranbo(CurriculumLevel.Grade1_TYMM, false, null, _rng);
                Assert.AreEqual(ProblemKind.SakuranboAddMake10, p.Kind);
                Assert.AreEqual(10, p.OperandA + p.SplitPartToTen);
                Assert.AreEqual(p.OperandB, p.SplitPartToTen + p.SplitRemainder);
                Assert.AreEqual(10 + p.SplitRemainder, p.TargetAnswer);
                Assert.AreEqual(p.OperandA + p.OperandB, p.TargetAnswer);
            }
        }

        [Test]
        public void SakuranboSubtraction_Genpo_SubtractsFromTenFirst()
        {
            for (int i = 0; i < 20; i++)
            {
                var p = ProblemGenerator.GenerateSakuranbo(CurriculumLevel.Grade1_TYMM, true, true, _rng);
                Assert.AreEqual(ProblemKind.SakuranboSubGenpo, p.Kind);
                Assert.GreaterOrEqual(p.OperandB, 6);
                Assert.AreEqual(p.OperandA, 10 + p.SplitRemainder);
                Assert.AreEqual((10 - p.OperandB) + p.SplitRemainder, p.TargetAnswer);
            }
        }

        [Test]
        public void SakuranboSubtraction_GenGenpo_ReachesTenFirst()
        {
            for (int i = 0; i < 20; i++)
            {
                var p = ProblemGenerator.GenerateSakuranbo(CurriculumLevel.Grade1_TYMM, true, false, _rng);
                Assert.AreEqual(ProblemKind.SakuranboSubGenGenpo, p.Kind);
                Assert.LessOrEqual(p.OperandB, 5);
                Assert.AreEqual(10, p.OperandA - p.SplitPartToTen);
                Assert.AreEqual(p.OperandB, p.SplitPartToTen + p.SplitRemainder);
                Assert.AreEqual(10 - p.SplitRemainder, p.TargetAnswer);
            }
        }

        [Test]
        public void NumberStringSet_ProducesThreeConnectedMakeTenSteps()
        {
            var set = ProblemGenerator.GenerateNumberStringSet(CurriculumLevel.Grade1_TYMM, _rng);
            Assert.AreEqual(3, set.Count);
            Assert.AreEqual(10, set[0].TargetAnswer);
            Assert.AreEqual(set[1].TargetAnswer, set[2].TargetAnswer);
            Assert.AreEqual(set[0].OperandA, set[2].OperandA);
        }

        [Test]
        public void TenFrame_Grade1Concrete_RespectsSubitisingLimitOfFive()
        {
            for (int i = 0; i < 25; i++)
            {
                var p = ProblemGenerator.GenerateTenFrame(CurriculumLevel.Grade1_TYMM, ScaffoldLevel.FullConcrete, false, _rng);
                Assert.LessOrEqual(p.OperandA, 5);
                Assert.GreaterOrEqual(p.OperandA, 1);
            }
        }

        [Test]
        public void GardenPath_RespectsMebGradeRanges()
        {
            var g2 = ProblemGenerator.GenerateGardenPath(CurriculumLevel.Grade2_TYMM, _rng);
            Assert.LessOrEqual(g2.TargetAnswer, 100);

            var g3 = ProblemGenerator.GenerateGardenPath(CurriculumLevel.Grade3_TYMM, _rng);
            Assert.Greater(g3.TargetAnswer, 100);
            Assert.LessOrEqual(g3.TargetAnswer, 1000);
        }
    }
}
