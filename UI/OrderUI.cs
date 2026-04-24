using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class OrderUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Order Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Orders", "Add Order", "Edit Order Status", "Delete Order",
                    "Manage Order Details", "← Back"
                });
                switch (choice)
                {
                    case "View All Orders": ViewAll(); break;
                    case "Add Order": Add(); break;
                    case "Edit Order Status": Edit(); break;
                    case "Delete Order": Delete(); break;
                    case "Manage Order Details": OrderDetailUI.Show(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Orders");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT o.OrderID, COALESCE(ac.CompanyName, pb.FullName) AS Customer,
                           o.TotalAmount, o.PlacementDate, o.CompleteDate, o.OrderStatus,
                           ISNULL(SUM(p.PaymentAmount),0) AS TotalPaid
                    FROM [ORDER] o
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON o.CustomerID = ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON o.CustomerID = pb.CustomerID
                    LEFT JOIN PAYMENT p ON o.OrderID = p.OrderID
                    GROUP BY o.OrderID, ac.CompanyName, pb.FullName,
                             o.TotalAmount, o.PlacementDate, o.CompleteDate, o.OrderStatus
                    ORDER BY o.OrderID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Customer","Total","Paid","Balance","Placed","Complete","Status");
                while (r.Read())
                {
                    var total = r.GetDecimal(2);
                    var paid = r.GetDecimal(6);
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                        total.ToString("N2"), paid.ToString("N2"), (total-paid).ToString("N2"),
                        r.GetDateTime(3).ToString("yyyy-MM-dd"),
                        r.IsDBNull(4) ? "-" : r.GetDateTime(4).ToString("yyyy-MM-dd"),
                        r.GetString(5));
                }
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Order");
            try
            {
                var customers = LookupDAL.GetCustomers();
                if (!customers.Any()) { UIHelper.Error("Please add a customer first."); UIHelper.PressAnyKey(); return; }
                var custName = UIHelper.Select("Select Customer", customers.Select(c => c.Name).ToList());
                var custId = customers.First(c => c.Name == custName).Id;
                var totalAmount = UIHelper.AskDecimal("Total Order Amount", 0);
                var placementDate = UIHelper.AskDate("Placement Date");
                var status = UIHelper.SelectString("Order Status", LookupDAL.GetOrderStatuses());

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    INSERT INTO [ORDER] (CustomerID,TotalAmount,PlacementDate,OrderStatus)
                    VALUES (@CID,@TOTAL,@DATE,@STATUS); SELECT SCOPE_IDENTITY()", conn);
                cmd.Parameters.AddWithValue("@CID", custId);
                cmd.Parameters.AddWithValue("@TOTAL", totalAmount);
                cmd.Parameters.AddWithValue("@DATE", placementDate.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@STATUS", status);
                var orderId = Convert.ToInt32(cmd.ExecuteScalar());
                UIHelper.Success($"Order created with OrderID = {orderId}");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Order Status");
            try
            {
                var orders = LookupDAL.GetOrders();
                if (!orders.Any()) { UIHelper.Info("No orders found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select order", orders.Select(o => o.Name).ToList());
                var order = orders.First(o => o.Name == sel);

                using var conn = DB.GetConnection();
                var getCmd = new SqlCommand("SELECT TotalAmount,PlacementDate,CompleteDate,OrderStatus FROM [ORDER] WHERE OrderID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", order.Id);
                using var r = getCmd.ExecuteReader();
                if (!r.Read()) return;
                var oldTotal = r.GetDecimal(0);
                r.Close();

                var status = UIHelper.SelectString("New Status", LookupDAL.GetOrderStatuses());
                var totalAmount = UIHelper.AskDecimal("Total Amount", 0);
                DateTime? completeDate = null;
                if (status == "Complete")
                    completeDate = UIHelper.AskDate("Complete Date");

                var updCmd = new SqlCommand(@"
                    UPDATE [ORDER] SET OrderStatus=@STATUS, TotalAmount=@TOTAL,
                    CompleteDate=@CDATE WHERE OrderID=@ID", conn);
                updCmd.Parameters.AddWithValue("@STATUS", status);
                updCmd.Parameters.AddWithValue("@TOTAL", totalAmount);
                updCmd.Parameters.AddWithValue("@CDATE", completeDate.HasValue ? completeDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                updCmd.Parameters.AddWithValue("@ID", order.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Order updated successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Order");
            try
            {
                var orders = LookupDAL.GetOrders();
                if (!orders.Any()) { UIHelper.Info("No orders found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select order to delete", orders.Select(o => o.Name).ToList());
                var order = orders.First(o => o.Name == sel);
                if (!UIHelper.Confirm($"Delete order #{order.Id}? This will remove all linked details and payments.")) return;

                using var conn = DB.GetConnection();
                using var tx = conn.BeginTransaction();
                try
                {
                    // Delete vehicles linked to order details of this order
                    var dv = new SqlCommand(@"
                        DELETE v FROM VEHICLE v
                        JOIN ORDER_DETAIL od ON v.OrderDetailID = od.OrderDetailID
                        WHERE od.OrderID=@ID", conn, tx);
                    dv.Parameters.AddWithValue("@ID", order.Id); dv.ExecuteNonQuery();

                    // Delete order_detail_model
                    var dodm = new SqlCommand(@"
                        DELETE odm FROM ORDER_DETAIL_MODEL odm
                        JOIN ORDER_DETAIL od ON odm.OrderDetailID = od.OrderDetailID
                        WHERE od.OrderID=@ID", conn, tx);
                    dodm.Parameters.AddWithValue("@ID", order.Id); dodm.ExecuteNonQuery();

                    // Delete order details
                    var dod = new SqlCommand("DELETE FROM ORDER_DETAIL WHERE OrderID=@ID", conn, tx);
                    dod.Parameters.AddWithValue("@ID", order.Id); dod.ExecuteNonQuery();

                    // Delete payments
                    var dp = new SqlCommand("DELETE FROM PAYMENT WHERE OrderID=@ID", conn, tx);
                    dp.Parameters.AddWithValue("@ID", order.Id); dp.ExecuteNonQuery();

                    // Delete order
                    var do2 = new SqlCommand("DELETE FROM [ORDER] WHERE OrderID=@ID", conn, tx);
                    do2.Parameters.AddWithValue("@ID", order.Id); do2.ExecuteNonQuery();

                    tx.Commit();
                    UIHelper.Success("Order deleted.");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
