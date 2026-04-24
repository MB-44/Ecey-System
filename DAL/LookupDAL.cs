using EceyEV.Helpers;
using Microsoft.Data.SqlClient;

namespace EceyEV.DAL
{
    public record LookupItem(int Id, string Name);
    public record LookupItemStr(string Id, string Name);

    public static class LookupDAL
    {
        public static List<LookupItem> GetCities()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT CityID, CityName + ', ' + Country AS Name FROM CITY ORDER BY CityName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetBatteryTypes()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT BatteryTypeID, BatteryTypeName FROM BATTERY_TYPE ORDER BY BatteryTypeName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetDriveTypes()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT DriveTypeID, DriveTypeName FROM DRIVE_TYPE ORDER BY DriveTypeName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetLogisticMethods()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT LogisticMethodID, MethodName FROM LOGISTIC_METHOD ORDER BY MethodName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetVehicleTypes()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT VehicleTypeID, VehicleTypeName FROM VEHICLE_TYPE ORDER BY VehicleTypeName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetPowerSources(int vehicleTypeId)
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT PowerSourceID, PowerSourceName FROM POWER_SOURCE WHERE VehicleTypeID = @VT ORDER BY PowerSourceName", conn);
            cmd.Parameters.AddWithValue("@VT", vehicleTypeId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetPortTypes()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT PortTypeID, PortTypeName FROM PORT_TYPE ORDER BY PortTypeName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetDestinations()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand(@"
                SELECT d.DestinationID,
                    'Dest #' + CAST(d.DestinationID AS VARCHAR) + ' (Est: ' + CONVERT(VARCHAR,d.EstDeliveryDate,23) + ')' AS Name
                FROM DESTINATION d ORDER BY d.DestinationID", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetOrders()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand(@"
                SELECT o.OrderID, 'Order #' + CAST(o.OrderID AS VARCHAR) + ' - ' +
                    COALESCE(ac.CompanyName, pb.FullName,'Unknown') + ' [' + o.OrderStatus + ']'
                FROM [ORDER] o
                LEFT JOIN AUTOMOTIVE_COMPANY ac ON o.CustomerID = ac.CustomerID
                LEFT JOIN PRIVATE_BUYER pb ON o.CustomerID = pb.CustomerID
                ORDER BY o.OrderID DESC", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetOrderDetails()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand(@"
                SELECT od.OrderDetailID,
                    'Detail #' + CAST(od.OrderDetailID AS VARCHAR) + ' (Order #' + CAST(od.OrderID AS VARCHAR) + ', Qty:' + CAST(od.Quantity AS VARCHAR) + ')'
                FROM ORDER_DETAIL od ORDER BY od.OrderDetailID DESC", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetLogistics()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand(@"
                SELECT l.LogisticID,
                    'Logistic #' + CAST(l.LogisticID AS VARCHAR) + ' - ' + lm.MethodName + ' [' + l.LogisticStatus + ']'
                FROM LOGISTIC l
                JOIN LOGISTIC_METHOD lm ON l.LogisticMethodID = lm.LogisticMethodID
                ORDER BY l.LogisticID DESC", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetCustomers()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand(@"
                SELECT c.CustomerID, COALESCE(ac.CompanyName, pb.FullName, 'Customer #' + CAST(c.CustomerID AS VARCHAR))
                FROM CUSTOMER c
                LEFT JOIN AUTOMOTIVE_COMPANY ac ON c.CustomerID = ac.CustomerID
                LEFT JOIN PRIVATE_BUYER pb ON c.CustomerID = pb.CustomerID
                ORDER BY c.CustomerID", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItem> GetVehicleModels()
        {
            var list = new List<LookupItem>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT ModelID, ModelName FROM VEHICLE_MODEL ORDER BY ModelName", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItem(r.GetInt32(0), r.GetString(1)));
            return list;
        }

        public static List<LookupItemStr> GetLogisticVehicles()
        {
            var list = new List<LookupItemStr>();
            using var conn = DB.GetConnection();
            var cmd = new SqlCommand("SELECT RegNumber, RegNumber + ' - ' + Brand + ' ' + Model FROM LOGISTIC_VEHICLE ORDER BY RegNumber", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(new LookupItemStr(r.GetString(0), r.GetString(1)));
            return list;
        }

        public static List<string> GetCurrencies() =>
            new() { "LKR", "USD", "EUR", "GBP", "JPY", "AUD", "CNY" };

        public static List<string> GetBodyTypes() =>
            new() { "SUV", "Sedan", "Hatchback", "MPV", "Pickup Truck", "Van", "Coupe" };

        public static List<string> GetOrderStatuses() =>
            new() { "Pending", "On Process", "Complete" };

        public static List<string> GetPaymentStatuses() =>
            new() { "Pending", "Complete" };

        public static List<string> GetQCStatuses() =>
            new() { "Pending", "Pass" };

        public static List<string> GetLogisticStatuses() =>
            new() { "Preparing", "Dispatched", "In Transit", "At Port", "Delivered", "Delayed" };
    }
}
