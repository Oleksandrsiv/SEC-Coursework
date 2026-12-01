using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using KPI_course_work.Models;
using KPI_course_work.Services;
using KPI_course_work.Tests.Generators;

namespace KPI_course_work.Tests.Services
{
    public class ScoringServiceTests
    {
        private readonly IScoringService _sut;
        private readonly ITestValidator _validator;

        public ScoringServiceTests()
        {
            _sut = new ScoringService();
            _validator = new TestValidator();
        }

        // P2 (Інваріант): підсумковий бал завжди перебуває в межах [0, MaxScore].
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_ScoreIsAlwaysWithinValidRange(ScoringScenario scenario)
        {
            // Act
            var result = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            // Assert
            result.Score.Should().BeInRange(0, result.MaxScore);
        }

        // P3 (Ідемпотентність): повторний розрахунок на тих самих даних повертає ідентичний результат.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_CalledTwice_ReturnsIdenticalResults(ScoringScenario scenario)
        {
            // Act
            var firstResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);
            var secondResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            // Assert
            firstResult.Should().BeEquivalentTo(secondResult);
        }

        // P8 (Без винятків): валідна доменна модель не повинна спричиняти винятків під час обчислення.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_ValidInput_NeverThrowsException(ScoringScenario scenario)
        {
            // Act
            Action act = () => _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            // Assert
            act.Should().NotThrow();
        }

        // P6 (Метаморфічна властивість): пропуск одного питання зменшує максимальний бал рівно на вагу цього питання.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_SkipOneQuestion_DecreasesScoreByQuestionPoints(Test test)
        {
            // Arrange
            var perfectAnswers = test.Questions!.ToDictionary(
                q => q.Id,
                q => q.AnswerOptions.Where(a => a.IsCorrect).Select(a => a.Id).ToList());

            var perfectResult = _sut.CalculateScore(test, perfectAnswers);
            var firstQuestion = test.Questions!.First();

            var imperfectAnswers = new Dictionary<int, List<int>>(perfectAnswers);
            imperfectAnswers.Remove(firstQuestion.Id);

            // Act
            var imperfectResult = _sut.CalculateScore(test, imperfectAnswers);

            // Assert
            imperfectResult.Score.Should().BeApproximately(perfectResult.Score - firstQuestion.Points, 1e-6);
        }

        // P4 (Інваріантність порядку): перестановка питань і обраних варіантів не впливає на результат.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_ReversedQuestionsAndOptionsOrder_ReturnsSameScore(ScoringScenario scenario)
        {
            // Arrange
            var reversedTest = new Test
            {
                Id = scenario.Test.Id,
                Title = scenario.Test.Title,
                ShowAnswersAtEnd = scenario.Test.ShowAnswersAtEnd,
                Questions = scenario.Test.Questions!.AsEnumerable().Reverse().ToList()
            };

            var reversedAnswers = scenario.UserAnswers.ToDictionary(
                kv => kv.Key,
                kv => kv.Value.AsEnumerable().Reverse().ToList());

            // Act
            var originalResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);
            var reversedResult = _sut.CalculateScore(reversedTest, reversedAnswers);

            // Assert
            reversedResult.MaxScore.Should().Be(originalResult.MaxScore);
            reversedResult.Score.Should().BeApproximately(originalResult.Score, 1e-9);
        }

        // P6 (Метаморфічна властивість із передумовою): вибір додаткової хибної відповіді у MultipleChoice не збільшує бал.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public Property CalculateScore_AddingWrongOptionInMultipleChoice_NeverIncreasesScore(ScoringScenario scenario)
        {
            // Arrange: шукаємо MultipleChoice питання з хоча б одним необраним неправильним варіантом
            Question? targetQuestion = null;
            AnswerOption? unselectedWrongOption = null;

            foreach (var q in scenario.Test.Questions!.Where(q => q.Type == QuestionType.MultipleChoice))
            {
                scenario.UserAnswers.TryGetValue(q.Id, out var selectedIds);
                selectedIds ??= [];

                var wrongOpt = q.AnswerOptions.FirstOrDefault(o => !o.IsCorrect && !selectedIds.Contains(o.Id));
                if (wrongOpt != null)
                {
                    targetQuestion = q;
                    unselectedWrongOption = wrongOpt;
                    break;
                }
            }

            bool hasCandidate = targetQuestion != null && unselectedWrongOption != null;
            bool ok = true;

            if (hasCandidate)
            {
                // Act
                var beforeResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

                var modifiedAnswers = scenario.UserAnswers.ToDictionary(
                    kv => kv.Key,
                    kv => new List<int>(kv.Value));

                modifiedAnswers.TryAdd(targetQuestion!.Id, []);
                modifiedAnswers[targetQuestion.Id].Add(unselectedWrongOption!.Id);

                var afterResult = _sut.CalculateScore(scenario.Test, modifiedAnswers);

                // Assert
                ok = afterResult.Score <= beforeResult.Score + 1e-9;
            }

            return ok.When(hasCandidate);
        }

        // Перевірка якості генератора: усі згенеровані сценарії валідні й містять коректні ID відповідей.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void TestDataGen_AlwaysProducesValidTestsAndMatchingAnswerIds(ScoringScenario scenario)
        {
            // Act
            bool isValid = _validator.IsTestValidForPublishing(scenario.Test, out string error);
            var questionsById = scenario.Test.Questions!.ToDictionary(q => q.Id);

            // Assert
            isValid.Should().BeTrue(error);

            foreach (var (questionId, selectedOptionIds) in scenario.UserAnswers)
            {
                questionsById.Should().ContainKey(questionId);
                var validOptionIds = questionsById[questionId].AnswerOptions.Select(o => o.Id).ToHashSet();
                selectedOptionIds.Should().OnlyContain(id => validOptionIds.Contains(id));
            }
        }
    }
}