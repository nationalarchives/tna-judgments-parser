using System.Collections.Generic;
using System.Xml;
using System.Xml.Schema;

namespace UK.Gov.Legislation.Judgments.AkomaNtoso;

public interface IValidator
{
    List<ValidationEventArgs> Validate(XmlDocument akn);
}

public class Validator : IValidator
{
    private readonly XmlSchemaSet Schemas = new();

    public Validator()
    {
        // The schemas are embedded in the judgments assembly, which shares them with the legislation validator
        var assembly = typeof(Builder).Assembly;
        using (var stream = assembly.GetManifestResourceStream("akn.akomantoso30.xsd"))
        {
            using (var reader = XmlReader.Create(stream))
            {
                Schemas.Add(Builder.ns, reader);
            }
        }

        using (var stream = assembly.GetManifestResourceStream("akn.xml.xsd"))
        {
            using (var reader = XmlReader.Create(stream))
            {
                Schemas.Add("http://www.w3.org/XML/1998/namespace", reader);
            }
        }
    }

    public List<ValidationEventArgs> Validate(XmlDocument akn)
    {
        var copy = (XmlDocument)akn.CloneNode(true);
        copy.Schemas = Schemas;
        var errors = new List<ValidationEventArgs>();
        copy.Validate((sender, e) => errors.Add(e)); // modifies the DOM
        return errors;
    }
}
