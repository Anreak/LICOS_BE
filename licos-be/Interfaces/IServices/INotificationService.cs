namespace licos_be.Interfaces.IServices
{
    public interface INotificationService
    {
        Task NotifyAsync(
            Guid receiverId,
            string type,
            Dictionary<string, string> data,
            bool sendEmail = true);

        Task NotifyManyAsync(
            List<Guid> receiverIds,
            string type,
            Dictionary<string, string> data,
            bool sendEmail = true);
    }
}
