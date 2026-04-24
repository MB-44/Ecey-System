using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class PaymentUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Payment Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Payments", "Add Payment", "Edit Payment", "Delete Payment", "← Back"
                });
                switch (choice)
                {
                    case "View All Payments": ViewAll(); break;
                    case "Add Payment": Add(); break;
                    case "Edit Payment": Edit(); break;
                    case "Delete Payment": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Payments");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT p.PaymentID, COALESCE(ac.CompanyName,pb.FullName) AS Customer,
                           p.OrderID, p.PaymentAmount, p.PaymentStatus, p.PaymentDate,
                           o.TotalAmount,
                           o.TotalAmount - ISNULL((SELECT SUM(p2.PaymentAmount) FROM PAYMENT p2 WHERE p2.OrderID=p.OrderID),0) AS Balance
                    FROM PAYMENT p
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON p.CustomerID=ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON p.CustomerID=pb.CustomerID
                    JOIN [ORDER] o ON p.OrderID=o.OrderID
                    ORDER BY p.PaymentID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Customer","OrderID","Amount","Status","Date","OrderTotal","Balance");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetInt32(2).ToString(),
                        r.GetDecimal(3).ToString("N2"), r.GetString(4),
                        r.GetDateTime(5).ToString("yyyy-MM-dd"),
                        r.GetDecimal(6).ToString("N2"), r.GetDecimal(7).ToString("N2"));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Payment");
            try
            {
                var customers = LookupDAL.GetCustomers();
                var orders = LookupDAL.GetOrders();
                if (!customers.Any() || !orders.Any()) { UIHelper.Error("Customers and orders required first."); UIHelper.PressAnyKey(); return; }

                var custName = UIHelper.Select("Select Customer", customers.Select(c => c.Name).ToList());
                var custId = customers.First(c => c.Name == custName).Id;
                var ordName = UIHelper.Select("Select Order", orders.Select(o => o.Name).ToList());
                var ordId = orders.First(o => o.Name == ordName).Id;
                var amount = UIHelper.AskDecimal("Payment Amount", 0.01m);
                var status = UIHelper.SelectString("Payment Status", LookupDAL.GetPaymentStatuses());
                var date = UIHelper.AskDate("Payment Date");

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    INSERT INTO PAYMENT (CustomerID,OrderID,PaymentAmount,PaymentStatus,PaymentDate)
                    VALUES (@CID,@OID,@AMT,@STATUS,@DATE)", conn);
                cmd.Parameters.AddWithValue("@CID", custId);
                cmd.Parameters.AddWithValue("@OID", ordId);
                cmd.Parameters.AddWithValue("@AMT", amount);
                cmd.Parameters.AddWithValue("@STATUS", status);
                cmd.Parameters.AddWithValue("@DATE", date.ToString("yyyy-MM-dd"));
                cmd.ExecuteNonQuery();
                UIHelper.Success("Payment added successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Payment");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand(@"
                    SELECT p.PaymentID, 'Payment #' + CAST(p.PaymentID AS VARCHAR) + ' - ' +
                        COALESCE(ac.CompanyName,pb.FullName) + ' (' + CAST(p.PaymentAmount AS VARCHAR) + ')'
                    FROM PAYMENT p
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON p.CustomerID=ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON p.CustomerID=pb.CustomerID
                    ORDER BY p.PaymentID DESC", conn);
                using var lr = listCmd.ExecuteReader();
                var payments = new List<LookupItem>();
                while (lr.Read()) payments.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!payments.Any()) { UIHelper.Info("No payments found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select payment to edit", payments.Select(p => p.Name).ToList());
                var payment = payments.First(p => p.Name == sel);

                var amount = UIHelper.AskDecimal("Payment Amount", 0.01m);
                var status = UIHelper.SelectString("Payment Status", LookupDAL.GetPaymentStatuses());
                var date = UIHelper.AskDate("Payment Date");

                var updCmd = new SqlCommand("UPDATE PAYMENT SET PaymentAmount=@AMT,PaymentStatus=@STATUS,PaymentDate=@DATE WHERE PaymentID=@ID", conn);
                updCmd.Parameters.AddWithValue("@AMT", amount);
                updCmd.Parameters.AddWithValue("@STATUS", status);
                updCmd.Parameters.AddWithValue("@DATE", date.ToString("yyyy-MM-dd"));
                updCmd.Parameters.AddWithValue("@ID", payment.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Payment updated.");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Payment");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand(@"
                    SELECT p.PaymentID, 'Payment #' + CAST(p.PaymentID AS VARCHAR) + ' - ' +
                        COALESCE(ac.CompanyName,pb.FullName) + ' (' + CAST(p.PaymentAmount AS VARCHAR) + ')'
                    FROM PAYMENT p
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON p.CustomerID=ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON p.CustomerID=pb.CustomerID
                    ORDER BY p.PaymentID DESC", conn);
                using var lr = listCmd.ExecuteReader();
                var payments = new List<LookupItem>();
                while (lr.Read()) payments.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!payments.Any()) { UIHelper.Info("No payments found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select payment to delete", payments.Select(p => p.Name).ToList());
                var payment = payments.First(p => p.Name == sel);
                if (!UIHelper.Confirm($"Delete payment #{payment.Id}?")) return;

                var cmd = new SqlCommand("DELETE FROM PAYMENT WHERE PaymentID=@ID", conn);
                cmd.Parameters.AddWithValue("@ID", payment.Id);
                cmd.ExecuteNonQuery();
                UIHelper.Success("Payment deleted.");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
