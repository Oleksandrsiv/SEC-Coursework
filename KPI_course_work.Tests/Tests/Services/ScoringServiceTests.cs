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

        // P2: Інваріант - Вихідна оцінка завжди має перебувати в межах допустимого математичного діапазону.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })] // Reverted to classic array syntax for xUnit discovery
        public void CalculateScore_ScoreIsAlwaysWithinValidRange(ScoringScenario scenario)
        {
            var result = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            result.Score.Should().BeInRange(0, result.MaxScore);
        }

        // P3: Ідемпотентність - Виконання розрахунку двічі дає абсолютно той самий результат.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_CalledTwice_ReturnsIdenticalResults(ScoringScenario scenario)
        {
            var firstResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);
            var secondResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            firstResult.Should().BeEquivalentTo(secondResult);
        }

        // P8: Без винятків - Коректні об'єкти доменної моделі в жодному разі не повинні призводити до збою в роботі сервісу.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_ValidInput_NeverThrowsException(ScoringScenario scenario)
        {
            Action act = () => _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

            act.Should().NotThrow();
        }

        // P6: Метаморфічна - Зміна вхідних даних у відомий спосіб призводить до передбачуваної зміни вихідних даних.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void CalculateScore_SkipOneQuestion_DecreasesScoreByQuestionPoints(Test test)
        {
            // Arrange
            var perfectAnswers = new Dictionary<int, List<int>>();
            foreach (var q in test.Questions!)
            {
                var correctIds = q.AnswerOptions.Where(a => a.IsCorrect).Select(a => a.Id).ToList();
                perfectAnswers[q.Id] = correctIds;
            }

            var perfectResult = _sut.CalculateScore(test, perfectAnswers);

            var firstQuestion = test.Questions!.First();

            // Act
            var imperfectAnswers = new Dictionary<int, List<int>>(perfectAnswers);
            imperfectAnswers.Remove(firstQuestion.Id);

            var imperfectResult = _sut.CalculateScore(test, imperfectAnswers);

            // Assert
            imperfectResult.Score.Should().BeApproximately(perfectResult.Score - firstQuestion.Points, 1e-6);
        }

        // P4: Різні шляхи - Перестановка порядку питань у тесті та порядку обраних варіантів відповіді має приводити до того самого результату.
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

        // P6: Метаморфічна (з передумовою When) - Додавання ще однієї неправильної відповіді у MultipleChoice ніколи не повинно збільшувати підсумковий бал.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public Property CalculateScore_AddingWrongOptionInMultipleChoice_NeverIncreasesScore(ScoringScenario scenario)
        {
            // Шукаємо MultipleChoice питання, у якому є хоча б один ще не обраний неправильний варіант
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
                var beforeResult = _sut.CalculateScore(scenario.Test, scenario.UserAnswers);

                var modifiedAnswers = scenario.UserAnswers.ToDictionary(
                    kv => kv.Key,
                    kv => new List<int>(kv.Value));

                if (!modifiedAnswers.ContainsKey(targetQuestion!.Id))
                {
                    modifiedAnswers[targetQuestion.Id] = [];
                }

                modifiedAnswers[targetQuestion.Id].Add(unselectedWrongOption!.Id);

                var afterResult = _sut.CalculateScore(scenario.Test, modifiedAnswers);

                ok = afterResult.Score <= beforeResult.Score + 1e-9;
            }

            return ok.When(hasCandidate);
        }

        // Перевірка генератора - Усі згенеровані сценарії мають проходити бізнес-валідацію та містити лише існуючі ID питань і варіантів.
        [Property(Arbitrary = new[] { typeof(TestDataGen) })]
        public void TestDataGen_AlwaysProducesValidTestsAndMatchingAnswerIds(ScoringScenario scenario)
        {
            bool isValid = _validator.IsTestValidForPublishing(scenario.Test, out string error);
            isValid.Should().BeTrue(error);

            var questionsById = scenario.Test.Questions!.ToDictionary(q => q.Id);

            foreach (var (questionId, selectedOptionIds) in scenario.UserAnswers)
            {
                questionsById.Should().ContainKey(questionId);
                var validOptionIds = questionsById[questionId].AnswerOptions.Select(o => o.Id).ToHashSet();
                selectedOptionIds.Should().OnlyContain(id => validOptionIds.Contains(id));
            }
        }
    }
}