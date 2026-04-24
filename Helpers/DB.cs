using Microsoft.Data.SqlClient;

namespace EceyEV.Helpers
{
    public static class DB
    {
        private static string _connectionString = "";

        public static void Configure(string connectionString)
        {
            _connectionString = connectionString;
        }

        public static SqlConnection GetConnection()
        {
            var conn = new SqlConnection(_connectionString);
            conn.Open();
            return conn;
        }

        public static bool TestConnection(string connectionString)
        {
            try
            {
                using var conn = new SqlConnection(connectionString);
                conn.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
