using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.UnitTests.StudyPlans;

public class StudyPlanQuestionRulesTests
{
    private static SaveStudyPlanQuestionAnswerRequest Text(string text, bool isCorrect = false) => new(null, text, null, null, isCorrect);

    [Fact]
    public void A_single_choice_question_needs_exactly_one_correct_answer()
    {
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(
            StudyPlanQuestionTypeEnum.SingleChoice, [Text("2", true), Text("3", true)]));

        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(
            StudyPlanQuestionTypeEnum.SingleChoice, [Text("2"), Text("3")]));

        var answers = StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.SingleChoice, [Text("2", true), Text("3")]);

        Assert.Equal([0, 1], answers.Select(x => x.OrderIndex));
    }

    [Fact]
    public void A_multiple_choice_question_needs_two_options_and_a_correct_one()
    {
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.MultipleChoice, [Text("2", true)]));
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.MultipleChoice, [Text("2"), Text("3")]));

        Assert.Equal(2, StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.MultipleChoice, [Text("2", true), Text("3", true)]).Count);
    }

    [Fact]
    public void Text_answers_are_all_accepted_answers_and_must_differ()
    {
        var answers = StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.Text, [Text("eigenvector"), Text("eigen vector")]);

        Assert.All(answers, x => Assert.True(x.IsCorrect));
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.Text, [Text("Eigenvector"), Text("eigenvector")]));
        Assert.Empty(StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.Text, null));
    }

    [Fact]
    public void File_and_link_questions_take_one_matching_model_answer()
    {
        var fileId = Guid.NewGuid();

        Assert.Equal(fileId, StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.File, [new(null, null, fileId, null, false)]).Single().FileId);
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.File, [Text("solution")]));

        Assert.Equal("https://example.com/a", StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.Link, [new(null, null, null, "https://example.com/a", false)]).Single().Url);
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(StudyPlanQuestionTypeEnum.Link, [new(null, null, null, "javascript:alert(1)", false)]));
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(
            StudyPlanQuestionTypeEnum.Link, [new(null, null, null, "https://a.com", false), new(null, null, null, "https://b.com", false)]));
    }

    [Fact]
    public void Choice_answers_can_not_carry_files_or_links()
    {
        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(
            StudyPlanQuestionTypeEnum.SingleChoice, [new(null, "2", Guid.NewGuid(), null, true), Text("3")]));
    }

    [Fact]
    public void The_same_answer_can_not_be_listed_twice()
    {
        var id = Guid.NewGuid();

        Assert.Throws<BadRequestException>(() => StudyPlanQuestionRules.ValidateAnswers(
            StudyPlanQuestionTypeEnum.MultipleChoice, [new(id, "2", null, null, true), new(id, "3", null, null, false)]));
    }
}
