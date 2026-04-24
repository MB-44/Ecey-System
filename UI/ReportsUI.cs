using EceyEV.Helpers;
using Microsoft.Data.SqlClient;
using Spectre.Console;

namespace EceyEV.UI
{
    public static class ReportsUI
    {
        public static void Show()
        {
            while (true)
            {
                UIHelper.Header("Reports & Summaries");
                var choice = UIHelper.SelectString("Select report", new[]
                {
                    "Customer Summary (all types)",
                    "Order Summary with Payment Balance",
                    "Vehicle Production Status",
                    "Logistic Delivery Status",
                    "Vehicle Model Inventory",
                    "Payment Summary per Order",
                    "Vehicles by Logistic",
                    "Order Details with Models",
                    "← Back to Main Menu"
                });

                switch (choice)
                {
                    case "Customer Summary (all types)":        CustomerSummary();        break;
                    case "Order Summary with Payment Balance":  OrderSummary();           break;
                    case "Vehicle Production Status":           VehicleProductionStatus(); break;
                    case "Logistic Delivery Status":            LogisticStatus();         break;
                    case "Vehicle Model Inventory":             VehicleModelInventory();  break;
                    case "Payment Summary per Order":           PaymentSummary();         break;
                    case "Vehicles by Logistic":                VehiclesByLogistic();     break;
                    case "Order Details with Models":           OrderDetailsWithModels(); break;
                    default: return;
                }
            }
        }

