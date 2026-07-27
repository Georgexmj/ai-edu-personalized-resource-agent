using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.Identify
{

    public class IdentifyException : Exception
    {
        public string errMsg { get; set; }
        public IdentifyException(string exception)
        {
            errMsg = exception;
        }
    }

    public class StudentIdentify
    {
        private bool _found;
        private string? _studentId;
        private string? _studentName;
        public bool found { get => _found; set => _found = value; }
        public string? studentId => _studentId;
        public string? studentName => _studentName;
        public StudentIdentify(bool found,string? studentId,string? studentName)
        {
            _found = found;
            _studentId = studentId;
            _studentName = studentName;
        }

    }
    public class IdentifyStudent
    {
        public static StudentIdentify FoundStudent(string studentId)
        {
            using (SqlConnect sqlConnect = new SqlConnect(
                $"""
                    server={A3Agent.config["mysql:host"]};
                    user={A3Agent.config["mysql:user"]};
                    database={A3Agent.config["mysql:database"]};
                    port={A3Agent.config["mysql:port"]};
                    password={A3Agent.config["mysql:password"]}
                """))
            {
                string sql = $"SELECT * FROM student Where studentId = {studentId}";
                MySqlCommand mySqlCommand = new MySqlCommand(sql, sqlConnect.Connection);
                using (var reader = mySqlCommand.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new StudentIdentify(true, reader["studentId"].ToString(), reader["name"].ToString());
                    }
                }
            }
            throw new IdentifyException("not found student info");
        }
    }
}
