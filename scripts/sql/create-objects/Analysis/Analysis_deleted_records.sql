SELECT      T.CONTRACT_CATEGORY                                                         AS CONTRACT_CATEGORY
            , T.REVIEW_YEAR_START                                                       AS REVIEW_YEAR_START
            , T.REVIEW_YEAR_END                                                         AS REVIEW_YEAR_END
            , FORMAT(T.REVIEW_DATE, 'yyyy-MM-dd')                                       AS REVIEW_DATE
            , T.RATING                                                                  AS RATING
            , T.LOCATION_CODE                                                           AS LOCATION_CODE
            , L.DESCRIPTION_ABBR                                                        AS LOC_DESCRIPTION_ABBR
            , T.COMMENT_TEXT                                                            AS COMMENT_TEXT
            , SUBSTRING(T.ADDED_BY, 5, LEN(T.ADDED_BY))                                 AS ADDED_BY
            , NULLIF(CONVERT(DATE, T.ADDED_DATE), '1900-01-01')                         AS ADDED_DATE
            , SUBSTRING(T.CHANGED_BY, 5, LEN(T.CHANGED_BY))                             AS CHANGED_BY
            , NULLIF(CONVERT(DATE, T.CHANGED_DATE), '1900-01-01')                       AS CHANGED_DATE
            , SUBSTRING(T.DELETED_BY, 5, LEN(T.DELETED_BY))                             AS DELETED_BY
            , NULLIF(CONVERT(DATE, T.DELETED_DATE), '1900-01-01')                       AS DELETED_DATE
            , T.DELETED_COMMENT                                                         AS DELETED_COMMENT
            

FROM            IPDBA.HD_TEACHER_EVAL_RESULT_DELETED T
LEFT JOIN       WRDSB_50_TEST.[dbo].[EC_LOCATIONS] L ON L.LOCATION_CODE = T.LOCATION_CODE COLLATE Latin1_General_CI_AS
WHERE           T.EMPLOYEE_ID = '48785'