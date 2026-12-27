using RefLab.Domain.Billing;
using RefLab.Domain.ClinicalKnowledge;
using RefLab.Domain.Configuration;
using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Patients;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Tests.ClinicalContent;

/// <summary>
/// The clinical content of the laboratory.
/// </summary>
/// <remarks>
/// <para>
/// The classes below carry the content the laboratory owns — the correction
/// of a result, the comment of an analyte, the treatment of a patient, the
/// doctor who asked for the examination — and the marker of an abnormal
/// result. They had no test at all, so a change to any of them could have
/// broken the laboratory without a single test noticing.
/// </para>
/// </remarks>
public sealed class ClinicalContentTests
{
    /// <summary>
    /// The marker of a result is rendered in the form the laboratory chose.
    /// </summary>
    /// <remarks>
    /// A normal result carries no marker in the letter and in the symbol
    /// mode: the marker marks what is abnormal. In the word mode the
    /// classification is printed as it is, because that is the mode the
    /// laboratory chooses when it wants the word rather than the symbol.
    /// </remarks>
    [Theory]
    [InlineData(ResultClassification.High, "H")]
    [InlineData(ResultClassification.Low, "L")]
    [InlineData(ResultClassification.Critical, "C")]
    [InlineData(ResultClassification.Abnormal, "A")]
    [InlineData(ResultClassification.Unclassified, "?")]
    [InlineData(ResultClassification.Normal, "")]
    public void The_marker_of_a_result_is_rendered_as_a_letter(
        ResultClassification classification,
        string expected)
    {
        Assert.Equal(
            expected,
            ResultFlagRenderer.Render(classification, LaboratorySettings.FlagRenderingLetter));
    }

    /// <summary>
    /// The marker of a result is rendered as a symbol.
    /// </summary>
    [Theory]
    [InlineData(ResultClassification.High, "\u25B2")]
    [InlineData(ResultClassification.Low, "\u25BC")]
    [InlineData(ResultClassification.Critical, "\u25A0")]
    [InlineData(ResultClassification.Abnormal, "\u25CF")]
    [InlineData(ResultClassification.Unclassified, "\u25CB")]
    [InlineData(ResultClassification.Normal, "")]
    public void The_marker_of_a_result_is_rendered_as_a_symbol(
        ResultClassification classification,
        string expected)
    {
        Assert.Equal(
            expected,
            ResultFlagRenderer.Render(classification, LaboratorySettings.FlagRenderingSymbol));
    }

    /// <summary>
    /// The marker of a result is rendered as a word.
    /// </summary>
    [Fact]
    public void The_marker_of_a_result_is_rendered_as_a_word()
    {
        Assert.Equal(
            "High",
            ResultFlagRenderer.Render(ResultClassification.High, LaboratorySettings.FlagRenderingWord));

        // A mode the laboratory has not chosen falls back to the word, so
        // that a marker is never lost.
        Assert.Equal(
            "Critical",
            ResultFlagRenderer.Render(ResultClassification.Critical, 99));
    }

    /// <summary>
    /// A result that carries no classification carries no marker.
    /// </summary>
    [Fact]
    public void A_result_that_carries_no_classification_carries_no_marker()
    {
        Assert.Equal(string.Empty, ResultFlagRenderer.Render(null, LaboratorySettings.FlagRenderingLetter));
        Assert.Equal(string.Empty, ResultFlagRenderer.Render(null, LaboratorySettings.FlagRenderingSymbol));
        Assert.Equal(string.Empty, ResultFlagRenderer.Render(null, LaboratorySettings.FlagRenderingWord));
    }

    /// <summary>
    /// A correction carries the expression that produces the factor.
    /// </summary>
    [Fact]
    public void A_correction_carries_the_expression_that_produces_the_factor()
    {
        var correction = CorrectionFactor.Create(11, 5001, "  Dilution  ", "  1.5  ");

        Assert.Equal(11, correction.Id);
        Assert.Equal(5001, correction.TestCode);
        Assert.Equal("Dilution", correction.Name);
        Assert.Equal("1.5", correction.Expression);
        Assert.True(correction.IsActive);
    }

