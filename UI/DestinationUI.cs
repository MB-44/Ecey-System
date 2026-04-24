using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class DestinationUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Destination Management");
                var choice = UIHelper.SelectString("Select section", new[]
                {
                    "Destinations (Base)", "Ports", "Warehouses & Showrooms", "← Back"
                });
                switch (choice)
                {
                    case "Destinations (Base)": DestinationCRUD(); break;
                    case "Ports": PortCRUD(); break;
                    case "Warehouses & Showrooms": WarehouseCRUD(); break;
                    default: return;
                }
            }
        }

        // ─── DESTINATION ───────────────────────────────────────────────
        static void DestinationCRUD()
        {
            while (true)
            {
                UIHelper.Header("Destination Records");
                var choice = UIHelper.SelectString("Select action", new[]
                { "View All", "Add", "Edit", "Delete", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Destinations");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("SELECT DestinationID,EstDeliveryDate,ActualDeliveryDate FROM DESTINATION ORDER BY DestinationID DESC", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("ID","Est. Delivery","Actual Delivery");
                            while (r.Read())
                                t.AddRow(r.GetInt32(0).ToString(),
                                    r.GetDateTime(1).ToString("yyyy-MM-dd"),
                                    r.IsDBNull(2)?"-":r.GetDateTime(2).ToString("yyyy-MM-dd"));
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Add":
                        UIHelper.Header("Add Destination");
                        try
                        {
                            var estDate = UIHelper.AskDate("Estimated Delivery Date");
                            AnsiConsole.MarkupLine("[cyan]Actual Delivery Date (leave blank if not yet delivered):[/]");
                            var actualStr = Console.ReadLine();
                            DateTime? actual = string.IsNullOrWhiteSpace(actualStr) ? null : DateTime.Parse(actualStr);

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("INSERT INTO DESTINATION (EstDeliveryDate,ActualDeliveryDate) VALUES (@EST,@ACT); SELECT SCOPE_IDENTITY()", conn);
                            cmd.Parameters.AddWithValue("@EST", estDate.ToString("yyyy-MM-dd"));
                            cmd.Parameters.AddWithValue("@ACT", actual.HasValue ? actual.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                            var id = Convert.ToInt32(cmd.ExecuteScalar());
                            UIHelper.Success($"Destination created with ID = {id}");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Edit":
                        UIHelper.Header("Edit Destination");
                        try
                        {
                            var dests = LookupDAL.GetDestinations();
                            if (!dests.Any()) { UIHelper.Info("No destinations found."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select destination", dests.Select(d => d.Name).ToList());
                            var dest = dests.First(d => d.Name == sel);
                            var estDate = UIHelper.AskDate("Estimated Delivery Date");
                            AnsiConsole.MarkupLine("[cyan]Actual Delivery Date (blank = not yet):[/]");
                            var actualStr = Console.ReadLine();
                            DateTime? actual = string.IsNullOrWhiteSpace(actualStr) ? null : DateTime.Parse(actualStr);

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("UPDATE DESTINATION SET EstDeliveryDate=@EST,ActualDeliveryDate=@ACT WHERE DestinationID=@ID", conn);
                            cmd.Parameters.AddWithValue("@EST", estDate.ToString("yyyy-MM-dd"));
                            cmd.Parameters.AddWithValue("@ACT", actual.HasValue ? actual.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                            cmd.Parameters.AddWithValue("@ID", dest.Id);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Destination updated.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Delete":
                        UIHelper.Header("Delete Destination");
                        try
                        {
                            var dests = LookupDAL.GetDestinations();
                            if (!dests.Any()) { UIHelper.Info("No destinations."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select to delete", dests.Select(d => d.Name).ToList());
                            var dest = dests.First(d => d.Name == sel);
                            if (!UIHelper.Confirm($"Delete Destination #{dest.Id}?")) break;
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("DELETE FROM DESTINATION WHERE DestinationID=@ID", conn);
                            cmd.Parameters.AddWithValue("@ID", dest.Id); cmd.ExecuteNonQuery();
                            UIHelper.Success("Deleted.");
                        }
                        catch (SqlException ex) when (ex.Number == 547) { UIHelper.Error("Cannot delete — referenced by logistics, ports or warehouses."); }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }

        // ─── PORT ───────────────────────────────────────────────────────
        static void PortCRUD()
        {
            while (true)
            {
                UIHelper.Header("Port Management");
                var choice = UIHelper.SelectString("Select action", new[] { "View All", "Add", "Edit", "Delete", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Ports");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                SELECT p.PortID, c.CityName, c.Country, pt.PortTypeName,
                                       p.ContactNumber, p.ClearingAgent, p.DestinationID
                                FROM PORT p JOIN CITY c ON p.CityID=c.CityID
                                JOIN PORT_TYPE pt ON p.PortTypeID=pt.PortTypeID
                                ORDER BY p.PortID DESC", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("ID","City","Country","Type","Phone","Clearing Agent","DestID");
                            while (r.Read())
                                t.AddRow(r.GetInt32(0).ToString(),r.GetString(1),r.GetString(2),
                                    r.GetString(3),r.GetString(4),r.GetString(5),r.GetInt32(6).ToString());
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Add":
                        UIHelper.Header("Add Port");
                        try
                        {
                            var dests = LookupDAL.GetDestinations();
                            var cities = LookupDAL.GetCities();
                            var portTypes = LookupDAL.GetPortTypes();
                            if (!dests.Any()) { UIHelper.Error("Add a destination first."); UIHelper.PressAnyKey(); break; }

                            var destName = UIHelper.Select("Select Destination", dests.Select(d => d.Name).ToList());
                            var destId = dests.First(d => d.Name == destName).Id;
                            var cityName = UIHelper.Select("Select City", cities.Select(c => c.Name).ToList());
                            var cityId = cities.First(c => c.Name == cityName).Id;
                            var ptName = UIHelper.Select("Port Type", portTypes.Select(p => p.Name).ToList());
                            var ptId = portTypes.First(p => p.Name == ptName).Id;
                            var phone = UIHelper.Ask("Contact Number");
                            var agent = UIHelper.Ask("Clearing Agent");

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand("INSERT INTO PORT (DestinationID,CityID,PortTypeID,ContactNumber,ClearingAgent) VALUES (@D,@C,@PT,@PH,@AG)", conn);
                            cmd.Parameters.AddWithValue("@D", destId);
                            cmd.Parameters.AddWithValue("@C", cityId);
                            cmd.Parameters.AddWithValue("@PT", ptId);
                            cmd.Parameters.AddWithValue("@PH", phone);
                            cmd.Parameters.AddWithValue("@AG", agent);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Port added.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Edit":
                        UIHelper.Header("Edit Port");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var listCmd = new SqlCommand("SELECT PortID, 'Port #' + CAST(PortID AS VARCHAR) FROM PORT ORDER BY PortID", conn);
                            using var lr = listCmd.ExecuteReader();
                            var ports = new List<LookupItem>();
                            while (lr.Read()) ports.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                            lr.Close();
                            if (!ports.Any()) { UIHelper.Info("No ports."); UIHelper.PressAnyKey(); break; }

                            var sel = UIHelper.Select("Select port", ports.Select(p => p.Name).ToList());
                            var port = ports.First(p => p.Name == sel);
                            var phone = UIHelper.Ask("Contact Number");
                            var agent = UIHelper.Ask("Clearing Agent");
                            var portTypes = LookupDAL.GetPortTypes();
                            var ptName = UIHelper.Select("Port Type", portTypes.Select(p => p.Name).ToList());
                            var ptId = portTypes.First(p => p.Name == ptName).Id;

                            var updCmd = new SqlCommand("UPDATE PORT SET ContactNumber=@PH,ClearingAgent=@AG,PortTypeID=@PT WHERE PortID=@ID", conn);
                            updCmd.Parameters.AddWithValue("@PH", phone);
                            updCmd.Parameters.AddWithValue("@AG", agent);
                            updCmd.Parameters.AddWithValue("@PT", ptId);
                            updCmd.Parameters.AddWithValue("@ID", port.Id);
                            updCmd.ExecuteNonQuery();
                            UIHelper.Success("Port updated.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Delete":
                        UIHelper.Header("Delete Port");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var listCmd = new SqlCommand("SELECT PortID, 'Port #' + CAST(PortID AS VARCHAR) FROM PORT ORDER BY PortID", conn);
                            using var lr = listCmd.ExecuteReader();
                            var ports = new List<LookupItem>();
                            while (lr.Read()) ports.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                            lr.Close();
                            if (!ports.Any()) { UIHelper.Info("No ports."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select port to delete", ports.Select(p => p.Name).ToList());
                            var port = ports.First(p => p.Name == sel);
                            if (!UIHelper.Confirm($"Delete Port #{port.Id}?")) break;
                            var cmd = new SqlCommand("DELETE FROM PORT WHERE PortID=@ID", conn);
                            cmd.Parameters.AddWithValue("@ID", port.Id); cmd.ExecuteNonQuery();
                            UIHelper.Success("Port deleted.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }

        // ─── WAREHOUSE / SHOWROOM ────────────────────────────────────────
        static void WarehouseCRUD()
        {
            while (true)
            {
                UIHelper.Header("Warehouse / Showroom Management");
                var choice = UIHelper.SelectString("Select action", new[] { "View All", "Add", "Edit", "Delete", "← Back" });
                switch (choice)
                {
                    case "View All":
                        UIHelper.Header("All Warehouses & Showrooms");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                SELECT ws.WS_ID, ws.Name, ws.AddressLine1,
                                       c.CityName, c.Country, ws.ContactNumber,
                                       ws.ContactPerson, ws.DestinationID
                                FROM WAREHOUSE_SHOWROOM ws JOIN CITY c ON ws.CityID=c.CityID
                                ORDER BY ws.WS_ID DESC", conn);
                            using var r = cmd.ExecuteReader();
                            var t = UIHelper.MakeTable("ID","Name","Address","City","Country","Phone","Contact","DestID");
                            while (r.Read())
                                t.AddRow(r.GetInt32(0).ToString(),r.GetString(1),r.GetString(2),
                                    r.GetString(3),r.GetString(4),r.GetString(5),r.GetString(6),r.GetInt32(7).ToString());
                            AnsiConsole.Write(t);
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Add":
                        UIHelper.Header("Add Warehouse / Showroom");
                        try
                        {
                            var dests = LookupDAL.GetDestinations();
                            var cities = LookupDAL.GetCities();
                            if (!dests.Any()) { UIHelper.Error("Add a destination first."); UIHelper.PressAnyKey(); break; }

                            var destName = UIHelper.Select("Select Destination", dests.Select(d => d.Name).ToList());
                            var destId = dests.First(d => d.Name == destName).Id;
                            var name = UIHelper.Ask("Warehouse/Showroom Name");
                            var addr1 = UIHelper.Ask("Address Line 1");
                            var addr2 = UIHelper.AskOptional("Address Line 2");
                            var cityName = UIHelper.Select("Select City", cities.Select(c => c.Name).ToList());
                            var cityId = cities.First(c => c.Name == cityName).Id;
                            var phone = UIHelper.Ask("Contact Number");
                            var person = UIHelper.Ask("Contact Person");

                            using var conn = DB.GetConnection();
                            var cmd = new SqlCommand(@"
                                INSERT INTO WAREHOUSE_SHOWROOM
                                (DestinationID,Name,AddressLine1,AddressLine2,CityID,ContactNumber,ContactPerson)
                                VALUES (@D,@NAME,@A1,@A2,@C,@PH,@CP)", conn);
                            cmd.Parameters.AddWithValue("@D", destId);
                            cmd.Parameters.AddWithValue("@NAME", name);
                            cmd.Parameters.AddWithValue("@A1", addr1);
                            cmd.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                            cmd.Parameters.AddWithValue("@C", cityId);
                            cmd.Parameters.AddWithValue("@PH", phone);
                            cmd.Parameters.AddWithValue("@CP", person);
                            cmd.ExecuteNonQuery();
                            UIHelper.Success("Warehouse/Showroom added.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Edit":
                        UIHelper.Header("Edit Warehouse/Showroom");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var listCmd = new SqlCommand("SELECT WS_ID, Name FROM WAREHOUSE_SHOWROOM ORDER BY Name", conn);
                            using var lr = listCmd.ExecuteReader();
                            var ws = new List<LookupItem>();
                            while (lr.Read()) ws.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                            lr.Close();
                            if (!ws.Any()) { UIHelper.Info("None found."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select", ws.Select(w => w.Name).ToList());
                            var w2 = ws.First(w => w.Name == sel);

                            var name = UIHelper.Ask("Name", w2.Name);
                            var addr1 = UIHelper.Ask("Address Line 1");
                            var addr2 = UIHelper.AskOptional("Address Line 2");
                            var cities = LookupDAL.GetCities();
                            var cityName = UIHelper.Select("City", cities.Select(c => c.Name).ToList());
                            var cityId = cities.First(c => c.Name == cityName).Id;
                            var phone = UIHelper.Ask("Contact Number");
                            var person = UIHelper.Ask("Contact Person");

                            var updCmd = new SqlCommand(@"
                                UPDATE WAREHOUSE_SHOWROOM SET Name=@NAME,AddressLine1=@A1,
                                AddressLine2=@A2,CityID=@C,ContactNumber=@PH,ContactPerson=@CP
                                WHERE WS_ID=@ID", conn);
                            updCmd.Parameters.AddWithValue("@NAME", name);
                            updCmd.Parameters.AddWithValue("@A1", addr1);
                            updCmd.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                            updCmd.Parameters.AddWithValue("@C", cityId);
                            updCmd.Parameters.AddWithValue("@PH", phone);
                            updCmd.Parameters.AddWithValue("@CP", person);
                            updCmd.Parameters.AddWithValue("@ID", w2.Id);
                            updCmd.ExecuteNonQuery();
                            UIHelper.Success("Updated.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    case "Delete":
                        UIHelper.Header("Delete Warehouse/Showroom");
                        try
                        {
                            using var conn = DB.GetConnection();
                            var listCmd = new SqlCommand("SELECT WS_ID, Name FROM WAREHOUSE_SHOWROOM ORDER BY Name", conn);
                            using var lr = listCmd.ExecuteReader();
                            var ws = new List<LookupItem>();
                            while (lr.Read()) ws.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                            lr.Close();
                            if (!ws.Any()) { UIHelper.Info("None found."); UIHelper.PressAnyKey(); break; }
                            var sel = UIHelper.Select("Select to delete", ws.Select(w => w.Name).ToList());
                            var w2 = ws.First(w => w.Name == sel);
                            if (!UIHelper.Confirm($"Delete '{w2.Name}'?")) break;
                            var cmd = new SqlCommand("DELETE FROM WAREHOUSE_SHOWROOM WHERE WS_ID=@ID", conn);
                            cmd.Parameters.AddWithValue("@ID", w2.Id); cmd.ExecuteNonQuery();
                            UIHelper.Success("Deleted.");
                        }
                        catch (Exception ex) { UIHelper.ShowError(ex); }
                        UIHelper.PressAnyKey(); break;

                    default: return;
                }
            }
        }
    }
}
