SET ANSI_NULLS ON;
GO

SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER VIEW [competition].[vw_SubmissionRanking]
AS
WITH [ActiveLikes] AS
(
    SELECT
        [sl].[SubmissionId],
        COUNT_BIG(*) AS [ActiveLikeCount]
    FROM [engagement].[SubmissionLikes] AS [sl]
    WHERE [sl].[IsActive] = 1
    GROUP BY [sl].[SubmissionId]
),
[LatestValidVersions] AS
(
    SELECT
        [sv].[SubmissionId],
        MAX([sv].[SubmittedAt]) AS [LatestSubmittedAt]
    FROM [competition].[SubmissionVersions] AS [sv]
    WHERE [sv].[IsValid] = 1
    GROUP BY [sv].[SubmissionId]
),
[CompetitionLikeStats] AS
(
    SELECT
        [s].[CompetitionId],
        MAX(COALESCE([al].[ActiveLikeCount], 0)) AS [MaxLikeCount]
    FROM [competition].[Submissions] AS [s]
    LEFT JOIN [ActiveLikes] AS [al]
        ON [al].[SubmissionId] = [s].[SubmissionId]
    GROUP BY [s].[CompetitionId]
)
SELECT
    [c].[CompetitionId],
    [c].[CompetitionCode],
    [s].[SubmissionId],
    [s].[OwnerTypeCode],
    [s].[ParticipantId],
    [s].[TeamId],
    COALESCE([t].[TeamName], [ownerUser].[FullName], [ownerUser].[Email]) AS [OwnerDisplayName],
    [os].[OfficialScoreId],
    [os].[OrganizerNormalizedScore] AS [StoredOrganizerNormalizedScore],
    [os].[LikeCount] AS [StoredLikeCount],
    [os].[LikeNormalizedScore] AS [StoredLikeNormalizedScore],
    [os].[FinalScore] AS [StoredFinalScore],
    COALESCE([al].[ActiveLikeCount], 0) AS [ActiveLikeCount],
    CASE
        WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN CAST(0.00 AS decimal(9,2))
        ELSE CAST(COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount] AS decimal(9,2))
    END AS [CalculatedLikeNormalizedScore],
    CASE [c].[EvaluationModeCode]
        WHEN 'ORGANIZER_ONLY' THEN CAST(COALESCE([os].[OrganizerNormalizedScore], 0.00) AS decimal(9,2))
        WHEN 'LIKE_ONLY' THEN CAST(
            CASE
                WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
            END
            AS decimal(9,2)
        )
        ELSE CAST(
            (COALESCE([os].[OrganizerNormalizedScore], 0.00) * [c].[OrganizerWeightPct] / 100.0)
            + (
                CASE
                    WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                    ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                END * [c].[LikeWeightPct] / 100.0
            )
            AS decimal(9,2)
        )
    END AS [CalculatedFinalScore],
    [lv].[LatestSubmittedAt],
    ROW_NUMBER() OVER
    (
        PARTITION BY [c].[CompetitionId]
        ORDER BY
            CASE [c].[EvaluationModeCode]
                WHEN 'ORGANIZER_ONLY' THEN CAST(COALESCE([os].[OrganizerNormalizedScore], 0.00) AS decimal(9,2))
                WHEN 'LIKE_ONLY' THEN CAST(
                    CASE
                        WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                        ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                    END
                    AS decimal(9,2)
                )
                ELSE CAST(
                    (COALESCE([os].[OrganizerNormalizedScore], 0.00) * [c].[OrganizerWeightPct] / 100.0)
                    + (
                        CASE
                            WHEN COALESCE([cls].[MaxLikeCount], 0) = 0 THEN 0.00
                            ELSE COALESCE([al].[ActiveLikeCount], 0) * 100.0 / [cls].[MaxLikeCount]
                        END * [c].[LikeWeightPct] / 100.0
                    )
                    AS decimal(9,2)
                )
            END DESC,
            COALESCE([os].[OrganizerNormalizedScore], 0.00) DESC,
            COALESCE([al].[ActiveLikeCount], 0) DESC,
            [lv].[LatestSubmittedAt] ASC,
            [s].[SubmissionId] ASC
    ) AS [CalculatedRank]
FROM [competition].[Competitions] AS [c]
INNER JOIN [competition].[Submissions] AS [s]
    ON [s].[CompetitionId] = [c].[CompetitionId]
LEFT JOIN [competition].[CompetitionParticipants] AS [cp]
    ON [cp].[ParticipantId] = [s].[ParticipantId]
LEFT JOIN [auth].[Users] AS [ownerUser]
    ON [ownerUser].[UserId] = [cp].[UserId]
LEFT JOIN [competition].[Teams] AS [t]
    ON [t].[TeamId] = [s].[TeamId]
LEFT JOIN [competition].[OfficialScores] AS [os]
    ON [os].[SubmissionId] = [s].[SubmissionId]
LEFT JOIN [ActiveLikes] AS [al]
    ON [al].[SubmissionId] = [s].[SubmissionId]
LEFT JOIN [CompetitionLikeStats] AS [cls]
    ON [cls].[CompetitionId] = [c].[CompetitionId]
LEFT JOIN [LatestValidVersions] AS [lv]
    ON [lv].[SubmissionId] = [s].[SubmissionId];
GO
