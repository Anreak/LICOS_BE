using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CertTemplateField
{
    public Guid FieldId { get; set; }

    public Guid? TemplateId { get; set; }

    public string? FieldName { get; set; }

    public int? PosX { get; set; }

    public int? PosY { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public string? Style { get; set; }

    public virtual CertificateTemplate? Template { get; set; }
}
