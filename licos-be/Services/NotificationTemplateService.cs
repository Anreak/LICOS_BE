using licos_be.Constants;
using licos_be.Interfaces.IServices;

namespace licos_be.Services
{
    public class NotificationTemplateService : INotificationTemplateService
    {
        public (string subject, string body) Generate(
            string type,
            Dictionary<string, string> data)
        {
            var baseType = MapType(type);

            switch (baseType)
            {
                case NotificationTypes.CompetitionReminder:
                    return (
                        $"Nhắc nhở: {data["CompetitionName"]}",
                        $"Xin chào {data["UserName"]},<br/>" +
                        $"Sự kiện <b>{data["CompetitionName"]}</b> sẽ bắt đầu vào lúc {data["StartTime"]}."
                    );

                case NotificationTypes.CompetitionResult:
                    return (
                        $"Kết quả: {data["CompetitionName"]}",
                        $"Kết quả của <b>{data["CompetitionName"]}</b> đã được công bố."
                    );

                case NotificationTypes.CompetitionCancelled:
                    return (
                        $"Sự kiện đã hủy: {data["CompetitionName"]}",
                        $"Chúng tôi rất tiếc thông báo rằng <b>{data["CompetitionName"]}</b> đã bị hủy."
                    );

                case NotificationTypes.PendingAccessRequest:
                    return (
                        "Yêu cầu truy cập mới",
                        $"Người dùng <b>{data["UserName"]}</b> đã yêu cầu truy cập vào hệ thống."
                    );

                case NotificationTypes.SubmissionDeadlineReminder:
                    return (
                        "Nhắc nhở hạn nộp bài",
                        $"Xin chào {data["UserName"]},<br/>" +
                        $"Hạn nộp bài cho <b>{data["CompetitionName"]}</b> là lúc <b>{data["Deadline"]}</b>."
                    );

                case NotificationTypes.ScoreChanged:
                    string previousScore = data.ContainsKey("PreviousScore") ? data["PreviousScore"] : "N/A";
                    string updatedBy = data.ContainsKey("UpdatedBy") ? data["UpdatedBy"] : "Ban giám khảo";
                    string updatedAt = data.ContainsKey("UpdatedAt") ? data["UpdatedAt"] : DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm UTC");

                    return (
                        "Điểm số đã được cập nhật",
                        $"Xin chào {data["UserName"]},<br/>" +
                        $"Điểm số của bạn cho <b>{data["CompetitionName"]}</b> đã được cập nhật.<br/>" +
                        $"<b>Điểm cũ:</b> {previousScore}<br/>" +
                        $"<b>Điểm mới:</b> {data["Score"]}<br/>" +
                        $"<b>Cập nhật bởi:</b> {updatedBy}<br/>" +
                        $"<b>Thời gian cập nhật:</b> {updatedAt}<br/>"
                    );
                case "COMPETITION_SUSPENDED":
                    return (
                        $"Cuộc thi bị tạm dừng: {data["CompetitionName"]}",
                        $"Cuộc thi <b>{data["CompetitionName"]}</b> đã bị tạm dừng.<br/>" +
                        $"Trạng thái trước: <b>{data["PreviousStatus"]}</b><br/>" +
                        $"Trạng thái hiện tại: <b>{data["CurrentStatus"]}</b><br/>" +
                        $"Hành động bởi: <b>{data["ActionBy"]}</b><br/>" +
                        $"Lúc: <b>{data["AtUtc"]}</b><br/>" +
                        (string.IsNullOrWhiteSpace(data["Note"]) ? "" : $"Note: {data["Note"]}")
                    );
                case "COMPETITION_RESUMED":
                    return (
                        $"Cuộc thi bị tiếp tục: {data["CompetitionName"]}",
                        $"Cuộc thi <b>{data["CompetitionName"]}</b> đã được tiếp tục.<br/>" +
                        $"Trạng thái trước: <b>{data["PreviousStatus"]}</b><br/>" +
                        $"Trạng thái hiện tại: <b>{data["CurrentStatus"]}</b><br/>" +
                        $"Hành động bởi: <b>{data["ActionBy"]}</b><br/>" +
                        $"Lúc: <b>{data["AtUtc"]}</b><br/>" +
                        (string.IsNullOrWhiteSpace(data["Note"]) ? "" : $"Ghi chú: {data["Note"]}")
                    );
                case NotificationTypes.ParticipantRemoved:
                    return (
                        $"Cập nhật trạng thái tham gia: {data["CompetitionName"]}",
                        $"Trạng thái tham gia của bạn trong <b>{data["CompetitionName"]}</b> đã được thay đổi thành <b>{data["RemovalType"]}</b>.<br/>" +
                        $"Lý do: <b>{data["Reason"]}</b>"
                    );
                case NotificationTypes.AccessApproved:
                    return (
                        "Quyền truy cập được chấp thuận",
                        $"Xin chào {data["UserName"]},<br/>" +
                        $"Yêu cầu truy cập của bạn đã được <b>chấp thuận</b>.<br/>" +
                        $"Bạn có thể đăng nhập vào hệ thống ngay bây giờ."
                    );

                case NotificationTypes.CertificateAwarded:
                    return (
                        "Chứng chỉ mới",
                        $"Chúc mừng! Bạn đã nhận được chứng chỉ cho cuộc thi <b>{data["CompetitionName"]}</b>.<br/>" +
                        $"<b>Giải thưởng:</b> {data["PrizeName"]}<br/>" +
                        $"Bạn có thể xem chứng chỉ trong phần hồ sơ cá nhân."
                    );

                case NotificationTypes.JudgeGradingReminder:
                    return (
                        $"Nhắc nhở chấm điểm: {data["CompetitionName"]}",
                        $"Bạn còn <b>{data["Remaining"]}</b> bài chưa chấm trong cuộc thi <b>{data["CompetitionName"]}</b>.<br/>" +
                        $"Hạn công bố kết quả: <b>{data["Deadline"]}</b>"
                    );
                default:
                    return ("Thông báo", "Bạn có một thông báo mới.");
            }
        }

