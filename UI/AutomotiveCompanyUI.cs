using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class AutomotiveCompanyUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Automotive Company Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Companies",
                    "Add Company",
                    "Edit Company",
                    "Delete Company",
                    "← Back"
                });
                switch (choice)
                {
                    case "View All Companies": ViewAll(); break;
                    case "Add Company": Add(); break;
                    case "Edit Company": Edit(); break;
                    case "Delete Company": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Automotive Companies");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT ac.CustomerID, ac.CompanyName, ac.CompanyRegID, ac.CompanyEmail,
                           ac.ContactPhone, ac.ContactPerson, ac.Currency, ac.CreditLimit,
                           c.CityName, c.Country,
                           CASE WHEN d.CustomerID IS NOT NULL THEN 'Distributor'
                                WHEN dl.CustomerID IS NOT NULL THEN 'Dealer'
                                WHEN s.CustomerID IS NOT NULL THEN 'Showroom'
                                ELSE 'Unclassified' END AS CompanyType
                    FROM AUTOMOTIVE_COMPANY ac
                    JOIN CITY c ON ac.CityID = c.CityID
                    LEFT JOIN DISTRIBUTOR d ON ac.CustomerID = d.CustomerID
                    LEFT JOIN DEALER dl ON ac.CustomerID = dl.CustomerID
                    LEFT JOIN SHOWROOM s ON ac.CustomerID = s.CustomerID
                    ORDER BY ac.CompanyName", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Name","RegID","Email","Phone","Type","Currency","CreditLimit","City","Country");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetString(3), r.GetString(4), r.GetString(10),
                        r.GetString(6), r.GetDecimal(7).ToString("N2"),
                        r.GetString(8), r.GetString(9));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add Automotive Company");
            try
            {
                var cities = LookupDAL.GetCities();
                if (!cities.Any()) { UIHelper.Error("Please add a city first."); UIHelper.PressAnyKey(); return; }

                var regId = UIHelper.Ask("Company Registration ID");
                var name = UIHelper.Ask("Company Name");
                var email = UIHelper.Ask("Company Email");
                var phone = UIHelper.Ask("Contact Phone");
                var person = UIHelper.Ask("Contact Person");
                var currency = UIHelper.SelectString("Currency", LookupDAL.GetCurrencies());
                var creditLimit = UIHelper.AskDecimal("Credit Limit", 0);
                var addr1 = UIHelper.Ask("Address Line 1");
                var addr2 = UIHelper.AskOptional("Address Line 2");
                var cityName = UIHelper.Select("City", cities.Select(c => c.Name).ToList());
                var cityId = cities.First(c => c.Name == cityName).Id;
                var companyType = UIHelper.SelectString("Company Type", new[] { "Distributor", "Dealer", "Showroom" });

                using var conn = DB.GetConnection();
                using var tx = conn.BeginTransaction();
                try
                {
                    // Insert into CUSTOMER first
                    var cmd1 = new SqlCommand("INSERT INTO CUSTOMER DEFAULT VALUES; SELECT SCOPE_IDENTITY()", conn, tx);
                    var custId = Convert.ToInt32(cmd1.ExecuteScalar());

                    // Insert into AUTOMOTIVE_COMPANY
                    var cmd2 = new SqlCommand(@"
                        INSERT INTO AUTOMOTIVE_COMPANY
                        (CustomerID,CompanyRegID,CompanyName,CompanyEmail,ContactPhone,
                         ContactPerson,Currency,CreditLimit,AddressLine1,AddressLine2,CityID)
                        VALUES (@CID,@REG,@NAME,@EMAIL,@PHONE,@PERSON,@CUR,@CREDIT,@A1,@A2,@CITY)", conn, tx);
                    cmd2.Parameters.AddWithValue("@CID", custId);
                    cmd2.Parameters.AddWithValue("@REG", regId);
                    cmd2.Parameters.AddWithValue("@NAME", name);
                    cmd2.Parameters.AddWithValue("@EMAIL", email);
                    cmd2.Parameters.AddWithValue("@PHONE", phone);
                    cmd2.Parameters.AddWithValue("@PERSON", person);
                    cmd2.Parameters.AddWithValue("@CUR", currency);
                    cmd2.Parameters.AddWithValue("@CREDIT", creditLimit);
                    cmd2.Parameters.AddWithValue("@A1", addr1);
                    cmd2.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                    cmd2.Parameters.AddWithValue("@CITY", cityId);
                    cmd2.ExecuteNonQuery();

                    // Insert into subtype
                    var subtypeSql = companyType switch
                    {
                        "Distributor" => "INSERT INTO DISTRIBUTOR (CustomerID) VALUES (@CID)",
                        "Dealer" => "INSERT INTO DEALER (CustomerID) VALUES (@CID)",
                        _ => "INSERT INTO SHOWROOM (CustomerID) VALUES (@CID)"
                    };
                    var cmd3 = new SqlCommand(subtypeSql, conn, tx);
                    cmd3.Parameters.AddWithValue("@CID", custId);
                    cmd3.ExecuteNonQuery();

                    tx.Commit();
                    UIHelper.Success($"Company added with CustomerID = {custId}");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit Automotive Company");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT CustomerID, CompanyName FROM AUTOMOTIVE_COMPANY ORDER BY CompanyName", conn);
                using var lr = listCmd.ExecuteReader();
                var companies = new List<LookupItem>();
                while (lr.Read()) companies.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();

                if (!companies.Any()) { UIHelper.Info("No companies found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select company to edit", companies.Select(c => c.Name).ToList());
                var comp = companies.First(c => c.Name == sel);

                var getCmd = new SqlCommand(@"
                    SELECT CompanyRegID,CompanyName,CompanyEmail,ContactPhone,ContactPerson,
                           Currency,CreditLimit,AddressLine1,AddressLine2,CityID
                    FROM AUTOMOTIVE_COMPANY WHERE CustomerID=@ID", conn);
                getCmd.Parameters.AddWithValue("@ID", comp.Id);
                using var r = getCmd.ExecuteReader();
                if (!r.Read()) return;
                var old = new
                {
                    RegId = r.GetString(0), Name = r.GetString(1), Email = r.GetString(2),
                    Phone = r.GetString(3), Person = r.GetString(4), Currency = r.GetString(5),
                    Credit = r.GetDecimal(6), A1 = r.GetString(7),
                    A2 = r.IsDBNull(8) ? "" : r.GetString(8), CityId = r.GetInt32(9)
                };
                r.Close();

                var cities = LookupDAL.GetCities();
                var email = UIHelper.Ask("Company Email", old.Email);
                var phone = UIHelper.Ask("Contact Phone", old.Phone);
                var person = UIHelper.Ask("Contact Person", old.Person);
                var currency = UIHelper.SelectString("Currency", LookupDAL.GetCurrencies());
                var creditLimit = UIHelper.AskDecimal("Credit Limit", 0);
                var addr1 = UIHelper.Ask("Address Line 1", old.A1);
                var addr2 = UIHelper.AskOptional($"Address Line 2 (current: {old.A2})");
                var cityName = UIHelper.Select("City", cities.Select(c => c.Name).ToList());
                var cityId = cities.First(c => c.Name == cityName).Id;

                var updCmd = new SqlCommand(@"
                    UPDATE AUTOMOTIVE_COMPANY SET
                        CompanyEmail=@EMAIL, ContactPhone=@PHONE, ContactPerson=@PERSON,
                        Currency=@CUR, CreditLimit=@CREDIT,
                        AddressLine1=@A1, AddressLine2=@A2, CityID=@CITY
                    WHERE CustomerID=@ID", conn);
                updCmd.Parameters.AddWithValue("@EMAIL", email);
                updCmd.Parameters.AddWithValue("@PHONE", phone);
                updCmd.Parameters.AddWithValue("@PERSON", person);
                updCmd.Parameters.AddWithValue("@CUR", currency);
                updCmd.Parameters.AddWithValue("@CREDIT", creditLimit);
                updCmd.Parameters.AddWithValue("@A1", addr1);
                updCmd.Parameters.AddWithValue("@A2", string.IsNullOrWhiteSpace(addr2) ? DBNull.Value : addr2);
                updCmd.Parameters.AddWithValue("@CITY", cityId);
                updCmd.Parameters.AddWithValue("@ID", comp.Id);
                updCmd.ExecuteNonQuery();
                UIHelper.Success("Company updated successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete Automotive Company");
            try
            {
                using var conn = DB.GetConnection();
                var listCmd = new SqlCommand("SELECT CustomerID, CompanyName FROM AUTOMOTIVE_COMPANY ORDER BY CompanyName", conn);
                using var lr = listCmd.ExecuteReader();
                var companies = new List<LookupItem>();
                while (lr.Read()) companies.Add(new LookupItem(lr.GetInt32(0), lr.GetString(1)));
                lr.Close();
                if (!companies.Any()) { UIHelper.Info("No companies found."); UIHelper.PressAnyKey(); return; }

                var sel = UIHelper.Select("Select company to delete", companies.Select(c => c.Name).ToList());
                var comp = companies.First(c => c.Name == sel);
                if (!UIHelper.Confirm($"Delete '{comp.Name}'? This will also delete associated subtype records.")) return;

                using var tx = conn.BeginTransaction();
                try
                {
                    foreach (var tbl in new[] { "DISTRIBUTOR", "DEALER", "SHOWROOM" })
                    {
                        var d = new SqlCommand($"DELETE FROM {tbl} WHERE CustomerID=@ID", conn, tx);
                        d.Parameters.AddWithValue("@ID", comp.Id);
                        d.ExecuteNonQuery();
                    }
                    var d2 = new SqlCommand("DELETE FROM AUTOMOTIVE_COMPANY WHERE CustomerID=@ID", conn, tx);
                    d2.Parameters.AddWithValue("@ID", comp.Id);
                    d2.ExecuteNonQuery();
                    var d3 = new SqlCommand("DELETE FROM CUSTOMER WHERE CustomerID=@ID", conn, tx);
                    d3.Parameters.AddWithValue("@ID", comp.Id);
                    d3.ExecuteNonQuery();
                    tx.Commit();
                    UIHelper.Success("Company deleted.");
                }
                catch { tx.Rollback(); throw; }
            }
            catch (SqlException ex) when (ex.Number == 547)
            { UIHelper.Error("Cannot delete — company has linked orders or payments."); }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
