using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Web;
using System.Web.Configuration;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using static System.Data.Entity.Infrastructure.Design.Executor;
using ListViewItem = System.Web.UI.WebControls.ListViewItem;


namespace TPA
{
    public class EmployeeItem
    {
        public string EmpId { get; set; }
        public string FirstName { get; set; }
        public string Surname { get; set; }
        public string knownAsSurName { get; set; }
        public string knownAsFirstName { get; set; }
        public string DisplayText { get; set; }
    }
    public partial class _default : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

            if (IsPostBack)
                return;

            Session["auditComplete"] = true;

            if (Session["auditComplete"] == null || Convert.ToBoolean(Session["auditComplete"]) == false)
            {
                Response.Redirect("Login.aspx");
            }

            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetAllowResponseInBrowserHistory(false);
            Response.Cache.SetExpires(DateTime.UtcNow.AddHours(-1));
            Response.Cache.SetNoStore();

            if (!Page.IsPostBack)
            {
                if (Session["surname"] == null || Session["firstname"] == null)
                {
                    Session.Clear();
                    Session.Abandon();

                    Response.Redirect("login.aspx");
                }
            }
        }


        protected void btn_search_Click(object sender, EventArgs e)
        {
            if (pnlRecordForm.Visible == true)
                pnlRecordForm.Visible = false;
            pnl_employee.Visible = true;
            pnl_appraisal.Visible = true;
            pnl_delete.Visible = true;
            if (!GenerateQuery())
            {
                return;
            }

            showSearchData();
            saveSearchDetailsintoDB();
            LoadAppraisalrecords();
        }

        string searchFilter = string.Empty;
        string empid
        {
            get { return tb_empId.Text.Trim(); }
        }

        string surname
        {
            get { return tb_surname.Text.Trim(); }
        }

        string firstname
        {
            get { return tb_firstname.Text.Trim(); }
        }




        bool GenerateQuery()
        {

            searchFilter = string.Empty;


            try
            {
                string query = "";

                if (string.IsNullOrEmpty(surname) &&

                    string.IsNullOrEmpty(empid) &&
                    string.IsNullOrEmpty(firstname)

                    )
                    return false;

                var filtersObj = new
                {
                    Empid = empid,
                    Surname = surname,
                    Firstname = firstname

                };

                searchFilter = "Search Parameters : " + JsonConvert.SerializeObject(filtersObj);



                query = @"  SELECT		emp.EMPLOYEE_ID                                                     AS EIN
			                            , emp.SURNAME+', '+emp.FIRST_NAME                                   AS NAME
                                        , CONCAT_WS
											(' | ', 
			                                emp.EMP_GROUP_CODE,                    
			                                grp.DESCRIPTION_ABBR                    
                                            )                                                               AS GROUPS                
                                        , CONCAT_WS
											(' | ', 
			                                emp.HOME_LOCATION_CODE,                
			                                loc.DESCRIPTION_ABBR                  
                                            )                                                               AS LOCATION
                                        , CONCAT_WS
											(' | ', 
			                                emp.CONTRACT_CODE,                     
			                                cnt.DESCRIPTION_ABBR,                  
			                                CONVERT(VARCHAR(10), emp.CONTRACT_DATE, 120)                   
                                            )                                                               AS CONTRACT
			                            , CONVERT(VARCHAR(10), emp.ORIGINAL_START_DATE, 120)                AS ORIGINAL_START_DATE
			                            , CONVERT(VARCHAR(10), emp.REVIEW_DATE , 120)                       AS REVIEW_DATE
                                        , YEAR(emp.REVIEW_DATE) + 5                                         AS NEXT_REVIEW_YEAR
			                            , CONCAT_WS
											(' | ', 
											emp.TERMINATION_CODE,                 
											t.DESCRIPTION_ABBR,					
											CONVERT(VARCHAR(10), emp.TERMINATION_DATE, 120)                 
											)									                            AS TERMINATION
			                            , CONCAT_WS
											(' | ', 
											emp.PREVIOUS_TERMINATION_CODE, 
											pt.DESCRIPTION_ABBR, 
											CONVERT(VARCHAR(10), emp.PREVIOUS_TERMINATION_DATE, 120)
											)									                            AS PREVIOUS_TERMINATION
                            FROM		EC_EMPLOYEE emp
                            JOIN		EC_GROUP_CODES grp			ON  grp.EMP_GROUP_CODE = emp.EMP_GROUP_CODE
                            JOIN		EC_LOCATIONS loc			ON	loc.LOCATION_CODE = emp.HOME_LOCATION_CODE
                            LEFT JOIN	EC_CODE_CONTRACT_CODE cnt	ON	cnt.CODE_VALUE = emp.CONTRACT_CODE
                            LEFT JOIN	EC_CODE_TERMINATION_CODE t	ON	t.CODE_VALUE = emp.TERMINATION_CODE
                            LEFT JOIN	EC_CODE_TERMINATION_CODE pt	ON	pt.CODE_VALUE = emp.PREVIOUS_TERMINATION_CODE
                            WHERE ";



                query += string.IsNullOrEmpty(firstname) ? "" : "emp.first_name = @firstname AND ";
                query += string.IsNullOrEmpty(surname) ? "" : "emp.surname = @surname AND ";
                query += string.IsNullOrEmpty(empid) ? "" : "emp.employee_id = @empid AND ";

                query = query.Substring(0, query.Length - 4);


                Global.searchQuery = query;
                return true;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error occurred while building search query from reports page by user: " + Session["username"] + " . Error: " + ex.Message);
                Loggers.Log("Stack Trace: " + ex.StackTrace);
                Loggers.Log("Inner Exception: " + (ex.InnerException != null ? ex.InnerException.Message : "N/A"));
                Loggers.Log("Source: " + ex.Source);
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('An error occurred while building the search query. Please try again later.');", true);
                return false;
            }
        }

        protected void showSearchData()
        {
            try
            {
                DataSource_search.SelectCommand = Global.searchQuery;
                //Response.Write("Executing Query: " + DataSource_search.SelectCommand);
                LoadParameters();
                lv_search.DataBind();
                lv_search.SelectedIndex = -1;

                //visibility of add new record button needs to be enabled
                if (lv_search.Items.Count > 0)
                {
                    lblEmpDetails.Text = string.Format("Employee Details: {0} {1} ({2})", tb_firstname.Text, tb_surname.Text, tb_empId.Text);
                    pnl_appraisal.Visible = true;
                    btnAdd.Visible = true;
                }
                else
                {
                    lblEmpDetails.Text = "Employee Details";
                    pnl_appraisal.Visible = false;
                    btnAdd.Visible = false;
                }


            }
            catch (Exception ex)
            {
                Loggers.Log("Error occurred while binding search query " + Session["username"] + " . Error: " + ex.Message);
                Loggers.Log("Stack Trace: " + ex.StackTrace);
                Loggers.Log("Inner Exception: " + (ex.InnerException != null ? ex.InnerException.Message : "N/A"));
                Loggers.Log("Source: " + ex.Source);
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('An error occurred while binding search query. Please try again later.');", true);
            }

        }

        void LoadParameters()
        {
            try
            {
                // Clear old parameters(important!)
                DataSource_search.SelectParameters.Clear();

                if (!string.IsNullOrEmpty(firstname))
                    DataSource_search.SelectParameters.Add("firstname", firstname);
                if (!string.IsNullOrEmpty(surname))
                    DataSource_search.SelectParameters.Add("surname", surname);

                if (!string.IsNullOrEmpty(empid))
                    DataSource_search.SelectParameters.Add("empid", empid);


            }
            catch (Exception ex)
            {
                Loggers.Log("Error occurred while loading parameters from reports page by user: " + Session["username"] + " . Error: " + ex.Message);
                Loggers.Log("Stack Trace: " + ex.StackTrace);
                Loggers.Log("Inner Exception: " + (ex.InnerException != null ? ex.InnerException.Message : "N/A"));
                Loggers.Log("Source: " + ex.Source);
                ClientScript.RegisterStartupScript(this.GetType(), "alert", "alert('An error occurred while loading parameters. Please try again later.');", true);
            }
        }



        protected void btn_clear_Click(object sender, EventArgs e)
        {
            Global.searchQuery = string.Empty;
            clearSessionValues();
            pnl_employee.Visible = false;
            pnl_appraisal.Visible = false;
            pnl_delete.Visible = false;
            Response.Redirect("default.aspx");
        }

        void clearSessionValues()
        {
            Session["empId_text"] = null;
            Session["surname_text"] = null;
            Session["firstname_text"] = null;

        }








        [System.Web.Services.WebMethod]
        public static List<string> GetGroupCode(string prefix)
        {
            List<string> result = new List<string>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    SqlCommand cmd = new SqlCommand("SELECT DISTINCT emp_group_code AS grpcode " +
                                                    "FROM ec_employee_positions " +
                                                    "WHERE emp_group_code LIKE '%' + @p + '%' " +
                                                    "ORDER BY emp_group_code", con);
                    cmd.Parameters.AddWithValue("@p", prefix);
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        result.Add(dr["grpcode"].ToString());
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetGroupCode autocomplete method: " + ex.Message);
                return result;
            }
        }

        [System.Web.Services.WebMethod]
        public static List<string> GetJob(string prefix)
        {
            List<string> result = new List<string>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    SqlCommand cmd = new SqlCommand("SELECT DISTINCT job_code AS jobcode, description_text AS jobdesc " +
                                                    "FROM ec_jobs " +
                                                    "WHERE job_code LIKE '%' + @p + '%' OR description_text LIKE '%' + @p2 + '%' " +
                                                    "ORDER BY job_code", con);
                    cmd.Parameters.AddWithValue("@p", prefix);
                    cmd.Parameters.AddWithValue("@p2", prefix);
                    var query = cmd.CommandText;
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        result.Add(dr["jobcode"].ToString() + " - " + dr["jobdesc"].ToString());
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetJob autocomplete method: " + ex.Message);
                return result;

            }
        }


        [System.Web.Services.WebMethod]
        public static List<string> GetLocation(string prefix)
        {
            List<string> result = new List<string>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    SqlCommand cmd = new SqlCommand("SELECT DISTINCT    location_code AS loccode, description_abbr AS locdesc " +
                                                    "FROM               ec_locations " +
                                                    "WHERE              location_code LIKE '%' + @p + '%' OR description_abbr LIKE '%' + @p2 + '%' " +
                                                    "ORDER BY           location_code", con);
                    cmd.Parameters.AddWithValue("@p", prefix);
                    cmd.Parameters.AddWithValue("@p2", prefix);
                    var query = cmd.CommandText;
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        result.Add(dr["loccode"].ToString() + " - " + dr["locdesc"].ToString());
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetJob autocomplete method: " + ex.Message);
                return result;

            }
        }


        [System.Web.Services.WebMethod]
        public static List<EmployeeItem> GetEmployeeSurname(string prefix)
        {
            List<EmployeeItem> result = new List<EmployeeItem>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    string sql = @" SELECT DISTINCT     e.employee_id AS emp_id, e.first_name AS firstname, e.surname, e.known_as_first, e.known_as
                                    FROM                ec_employee e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
                                    WHERE               (e.surname LIKE  @p + '%'  OR e.known_as LIKE @p + '%')
                                    AND                 v.EMP_GROUP_CODE IN ('5100','5108','5107A','5108A','ECE') 
                                    AND                 v.home_loc_ind = 'Y'
                                    ORDER BY            e.surname, e.first_name";

                    SqlCommand cmd = new SqlCommand(sql, con);
                    cmd.Parameters.Add("@p", SqlDbType.VarChar).Value = prefix;

                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        var empid = dr["emp_id"].ToString();
                        var firstName = dr["firstname"].ToString();
                        var surName = dr["surname"].ToString();
                        var knownFirst = dr["known_as_first"].ToString();
                        var knownSur = dr["known_as"].ToString();

                        // Check if known-as fields are identical to legal names (case-insensitive)
                        bool hasDifferentFirst = !firstName.Equals(knownFirst, StringComparison.OrdinalIgnoreCase);
                        bool hasDifferentSur = !surName.Equals(knownSur, StringComparison.OrdinalIgnoreCase);

                        string displayText = $"{empid} - {surName}, {firstName}";

                        if (hasDifferentFirst || hasDifferentSur)
                        {
                            displayText += $" (Known as: {knownSur}, {knownFirst})";
                        }

                        result.Add(new EmployeeItem
                        {
                            EmpId = empid,
                            FirstName = firstName,
                            Surname = surName,
                            knownAsFirstName = knownFirst,
                            knownAsSurName = knownSur,
                            DisplayText = displayText
                        });
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetEmployee autocomplete method: " + ex.Message);
                return result;
            }
        }
        [System.Web.Services.WebMethod]
        public static List<EmployeeItem> GetEmployeeFirstname(string prefix)
        {
            List<EmployeeItem> result = new List<EmployeeItem>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    string sql = @" SELECT DISTINCT     e.employee_id AS emp_id, e.first_name AS firstname, e.surname, e.known_as_first, e.known_as
                                    FROM                ec_employee e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
                                    WHERE               (e.first_name LIKE  @p + '%' OR e.known_as_first LIKE @p + '%')
                                    AND                 v.EMP_GROUP_CODE IN ('5100','5108','5107A','5108A','ECE') 
                                    AND                 v.home_loc_ind = 'Y'
                                    ORDER BY            e.first_name, e.surname ";

                    SqlCommand cmd = new SqlCommand(sql, con);
                    cmd.Parameters.Add("@p", SqlDbType.VarChar).Value = prefix;

                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        var empid = dr["emp_id"].ToString();
                        var firstName = dr["firstname"].ToString();
                        var surName = dr["surname"].ToString();
                        var knownFirst = dr["known_as_first"].ToString();
                        var knownSur = dr["known_as"].ToString();

                        // Check if known-as fields are identical to legal names (case-insensitive)
                        bool hasDifferentFirst = !firstName.Equals(knownFirst, StringComparison.OrdinalIgnoreCase);
                        bool hasDifferentSur = !surName.Equals(knownSur, StringComparison.OrdinalIgnoreCase);

                        string displayText = $"{empid} - {surName}, {firstName}";

                        if (hasDifferentFirst || hasDifferentSur)
                        {
                            displayText += $" (Known as: {knownSur}, {knownFirst})";
                        }

                        result.Add(new EmployeeItem
                        {
                            EmpId = empid,
                            FirstName = firstName,
                            Surname = surName,
                            knownAsFirstName = knownFirst,
                            knownAsSurName = knownSur,
                            DisplayText = displayText
                        });
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetEmployee autocomplete method: " + ex.Message);
                return result;
            }
        }


        [System.Web.Services.WebMethod]
        public static List<EmployeeItem> GetEmployeebyempId(string prefix)
        {
            List<EmployeeItem> result = new List<EmployeeItem>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    string sql = @" SELECT DISTINCT e.employee_id AS emp_id, e.first_name AS firstname, e.surname, e.known_as_first, e.known_as
                                    FROM            ec_employee e JOIN hd_wrdsb_employee_view v ON e.EMPLOYEE_ID = v.EMPLOYEE_ID
                                    WHERE           e.employee_id LIKE  @p + '%' 
                                    AND             v.EMP_GROUP_CODE IN ('5100','5108','5107A','5108A','ECE') 
                                    AND             v.home_loc_ind = 'Y'
                                    ORDER BY        e.employee_id DESC ";

                    SqlCommand cmd = new SqlCommand(sql, con);
                    cmd.Parameters.Add("@p", SqlDbType.VarChar).Value = prefix;

                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        var empid = dr["emp_id"].ToString();
                        var firstName = dr["firstname"].ToString();
                        var surName = dr["surname"].ToString();
                        var knownFirst = dr["known_as_first"].ToString();
                        var knownSur = dr["known_as"].ToString();

                        // Check if known-as fields are identical to legal names (case-insensitive)
                        bool hasDifferentFirst = !firstName.Equals(knownFirst, StringComparison.OrdinalIgnoreCase);
                        bool hasDifferentSur = !surName.Equals(knownSur, StringComparison.OrdinalIgnoreCase);

                        string displayText = $"{empid} - {surName}, {firstName}";

                        if (hasDifferentFirst || hasDifferentSur)
                        {
                            displayText += $" (Known as: {knownSur}, {knownFirst})";
                        }

                        result.Add(new EmployeeItem
                        {
                            EmpId = empid,
                            FirstName = firstName,
                            Surname = surName,
                            knownAsFirstName = knownFirst,
                            knownAsSurName = knownSur,                          
                            DisplayText = displayText
                        });
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetEmployee autocomplete method: " + ex.Message);
                return result;
            }
        }

        [System.Web.Services.WebMethod]
        public static List<string> GetSuperintent(string prefix)
        {
            List<string> result = new List<string>();
            try
            {
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB"].ConnectionString))
                {
                    string sql = @" SELECT DISTINCT employee_id AS emp_id, first_name AS firstname, surname 
                                    FROM            ec_employee 
                                    WHERE           employee_id LIKE '%' + @p + '%' OR first_name LIKE '%' + @p + '%' OR surname LIKE '%' + @p + '%' 
                                    AND             emp_activity_code = 'ACTIVE'
                                    ORDER BY        employee_id DESC ";

                    SqlCommand cmd = new SqlCommand(sql, con);
                    cmd.Parameters.Add("@p", SqlDbType.VarChar).Value = prefix;

                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        result.Add(dr["emp_id"].ToString() + " - " + dr["surname"].ToString() + ", " + dr["firstname"].ToString());
                    }
                }
                return result;
            }
            catch (Exception ex)
            {
                Loggers.Log("Error in GetEmployee autocomplete method: " + ex.Message);
                return result;
            }
        }



        void saveSearchDetailsintoDB()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connString))
                {
                    con.Open();
                    var query = "INSERT INTO hd_tpa_audit (employee_id, firstname, surname, emailaddress, userid, Purpose, inquiry_date) " +
                                "VALUES (@empId, @firstName, @surName, @email, @userId, @purpose, @currenDate)";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@empId", Session["ein"]);
                        cmd.Parameters.AddWithValue("@firstName", Session["firstname"]);
                        cmd.Parameters.AddWithValue("@surName", Session["surname"]);
                        cmd.Parameters.AddWithValue("@email", Session["email"]);
                        cmd.Parameters.AddWithValue("@userId", Session["username"]);
                        cmd.Parameters.AddWithValue("@purpose", searchFilter);
                        cmd.Parameters.AddWithValue("@currenDate", DateTime.Now);

                        cmd.ExecuteNonQuery();
                    }

                    con.Close();
                }
            }
            catch (Exception ex)
            {
                Loggers.Log("Error inserting audit record: " + ex.Message);
                throw new Exception("Error inserting audit record: " + ex.Message);
            }
        }


        void LoadAppraisalrecords()
        {
            BindGrid(empid);
            Session["empId_text"] = empid;
            LoadDeletedAppraisalRecords(empid);
        }
        void BindGrid(string empId)
        {
            DataTable dt = new DataTable();
            string connString = ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString;
            string WRDSB = WebConfigurationManager.AppSettings["WrdsbDatabaseName"].ToString();

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = $@" SELECT             T.CONTRACT_CATEGORY                                                 AS EvaluationCategory   
                                                        , T.REVIEW_YEAR_START                                               AS ReviewStartYear
                                                        , T.REVIEW_YEAR_END                                                 AS ReviewEndYear
                                                        , T.REVIEW_DATE                                                     AS ReviewDate
                                                        , T.RATING                                                          AS Rating
                                                        
                                                         , T.LOCATION_CODE                                                  AS Location                                              
                                                         , L.DESCRIPTION_ABBR COLLATE Latin1_General_CI_AS                  AS LocDesc
                                                                                                                                                                        
                                                        , CONCAT_WS
                                                            (
                                                            ' - '
                                                            , TRIM(T.SUPERINTENDENT_ID)                             
                                                            , E.SURNAME + ', ' + E.FIRST_NAME COLLATE Latin1_General_CI_AS
                                                            )                                                               AS SuperintendentId
                                                        , T.COMMENT_TEXT                                                    AS Comment   
                                                        , SUBSTRING(T.ADDED_BY, 5, LEN(T.ADDED_BY))                         AS AddedBy
                                                        , NULLIF(CONVERT(DATE, T.ADDED_DATE), '1900-01-01')                 AS AddedDate
                                                        , SUBSTRING(T.CHANGED_BY, 5, LEN(T.CHANGED_BY))                     AS ChangedBy
                                                        , NULLIF(CONVERT(DATE, T.CHANGED_DATE), '1900-01-01')               AS ChangedDate
                                                        , T.Id

                                    FROM                [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] T 
                                    LEFT JOIN           [{WRDSB}].[dbo].[EC_LOCATIONS] L ON L.LOCATION_CODE = T.LOCATION_CODE COLLATE Latin1_General_CI_AS
                                    LEFT JOIN           [{WRDSB}].[dbo].[EC_EMPLOYEE] E ON E.EMPLOYEE_ID = TRIM(T.SUPERINTENDENT_ID) COLLATE Latin1_General_CI_AS
                                    WHERE               T.EMPLOYEE_ID =  @EmployeeID
                                    ORDER BY            T.ADDED_DATE DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@EmployeeID", empId);

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
                appraisalRecordsGrid.DataSource = dt;
                appraisalRecordsGrid.DataBind();
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "errAlert",
                    $"alert('Error: {safeMessage}');",
                    true
                );
            }


        }

        void LoadDeletedAppraisalRecords(string empId)
        {
            DataTable dt = new DataTable();
            string connString = ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString;
            string WRDSB = WebConfigurationManager.AppSettings["WrdsbDatabaseName"].ToString();

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    string sql = $@" SELECT             T.CONTRACT_CATEGORY                                                 AS EvaluationCategory   
                                                        , T.REVIEW_YEAR_START                                               AS ReviewStartYear
                                                        , T.REVIEW_YEAR_END                                                 AS ReviewEndYear
                                                        , T.REVIEW_DATE                                                     AS ReviewDate
                                                        , T.RATING                                                          AS Rating
                                                        
                                                         , T.LOCATION_CODE                                                  AS Location                                              
                                                         , L.DESCRIPTION_ABBR COLLATE Latin1_General_CI_AS                  AS LocDesc
                                                                                                                                                                        
                                                        
                                                        , T.COMMENT_TEXT                                                    AS Comment   
                                                        , SUBSTRING(T.ADDED_BY, 5, LEN(T.ADDED_BY))                         AS AddedBy
                                                        , NULLIF(CONVERT(DATE, T.ADDED_DATE), '1900-01-01')                 AS AddedDate
                                                        , SUBSTRING(T.CHANGED_BY, 5, LEN(T.CHANGED_BY))                     AS ChangedBy
                                                        , NULLIF(CONVERT(DATE, T.CHANGED_DATE), '1900-01-01')               AS ChangedDate
                                                        , T.DELETED_BY                                                      AS DeletedBy
                                                        , NULLIF(CONVERT(DATE, T.DELETED_DATE), '1900-01-01')               AS DeletedDate
                                                        , T.DELETED_COMMENT                                                 AS DeletedComment
            
                                                        , T.Id

                                    FROM                [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT_DELETED] T 
                                    LEFT JOIN           [{WRDSB}].[dbo].[EC_LOCATIONS] L ON L.LOCATION_CODE = T.LOCATION_CODE COLLATE Latin1_General_CI_AS
                                    WHERE               T.EMPLOYEE_ID =  @EmployeeID
                                    ORDER BY            T.ADDED_DATE DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@EmployeeID", empId);

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
                GridView_DeleteAppraisalRec.DataSource = dt;
                GridView_DeleteAppraisalRec.DataBind();

                if (GridView_DeleteAppraisalRec.Rows.Count == 0)
                    pnl_delete.Visible = false;
                else
                    pnl_delete.Visible = true;
                    
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "errAlert",
                    $"alert('Error: {safeMessage}');",
                    true
                );
            }


        }

        protected void btnEdit_Click(object sender, EventArgs e)
        {

            // Reset control values in server code if needed
            ClearFormFields(false);
            div_appraisalAlert.Attributes["class"] = "announcement-modify";
            lblFormTitle.Text = "Please Modify Appraisal";
            btnSave.CssClass = "btn btn-warning";
            btnSave.Text = "Modify";
            hfRecordId.Value = "1";
            pnlRecordForm.Visible = true; // Displays the form on page
            rfv_txtComment.Enabled = true;


            scrollToBottom();

            LinkButton btn = (LinkButton)sender;

            int rowIndex = Convert.ToInt32(btn.CommandArgument);

            try
            {
                string empId = Session["empId_text"].ToString();
                string WRDSB = WebConfigurationManager.AppSettings["WrdsbDatabaseName"].ToString();
                var Id = appraisalRecordsGrid.DataKeys[rowIndex].Value;
                Session["Id"] = Id;

                // Use this id to retrieve the row from the database
                string sql = $@" SELECT              T.CONTRACT_CATEGORY                         AS CONTRACT_CATEGORY
                                                    , T.REVIEW_YEAR_START                       AS REVIEW_YEAR_START
                                                    , T.REVIEW_YEAR_END                         AS REVIEW_YEAR_END
                                                    , FORMAT(T.REVIEW_DATE, 'yyyy-MM-dd')       AS REVIEW_DATE
                                                    , T.RATING                                  AS RATING
                                                    , T.LOCATION_CODE                           AS LOCATION_CODE
                                                    , L.DESCRIPTION_ABBR                        AS LOC_DESCRIPTION_ABBR
                                                    , T.COMMENT_TEXT                            AS COMMENT_TEXT
                                                    , TRIM(T.SUPERINTENDENT_ID)                 AS SUPERINTENDENT_ID
                                                    , E.SURNAME + ', ' + E.FIRST_NAME           AS SUPERINTENDENT_NAME
                                FROM                [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] T
                                LEFT JOIN           [{WRDSB}].[dbo].[EC_LOCATIONS] L ON L.LOCATION_CODE = T.LOCATION_CODE COLLATE Latin1_General_CI_AS
                                LEFT JOIN           [{WRDSB}].[dbo].[EC_EMPLOYEE] E ON E.EMPLOYEE_ID = TRIM(T.SUPERINTENDENT_ID) COLLATE Latin1_General_CI_AS
                                WHERE               T.Id = @Id AND T.EMPLOYEE_ID = @empId";
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@Id", Id);
                        cmd.Parameters.AddWithValue("@empId", empId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                while (reader.Read())
                                {
                                    var categoryValue = reader["CONTRACT_CATEGORY"].ToString();
                                    // Verify the item actually exists in the dropdown before selecting it
                                    if (ddlCategory.Items.FindByValue(categoryValue) != null)
                                    {
                                        ddlCategory.SelectedValue = categoryValue;
                                    }
                                    else
                                    {
                                        ddlCategory.SelectedIndex = 0; // Fallback to default/first item (e.g., "--Select--")
                                    }
                                    txtReviewStartYear.Text = reader["REVIEW_YEAR_START"].ToString();
                                    txtReviewEndYear.Text = reader["REVIEW_YEAR_END"].ToString();
                                    txtReviewDate.Text = reader["REVIEW_DATE"].ToString();
                                    var ratingValue = reader["RATING"].ToString();
                                    // Verify the item actually exists in the dropdown before selecting it
                                    if (ddlRating.Items.FindByValue(ratingValue) != null)
                                    {
                                        ddlRating.SelectedValue = ratingValue;
                                    }
                                    else
                                    {
                                        ddlRating.SelectedIndex = 0; // Fallback to default/first item (e.g., "--Select--")
                                    }
                                    txtLocation.Text = reader["LOCATION_CODE"].ToString();
                                    txtLocDesc.Text = reader["LOC_DESCRIPTION_ABBR"].ToString();
                                    txtComment.Text = reader["COMMENT_TEXT"].ToString();
                                    txtSuperintendentId.Text = reader["SUPERINTENDENT_ID"].ToString();
                                    txtSuperintendentName.Text = reader["SUPERINTENDENT_NAME"].ToString();

                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "errAlert",
                    $"alert('Error: {safeMessage}');",
                    true
                );
            }
        }

        protected void btnDelete_Click(object sender, EventArgs e)
        {

            string groupCode = Session["emp_group_code"]?.ToString().Trim();
            var allowedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "6001" };

            if (string.IsNullOrEmpty(groupCode) || !allowedGroups.Contains(groupCode))
            {
                return; // Block unauthorized deletion
            }


            // Reset control values in server code if needed
            ClearFormFields(true);
            div_appraisalAlert.Attributes["class"] = "announcement-delete";
            lblFormTitle.Text = "Please provide reason for deletion";
            btnSave.CssClass = "btn btn-sm btn-danger";
            btnSave.Text = "Delete";
            hfRecordId.Value = "-1";
            pnlRecordForm.Visible = true; // Displays the form on page
            rfv_txtComment.Enabled = false;


            scrollToBottom();

            LinkButton btn = (LinkButton)sender;

            int rowIndex = Convert.ToInt32(btn.CommandArgument);

            try
            {
                string empId = Session["empId_text"].ToString();
                string WRDSB = WebConfigurationManager.AppSettings["WrdsbDatabaseName"].ToString();
                var Id = appraisalRecordsGrid.DataKeys[rowIndex].Value;
                Session["Id"] = Id;

                // Use this id to retrieve the row from the database
                string sql = $@" SELECT              T.CONTRACT_CATEGORY                         AS CONTRACT_CATEGORY
                                                    , T.REVIEW_YEAR_START                       AS REVIEW_YEAR_START
                                                    , T.REVIEW_YEAR_END                         AS REVIEW_YEAR_END
                                                    , FORMAT(T.REVIEW_DATE, 'yyyy-MM-dd')       AS REVIEW_DATE
                                                    , T.RATING                                  AS RATING
                                                    , T.LOCATION_CODE                           AS LOCATION_CODE
                                                    , L.DESCRIPTION_ABBR                        AS LOC_DESCRIPTION_ABBR
                                                    , T.COMMENT_TEXT                            AS COMMENT_TEXT
                                                    , TRIM(T.SUPERINTENDENT_ID)                 AS SUPERINTENDENT_ID
                                                    , E.SURNAME + ', ' + E.FIRST_NAME           AS SUPERINTENDENT_NAME
                                FROM                [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] T
                                LEFT JOIN           [{WRDSB}].[dbo].[EC_LOCATIONS] L ON L.LOCATION_CODE = T.LOCATION_CODE COLLATE Latin1_General_CI_AS
                                LEFT JOIN           [{WRDSB}].[dbo].[EC_EMPLOYEE] E ON E.EMPLOYEE_ID = TRIM(T.SUPERINTENDENT_ID) COLLATE Latin1_General_CI_AS
                                WHERE               T.Id = @Id AND T.EMPLOYEE_ID = @empId";
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@Id", Id);
                        cmd.Parameters.AddWithValue("@empId", empId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.HasRows)
                            {
                                while (reader.Read())
                                {
                                    var categoryValue = reader["CONTRACT_CATEGORY"].ToString();
                                    // Verify the item actually exists in the dropdown before selecting it
                                    if (ddlCategory.Items.FindByValue(categoryValue) != null)
                                    {
                                        ddlCategory.SelectedValue = categoryValue;
                                    }
                                    else
                                    {
                                        ddlCategory.SelectedIndex = 0; // Fallback to default/first item (e.g., "--Select--")
                                    }
                                    txtReviewStartYear.Text = reader["REVIEW_YEAR_START"].ToString();
                                    txtReviewEndYear.Text = reader["REVIEW_YEAR_END"].ToString();
                                    txtReviewDate.Text = reader["REVIEW_DATE"].ToString();
                                    var ratingValue = reader["RATING"].ToString();
                                    // Verify the item actually exists in the dropdown before selecting it
                                    if (ddlRating.Items.FindByValue(ratingValue) != null)
                                    {
                                        ddlRating.SelectedValue = ratingValue;
                                    }
                                    else
                                    {
                                        ddlRating.SelectedIndex = 0; // Fallback to default/first item (e.g., "--Select--")
                                    }
                                    txtLocation.Text = reader["LOCATION_CODE"].ToString();
                                    txtLocDesc.Text = reader["LOC_DESCRIPTION_ABBR"].ToString();
                                    txtComment.Text = reader["COMMENT_TEXT"].ToString();
                                    txtSuperintendentId.Text = reader["SUPERINTENDENT_ID"].ToString();
                                    txtSuperintendentName.Text = reader["SUPERINTENDENT_NAME"].ToString();

                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "errAlert",
                    $"alert('Error: {safeMessage}');",
                    true
                );
            }
        }
        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (hfRecordId.Value == "0")
            {
                addAppraisalRecord();
                BindGrid(Session["empId_text"].ToString());
                pnlRecordForm.Visible = false;
                appraisalRecordsGrid.SelectedRowStyle.BackColor = ColorTranslator.FromHtml("#d4edda");
                appraisalRecordsGrid.SelectedIndex = 0;
            }
            else if(hfRecordId.Value == "-1")
            {
                deleteAppraisalRecord();
            }
            else
            {
                updateAppraisalRecord();
                BindGrid(Session["empId_text"].ToString());
                pnlRecordForm.Visible = false;
                //appraisalRecordsGrid.SelectedIndex = -1;

            }
        }
        void deleteAppraisalRecord()
        {
            pnlRecordForm.Visible = false;
            appraisalRecordsGrid.SelectedIndex = -1;

            try
            {


                //string sql = @"DELETE FROM [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] WHERE Id = @Id";
                //using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString))
                //{
                //    using (SqlCommand cmd = new SqlCommand(sql, con))
                //    {
                //        cmd.Parameters.AddWithValue("@Id", id);
                //        con.Open();
                //        cmd.ExecuteNonQuery();
                //        con.Close();
                //    }
                //}


                int id = Convert.ToInt32(Session["Id"]);
                string deleteReason = txtReasonForDeletion.Text.Trim();
                string currentUser = Session["username"].ToString();  // Or your session username variable

                string connStr = ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString;

                string sql = @"
                DELETE FROM [IPDBA].[HD_TEACHER_EVAL_RESULT]
                OUTPUT 
                    DELETED.[Id],
                    DELETED.[EMPLOYEE_ID],
                    DELETED.[CONTRACT_CATEGORY],
                    DELETED.[REVIEW_YEAR_START],
                    DELETED.[REVIEW_YEAR_END],
                    DELETED.[REVIEW_DATE],
                    DELETED.[RATING],
                    DELETED.[LOCATION_CODE],
                    DELETED.[NEXT_REVIEW_YEAR_START],
                    DELETED.[NEXT_REVIEW_YEAR_END],
                    DELETED.[COMMENT_TEXT],
                    DELETED.[ADDED_BY],
                    DELETED.[ADDED_DATE],
                    DELETED.[CHANGED_BY],
                    DELETED.[CHANGED_DATE],
                    DELETED.[SUPERINTENDENT_ID],
                    @DeletedComment,
                    @DeletedBy,
                    SYSDATETIME()
                INTO [IPDBA].[HD_TEACHER_EVAL_RESULT_DELETED]
                (
                    [Id],
                    [EMPLOYEE_ID],
                    [CONTRACT_CATEGORY],
                    [REVIEW_YEAR_START],
                    [REVIEW_YEAR_END],
                    [REVIEW_DATE],
                    [RATING],
                    [LOCATION_CODE],
                    [NEXT_REVIEW_YEAR_START],
                    [NEXT_REVIEW_YEAR_END],
                    [COMMENT_TEXT],
                    [ADDED_BY],
                    [ADDED_DATE],
                    [CHANGED_BY],
                    [CHANGED_DATE],
                    [SUPERINTENDENT_ID],
                    [DELETED_COMMENT],
                    [DELETED_BY],
                    [DELETED_DATE]
                )
                WHERE [Id] = @Id;";

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand(sql, conn, transaction))
                            {
                                cmd.CommandType = CommandType.Text;
                                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                                cmd.Parameters.Add("@DeletedComment", SqlDbType.VarChar, 500).Value = deleteReason;
                                cmd.Parameters.Add("@DeletedBy", SqlDbType.VarChar, 30).Value = currentUser;

                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }


                BindGrid(Session["empId_text"].ToString());
                LoadDeletedAppraisalRecords(Session["empId_text"].ToString());

            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                ScriptManager.RegisterStartupScript(
                    this,
                    this.GetType(),
                    "errAlert",
                    $"alert('Error: {safeMessage}');",
                    true
                );
            }
        }
        void addAppraisalRecord()
        {
            int recordId = Convert.ToInt32(hfRecordId.Value);
            string empId = Session["empId_text"].ToString();
            string category = ddlCategory.SelectedValue;
            string reviewStartDate = txtReviewStartYear.Text;
            string reviewEndDate = txtReviewEndYear.Text;
            TimeSpan timeOfDay = DateTime.Now.TimeOfDay;
            string reviewDate = txtReviewDate.Text + " " + timeOfDay.ToString(@"hh\:mm\:ss");
            string rating = ddlRating.SelectedValue;
            string location = txtLocation.Text;
            string comment = txtComment.Text;
            string addedBy = "OPS$"+Session["username"].ToString();
            string superintendentId = txtSuperintendentId.Text;

            try
            {

                string sql = @"INSERT INTO [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] 
                (
                    [EMPLOYEE_ID]
                    , [CONTRACT_CATEGORY]
                    , [REVIEW_YEAR_START]
                    , [REVIEW_YEAR_END]
                    , [REVIEW_DATE]
                    , [RATING]
                    , [LOCATION_CODE]
                    , [NEXT_REVIEW_YEAR_START]
                    , [NEXT_REVIEW_YEAR_END]
                    , [COMMENT_TEXT]
                    , [ADDED_BY]
                    , [ADDED_DATE]
                    , [CHANGED_BY]
                    , [CHANGED_DATE]
                    , [SUPERINTENDENT_ID]
                )
                VALUES
                (
                    @empId,
                    @category,
                    @reviewStartDate,
                    @reviewEndDate,
                    @reviewDate,             -- To get exact review date and time
                    @rating,
                    @location,
                    NULL,                  -- NEXT_REVIEW_YEAR_START
                    NULL,                  -- NEXT_REVIEW_YEAR_END
                    @comment,
                    @addedBy,              -- ADDED_BY
                    GETDATE(),             -- ADDED_DATE
                    NULL,                  -- CHANGED_BY 
                    NULL,                  -- CHANGED_DATE 
                    @superintendentId                   
                )";
                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@empId", empId);
                        cmd.Parameters.AddWithValue("@category", category);
                        cmd.Parameters.AddWithValue("@reviewStartDate", reviewStartDate);
                        cmd.Parameters.AddWithValue("@reviewEndDate", reviewEndDate);
                        cmd.Parameters.AddWithValue("@reviewDate", reviewDate);
                        cmd.Parameters.AddWithValue("@rating", rating);
                        cmd.Parameters.AddWithValue("@location", location);
                        cmd.Parameters.AddWithValue("@comment", comment);
                        cmd.Parameters.AddWithValue("@addedBy", addedBy);
                        cmd.Parameters.AddWithValue("@superintendentId", superintendentId);

                        con.Open();
                        cmd.ExecuteNonQuery();
                        con.Close();
                    }
                }

                
            }
            catch (Exception ex)
            {
                Loggers.Log("Error Occurred - " + ex.Message);
            }
        }

        void updateAppraisalRecord()
        {
            string empId = Session["empId_text"].ToString();
            string category = ddlCategory.SelectedValue;
            string reviewStartDate = txtReviewStartYear.Text;
            string reviewEndDate = txtReviewEndYear.Text;
            TimeSpan timeOfDay = DateTime.Now.TimeOfDay;
            string reviewDate = txtReviewDate.Text + " " + timeOfDay.ToString(@"hh\:mm\:ss");
            string rating = ddlRating.SelectedValue;
            string location = txtLocation.Text;
            string comment = txtComment.Text;
            string changedBy = "OPS$" + Session["username"].ToString();
            string superintendentId = txtSuperintendentId.Text;

            try
            {

                string sql = @"UPDATE   [HDHRP].[IPDBA].[HD_TEACHER_EVAL_RESULT] 
                               SET      CONTRACT_CATEGORY = @category
                                        , REVIEW_YEAR_START = @reviewStartDate
                                        , REVIEW_YEAR_END = @reviewEndDate
                                        , REVIEW_DATE = @reviewDate
                                        , RATING = @rating
                                        , LOCATION_CODE = @location
                                        , COMMENT_TEXT = @comment
                                        , CHANGED_BY = @changedBy
                                        , CHANGED_DATE = getdate()
                                        , SUPERINTENDENT_ID = @superintendentId
                                WHERE   EMPLOYEE_ID = @empId AND Id = @Id";


                using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["SQLDB_HDHRP"].ConnectionString))
                {
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {

                        cmd.Parameters.AddWithValue("@Id", Session["Id"].ToString());
                        cmd.Parameters.AddWithValue("@empId", empId);
                        cmd.Parameters.AddWithValue("@category", category);
                        cmd.Parameters.AddWithValue("@reviewStartDate", reviewStartDate);
                        cmd.Parameters.AddWithValue("@reviewEndDate", reviewEndDate);
                        cmd.Parameters.AddWithValue("@reviewDate", reviewDate);
                        cmd.Parameters.AddWithValue("@rating", rating);
                        cmd.Parameters.AddWithValue("@location", location);
                        cmd.Parameters.AddWithValue("@comment", comment);
                        cmd.Parameters.AddWithValue("@changedBy", changedBy);
                        cmd.Parameters.AddWithValue("@superintendentId", superintendentId);

                        con.Open();
                        cmd.ExecuteNonQuery();
                        con.Close();
                    }
                }               
            }
            catch (Exception ex)
            {            
                Loggers.Log( "Error Occurred - " + ex.Message);
            }
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            // Reset control values in server code if needed
            ClearFormFields(false);
            div_appraisalAlert.Attributes["class"] = "announcement";
            lblFormTitle.Text = "Please Submit New Appraisal";
            btnSave.Attributes["class"] = "btn btn-success";
            btnSave.Text = "Submit";
            btnSave.CssClass = "btn btn-success";
            hfRecordId.Value = "0";
            int currentYear = DateTime.Now.Year;
            // Set start year to previous year
            txtReviewStartYear.Text = (currentYear - 1).ToString();

            // Set end year to current year 
            txtReviewEndYear.Text = (currentYear).ToString();

            // Set Review Date with specific format
            txtReviewDate.Text = DateTime.Today.ToString("yyyy-MM-dd");

            pnlRecordForm.Visible = true; // Displays the form on page
            rfv_txtComment.Enabled = false;

            scrollToBottom();
        }
        void scrollToBottom()
        {
            // Register script to scroll to the bottom of the form or window
            string script = @"
            setTimeout(function() {
                var submitBtn = document.getElementById('" + btnSave.ClientID + @"');
                if (submitBtn) {
                submitBtn.scrollIntoView({ behavior: 'smooth', block: 'end' });
                } else {
                window.scrollTo({ top: document.body.scrollHeight, behavior: 'smooth' });
                }
            }, 100);";

            ScriptManager.RegisterStartupScript(this, GetType(), "ScrollToBottom", script, true);
        }
        // Helper to reset fields
        private void ClearFormFields(bool deleteFlag)
        {
            ddlCategory.SelectedIndex = 0;
            txtReviewStartYear.Text = string.Empty;
            txtReviewEndYear.Text = string.Empty;
            txtReviewDate.Text = string.Empty;
            ddlRating.SelectedIndex = 0;
            txtLocation.Text = string.Empty;
            txtLocDesc.Text = string.Empty;
            txtSuperintendentId.Text = string.Empty;
            txtSuperintendentName.Text = string.Empty;
            txtComment.Text = string.Empty;
            appraisalRecordsGrid.SelectedIndex = -1;
            

            if (deleteFlag)
            {
                ddlCategory.Enabled = false;
                txtReviewStartYear.Enabled = false;
                txtReviewEndYear.Enabled = false;
                txtReviewDate.Enabled = false;
                ddlRating.Enabled = false;
                txtLocation.Enabled = false;
                txtComment.Enabled = false;

                lblReasonForDeletion.Visible = true;
                txtReasonForDeletion.Visible = true;
                rfvReasonForDeletion.Enabled = true;
                txtReasonForDeletion.Text = string.Empty;


            }
            else
            {
                ddlCategory.Enabled = true;
                txtReviewStartYear.Enabled = true;
                txtReviewEndYear.Enabled = true;
                txtReviewDate.Enabled = true;
                ddlRating.Enabled = true;
                txtLocation.Enabled = true;
                txtComment.Enabled = true;

                lblReasonForDeletion.Visible = false;
                txtReasonForDeletion.Visible = false;
                rfvReasonForDeletion.Enabled = false;

             

            }
        }

        protected void btnCancel_Click(object sender, EventArgs e)
        {
            pnlRecordForm.Visible = false;
            appraisalRecordsGrid.SelectedIndex = -1;
        }

        protected void appraisalRecordsGrid_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ModifyRecord")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                appraisalRecordsGrid.SelectedRowStyle.BackColor = ColorTranslator.FromHtml("#FFF3CD");

                // Sets SelectedIndex to highlight the row using SelectedRowStyle
                appraisalRecordsGrid.SelectedIndex = rowIndex;
            }
            if (e.CommandName == "DeleteRecord")
            {
                int rowIndex = Convert.ToInt32(e.CommandArgument);
                appraisalRecordsGrid.SelectedRowStyle.BackColor = ColorTranslator.FromHtml("#F8D7DA");
                // Sets SelectedIndex to highlight the row using SelectedRowStyle
                appraisalRecordsGrid.SelectedIndex = rowIndex;
            }
        }

        protected void appraisalRecordsGrid_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                LinkButton btnDelete = (LinkButton)e.Row.FindControl("btnDelete");
                if (btnDelete != null)
                {
                    string groupCode = Session["emp_group_code"]?.ToString().Trim();

                    // the exact group codes that should be allowed to delete
                    var allowedGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    {
                        "6001"
                
                    };

                    if (string.IsNullOrEmpty(groupCode) || !allowedGroups.Contains(groupCode))
                    {
                       // btnDelete.Enabled = false;
                       // btnDelete.CssClass += " disabled"; // Visually dims button and blocks Bootstrap click
                        btnDelete.Visible = false;
                        
                        
                    }
                }
            }
        }

        protected void linkBtn_delete_Click(object sender, EventArgs e)
        {
            Panel_DeleteAppraisalRec.Visible = !Panel_DeleteAppraisalRec.Visible;
        }
    }
}