        private string MapType(string type)
        {
            if (string.IsNullOrEmpty(type))
                return type;

            // Kiểu rút gọn
            if (type.StartsWith("CR:"))
                return NotificationTypes.CompetitionReminder;

            if (type.StartsWith("RS:"))
                return NotificationTypes.CompetitionResult;

            if (type.StartsWith("CC:"))
                return NotificationTypes.CompetitionCancelled;

            if (type.StartsWith("SDR:"))
                return NotificationTypes.SubmissionDeadlineReminder;

            if (type.StartsWith("JGR:"))
                return NotificationTypes.JudgeGradingReminder;

            // Kiểu đầy đủ (trường hợp dùng trực tiếp constant)
            if (type.StartsWith(NotificationTypes.CompetitionReminder))
                return NotificationTypes.CompetitionReminder;

            if (type.StartsWith(NotificationTypes.CompetitionResult))
                return NotificationTypes.CompetitionResult;

            if (type.StartsWith(NotificationTypes.CompetitionCancelled))
                return NotificationTypes.CompetitionCancelled;

            if (type.StartsWith(NotificationTypes.PendingAccessRequest))
                return NotificationTypes.PendingAccessRequest;

            if (type.StartsWith(NotificationTypes.SubmissionDeadlineReminder))
                return NotificationTypes.SubmissionDeadlineReminder;

            if (type.StartsWith(NotificationTypes.ScoreChanged))
                return NotificationTypes.ScoreChanged;

            if (type.StartsWith(NotificationTypes.AccessApproved))
                return NotificationTypes.AccessApproved;

            if (type.StartsWith(NotificationTypes.CertificateAwarded))
                return NotificationTypes.CertificateAwarded;

            return type;
        }
    }
}