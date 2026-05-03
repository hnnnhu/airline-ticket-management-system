using System;
using System.Collections.Generic;

namespace MinimalDashboard.ViewModels
{
    // ==========================================
    // 1. VIEWMODELS DÙNG CHUNG (COMMON)
    // ==========================================

    public class TrendValue
    {
        public decimal CurrentValue { get; set; }
        public decimal? PreviousValue { get; set; } // Dùng cho Ghost Line/Faded Bar
        public double? ChangePercentage { get; set; } // % tăng/giảm
        public bool IsPositive => ChangePercentage >= 0;
    }

    public class ChartDataPoint
    {
        public string Label { get; set; } // Tháng/Quý/Ngày
        public decimal Value { get; set; }
        public decimal? CompareValue { get; set; } // Hiển thị khi bật Compare toggle
    }

    public class GlobalFilterViewModel
    {
        public string TimeRangeType { get; set; } // Month, Quarter, Year, Custom
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public bool IsCompareEnabled { get; set; }
        public string CompareType { get; set; } // MoM, QoQ, YoY
    }

    // ==========================================
    // 2. VIEWMODELS CHO TỪNG PHÂN HỆ DASHBOARD
    // ==========================================

    // --- A. Nhân sự (Lương - Thưởng) ---
    public class HRDashboardViewModel
    {
        // 1. KPIs
        public TrendValue TotalSalary { get; set; }
        public TrendValue TotalBonus { get; set; }
        public TrendValue AverageSalary { get; set; }
        public TrendValue Headcount { get; set; }

        // 2. Charts
        public List<ChartDataPoint> SalaryTrendChart { get; set; } // Line chart
        public List<ChartDataPoint> BonusByMonthChart { get; set; } // Bar chart

        // 3. Table
        public List<HREmployeeRow> EmployeeTable { get; set; }
    }

    public class HREmployeeRow
    {
        public string EmployeeName { get; set; }
        public decimal Salary { get; set; }
        public decimal Bonus { get; set; }
        public decimal TotalIncome => Salary + Bonus;
    }

    // --- B. Sản phẩm (Báo cáo kinh doanh) ---
    public class ProductDashboardViewModel
    {
        // 1. KPIs
        public TrendValue TotalSoldQty { get; set; }
        public TrendValue TotalRevenue { get; set; }
        public string TopProductName { get; set; }

        // 2. Charts
        public List<ChartDataPoint> RevenueTrendChart { get; set; }
        public List<ChartDataPoint> TopProductsChart { get; set; }

        // 3. Table
        public List<ProductRow> ProductTable { get; set; }
    }

    public class ProductRow
    {
        public string ProductName { get; set; }
        public int SoldQuantity { get; set; }
        public decimal Revenue { get; set; }
    }

    // --- C. Xuất kho (Inventory) ---
    public class InventoryDashboardViewModel
    {
        // 1. KPIs
        public TrendValue TotalExportQty { get; set; }
        public TrendValue TotalTickets { get; set; }

        // 2. Charts
        public List<ChartDataPoint> ExportTrendChart { get; set; }
        public List<ChartDataPoint> ProductDistributionChart { get; set; }

        // 3. Table
        public List<InventoryTicketRow> TicketTable { get; set; }
    }

    public class InventoryTicketRow
    {
        public string TicketCode { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public DateTime ExportDate { get; set; }
    }

    // --- D. Lợi nhuận (Profit) ---
    public class ProfitDashboardViewModel
    {
        // 1. KPIs
        public TrendValue TotalRevenue { get; set; }
        public TrendValue TotalCost { get; set; }
        public TrendValue TotalProfit { get; set; }

        // 2. Charts
        public List<ChartDataPoint> ProfitTrendChart { get; set; }
        public List<ProfitComparisonPoint> RevenueVsCostChart { get; set; } // Combo chart

        // 3. Table
        public List<ProfitReportRow> ProfitTable { get; set; }
    }

    public class ProfitComparisonPoint : ChartDataPoint
    {
        public decimal CostValue { get; set; }
    }

    public class ProfitReportRow
    {
        public string Period { get; set; } // Tháng/Quý
        public decimal Revenue { get; set; }
        public decimal Cost { get; set; }
        public decimal Profit => Revenue - Cost;
    }

    // ==========================================
    // 3. MASTER VIEWMODEL (PHẢN HỒI TỪ API)
    // ==========================================

    public class DashboardResponse
    {
        public GlobalFilterViewModel AppliedFilter { get; set; }

        // Tùy vào route mà backend sẽ quyết định trả về data nào (có thể null nếu không gọi)
        public HRDashboardViewModel HRData { get; set; }
        public ProductDashboardViewModel ProductData { get; set; }
        public InventoryDashboardViewModel InventoryData { get; set; }
        public ProfitDashboardViewModel ProfitData { get; set; }

        public DateTime GeneratedAt { get; set; } = DateTime.Now;
    }
}