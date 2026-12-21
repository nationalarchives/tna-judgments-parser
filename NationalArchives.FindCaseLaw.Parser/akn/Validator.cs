#nullable enable

using System.Collections.Generic;
using System.Linq;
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
        using (var stream = assembly.GetManifestResourceStream("akn.akomantoso30.xsd")!)
        {
            using (var reader = XmlReader.Create(stream))
            {
                var akn = XmlSchema.Read(reader, null)!;
                MakeIdentificationOptional(akn);
                Schemas.Add(akn);
            }
        }

        using (var stream = assembly.GetManifestResourceStream("akn.xml.xsd")!)
        {
            using (var reader = XmlReader.Create(stream))
            {
                Schemas.Add("http://www.w3.org/XML/1998/namespace", reader);
            }
        }
    }

    /// <summary>
    /// Akoma Ntoso requires `identification` as the first child of every `meta`, but the FCL parser's output
    /// doesn't need it: only the final XML served to the public has to be fully compliant. Relax the schema in memory
    /// rather than editing the XSD, which the legislation validator also uses as its full Akoma Ntoso check.
    /// </summary>
    private static void MakeIdentificationOptional(XmlSchema akn)
    {
        var meta = akn.Items.OfType<XmlSchemaElement>().Single(e => e.Name == "meta");
        var sequence = (XmlSchemaSequence)((XmlSchemaComplexType)meta.SchemaType!).Particle!;
        var identification = sequence.Items.OfType<XmlSchemaElement>()
                                     .Single(e => e.RefName.Name == "identification");
        identification.MinOccurs = 0;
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