    /// <summary>
    /// A correction that carries nothing is refused.
    /// </summary>
    [Fact]
    public void A_correction_that_carries_nothing_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() => CorrectionFactor.Create(0, 5001, "name", "1"));
        Assert.Throws<InvalidPatientOrderException>(() => CorrectionFactor.Create(1, 0, "name", "1"));
        Assert.Throws<InvalidPatientOrderException>(() => CorrectionFactor.Create(1, 5001, "  ", "1"));
        Assert.Throws<InvalidPatientOrderException>(() => CorrectionFactor.Create(1, 5001, "name", "  "));
    }

    /// <summary>
    /// The expression of a correction is amended, and the correction is
    /// withdrawn and put back.
    /// </summary>
    [Fact]
    public void The_expression_of_a_correction_is_amended_and_its_state_is_changed()
    {
        var correction = CorrectionFactor.Create(11, 5001, "Dilution", "1.5");

        correction.SetExpression("  2.0  ");

        Assert.Equal("2.0", correction.Expression);

        correction.SetActive(false);

        Assert.False(correction.IsActive);

        correction.SetActive(true);

        Assert.True(correction.IsActive);

        Assert.Throws<InvalidPatientOrderException>(() => correction.SetExpression("  "));
    }

    /// <summary>
    /// A comment carries its text verbatim, in Arabic and in English.
    /// </summary>
    [Fact]
    public void A_comment_carries_its_text_verbatim()
    {
        var arabic = TestComment.Create(7, 5001, "  Underwood the patient's fasting  ");
        var english = TestComment.Create(8, 5001, "  Sample haemolysed  ");

        Assert.Equal(7, arabic.Id);
        Assert.Equal(5001, arabic.TestCode);
        Assert.Equal("Underwood the patient's fasting", arabic.Text);
        Assert.Equal("Sample haemolysed", english.Text);

        // The text of a comment is clinical content and is stored exactly as
        // the laboratory wrote it, in whatever script it wrote it.
        var arabicText = TestComment.Create(9, 5001, "العينة من فالين");

        Assert.Equal("العينة من فالين", arabicText.Text);
    }

    /// <summary>
    /// A comment that carries nothing is refused.
    /// </summary>
    [Fact]
    public void A_comment_that_carries_nothing_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() => TestComment.Create(0, 5001, "text"));
        Assert.Throws<InvalidPatientOrderException>(() => TestComment.Create(1, 0, "text"));
        Assert.Throws<InvalidPatientOrderException>(() => TestComment.Create(1, 5001, "   "));
    }

    /// <summary>
    /// The text of a comment is amended, and an empty text is refused.
    /// </summary>
    [Fact]
    public void The_text_of_a_comment_is_amended()
    {
        var comment = TestComment.Create(7, 5001, "The first text");

        comment.SetText("  The second text  ");

        Assert.Equal("The second text", comment.Text);

        Assert.Throws<InvalidPatientOrderException>(() => comment.SetText("   "));
    }

    /// <summary>
    /// A treatment belongs to a patient and carries a name.
    /// </summary>
    [Fact]
    public void A_treatment_belongs_to_a_patient_and_carries_a_name()
    {
        var patientId = new PatientId(Guid.NewGuid());

        var treatment = PatientTreatment.Create(patientId, "  Metformin  ", new DateOnly(2026, 3, 1));

        Assert.NotEqual(Guid.Empty, treatment.Id);
        Assert.Equal(patientId, treatment.PatientId);
        Assert.Equal("Metformin", treatment.Name);
        Assert.Equal(new DateOnly(2026, 3, 1), treatment.StartedOn);
        Assert.Null(treatment.StoppedOn);
        Assert.Null(treatment.Notes);
    }

    /// <summary>
    /// A treatment that belongs to nobody, or carries no name, is refused.
    /// </summary>
    [Fact]
    public void A_treatment_that_belongs_to_nobody_is_refused()
    {
        Assert.Throws<InvalidPatientOrderException>(() =>
            PatientTreatment.Create(new PatientId(Guid.Empty), "Metformin"));

        Assert.Throws<InvalidPatientOrderException>(() =>
            PatientTreatment.Create(new PatientId(Guid.NewGuid()), "   "));
    }

    /// <summary>
    /// The note of a treatment is amended, and an empty note clears it.
    /// </summary>
    [Fact]
    public void The_note_of_a_treatment_is_amended()
    {
        var treatment = PatientTreatment.Create(
            new PatientId(Guid.NewGuid()),
            "Metformin",
            notes: "  Twice daily  ");

        Assert.Equal("Twice daily", treatment.Notes);

        treatment.SetNotes("  Once daily  ");

        Assert.Equal("Once daily", treatment.Notes);

        // An empty note clears the note rather than storing an empty one.
        treatment.SetNotes("   ");

        Assert.Null(treatment.Notes);
    }

    /// <summary>
    /// The day a treatment stopped is recorded.
    /// </summary>
    [Fact]
    public void The_day_a_treatment_stopped_is_recorded()
    {
        var treatment = PatientTreatment.Create(new PatientId(Guid.NewGuid()), "Metformin");

        Assert.Null(treatment.StoppedOn);

        treatment.Stop(new DateOnly(2026, 3, 10));

        Assert.Equal(new DateOnly(2026, 3, 10), treatment.StoppedOn);
    }

    /// <summary>
    /// A treating physician carries a code and a name.
    /// </summary>
    [Fact]
    public void A_treating_physician_carries_a_code_and_a_name()
    {
        var physician = TreatingPhysician.Create(3, "  TP-001  ", "  Dr. Amina  ");

        Assert.Equal(3, physician.Id);
        Assert.Equal("TP-001", physician.Code);
        Assert.Equal("Dr. Amina", physician.Name);
        Assert.Null(physician.Phone);
    }

    /// <summary>
    /// A treating physician that carries nothing is refused.
    /// </summary>
    [Fact]
    public void A_treating_physician_that_carries_nothing_is_refused()
    {
        Assert.Throws<InvalidPaymentException>(() => TreatingPhysician.Create(0, "TP-001", "Dr. Amina"));
        Assert.Throws<InvalidPaymentException>(() => TreatingPhysician.Create(3, "   ", "Dr. Amina"));
        Assert.Throws<InvalidPaymentException>(() => TreatingPhysician.Create(3, "TP-001", "   "));
    }

    /// <summary>
    /// The telephone number of a treating physician is recorded, and an empty
    /// number clears it.
    /// </summary>
    [Fact]
    public void The_telephone_number_of_a_treating_physician_is_recorded()
    {
        var physician = TreatingPhysician.Create(3, "TP-001", "Dr. Amina");

        physician.SetPhone("  +20 100 000 0000  ");

        Assert.Equal("+20 100 000 0000", physician.Phone);

        physician.SetPhone("   ");

        Assert.Null(physician.Phone);
    }
}
