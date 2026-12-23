#nullable enable

using System.Xml;
using System.Xml.Schema;

using Shouldly;

using UK.Gov.Legislation.Judgments.AkomaNtoso;

using Xunit;

namespace test.akn;

public class TestValidator
{
    private readonly Validator validator = new();

    [Fact]
    public void Validate_NoIdentification_ReturnsNoErrors()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta/>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_NoIdentificationInAttachment_ReturnsNoErrors()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta/>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                      <attachments><attachment><doc name="annex">
                                        <meta/>
                                        <mainBody><p>Annex</p></mainBody>
                                      </doc></attachment></attachments>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_CompleteIdentification_ReturnsNoErrors()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta><identification source="#source">
                                        <FRBRWork>
                                          <FRBRthis value="work"/><FRBRuri value="work"/><FRBRdate date="2020-01-01" name="judgment"/>
                                          <FRBRauthor href="#author"/><FRBRcountry value="GB-UKM"/>
                                        </FRBRWork>
                                        <FRBRExpression>
                                          <FRBRthis value="expression"/><FRBRuri value="expression"/><FRBRdate date="2020-01-01" name="judgment"/>
                                          <FRBRauthor href="#author"/><FRBRlanguage language="eng"/>
                                        </FRBRExpression>
                                        <FRBRManifestation>
                                          <FRBRthis value="manifestation"/><FRBRuri value="manifestation"/><FRBRdate date="2020-01-01" name="transform"/>
                                          <FRBRauthor href="#author"/>
                                        </FRBRManifestation>
                                      </identification></meta>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_CompleteIdentificationInAttachment_ReturnsNoErrors()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta/>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                      <attachments><attachment><doc name="annex">
                                        <meta><identification source="#source">
                                          <FRBRWork>
                                            <FRBRthis value="annex-work"/><FRBRuri value="annex-work"/><FRBRdate date="2020-01-01" name="judgment"/>
                                            <FRBRauthor href="#author"/><FRBRcountry value="GB-UKM"/>
                                          </FRBRWork>
                                          <FRBRExpression>
                                            <FRBRthis value="annex-expression"/><FRBRuri value="annex-expression"/><FRBRdate date="2020-01-01" name="judgment"/>
                                            <FRBRauthor href="#author"/><FRBRlanguage language="eng"/>
                                          </FRBRExpression>
                                          <FRBRManifestation>
                                            <FRBRthis value="annex-manifestation"/><FRBRuri value="annex-manifestation"/><FRBRdate date="2020-01-01" name="transform"/>
                                            <FRBRauthor href="#author"/>
                                          </FRBRManifestation>
                                        </identification></meta>
                                        <mainBody><p>Annex</p></mainBody>
                                      </doc></attachment></attachments>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_IncompleteIdentification_ReturnsIncompleteContentError()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta><identification source="#source"/></meta>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        var error = errors.ShouldHaveSingleItem();
        error.Severity.ShouldBe(XmlSeverityType.Error);
        error.Message.ShouldBe(
            "The element 'identification' in namespace 'http://docs.oasis-open.org/legaldocml/ns/akn/3.0' has incomplete content. List of possible elements expected: 'FRBRWork' in namespace 'http://docs.oasis-open.org/legaldocml/ns/akn/3.0'.");
    }

    [Fact]
    public void Validate_UnknownElementInMeta_ReturnsInvalidChildElementError()
    {
        var akn = MakeXmlDocument("""
                                  <akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
                                    <judgment name="judgment">
                                      <meta><unknown/></meta>
                                      <header><p>Header</p></header>
                                      <judgmentBody><decision><p>Decision</p></decision></judgmentBody>
                                    </judgment>
                                  </akomaNtoso>
                                  """);

        var errors = validator.Validate(akn);

        var error = errors.ShouldHaveSingleItem();
        error.Severity.ShouldBe(XmlSeverityType.Error);
        error.Message.ShouldBe(
            "The element 'meta' in namespace 'http://docs.oasis-open.org/legaldocml/ns/akn/3.0' has invalid child element 'unknown' in namespace 'http://docs.oasis-open.org/legaldocml/ns/akn/3.0'. List of possible elements expected: 'identification, publication, classification, lifecycle, workflow, analysis, temporalData, references, notes, proprietary, presentation' in namespace 'http://docs.oasis-open.org/legaldocml/ns/akn/3.0'.");
    }

    private static XmlDocument MakeXmlDocument(string xmlString)
    {
        var akn = new XmlDocument();
        akn.LoadXml(xmlString);
        return akn;
    }
}
