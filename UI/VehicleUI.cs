using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class VehicleUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Manufactured Vehicle Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Vehicles", "Add Vehicle", "Edit Vehicle", "Delete Vehicle", "← Back"
                });
                switch (choice)
                {
                    case "View All Vehicles": ViewAll(); break;
                    case "Add Vehicle": Add(); break;
                    case "Edit Vehicle": Edit(); break;
                    case "Delete Vehicle": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Manufactured Vehicles");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT v.VehicleID, v.VIN, v.Colour, v.Weight,
                           v.ManufactureDate, v.QCStatus,
                           od.OrderDetailID, od.OrderID,
                           l.LogisticStatus
                    FROM VEHICLE v
                    JOIN ORDER_DETAIL od ON v.OrderDetailID = od.OrderDetailID
                    JOIN LOGISTIC l ON v.LogisticID = l.LogisticID
                    ORDER BY v.VehicleID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","VIN","Colour","Weight(kg)","MfgDate","QCStatus","DetailID","OrderID","LogisticStatus");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetDecimal(3).ToString(), r.GetDateTime(4).ToString("yyyy-MM-dd"),
                        r.GetString(5), r.GetInt32(6).ToString(), r.GetInt32(7).ToString(),
                        r.GetString(8));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Manufactured Vehicle");
            try
            {
                var details = LookupDAL.GetOrderDetails();
                var logistics = LookupDAL.GetLogistics();
                if (!details.Any()) { UIHelper.Error("Please create order details first."); UIHelper.PressAnyKey(); return; }
                if (!logistics.Any()) { UIHelper.Error("Please create a logistic record first."); UIHelper.PressAnyKey(); return; }

                var detName = UIHelper.Select("Select Order Detail", details.Select(d => d.Name).ToList());
                var detId = details.First(d => d.Name == detName).Id;
                var logName = UIHelper.Select("Select Logistic", logistics.Select(l => l.Name).ToList());
                var logId = logistics.First(l => l.Name == logName).Id;
                var vin = UIHelper.Ask("VIN (17 characters)");
                while (vin.Length != 17)
                {
                    UIHelper.Error("VIN must be exactly 17 characters.");
                    vin = UIHelper.Ask("VIN (17 characters)");
                }
                var chassis = UIHelper.Ask("Chassis Serial Number");
                var motor = UIHelper.Ask("Motor Serial Number");
                var colour = UIHelper.Ask("Colour");
                var weight = UIHelper.AskDecimal("Weight (kg)", 0.1m);
                var mfgDate = UIHelper.AskDate("Manufacture Date");
                var qcStatus = UIHelper.SelectString("QC Status", LookupDAL.GetQCStatuses());

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    INSERT INTO VEHICLE
                    (OrderDetailID,LogisticID,VIN,ChassisSerial,MotorSerial,Colour,Weight,ManufactureDate,QCStatus)
                    VALUES (@DID,@LID,@VIN,@CHASSIS,@MOTOR,@COL,@WGT,@DATE,@QC)", conn);
                cmd.Parameters.AddWithValue("@DID", detId);
                cmd.Parameters.AddWithValue("@LID", logId);
                cmd.Parameters.AddWithValue("@VIN", vin);
                cmd.Parameters.AddWithValue("@CHASSIS", chassis);
                cmd.Parameters.AddWithValue("@MOTOR", motor);
                cmd.Parameters.AddWithValue("@COL", colour);
                cmd.Parameters.AddWithValue("@WGT", weight);
                cmd.Parameters.AddWithValue("@DATE", mfgDate.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@QC", qcStatus);
                cmd.ExecuteNonQuery();
                UIHelper.Success("Vehicle added successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Vehicle");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT VehicleID, VIN + ' - ' + Colour FROM VEHICLE ORDER BY VehicleID DESC", conn);
                using var lr = listCmd.ExecuteReader();
                var vehicles = new List<LookupItem>();
                while (lr.Read()) vehicles.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!vehicles.Any()) { UIHelper.Info("No vehicles found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select vehicle", vehicles.Select(v => v.Name).ToList());
                var veh = vehicles.First(v => v.Name == sel);

                var getCmd = new SqlCommand("SELECT Colour,Weight,QCStatus FROM VEHICLE WHERE VehicleID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", veh.Id);
                using var r = getCmd.ExecuteReader();
                if (!r.Read()) return;
                var oldColour = r.GetString(0);
                r.Close();

                var logistics = LookupDAL.GetLogistics();
                var logName = UIHelper.Select("Select Logistic", logistics.Select(l => l.Name).ToList());
                var logId = logistics.First(l => l.Name == logName).Id;
                var colour = UIHelper.Ask("Colour", oldColour);
                var weight = UIHelper.AskDecimal("Weight (kg)", 0.1m);
                var qcStatus = UIHelper.SelectString("QC Status", LookupDAL.GetQCStatuses());

                var updCmd = new SqlCommand("UPDATE VEHICLE SET Colour=@COL,Weight=@WGT,QCStatus=@QC,LogisticID=@LID WHERE VehicleID=@ID", conn);
                updCmd.Parameters.AddWithValue("@COL", colour);
                updCmd.Parameters.AddWithValue("@WGT", weight);
                updCmd.Parameters.AddWithValue("@QC", qcStatus);
                updCmd.Parameters.AddWithValue("@LID", logId);
                updCmd.Parameters.AddWithValue("@ID", veh.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Vehicle updated.");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Vehicle");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT VehicleID, VIN + ' - ' + Colour FROM VEHICLE ORDER BY VehicleID DESC", conn);
                using var lr = listCmd.ExecuteReader();
                var vehicles = new List<LookupItem>();
                while (lr.Read()) vehicles.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!vehicles.Any()) { UIHelper.Info("No vehicles found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select vehicle to delete", vehicles.Select(v => v.Name).ToList());
                var veh = vehicles.First(v => v.Name == sel);
                if (!UIHelper.Confirm($"Delete vehicle #{veh.Id}?")) return;

                var cmd = new SqlCommand("DELETE FROM VEHICLE WHERE VehicleID=@ID", conn);
                cmd.Parameters.AddWithValue("@ID", veh.Id);
                cmd.ExecuteNonQuery();
                UIHelper.Success("Vehicle deleted.");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
