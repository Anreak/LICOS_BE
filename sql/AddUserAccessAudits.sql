-- =============================================
-- Tạo bảng lưu lịch sử duyệt user (Approve/Reject)
-- Chạy script này trên SQL Server database
-- =============================================

CREATE TABLE [auth].[UserAccessAudits] (
    [UserAccessAuditId]  UNIQUEIDENTIFIER  NOT NULL  DEFAULT (NEWSEQUENTIALID()),
    [UserId]             UNIQUEIDENTIFIER  NOT NULL,
    [Action]             VARCHAR(20)       NOT NULL,  -- 'APPROVED' hoặc 'REJECTED'
    [ActionAt]           DATETIME2(0)      NOT NULL  DEFAULT (SYSUTCDATETIME()),
    [ActionByUserId]     UNIQUEIDENTIFIER  NOT NULL,  -- Admin thực hiện duyệt
    CONSTRAINT [PK_UserAccessAudits] PRIMARY KEY CLUSTERED ([UserAccessAuditId]),
    CONSTRAINT [FK_UserAccessAudits_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_UserAccessAudits_ActionByUser] FOREIGN KEY ([ActionByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [CK_UserAccessAudits_Action] CHECK ([Action] IN ('APPROVED', 'REJECTED'))
);
GO

-- Index để tìm kiếm nhanh hơn
CREATE NONCLUSTERED INDEX [IX_UserAccessAudits_ActionAt]
    ON [auth].[UserAccessAudits] ([ActionAt] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_UserAccessAudits_Action]
    ON [auth].[UserAccessAudits] ([Action]);
GO
