SELECT	DISTINCT e.employee_id , e.first_name , e.surname, e.known_as_first, e.known_as, v.job_desc, v.JOB_CODE, v.EMP_GROUP_CODE, v.emp_group_desc
FROM	EC_EMPLOYEE e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
WHERE	v.EMP_GROUP_CODE IN ('5100','5108','5107A','5108A','ECE') AND v.home_loc_ind = 'Y'
--AND		e.EMPLOYEE_ID = '35666'  
--AND		v.job_desc LIKE '


--SELECT DESCRIPTION_ABBR, DESCRIPTION_TEXT, JOB_CODE FROM EC_JOBS WHERE 
--DESCRIPTION_ABBR LIKE 'Tchr/Elem'
--DESCRIPTION_ABBR LIKE 'tChr%' 
--OR DESCRIPTION_ABBR LIKE 'Teacher%'
--OR DESCRIPTION_ABBR LIKE 'dece%'

SELECT DISTINCT     e.employee_id AS emp_id, e.first_name AS firstname, e.surname, e.known_as_first, e.known_as
                                    FROM                ec_employee e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
                                    WHERE               e.surname LIKE  'durai%'  OR e.known_as LIKE  'd%'
                                    ORDER BY            e.surname, e.first_name

SELECT DISTINCT e.employee_id AS emp_id, e.first_name AS firstname, e.surname, e.known_as_first, e.known_as, v.job_desc, v.job_desc
                                    FROM            ec_employee e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
                                    WHERE           e.employee_id LIKE   '3566%' AND (v.job_desc LIKE 'Tchr%' OR v.job_desc LIKE 'Teacher%' OR v.job_desc LIKE 'Admin%' OR v.job_desc LIKE 'DECE%') AND v.home_loc_ind = 'Y'
                                    ORDER BY        e.employee_id DESC 


                                    