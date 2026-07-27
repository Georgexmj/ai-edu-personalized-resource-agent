using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace A3.Identify
{
    public class SqlConnect : IDisposable
    {
        private MySqlConnection? _mysqlConnection;
        private bool _connectStatus;
        public SqlConnect(string connectString)
        {
            try
            {
                _mysqlConnection = new MySqlConnection(connectString);
                _mysqlConnection.Open();
            }catch(Exception ex)
            {
                _mysqlConnection?.Dispose();
                throw new Exception(ex.Message);
            }
         
        }
        public MySqlConnection? Connection => _mysqlConnection;

        public void Dispose()
        {
            if (!_connectStatus) return;
            Disposeing();
        }
        protected void Disposeing()
        {
            if (_mysqlConnection?.State == System.Data.ConnectionState.Open)
                _mysqlConnection.Close();
            _mysqlConnection?.Dispose();
            _mysqlConnection = null;
        }
    }
}
