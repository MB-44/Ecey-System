using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class OrderDetailUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Order Detail Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Order Details", "Add Order Detail", "Edit Order Detail",
                    "Delete Order Detail", "← Back"
                });
                switch (choice)
                {
                    case "View All Order Details": ViewAll(); break;
                    case "Add Order Detail": Add(); break;
                    case "Edit Order Detail": Edit(); break;
                    case "Delete Order Detail": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Order Details");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT od.OrderDetailID, od.OrderID, od.Quantity,
                           STRING_AGG(vm.ModelName, ', ') AS Models
                    FROM ORDER_DETAIL od
                    LEFT JOIN ORDER_DETAIL_MODEL odm ON od.OrderDetailID = odm.OrderDetailID
                    LEFT JOIN VEHICLE_MODEL vm ON odm.ModelID = vm.ModelID
                    GROUP BY od.OrderDetailID, od.OrderID, od.Quantity
                    ORDER BY od.OrderID DESC, od.OrderDetailID", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("DetailID","OrderID","Quantity","Vehicle Models");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetInt32(1).ToString(),
                        r.GetInt32(2).ToString(), r.IsDBNull(3) ? "-" : r.GetString(3));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Order Detail");
            try
            {
                var orders = LookupDAL.GetOrders();
                if (!orders.Any()) { UIHelper.Error("Please create an order first."); UIHelper.PressAnyKey(); return; }
                var models = LookupDAL.GetVehicleModels();
                if (!models.Any()) { UIHelper.Error("Please add vehicle models first."); UIHelper.PressAnyKey(); return; }

                var ordName = UIHelper.Select("Select Order", orders.Select(o => o.Name).ToList());
                var ordId = orders.First(o => o.Name == ordName).Id;
                var qty = UIHelper.AskInt("Quantity", 1, 9999);

                // Select multiple models for this detail
                AnsiConsole.MarkupLine("[cyan]Select vehicle model(s) for this order detail:[/]");
                var modelName = UIHelper.Select("Select Vehicle Model", models.Select(m => m.Name).ToList());
                var modelId = models.First(m => m.Name == modelName).Id;

                using var conn = DB.GetConnection();
                using var tx = conn.BeginTransaction();
                try
                {
                    var cmd1 = new SqlCommand("INSERT INTO ORDER_DETAIL (OrderID,Quantity) VALUES (@OID,@QTY); SELECT SCOPE_IDENTITY()", conn, tx);
                    cmd1.Parameters.AddWithValue("@OID", ordId);
                    cmd1.Parameters.AddWithValue("@QTY", qty);
                    var detailId = Convert.ToInt32(cmd1.ExecuteScalar());

                    var cmd2 = new SqlCommand("INSERT INTO ORDER_DETAIL_MODEL (OrderDetailID,ModelID) VALUES (@DID,@MID)", conn, tx);
                    cmd2.Parameters.AddWithValue("@DID", detailId);
                    cmd2.Parameters.AddWithValue("@MID", modelId);
                    cmd2.ExecuteNonQuery();

                    tx.Commit();
                    UIHelper.Success($"Order detail added with ID = {detailId}");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Order Detail");
            try
            {
                var details = LookupDAL.GetOrderDetails();
                if (!details.Any()) { UIHelper.Info("No order details found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select detail to edit", details.Select(d => d.Name).ToList());
                var detail = details.First(d => d.Name == sel);

                using var conn = DB.GetConnection();
                var getCmd = new SqlCommand("SELECT Quantity FROM ORDER_DETAIL WHERE OrderDetailID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", detail.Id);
                var oldQty = (int)(getCmd.ExecuteScalar() ?? 1);

                var qty = UIHelper.AskInt("Quantity", 1, 9999);

                var updCmd = new SqlCommand("UPDATE ORDER_DETAIL SET Quantity=@QTY WHERE OrderDetailID=@ID", conn);
                updCmd.Parameters.AddWithValue("@QTY", qty);
                updCmd.Parameters.AddWithValue("@ID", detail.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Order detail updated.");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Order Detail");
            try
            {
                var details = LookupDAL.GetOrderDetails();
                if (!details.Any()) { UIHelper.Info("No order details found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select detail to delete", details.Select(d => d.Name).ToList());
                var detail = details.First(d => d.Name == sel);
                if (!UIHelper.Confirm($"Delete detail #{detail.Id}?")) return;

                using var conn = DB.GetConnection();
                using var tx = conn.BeginTransaction();
                try
                {
                    var dv = new SqlCommand("DELETE FROM VEHICLE WHERE OrderDetailID=@ID", conn, tx);
                    dv.Parameters.AddWithValue("@ID", detail.Id); dv.ExecuteNonQuery();
                    var dodm = new SqlCommand("DELETE FROM ORDER_DETAIL_MODEL WHERE OrderDetailID=@ID", conn, tx);
                    dodm.Parameters.AddWithValue("@ID", detail.Id); dodm.ExecuteNonQuery();
                    var dod = new SqlCommand("DELETE FROM ORDER_DETAIL WHERE OrderDetailID=@ID", conn, tx);
                    dod.Parameters.AddWithValue("@ID", detail.Id); dod.ExecuteNonQuery();
                    tx.Commit();
                    UIHelper.Success("Order detail deleted.");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
