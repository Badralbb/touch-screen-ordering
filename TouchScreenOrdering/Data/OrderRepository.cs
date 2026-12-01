using System.Data;
using Microsoft.Data.SqlClient;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Data;

/// <summary>A snapshot of the cart, taken on the UI thread, ready to be saved.</summary>
internal sealed record OrderDraft(
    DineOption Dine,
    decimal Subtotal,
    decimal TaxRate,
    decimal Tax,
    decimal Total,
    string PaymentMethod,
    IReadOnlyList<OrderDraftLine> Lines)
{
    public static OrderDraft From(AppState state, string paymentMethod) => new(
        state.Dine, state.Subtotal, AppState.TaxRate, state.Tax, state.Total, paymentMethod,
        state.Cart.Select(l => new OrderDraftLine(
            l.DishId, l.Name, l.SizeId, l.Detail, l.UnitPrice, l.Qty,
            Catalog.Extras.Where(e => l.ExtraIds.Contains(e.Id)).ToList())).ToList());
}

internal sealed record OrderDraftLine(
    string DishId, string Name, string SizeId, string Detail, decimal UnitPrice, int Qty,
    IReadOnlyList<ExtraOption> Extras);

/// <summary>Saves orders: one Orders row, its OrderLines and OrderLineExtras, all in one transaction.</summary>
internal static class OrderRepository
{
    /// <summary>Saves the order and returns the customer-facing order number from the database.</summary>
    public static int Save(OrderDraft order)
    {
        using var conn = Db.Open();
        using var tx = conn.BeginTransaction();

        // Pay-at-counter orders aren't paid yet.
        string status = order.PaymentMethod == "counter" ? "AwaitingPayment" : "Paid";

        int orderId, orderNumber;
        using (var cmd = new SqlCommand("""
            INSERT dbo.Orders (DineOption, Subtotal, TaxRate, Tax, Total, PaymentMethod, Status, KioskId)
            OUTPUT INSERTED.OrderId, INSERTED.OrderNumber
            VALUES (@dine, @subtotal, @taxRate, @tax, @total, @method, @status, @kiosk);
            """, conn, tx))
        {
            cmd.Parameters.Add("@dine", SqlDbType.NVarChar, 10).Value = order.Dine.ToString();
            Money(cmd, "@subtotal", order.Subtotal);
            cmd.Parameters.Add(new SqlParameter("@taxRate", SqlDbType.Decimal) { Precision = 5, Scale = 4, Value = order.TaxRate });
            Money(cmd, "@tax", order.Tax);
            Money(cmd, "@total", order.Total);
            cmd.Parameters.Add("@method", SqlDbType.NVarChar, 30).Value = order.PaymentMethod;
            cmd.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = status;
            cmd.Parameters.Add("@kiosk", SqlDbType.NVarChar, 40).Value = Environment.MachineName;
            using var r = cmd.ExecuteReader();
            r.Read();
            orderId = r.GetInt32(0);
            orderNumber = r.GetInt32(1);
        }

        foreach (var line in order.Lines)
        {
            int lineId;
            using (var cmd = new SqlCommand("""
                INSERT dbo.OrderLines (OrderId, DishId, DishName, SizeId, Detail, UnitPrice, Qty)
                OUTPUT INSERTED.OrderLineId
                VALUES (@order, @dish, @name, @size, @detail, @price, @qty);
                """, conn, tx))
            {
                cmd.Parameters.Add("@order", SqlDbType.Int).Value = orderId;
                cmd.Parameters.Add("@dish", SqlDbType.NVarChar, 32).Value = line.DishId;
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 80).Value = line.Name;
                cmd.Parameters.Add("@size", SqlDbType.NVarChar, 32).Value = line.SizeId;
                cmd.Parameters.Add("@detail", SqlDbType.NVarChar, 300).Value = line.Detail;
                Money(cmd, "@price", line.UnitPrice);
                cmd.Parameters.Add("@qty", SqlDbType.Int).Value = line.Qty;
                lineId = (int)cmd.ExecuteScalar()!;
            }

            foreach (var extra in line.Extras)
            {
                using var cmd = new SqlCommand("""
                    INSERT dbo.OrderLineExtras (OrderLineId, ExtraId, ExtraName, Price)
                    VALUES (@line, @extra, @name, @price);
                    """, conn, tx);
                cmd.Parameters.Add("@line", SqlDbType.Int).Value = lineId;
                cmd.Parameters.Add("@extra", SqlDbType.NVarChar, 32).Value = extra.Id;
                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 60).Value = extra.Name;
                Money(cmd, "@price", extra.Price);
                cmd.ExecuteNonQuery();
            }
        }

        tx.Commit();
        return orderNumber;
    }

    private static void Money(SqlCommand cmd, string name, decimal value) =>
        cmd.Parameters.Add(new SqlParameter(name, SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = value });
}