        static void CustomerSummary()
        {
            UIHelper.Header("Customer Summary");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        c.CustomerID,
                        CASE
                            WHEN d.CustomerID  IS NOT NULL THEN 'Distributor'
                            WHEN dl.CustomerID IS NOT NULL THEN 'Dealer'
                            WHEN s.CustomerID  IS NOT NULL THEN 'Showroom'
                            WHEN pb.CustomerID IS NOT NULL THEN 'Private Buyer'
                            ELSE 'Unclassified'
                        END AS CustomerType,
                        COALESCE(ac.CompanyName, pb.FullName, 'N/A') AS CustomerName,
                        COALESCE(ac.CompanyEmail, pb.Email, 'N/A') AS Email,
                        COALESCE(ac.ContactPhone, pb.ContactNumber, 'N/A') AS Phone,
                        COALESCE(ac.Currency, pb.Currency, 'N/A') AS Currency,
                        ci.CityName, ci.Country
                    FROM CUSTOMER c
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON c.CustomerID = ac.CustomerID
                    LEFT JOIN DISTRIBUTOR d  ON c.CustomerID = d.CustomerID
                    LEFT JOIN DEALER dl      ON c.CustomerID = dl.CustomerID
                    LEFT JOIN SHOWROOM s     ON c.CustomerID = s.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON c.CustomerID = pb.CustomerID
                    LEFT JOIN CITY ci ON COALESCE(ac.CityID, pb.CityID) = ci.CityID
                    ORDER BY c.CustomerID", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Type","Name","Email","Phone","Currency","City","Country");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetString(3), r.GetString(4), r.GetString(5),
                        r.IsDBNull(6) ? "-" : r.GetString(6),
                        r.IsDBNull(7) ? "-" : r.GetString(7));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void OrderSummary()
        {
            UIHelper.Header("Order Summary with Payment Balance");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        o.OrderID,
                        COALESCE(ac.CompanyName, pb.FullName) AS Customer,
                        o.TotalAmount,
                        ISNULL(SUM(p.PaymentAmount), 0) AS TotalPaid,
                        o.TotalAmount - ISNULL(SUM(p.PaymentAmount), 0) AS BalanceDue,
                        o.PlacementDate,
                        o.CompleteDate,
                        o.OrderStatus,
                        COUNT(DISTINCT od.OrderDetailID) AS DetailCount,
                        COUNT(DISTINCT v.VehicleID) AS VehicleCount
                    FROM [ORDER] o
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON o.CustomerID = ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON o.CustomerID = pb.CustomerID
                    LEFT JOIN PAYMENT p ON o.OrderID = p.OrderID
                    LEFT JOIN ORDER_DETAIL od ON o.OrderID = od.OrderID
                    LEFT JOIN VEHICLE v ON od.OrderDetailID = v.OrderDetailID
                    GROUP BY o.OrderID, ac.CompanyName, pb.FullName,
                             o.TotalAmount, o.PlacementDate, o.CompleteDate, o.OrderStatus
                    ORDER BY o.OrderID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("OrderID","Customer","Total","Paid","Balance","Status","Details","Vehicles");
                while (r.Read())
                {
                    var total = r.GetDecimal(2);
                    var paid = r.GetDecimal(3);
                    var balance = r.GetDecimal(4);
                    var balanceColor = balance > 0 ? "red" : "green";
                    t.AddRow(
                        r.GetInt32(0).ToString(),
                        r.GetString(1),
                        total.ToString("N2"),
                        paid.ToString("N2"),
                        $"[{balanceColor}]{balance:N2}[/]",
                        r.GetString(7),
                        r.GetInt32(8).ToString(),
                        r.GetInt32(9).ToString());
                }
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void VehicleProductionStatus()
        {
            UIHelper.Header("Vehicle Production Status");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        v.VehicleID, v.VIN,
                        STRING_AGG(vm.ModelName, ', ') AS Models,
                        v.Colour, v.Weight,
                        v.ManufactureDate, v.QCStatus,
                        od.OrderID, l.LogisticStatus
                    FROM VEHICLE v
                    JOIN ORDER_DETAIL od ON v.OrderDetailID = od.OrderDetailID
                    JOIN ORDER_DETAIL_MODEL odm ON od.OrderDetailID = odm.OrderDetailID
                    JOIN VEHICLE_MODEL vm ON odm.ModelID = vm.ModelID
                    JOIN LOGISTIC l ON v.LogisticID = l.LogisticID
                    GROUP BY v.VehicleID, v.VIN, v.Colour, v.Weight,
                             v.ManufactureDate, v.QCStatus, od.OrderID, l.LogisticStatus
                    ORDER BY v.VehicleID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","VIN","Model","Colour","Weight","MfgDate","QC","OrderID","LogStatus");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                        r.IsDBNull(2) ? "-" : r.GetString(2),
                        r.GetString(3), r.GetDecimal(4).ToString(),
                        r.GetDateTime(5).ToString("yyyy-MM-dd"),
                        r.GetString(6) == "Pass" ? "[green]Pass[/]" : "[yellow]Pending[/]",
                        r.GetInt32(7).ToString(), r.GetString(8));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void LogisticStatus()
        {
            UIHelper.Header("Logistic Delivery Status");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        l.LogisticID,
                        lm.MethodName,
                        l.DispatchedDate,
                        l.LogisticStatus,
                        d.EstDeliveryDate,
                        d.ActualDeliveryDate,
                        COUNT(DISTINCT v.VehicleID) AS VehicleCount,
                        STRING_AGG(DISTINCT lv.Brand + ' ' + lv.Model, ', ') AS CarrierVehicles
                    FROM LOGISTIC l
                    JOIN LOGISTIC_METHOD lm ON l.LogisticMethodID = lm.LogisticMethodID
                    JOIN DESTINATION d ON l.DestinationID = d.DestinationID
                    LEFT JOIN VEHICLE v ON v.LogisticID = l.LogisticID
                    LEFT JOIN LOGISTIC_VEHICLE_USAGE lvu ON lvu.LogisticID = l.LogisticID
                    LEFT JOIN LOGISTIC_VEHICLE lv ON lvu.RegNumber = lv.RegNumber
                    GROUP BY l.LogisticID, lm.MethodName, l.DispatchedDate,
                             l.LogisticStatus, d.EstDeliveryDate, d.ActualDeliveryDate
                    ORDER BY l.LogisticID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Method","Dispatched","Status","EstDelivery","ActualDelivery","Vehicles","Carriers");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                        r.GetDateTime(2).ToString("yyyy-MM-dd"), r.GetString(3),
                        r.GetDateTime(4).ToString("yyyy-MM-dd"),
                        r.IsDBNull(5) ? "[yellow]Pending[/]" : r.GetDateTime(5).ToString("yyyy-MM-dd"),
                        r.GetInt32(6).ToString(),
                        r.IsDBNull(7) ? "-" : r.GetString(7));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void VehicleModelInventory()
        {
            UIHelper.Header("Vehicle Model Inventory");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        vm.ModelID, vm.ModelName, vm.BodyType,
                        bt.BatteryTypeName, vm.BatteryCapacity,
                        vm.MotorPower, vm.TopSpeed,
                        dt.DriveTypeName, vm.SeatingCapacity,
                        vm.Price,
                        COUNT(DISTINCT odm.OrderDetailID) AS TimesOrdered,
                        ISNULL(SUM(od.Quantity),0) AS TotalQtyOrdered
                    FROM VEHICLE_MODEL vm
                    JOIN BATTERY_TYPE bt ON vm.BatteryTypeID = bt.BatteryTypeID
                    JOIN DRIVE_TYPE dt ON vm.DriveTypeID = dt.DriveTypeID
                    LEFT JOIN ORDER_DETAIL_MODEL odm ON vm.ModelID = odm.ModelID
                    LEFT JOIN ORDER_DETAIL od ON odm.OrderDetailID = od.OrderDetailID
                    GROUP BY vm.ModelID, vm.ModelName, vm.BodyType, bt.BatteryTypeName,
                             vm.BatteryCapacity, vm.MotorPower, vm.TopSpeed,
                             dt.DriveTypeName, vm.SeatingCapacity, vm.Price
                    ORDER BY TotalQtyOrdered DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("ID","Model","Body","Battery","Cap","Power","TopSpd","Drive","Seats","Price","Orders","TotalQty");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetString(3), r.GetDecimal(4).ToString(),
                        r.GetDecimal(5).ToString(), r.GetDecimal(6).ToString(),
                        r.GetString(7), r.GetInt32(8).ToString(),
                        r.GetDecimal(9).ToString("N2"),
                        r.GetInt32(10).ToString(), r.GetInt32(11).ToString());
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void PaymentSummary()
        {
            UIHelper.Header("Payment Summary per Order");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        o.OrderID,
                        COALESCE(ac.CompanyName, pb.FullName) AS Customer,
                        o.TotalAmount,
                        COUNT(p.PaymentID) AS PaymentCount,
                        ISNULL(SUM(p.PaymentAmount), 0) AS TotalPaid,
                        o.TotalAmount - ISNULL(SUM(p.PaymentAmount), 0) AS BalanceDue,
                        MIN(p.PaymentDate) AS FirstPayment,
                        MAX(p.PaymentDate) AS LastPayment,
                        CASE
                            WHEN ISNULL(SUM(p.PaymentAmount),0) >= o.TotalAmount THEN 'Fully Paid'
                            WHEN ISNULL(SUM(p.PaymentAmount),0) >= o.TotalAmount * 0.5 THEN 'Advance Met'
                            ELSE 'Below 50% Advance'
                        END AS PaymentHealth
                    FROM [ORDER] o
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON o.CustomerID = ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON o.CustomerID = pb.CustomerID
                    LEFT JOIN PAYMENT p ON o.OrderID = p.OrderID
                    GROUP BY o.OrderID, ac.CompanyName, pb.FullName, o.TotalAmount
                    ORDER BY o.OrderID DESC", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("OrderID","Customer","Total","#Payments","Paid","Balance","FirstPay","LastPay","Health");
                while (r.Read())
                {
                    var health = r.GetString(8);
                    var healthDisplay = health switch
                    {
                        "Fully Paid" => "[green]Fully Paid[/]",
                        "Advance Met" => "[yellow]Advance Met[/]",
                        _ => "[red]Below 50%[/]"
                    };
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1),
                        r.GetDecimal(2).ToString("N2"), r.GetInt32(3).ToString(),
                        r.GetDecimal(4).ToString("N2"), r.GetDecimal(5).ToString("N2"),
                        r.IsDBNull(6) ? "-" : r.GetDateTime(6).ToString("yyyy-MM-dd"),
                        r.IsDBNull(7) ? "-" : r.GetDateTime(7).ToString("yyyy-MM-dd"),
                        healthDisplay);
                }
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void VehiclesByLogistic()
        {
            UIHelper.Header("Vehicles by Logistic");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        l.LogisticID, lm.MethodName, l.LogisticStatus,
                        v.VehicleID, v.VIN, v.Colour, v.QCStatus,
                        od.OrderID,
                        STRING_AGG(vm.ModelName, ', ') AS Models
                    FROM LOGISTIC l
                    JOIN LOGISTIC_METHOD lm ON l.LogisticMethodID = lm.LogisticMethodID
                    JOIN VEHICLE v ON v.LogisticID = l.LogisticID
                    JOIN ORDER_DETAIL od ON v.OrderDetailID = od.OrderDetailID
                    LEFT JOIN ORDER_DETAIL_MODEL odm ON od.OrderDetailID = odm.OrderDetailID
                    LEFT JOIN VEHICLE_MODEL vm ON odm.ModelID = vm.ModelID
                    GROUP BY l.LogisticID, lm.MethodName, l.LogisticStatus,
                             v.VehicleID, v.VIN, v.Colour, v.QCStatus, od.OrderID
                    ORDER BY l.LogisticID, v.VehicleID", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("LogID","Method","LogStatus","VehID","VIN","Colour","QC","OrderID","Models");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetString(1), r.GetString(2),
                        r.GetInt32(3).ToString(), r.GetString(4), r.GetString(5),
                        r.GetString(6), r.GetInt32(7).ToString(),
                        r.IsDBNull(8) ? "-" : r.GetString(8));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }

        static void OrderDetailsWithModels()
        {
            UIHelper.Header("Order Details with Vehicle Models");
            try
            {
                using var conn = DB.GetConnection();
                var cmd = new SqlCommand(@"
                    SELECT
                        od.OrderDetailID, od.OrderID,
                        COALESCE(ac.CompanyName, pb.FullName) AS Customer,
                        vm.ModelName, vm.BodyType, vm.Price,
                        od.Quantity,
                        vm.Price * od.Quantity AS LineTotal,
                        o.OrderStatus
                    FROM ORDER_DETAIL od
                    JOIN [ORDER] o ON od.OrderID = o.OrderID
                    LEFT JOIN AUTOMOTIVE_COMPANY ac ON o.CustomerID = ac.CustomerID
                    LEFT JOIN PRIVATE_BUYER pb ON o.CustomerID = pb.CustomerID
                    JOIN ORDER_DETAIL_MODEL odm ON od.OrderDetailID = odm.OrderDetailID
                    JOIN VEHICLE_MODEL vm ON odm.ModelID = vm.ModelID
                    ORDER BY od.OrderID DESC, od.OrderDetailID", conn);
                using var r = cmd.ExecuteReader();
                var t = UIHelper.MakeTable("DetailID","OrderID","Customer","Model","Body","UnitPrice","Qty","LineTotal","Status");
                while (r.Read())
                    t.AddRow(r.GetInt32(0).ToString(), r.GetInt32(1).ToString(),
                        r.GetString(2), r.GetString(3), r.GetString(4),
                        r.GetDecimal(5).ToString("N2"), r.GetInt32(6).ToString(),
                        r.GetDecimal(7).ToString("N2"), r.GetString(8));
                AnsiConsole.Write(t);
            }
            catch (Exception ex) { UIHelper.ShowError(ex); }
            UIHelper.PressAnyKey();
        }
    }
}
