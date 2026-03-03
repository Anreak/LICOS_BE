namespace licos_be.Interfaces.IServices
{
    public interface INotificationTemplateService
    {
        (string subject, string body) Generate(
            string type,
            Dictionary<string, string> data);
    }
}
