using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class LogisticUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Logistics Management");
                var choice = UIHelper.SelectString("Select section", new[]
                {
                    "Logistics Records", "Carrier Vehicles (Ships/Trucks/Trains)",
                    "Logistic Vehicle Usage", "← Back"
                });
                switch (choice)
                {
                    case "Logistics Records": LogisticCRUD(); break;
                    case "Carrier Vehicles (Ships/Trucks/Trains)": CarrierVehicleCRUD(); break;
                    case "Logistic Vehicle Usage": UsageCRUD(); break;
                    default: return;
                }
            }
        }

        // ─── LOGISTIC ─────────────────────────────────────────────────────
        static void LogisticCRUD()
        {
            while (true)
            {
                UIHelper.Header("Logistic Records");
                var choice = UIHelper.SelectString("Select action", new[] { "View All", "Add", "Edit", "Delete", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Logistics");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                SELECT l.LogisticID, lm.MethodName, l.DispatchedDate,
                                       l.LogisticStatus, l.DestinationID
                                FROM LOGISTIC l
                                JOIN LOGISTIC_METHOD lm ON l.LogisticMethodID=lm.LogisticMethodID
                                ORDER BY l.LogisticID DESC", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("ID","Method","Dispatched","Status","DestID");
                            while (r.Read())
                                t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                                    r.GetDateTime(2).ToString("yyyy-MM-dd"),
                                    r.GetString(3), r.GetInt32(4).ToString());
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Add":
                        UIHelper.Header("Add Logistic");
                        try
                        {
                            var dests = LookupDAL.GetDestinations();
                            var methods = LookupDAL.GetLogisticMethods();
                            if (!dests.Any()) { UIHelper.Error("Add a destination first."); UIHelper.PressAnyKey(); break; }

                            var destName = UIHelper.Select("Select Destination", dests.Select(d => d.Name).ToList());
                            var destId = dests.First(d => d.Name == destName).Id;
                            var methodName = UIHelper.Select("Logistic Method", methods.Select(m => m.Name).ToList());
                            var methodId = methods.First(m => m.Name == methodName).Id;
                            var dispatchDate = UIHelper.AskDate("Dispatched Date");
                            var status = UIHelper.SelectString("Status", LookupDAL.GetLogisticStatuses());

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                INSERT INTO LOGISTIC (DestinationID,LogisticMethodID,DispatchedDate,LogisticStatus)
                                VALUES (@D,@M,@DATE,@STATUS); SELECT SCOPE_IDENTITY()", conn);
                            cmd.Parameters.AddWithValue("@D", destId);
                            cmd.Parameters.AddWithValue("@M", methodId);
                            cmd.Parameters.AddWithValue("@DATE", dispatchDate.ToString("yyyy-MM-dd"));
                            cmd.Parameters.AddWithValue("@STATUS", status);
                            var id = Convert.ToInt32(cmd.ExecuteScalar());
                            UIHelper.Success($"Logistic created with ID = {id}");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Edit":
                        UIHelper.Header("Edit Logistic");
                        try
                        {
                            var logistics = LookupDAL.GetLogistics();
                            if (!logistics.Any()) { UIHelper.Info("No logistics."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select logistic", logistics.Select(l => l.Name).ToList());
                            var log = logistics.First(l => l.Name == sel);
                            var status = UIHelper.SelectString("New Status", LookupDAL.GetLogisticStatuses());
                            var dispatchDate = UIHelper.AskDate("Dispatched Date");

                            using var conn = DB.GetConnection();
                            var updCmd = new SqlCommand("UPDATE LOGISTIC SET LogisticStatus=@STATUS,DispatchedDate=@DATE WHERE LogisticID=@ID", conn);
                            updCmd.Parameters.AddWithValue("@STATUS", status);
                            updCmd.Parameters.AddWithValue("@DATE", dispatchDate.ToString("yyyy-MM-dd"));
                            updCmd.Parameters.AddWithValue("@ID", log.Id);
                            updCmd.ExecuteNonQuery();
                            UIHelper.Success("Logistic updated.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Delete":
                        UIHelper.Header("Delete Logistic");
                        try
                        {
                            var logistics = LookupDAL.GetLogistics();
                            if (!logistics.Any()) { UIHelper.Info("No logistics."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select to delete", logistics.Select(l => l.Name).ToList());
                            var log = logistics.First(l => l.Name == sel);
                            if (!UIHelper.Confirm($"Delete Logistic #{log.Id}?")) break;

                            using var conn = DB.GetConnection();
                            using var tx = conn.BeginTransaction();
                            try
                            {
                                var d1 = new SqlCommand("DELETE FROM LOGISTIC_VEHICLE_USAGE WHERE LogisticID=@ID", conn, tx);
                                d1.Parameters.AddWithValue("@ID", log.Id); d1.ExecuteNonQuery();
                                var d2 = new SqlCommand("UPDATE VEHICLE SET LogisticID=NULL WHERE LogisticID=@ID", conn, tx);
                                d2.Parameters.AddWithValue("@ID", log.Id);
                                // Can't set NULL if FK is NOT NULL — just warn
                                var d3 = new SqlCommand("DELETE FROM LOGISTIC WHERE LogisticID=@ID", conn, tx);
                                d3.Parameters.AddWithValue("@ID", log.Id); d3.ExecuteNonQuery();
                                tx.Commit();
                                UIHelper.Success("Logistic deleted.");
                            }
                            catch { tx.Rollback(); throw; }
                        }
                        catch (SqlException ex) when (ex.Number == 547)
                        { UIHelper.Error("Cannot delete — vehicles are assigned to this logistic."); }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }

        // ─── CARRIER VEHICLE ─────────────────────────────────────────────
        static void CarrierVehicleCRUD()
        {
            while (true)
            {
                UIHelper.Header("Carrier Vehicle Management");
                var choice = UIHelper.SelectString("Select action", new[] { "View All", "Add", "Edit", "Delete", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Carrier Vehicles");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                SELECT lv.RegNumber, vt.VehicleTypeName, lv.Brand, lv.Model,
                                       ps.PowerSourceName, lv.ManufacturedYear, lv.RegisteredCompany
                                FROM LOGISTIC_VEHICLE lv
                                JOIN VEHICLE_TYPE vt ON lv.VehicleTypeID=vt.VehicleTypeID
                                JOIN POWER_SOURCE ps ON lv.PowerSourceID=ps.PowerSourceID
                                ORDER BY lv.RegNumber", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("RegNumber","Type","Brand","Model","PowerSource","Year","Company");
                            while (r.Read())
                                t.AddRow(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3),
                                    r.GetString(4),r.GetInt32(5).ToString(),r.GetString(6));
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Add":
                        UIHelper.Header("Add Carrier Vehicle");
                        try
                        {
                            var vTypes = LookupDAL.GetVehicleTypes();
                            var regNum = UIHelper.Ask("Registration Number");
                            var vtName = UIHelper.Select("Vehicle Type", vTypes.Select(v => v.Name).ToList());
                            var vtId = vTypes.First(v => v.Name == vtName).Id;
                            var pSources = LookupDAL.GetPowerSources(vtId);
                            if (!pSources.Any()) { UIHelper.Error("No power sources for this vehicle type."); UIHelper.PressAnyKey(); break; }
                            var psName = UIHelper.Select("Power Source", pSources.Select(p => p.Name).ToList());
                            var psId = pSources.First(p => p.Name == psName).Id;
                            var brand = UIHelper.Ask("Brand");
                            var model = UIHelper.Ask("Model");
                            var year = UIHelper.AskInt("Manufactured Year", 1900, 2100);
                            var company = UIHelper.Ask("Registered Company");

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                INSERT INTO LOGISTIC_VEHICLE
                                (RegNumber,VehicleTypeID,Brand,Model,PowerSourceID,ManufacturedYear,RegisteredCompany)
                                VALUES (@REG,@VT,@BRAND,@MODEL,@PS,@YEAR,@CO)", conn);
                            cmd.Parameters.AddWithValue("@REG", regNum);
                            cmd.Parameters.AddWithValue("@VT", vtId);
                            cmd.Parameters.AddWithValue("@BRAND", brand);
                            cmd.Parameters.AddWithValue("@MODEL", model);
                            cmd.Parameters.AddWithValue("@PS", psId);
                            cmd.Parameters.AddWithValue("@YEAR", year);
                            cmd.Parameters.AddWithValue("@CO", company);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Carrier vehicle added.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Edit":
                        UIHelper.Header("Edit Carrier Vehicle");
                        try
                        {
                            var lvs = LookupDAL.GetLogisticVehicles();
                            if (!lvs.Any()) { UIHelper.Info("None found."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select vehicle", lvs.Select(l => l.Name).ToList());
                            var lv = lvs.First(l => l.Name == sel);

                            using var conn = DB.GetConnection();
                            var getCmd = new SqlCommand("SELECT VehicleTypeID FROM LOGISTIC_VEHICLE WHERE RegNumber=@REG", conn);
                            getCmd.Parameters.AddWithValue("@REG", lv.Id);
                            var vtId = (int)(getCmd.ExecuteScalar() ?? 1);

                            var pSources = LookupDAL.GetPowerSources(vtId);
                            var brand = UIHelper.Ask("Brand");
                            var model = UIHelper.Ask("Model");
                            var psName = UIHelper.Select("Power Source", pSources.Select(p => p.Name).ToList());
                            var psId = pSources.First(p => p.Name == psName).Id;
                            var year = UIHelper.AskInt("Manufactured Year", 1900, 2100);
                            var company = UIHelper.Ask("Registered Company");

                            var updCmd = new SqlCommand(@"
                                UPDATE LOGISTIC_VEHICLE SET Brand=@BRAND,Model=@MODEL,
                                PowerSourceID=@PS,ManufacturedYear=@YEAR,RegisteredCompany=@CO
                                WHERE RegNumber=@REG", conn);
                            updCmd.Parameters.AddWithValue("@BRAND", brand);
                            updCmd.Parameters.AddWithValue("@MODEL", model);
                            updCmd.Parameters.AddWithValue("@PS", psId);
                            updCmd.Parameters.AddWithValue("@YEAR", year);
                            updCmd.Parameters.AddWithValue("@CO", company);
                            updCmd.Parameters.AddWithValue("@REG", lv.Id);
                            updCmd.ExecuteNonQuery();
                            UIHelper.Success("Carrier vehicle updated.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Delete":
                        UIHelper.Header("Delete Carrier Vehicle");
                        try
                        {
                            var lvs = LookupDAL.GetLogisticVehicles();
                            if (!lvs.Any()) { UIHelper.Info("None found."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select to delete", lvs.Select(l => l.Name).ToList());
                            var lv = lvs.First(l => l.Name == sel);
                            if (!UIHelper.Confirm($"Delete '{lv.Id}'?")) break;

                            using var conn = DB.GetConnection();
                            using var tx = conn.BeginTransaction();
                            var d1 = new SqlCommand("DELETE FROM LOGISTIC_VEHICLE_USAGE WHERE RegNumber=@REG", conn, tx);
                            d1.Parameters.AddWithValue("@REG", lv.Id); d1.ExecuteNonQuery();
                            var d2 = new SqlCommand("DELETE FROM LOGISTIC_VEHICLE WHERE RegNumber=@REG", conn, tx);
                            d2.Parameters.AddWithValue("@REG", lv.Id); d2.ExecuteNonQuery();
                            tx.Commit();
                            UIHelper.Success("Deleted.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }

        // ─── USAGE ─────────────────────────────────────────────────────
        static void UsageCRUD()
        {
            while (true)
            {
                UIHelper.Header("Logistic Vehicle Usage");
                var choice = UIHelper.SelectString("Select action", new[] { "View All", "Assign Vehicle to Logistic", "Remove Assignment", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Logistic Vehicle Assignments");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                SELECT lvu.LogisticID, lm.MethodName, lvu.RegNumber,
                                       lv.Brand + ' ' + lv.Model AS Vehicle
                                FROM LOGISTIC_VEHICLE_USAGE lvu
                                JOIN LOGISTIC l ON lvu.LogisticID=l.LogisticID
                                JOIN LOGISTIC_METHOD lm ON l.LogisticMethodID=lm.LogisticMethodID
                                JOIN LOGISTIC_VEHICLE lv ON lvu.RegNumber=lv.RegNumber
                                ORDER BY lvu.LogisticID", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("LogisticID","Method","RegNumber","Vehicle");
                            while (r.Read())
                                t.AddRow(r.GetInt32(0).ToString(),r.GetString(1),r.GetString(2),r.GetString(3));
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Assign Vehicle to Logistic":
                        UIHelper.Header("Assign Carrier Vehicle to Logistic");
                        try
                        {
                            var logistics = LookupDAL.GetLogistics();
                            var lvs = LookupDAL.GetLogisticVehicles();
                            if (!logistics.Any() || !lvs.Any()) { UIHelper.Error("Need logistics and carrier vehicles first."); UIHelper.PressAnyKey(); break; }
                            var logName = UIHelper.Select("Select Logistic", logistics.Select(l => l.Name).ToList());
                            var logId = logistics.First(l => l.Name == logName).Id;
                            var lvName = UIHelper.Select("Select Carrier Vehicle", lvs.Select(l => l.Name).ToList());
                            var regNum = lvs.First(l => l.Name == lvName).Id;

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("INSERT INTO LOGISTIC_VEHICLE_USAGE (LogisticID,RegNumber) VALUES (@LID,@REG)", conn);
                            cmd.Parameters.AddWithValue("@LID", logId);
                            cmd.Parameters.AddWithValue("@REG", regNum);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Assignment added.");
                        }
                        catch (SqlException ex) when (ex.Number == 2627)
                        { UIHelper.Error("This vehicle is already assigned to this logistic."); }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Remove Assignment":
                        UIHelper.Header("Remove Vehicle Assignment");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var listCmd = new SqlCommand(@"
                                SELECT CAST(lvu.LogisticID AS VARCHAR) + '|' + lvu.RegNumber,
                                    'Logistic #' + CAST(lvu.LogisticID AS VARCHAR) + ' - ' + lvu.RegNumber
                                FROM LOGISTIC_VEHICLE_USAGE lvu ORDER BY lvu.LogisticID", conn);
                            using var lr = listCmd.ExecuteReader();
                            var usages = new List<(string Key, string Label)>();
                            while (lr.Read()) usages.Add((lr.GetString(0), lr.GetString(1)));
                            lr.Close();
                            if (!usages.Any()) { UIHelper.Info("No assignments."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.SelectString("Select assignment to remove", usages.Select(u => u.Label).ToList());
                            var key = usages.First(u => u.Label == sel).Key;
                            var parts = key.Split('|');
                            if (!UIHelper.Confirm($"Remove assignment?")) break;
                            var cmd = new SqlCommand("DELETE FROM LOGISTIC_VEHICLE_USAGE WHERE LogisticID=@LID AND RegNumber=@REG", conn);
                            cmd.Parameters.AddWithValue("@LID", int.Parse(parts[0]));
                            cmd.Parameters.AddWithValue("@REG", parts[1]);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Assignment removed.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }
    }
}
