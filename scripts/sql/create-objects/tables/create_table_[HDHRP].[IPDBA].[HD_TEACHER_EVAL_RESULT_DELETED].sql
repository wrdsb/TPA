CREATE TABLE [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT_DELETED]
(
    [AUDIT_ID] [int] IDENTITY(1,1) PRIMARY KEY,
    [Id] [int] NOT NULL, -- Stores the original record's Id
    [EMPLOYEE_ID] [varchar](9) NOT NULL,
    [CONTRACT_CATEGORY] [varchar](15) NOT NULL,
    [REVIEW_YEAR_START] [numeric](4, 0) NOT NULL,
    [REVIEW_YEAR_END] [numeric](4, 0) NOT NULL,
    [REVIEW_DATE] [datetime2](0) NULL,
    [RATING] [varchar](30) NULL,
    [LOCATION_CODE] [varchar](8) NULL,
    [NEXT_REVIEW_YEAR_START] [numeric](4, 0) NULL,
    [NEXT_REVIEW_YEAR_END] [numeric](4, 0) NULL,
    [COMMENT_TEXT] [varchar](250) NULL,
    [ADDED_BY] [varchar](30) NOT NULL,
    [ADDED_DATE] [datetime2](0) NOT NULL,
    [CHANGED_BY] [varchar](30) NULL,
    [CHANGED_DATE] [datetime2](0) NULL,
    [SUPERINTENDENT_ID] [varchar](9) NULL,
    
    -- Deletion Audit Columns
    [DELETED_COMMENT] [varchar](500) NOT NULL,
    [DELETED_BY] [varchar](30) NOT NULL,
    [DELETED_DATE] [datetime2](0) NOT NULL DEFAULT SYSDATETIME()
);