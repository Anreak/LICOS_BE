namespace licos_be.Constants;

public static class CertificateFields
{
    // Smart Fields (Resolved dynamically based on relational entity data)
    public const string WinnerName = "WinnerName";
    public const string CompetitionName = "CompetitionName";
    public const string PrizeName = "PrizeName";
    public const string IssueDate = "IssueDate";
    public const string CertificateId = "CertificateId";
    public const string QRCode = "QRCode";
    
    // Custom Fields (Literal Text inserted by Organizer via UI)
    public const string AwardNote = "AwardNote";
    public const string CustomText = "CustomText";

    public static readonly string[] AllFields = 
    { 
        WinnerName, CompetitionName, PrizeName, IssueDate, CertificateId, QRCode, AwardNote, CustomText 
    };
}
