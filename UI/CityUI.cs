using EceyEV.DAL;
using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class CityUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("City Management");
                var choice = UIHelper.SelectString("Select action", new[]
                {
                    "View All Cities",
                    "Add City",
                    "Edit City",
                    "Delete City",
                    "← Back to Main Menu"
                });

                switch (choice)
                {
                    case "View All Cities": ViewAll(); break;
                    case "Add City": Add(); break;
                    case "Edit City": Edit(); break;
                    case "Delete City": Delete(); break;
                    default: return;
                }
            }
        }

        static void ViewAll()
        {
            UIHelper.Header("All Cities");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand("SELECT CityID, CityName, Province, ZipCode, Country FROM CITY ORDER BY CityName", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID", "City", "Province", "ZipCode", "Country");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                        r.IsDBNull(2) ? "-" : r.GetString(2), r.GetString(3), r.GetString(4));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Add()
        {
            UIHelper.Header("Add City");
            try
            {
                var name = UIHelper.Ask("City Name");
                var province = UIHelper.AskOptional("Province");
                var zip = UIHelper.Ask("ZipCode");
                var country = UIHelper.Ask("Country");

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand("INSERT INTO CITY (CityName,Province,ZipCode,Country) VALUES (@N,@P,@Z,@C)", conn);
                cmd.Parameters.AddWithValue("@N", name);
                cmd.Parameters.AddWithValue("@P", string.IsNullOrWhiteSpace(province) ? DBNull.Value : province);
                cmd.Parameters.AddWithValue("@Z", zip);
                cmd.Parameters.AddWithValue("@C", country);
                cmd.ExecuteNonQuery();
                UIHelper.Success("City added successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Edit()
        {
            UIHelper.Header("Edit City");
            try
            {
                var cities = LookupDAL.GetCities();
                if (!cities.Any()) { UIHelper.Info("No cities found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select city to edit", cities.Select(c => c.Name).ToList());
                var city = cities.First(c => c.Name == sel);

                using var conn = DB.GetConnection();
                var cmdGet = new SqlCommand("SELECT CityName,Province,ZipCode,Country FROM CITY WHERE CityID=@ID", conn);
                cmdGet.Parameters.AddWithValue("@ID", city.Id);
                using var r = cmdGet.ExecuteReader();
                if (!r.Read()) { UIHelper.Error("City not found."); UIHelper.PressAnyKey(); return; }
                var oldName = r.GetString(0);
                var oldProv = r.IsDBNull(1) ? "" : r.GetString(1);
                var oldZip = r.GetString(2);
                var oldCountry = r.GetString(3);
                r.Close();

                var name = UIHelper.Ask("City Name", oldName);
                var province = UIHelper.AskOptional($"Province (current: {oldProv})");
                var zip = UIHelper.Ask("ZipCode", oldZip);
                var country = UIHelper.Ask("Country", oldCountry);

                var cmdUpd = new SqlCommand("UPDATE CITY SET CityName=@N,Province=@P,ZipCode=@Z,Country=@C WHERE CityID=@ID", conn);
                cmdUpd.Parameters.AddWithValue("@N", name);
                cmdUpd.Parameters.AddWithValue("@P", string.IsNullOrWhiteSpace(province) ? (object)DBNull.Value : province);
                cmdUpd.Parameters.AddWithValue("@Z", zip);
                cmdUpd.Parameters.AddWithValue("@C", country);
                cmdUpd.Parameters.AddWithValue("@ID", city.Id);
                cmdUpd.ExecuteNonQuery();
                UIHelper.Success("City updated successfully!");
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void Delete()
        {
            UIHelper.Header("Delete City");
            try
            {
                var cities = LookupDAL.GetCities();
                if (!cities.Any()) { UIHelper.Info("No cities found."); UIHelper.PressAnyKey(); return; }
                var sel = UIHelper.Select("Select city to delete", cities.Select(c => c.Name).ToList());
                var city = cities.First(c => c.Name == sel);
                if (!UIHelper.Confirm($"Delete '{city.Name}'?")) return;

                using var conn = DB.GetConnection();
                var cmd = new SqlCommand("DELETE FROM CITY WHERE CityID=@ID", conn);
                cmd.Parameters.AddWithValue("@ID", city.Id);
                cmd.ExecuteNonQuery();
                UIHelper.Success("City deleted.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            { UIHelper.Error("Cannot delete — city is referenced by other records."); }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
