namespace OutletIQ.Application.Features.Ai;

/// <summary>
/// The only database objects the AI may query. They are PostgreSQL views (created in a migration)
/// that already filter rows to the caller's outlets, and a dedicated read-only role can read
/// nothing else. The text is sent to the model as part of its prompt.
/// </summary>
public static class AiSchema
{
    public const string Description = """
        PostgreSQL views (read-only). Money is in Indian Rupees. Dates are business dates (type date).
        ai_outlets(outlet_id uuid, code text, name text, city text, area text)
        ai_items(item_id uuid, sku text, name text, category text, gst_rate numeric, unit text)
        ai_bills(bill_id uuid, outlet_id uuid, outlet_code text, outlet_name text, bill_number text, business_date date,
                 billed_at timestamptz, payment_mode text -- 'Cash' | 'Upi' | 'Card',
                 status text -- 'Completed' | 'Voided', sub_total numeric, tax_total numeric, grand_total numeric)
        ai_bill_lines(bill_id uuid, outlet_id uuid, outlet_code text, business_date date, bill_status text,
                      item_id uuid, item_name text, category text, quantity numeric, unit_price numeric,
                      tax_amount numeric, line_total numeric)
        ai_stock(outlet_id uuid, outlet_code text, item_id uuid, item_name text, quantity numeric,
                 reorder_level numeric, is_low boolean)
        ai_day_closes(outlet_id uuid, outlet_code text, business_date date, bill_count int, total_sales numeric,
                      expected_cash numeric, counted_cash numeric, difference numeric, status text -- 'Balanced' | 'Mismatch')
        Rules: sales figures must only count status = 'Completed'. Use grand_total for bill sales and line_total for item sales.
        """;
}
