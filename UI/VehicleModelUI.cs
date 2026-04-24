using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class VehicleModelUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Vehicle Model Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Models", "Add Model", "Edit Model", "Delete Model", "← Back"
                });
                switch (choice)
                {
                    case "View All Models": ViewAll(); break;
                    case "Add Model": Add(); break;
                    case "Edit Model": Edit(); break;
                    case "Delete Model": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Vehicle Models");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT vm.ModelID, vm.ModelName, vm.BodyType, bt.BatteryTypeName,
                           vm.BatteryCapacity, vm.MotorPower, vm.ChargingTime, vm.TopSpeed,
                           dt.DriveTypeName, vm.SeatingCapacity, vm.Price
                    FROM VEHICLE_MODEL vm
                    JOIN BATTERY_TYPE bt ON vm.BatteryTypeID = bt.BatteryTypeID
                    JOIN DRIVE_TYPE dt ON vm.DriveTypeID = dt.DriveTypeID
                    ORDER BY vm.ModelName", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Model","Body","Battery","Cap(kWh)","Power(kW)","Charge(h)","TopSpd","Drive","Seats","Price");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetString(3), r.GetDecimal(4).ToString(), r.GetDecimal(5).ToString(),
                        r.GetDecimal(6).ToString(), r.GetDecimal(7).ToString(),
                        r.GetString(8), r.GetInt32(9).ToString(), r.GetDecimal(10).ToString("N2"));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Vehicle Model");
            try
            {
                var batteries = LookupDAL.GetBatteryTypes();
                var drives = LookupDAL.GetDriveTypes();

                var name = UIHelper.Ask("Model Name");
                var bodyType = UIHelper.SelectString("Body Type", LookupDAL.GetBodyTypes());
                var batName = UIHelper.Select("Battery Type", batteries.Select(b => b.Name).ToList());
                var batId = batteries.First(b => b.Name == batName).Id;
                var batCap = UIHelper.AskDecimal("Battery Capacity (kWh)", 0.1m);
                var motorPow = UIHelper.AskDecimal("Motor Power (kW)", 0.1m);
                var chargeTime = UIHelper.AskDecimal("Charging Time (hours)", 0.1m);
                var topSpeed = UIHelper.AskDecimal("Top Speed (km/h)", 1);
                var drvName = UIHelper.Select("Drive Type", drives.Select(d => d.Name).ToList());
                var drvId = drives.First(d => d.Name == drvName).Id;
                var seats = UIHelper.AskInt("Seating Capacity", 1, 20);
                var price = UIHelper.AskDecimal("Price", 0.01m);

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    INSERT INTO VEHICLE_MODEL
                    (ModelName,BodyType,BatteryTypeID,BatteryCapacity,MotorPower,
                     ChargingTime,TopSpeed,DriveTypeID,SeatingCapacity,Price)
                    VALUES (@NAME,@BODY,@BAT,@CAP,@POW,@CHR,@SPD,@DRV,@SEATS,@PRICE)", conn);
                cmd.Parameters.AddWithValue("@NAME", name);
                cmd.Parameters.AddWithValue("@BODY", bodyType);
                cmd.Parameters.AddWithValue("@BAT", batId);
                cmd.Parameters.AddWithValue("@CAP", batCap);
                cmd.Parameters.AddWithValue("@POW", motorPow);
                cmd.Parameters.AddWithValue("@CHR", chargeTime);
                cmd.Parameters.AddWithValue("@SPD", topSpeed);
                cmd.Parameters.AddWithValue("@DRV", drvId);
                cmd.Parameters.AddWithValue("@SEATS", seats);
                cmd.Parameters.AddWithValue("@PRICE", price);
                cmd.ExecuteNonQuery();
                UIHelper.Success("Vehicle model added successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Vehicle Model");
            try
            {
                var models = LookupDAL.GetVehicleModels();
                if (!models.Any()) { UIHelper.Info("No models found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select model", models.Select(m => m.Name).ToList());
                var model = models.First(m => m.Name == sel);

                using var conn = DB.GetConnection();
                var getCmd = new SqlCommand(@"
                    SELECT ModelName,BodyType,BatteryTypeID,BatteryCapacity,MotorPower,
                           ChargingTime,TopSpeed,DriveTypeID,SeatingCapacity,Price
                    FROM VEHICLE_MODEL WHERE ModelID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", model.Id);
                using var r = getCmd.ExecuteReader();
                if (!r.Read()) return;
                var old = new { Name=r.GetString(0), Body=r.GetString(1), BatId=r.GetInt32(2), Cap=r.GetDecimal(3), Pow=r.GetDecimal(4), Chr=r.GetDecimal(5), Spd=r.GetDecimal(6), DrvId=r.GetInt32(7), Seats=r.GetInt32(8), Price=r.GetDecimal(9) };
                r.Close();

                var batteries = LookupDAL.GetBatteryTypes();
                var drives = LookupDAL.GetDriveTypes();

                var name = UIHelper.Ask("Model Name", old.Name);
                var bodyType = UIHelper.SelectString("Body Type", LookupDAL.GetBodyTypes());
                var batName = UIHelper.Select("Battery Type", batteries.Select(b => b.Name).ToList());
                var batId = batteries.First(b => b.Name == batName).Id;
                var batCap = UIHelper.AskDecimal("Battery Capacity (kWh)", 0.1m);
                var motorPow = UIHelper.AskDecimal("Motor Power (kW)", 0.1m);
                var chargeTime = UIHelper.AskDecimal("Charging Time (hours)", 0.1m);
                var topSpeed = UIHelper.AskDecimal("Top Speed (km/h)", 1);
                var drvName = UIHelper.Select("Drive Type", drives.Select(d => d.Name).ToList());
                var drvId = drives.First(d => d.Name == drvName).Id;
                var seats = UIHelper.AskInt("Seating Capacity", 1, 20);
                var price = UIHelper.AskDecimal("Price", 0.01m);

                var updCmd = new SqlCommand(@"
                    UPDATE VEHICLE_MODEL SET ModelName=@NAME,BodyType=@BODY,BatteryTypeID=@BAT,
                    BatteryCapacity=@CAP,MotorPower=@POW,ChargingTime=@CHR,TopSpeed=@SPD,
                    DriveTypeID=@DRV,SeatingCapacity=@SEATS,Price=@PRICE WHERE ModelID=@ID", conn);
                updCmd.Parameters.AddWithValue("@NAME", name); updCmd.Parameters.AddWithValue("@BODY", bodyType);
                updCmd.Parameters.AddWithValue("@BAT", batId); updCmd.Parameters.AddWithValue("@CAP", batCap);
                updCmd.Parameters.AddWithValue("@POW", motorPow); updCmd.Parameters.AddWithValue("@CHR", chargeTime);
                updCmd.Parameters.AddWithValue("@SPD", topSpeed); updCmd.Parameters.AddWithValue("@DRV", drvId);
                updCmd.Parameters.AddWithValue("@SEATS", seats); updCmd.Parameters.AddWithValue("@PRICE", price);
                updCmd.Parameters.AddWithValue("@ID", model.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Model updated successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Vehicle Model");
            try
            {
                var models = LookupDAL.GetVehicleModels();
                if (!models.Any()) { UIHelper.Info("No models found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select model to delete", models.Select(m => m.Name).ToList());
                var model = models.First(m => m.Name == sel);
                if (!UIHelper.Confirm($"Delete '{model.Name}'?")) return;

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand("DELETE FROM VEHICLE_MODEL WHERE ModelID=@ID", conn);
                cmd.Parameters.AddWithValue("@ID", model.Id);
                cmd.ExecuteNonQuery();
                UIHelper.Success("Model deleted.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            { UIHelper.Error("Cannot delete — model is referenced in order details."); }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
