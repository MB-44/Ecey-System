using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class PrivateBuyerUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Private Buyer Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Buyers", "Add Buyer", "Edit Buyer", "Delete Buyer", "← Back"
                });
                switch (choice)
                {
                    case "View All Buyers": ViewAll(); break;
                    case "Add Buyer": Add(); break;
                    case "Edit Buyer": Edit(); break;
                    case "Delete Buyer": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Private Buyers");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT pb.CustomerID, pb.FullName, pb.NIC_Number, pb.Email,
                           pb.ContactNumber, pb.Currency, pb.AddressLine1,
                           c.CityName, c.Country
                    FROM PRIVATE_BUYER pb
                    JOIN CITY c ON pb.CityID = c.CityID
                    ORDER BY pb.FullName", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Full Name","NIC","Email","Phone","Currency","Address","City","Country");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetString(3), r.GetString(4), r.GetString(5),
                        r.GetString(6), r.GetString(7), r.GetString(8));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Private Buyer");
            try
            {
                var cities = LookupDAL.GetCities();
                if (!cities.Any()) { UIHelper.Error("Please add a city first."); UIHelper.PressAnyKey(); return; }

                var fullName = UIHelper.Ask("Full Name");
                var nic = UIHelper.Ask("NIC Number");
                var email = UIHelper.Ask("Email");
                var phone = UIHelper.Ask("Contact Number");
                var currency = UIHelper.SelectString("Currency", LookupDAL.GetCurrencies());
                var addr1 = UIHelper.Ask("Address Line 1");
                var addr2 = UIHelper.AskOptional("Address Line 2");
                var cityName = UIHelper.Select("City", cities.Select(c => c.Name).ToList());
                var cityId = cities.First(c => c.Name == cityName).Id;

                using var conn = DB.GetConnection();
                using var tx = conn.BeginTransaction();
                try
                {
                    var cmd1 = new SqlCommand("INSERT INTO CUSTOMER DEFAULT VALUES; SELECT SCOPE_IDENTITY()", conn, tx);
                    var custId = Convert.ToInt32(cmd1.ExecuteScalar());

                    var cmd2 = new SqlCommand(@"
                        INSERT INTO PRIVATE_BUYER
                        (CustomerID,FullName,NIC_Number,Email,ContactNumber,Currency,AddressLine1,AddressLine2,CityID)
                        VALUES (@CID,@NAME,@NIC,@EMAIL,@PHONE,@CUR,@A1,@A2,@CITY)", conn, tx);
                    cmd2.Parameters.AddWithValue("@CID", custId);
                    cmd2.Parameters.AddWithValue("@NAME", fullName);
                    cmd2.Parameters.AddWithValue("@NIC", nic);
                    cmd2.Parameters.AddWithValue("@EMAIL", email);
                    cmd2.Parameters.AddWithValue("@PHONE", phone);
                    cmd2.Parameters.AddWithValue("@CUR", currency);
                    cmd2.Parameters.AddWithValue("@A1", addr1);
                    cmd2.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                    cmd2.Parameters.AddWithValue("@CITY", cityId);
                    cmd2.ExecuteNonQuery();
                    tx.Commit();
                    UIHelper.Success($"Private buyer added with CustomerID = {custId}");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Private Buyer");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT CustomerID, FullName FROM PRIVATE_BUYER ORDER BY FullName", conn);
                using var lr = listCmd.ExecuteReader();
                var buyers = new List<LookupItem>();
                while (lr.Read()) buyers.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!buyers.Any()) { UIHelper.Info("No buyers found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select buyer", buyers.Select(b => b.Name).ToList());
                var buyer = buyers.First(b => b.Name == sel);

                var getCmd = new SqlCommand("SELECT FullName,NIC_Number,Email,ContactNumber,Currency,AddressLine1,AddressLine2,CityID FROM PRIVATE_BUYER WHERE CustomerID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", buyer.Id);
                using var r = getCmd.ExecuteReader();
                if (!r.Read()) return;
                var old = new { Name=r.GetString(0), NIC=r.GetString(1), Email=r.GetString(2), Phone=r.GetString(3), Cur=r.GetString(4), A1=r.GetString(5), A2=r.IsDBNull(6)?"":r.GetString(6), CityId=r.GetInt32(7) };
                r.Close();

                var cities = LookupDAL.GetCities();
                var email = UIHelper.Ask("Email", old.Email);
                var phone = UIHelper.Ask("Contact Number", old.Phone);
                var currency = UIHelper.SelectString("Currency", LookupDAL.GetCurrencies());
                var addr1 = UIHelper.Ask("Address Line 1", old.A1);
                var addr2 = UIHelper.AskOptional($"Address Line 2 (current: {old.A2})");
                var cityName = UIHelper.Select("City", cities.Select(c => c.Name).ToList());
                var cityId = cities.First(c => c.Name == cityName).Id;

                var updCmd = new SqlCommand(@"
                    UPDATE PRIVATE_BUYER SET Email=@EMAIL,ContactNumber=@PHONE,Currency=@CUR,
                    AddressLine1=@A1,AddressLine2=@A2,CityID=@CITY WHERE CustomerID=@ID", conn);
                updCmd.Parameters.AddWithValue("@EMAIL", email);
                updCmd.Parameters.AddWithValue("@PHONE", phone);
                updCmd.Parameters.AddWithValue("@CUR", currency);
                updCmd.Parameters.AddWithValue("@A1", addr1);
                updCmd.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                updCmd.Parameters.AddWithValue("@CITY", cityId);
                updCmd.Parameters.AddWithValue("@ID", buyer.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Buyer updated successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Private Buyer");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT CustomerID, FullName FROM PRIVATE_BUYER ORDER BY FullName", conn);
                using var lr = listCmd.ExecuteReader();
                var buyers = new List<LookupItem>();
                while (lr.Read()) buyers.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!buyers.Any()) { UIHelper.Info("No buyers found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select buyer to delete", buyers.Select(b => b.Name).ToList());
                var buyer = buyers.First(b => b.Name == sel);
                if (!UIHelper.Confirm($"Delete '{buyer.Name}'?")) return;

                using var tx = conn.BeginTransaction();
                try
                {
                    var d1 = new SqlCommand("DELETE FROM PRIVATE_BUYER WHERE CustomerID=@ID", conn, tx);
                    d1.Parameters.AddWithValue("@ID", buyer.Id); d1.ExecuteNonQuery();
                    var d2 = new SqlCommand("DELETE FROM CUSTOMER WHERE CustomerID=@ID", conn, tx);
                    d2.Parameters.AddWithValue("@ID", buyer.Id); d2.ExecuteNonQuery();
                    tx.Commit();
                    UIHelper.Success("Buyer deleted.");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (SqlException ex) when (ex.Number == 547)
            { UIHelper.Error("Cannot delete — buyer has linked orders or payments."); }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
