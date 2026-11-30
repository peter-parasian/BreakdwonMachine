using System.Globalization;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Services;

public static class NotificationBuilder
{
    private const string TitleDamageReportApproved = "Laporan kerusakan disetujui";
    private const string MessageDamageReportApproved = "Laporan kerusakan mesin {0} disetujui dan sudah dijadwalkan perbaikannya.";

    private const string TitleDamageReportRejected = "Laporan kerusakan ditolak";
    private const string MessageDamageReportRejected = "Laporan kerusakan mesin {0} ditolak. Alasan: {1}";

    private const string TitleRepairScheduleApproved = "Jadwal perbaikan disetujui";
    private const string MessageRepairScheduleApproved = "Jadwal perbaikan mesin {0} disetujui dan form KYT telah dibuat.";

    private const string TitleRepairScheduleRejected = "Jadwal perbaikan ditolak";
    private const string MessageRepairScheduleRejected = "Jadwal perbaikan mesin {0} ditolak. Alasan: {1}";

    private const string TitleKytReportApproved = "Form KYT disetujui";
    private const string MessageKytReportApproved = "Form KYT untuk mesin {0} disetujui. Perbaikan dapat dimulai.";

    private const string TitleKytReportRejected = "Form KYT ditolak";
    private const string MessageKytReportRejected = "Form KYT untuk mesin {0} ditolak. Alasan: {1}";

    private const string TitleRepairCompleted = "Perbaikan mesin selesai";
    private const string MessageRepairCompleted = "Perbaikan mesin {0} telah selesai dan mesin kembali Operasional.";

    public static Notification BuildDamageReportApproved(
        int recipientUserId,
        int reportId,
        string machineName,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.DamageReportApproved,
            TitleDamageReportApproved,
            string.Format(CultureInfo.InvariantCulture, MessageDamageReportApproved, machineName),
            NotificationReferenceTypes.DamageReport,
            reportId,
            nowUtc);

    public static Notification BuildDamageReportRejected(
        int recipientUserId,
        int reportId,
        string machineName,
        string reason,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.DamageReportRejected,
            TitleDamageReportRejected,
            string.Format(CultureInfo.InvariantCulture, MessageDamageReportRejected, machineName, reason),
            NotificationReferenceTypes.DamageReport,
            reportId,
            nowUtc);

    public static Notification BuildRepairScheduleApproved(
        int recipientUserId,
        int scheduleId,
        string machineName,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.RepairScheduleApproved,
            TitleRepairScheduleApproved,
            string.Format(CultureInfo.InvariantCulture, MessageRepairScheduleApproved, machineName),
            NotificationReferenceTypes.RepairSchedule,
            scheduleId,
            nowUtc);

    public static Notification BuildRepairScheduleRejected(
        int recipientUserId,
        int scheduleId,
        string machineName,
        string reason,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.RepairScheduleRejected,
            TitleRepairScheduleRejected,
            string.Format(CultureInfo.InvariantCulture, MessageRepairScheduleRejected, machineName, reason),
            NotificationReferenceTypes.RepairSchedule,
            scheduleId,
            nowUtc);

    public static Notification BuildKytReportApproved(
        int recipientUserId,
        int kytId,
        string machineName,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.KytReportApproved,
            TitleKytReportApproved,
            string.Format(CultureInfo.InvariantCulture, MessageKytReportApproved, machineName),
            NotificationReferenceTypes.KytReport,
            kytId,
            nowUtc);

    public static Notification BuildKytReportRejected(
        int recipientUserId,
        int kytId,
        string machineName,
        string reason,
        DateTime nowUtc)
        => Create(
            recipientUserId,
            NotificationTypes.KytReportRejected,
            TitleKytReportRejected,
            string.Format(CultureInfo.InvariantCulture, MessageKytReportRejected, machineName, reason),
            NotificationReferenceTypes.KytReport,
            kytId,
            nowUtc);

    public static IReadOnlyList<Notification> BuildRepairCompleted(
        IEnumerable<int> recipientUserIds,
        int reportId,
        string machineName,
        DateTime nowUtc)
    {
        var message = string.Format(CultureInfo.InvariantCulture, MessageRepairCompleted, machineName);
        return recipientUserIds
            .Select(userId => Create(
                userId,
                NotificationTypes.RepairCompleted,
                TitleRepairCompleted,
                message,
                NotificationReferenceTypes.DamageReport,
                reportId,
                nowUtc))
            .ToList();
    }

    private static Notification Create(
        int recipientUserId,
        string type,
        string title,
        string message,
        string referenceType,
        int referenceId,
        DateTime nowUtc)
        => new()
        {
            RecipientUserId = recipientUserId,
            Type = type,
            Title = title,
            Message = message,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            IsRead = false,
            ReadAt = null,
            CreatedAt = nowUtc
        };
}