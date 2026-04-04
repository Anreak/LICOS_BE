using System;
using System.Collections.Generic;

namespace licos_be.Models;

public partial class CertTemplateField
{
    public Guid FieldId { get; set; }

    public Guid? TemplateId { get; set; }

    public string? FieldName { get; set; }

    public double? PosX { get; set; }

    public double? PosY { get; set; }

    public double? Width { get; set; }

    public double? Height { get; set; }

    public string? Style { get; set; }

    public virtual CertificateTemplate? Template { get; set; }
}
