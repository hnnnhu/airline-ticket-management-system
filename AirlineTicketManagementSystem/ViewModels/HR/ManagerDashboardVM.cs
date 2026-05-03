using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AirlineTicketManagementSystem.ViewModels.HR
{
    [Area("Manager")]
    public class ManagerDashboardVM
    {
        // ROW 1: Action Required
        public ActionRequiredViewModel ActionRequired { get; set; }

        // ROW 2: KPI Tổng quan
        public KpiOverviewViewModel KpiOverview { get; set; }

        // ROW 3: Biểu đồ phân tích
        public DashboardChartsViewModel Charts { get; set; }

        // ROW 4: Vận hành hệ thống
        public SystemOperationsViewModel Operations { get; set; }

        // ROW 5: Activity Log & Quick Actions
        public ActivityAndActionViewModel ActivityData { get; set; }

        // Constructor để chống NullReferenceException trên View
        public ManagerDashboardVM()
        {
            ActionRequired = new ActionRequiredViewModel();
            KpiOverview = new KpiOverviewViewModel();
            Charts = new DashboardChartsViewModel();
            Operations = new SystemOperationsViewModel();
            ActivityData = new ActivityAndActionViewModel();
        }
    }

    public class ActionRequiredViewModel
    {
        public int PendingOrdersCount { get; set; }
        public int PendingLeavesCount { get; set; }
        public int PendingInventoryReceipts { get; set; }
        public int LowStockTicketsCount { get; set; }
    }

    public class KpiOverviewViewModel
    {
        public KpiMetric DailyRevenue { get; set; }
        public KpiMetric MonthlyRevenue { get; set; }
        public KpiMetric TicketsSold { get; set; }
        public KpiMetric Profit { get; set; }

        public KpiOverviewViewModel()
        {
            DailyRevenue = new KpiMetric();
            MonthlyRevenue = new KpiMetric();
            TicketsSold = new KpiMetric();
            Profit = new KpiMetric();
        }
    }

    public class KpiMetric
    {
        public decimal CurrentValue { get; set; }
        public decimal PreviousValue { get; set; }
        public double PercentageChange { get; set; }
        public bool IsPositiveGrowth => PercentageChange >= 0;
    }

    public class DashboardChartsViewModel
    {
        public IEnumerable<ChartDataPoint<string, decimal>> RevenueLineChart { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> OrderStatusDonut { get; set; }
        public IEnumerable<ChartDataPoint<string, decimal>> RevenueByAirlineBar { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> EmployeeStatusPie { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> AttendanceTrendLine { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> LeaveAnalyticsBar { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> InventoryStockBar { get; set; }
        public IEnumerable<ChartDataPoint<string, int>> InventoryMovementLine { get; set; }

        public DashboardChartsViewModel()
        {
            // Khởi tạo List rỗng để View lặp foreach không bị lỗi nếu Controller chưa truyền data
            RevenueLineChart = Enumerable.Empty<ChartDataPoint<string, decimal>>();
            OrderStatusDonut = Enumerable.Empty<ChartDataPoint<string, int>>();
            RevenueByAirlineBar = Enumerable.Empty<ChartDataPoint<string, decimal>>();
            EmployeeStatusPie = Enumerable.Empty<ChartDataPoint<string, int>>();
            AttendanceTrendLine = Enumerable.Empty<ChartDataPoint<string, int>>();
            LeaveAnalyticsBar = Enumerable.Empty<ChartDataPoint<string, int>>();
            InventoryStockBar = Enumerable.Empty<ChartDataPoint<string, int>>();
            InventoryMovementLine = Enumerable.Empty<ChartDataPoint<string, int>>();
        }
    }

    public class ChartDataPoint<TLabel, TValue>
    {
        public TLabel Label { get; set; }
        public TValue Value { get; set; }
    }

    public class SystemOperationsViewModel
    {
        public HrMetrics Hr { get; set; }
        public InventoryMetrics Inventory { get; set; }
        public CrmMetrics Crm { get; set; }

        public SystemOperationsViewModel()
        {
            Hr = new HrMetrics();
            Inventory = new InventoryMetrics();
            Crm = new CrmMetrics();
        }
    }

    public class HrMetrics
    {
        public int TotalEmployees { get; set; }
        public int WorkingToday { get; set; }
        public int OffToday { get; set; }
        public int LateToday { get; set; }
    }

    public class InventoryMetrics
    {
        public int TotalTicketsInStock { get; set; }
        public int TicketsNearEmpty { get; set; }
        public List<string> TopSellingRoutes { get; set; }

        public InventoryMetrics()
        {
            TopSellingRoutes = new List<string>();
        }
    }

    public class CrmMetrics
    {
        public int NewCustomersThisMonth { get; set; }
        public int PotentialCustomers { get; set; }
        public int VipCustomers { get; set; }
    }

    public class ActivityAndActionViewModel
    {
        public IEnumerable<ActivityLogItem> RecentActivities { get; set; }
        public IEnumerable<string> AllowedQuickActions { get; set; }

        public ActivityAndActionViewModel()
        {
            RecentActivities = Enumerable.Empty<ActivityLogItem>();
            AllowedQuickActions = Enumerable.Empty<string>();
        }
    }

    public class ActivityLogItem
    {
        public string TimeAgo { get; set; }
        public string ActionDescription { get; set; }
        public string ModuleColor { get; set; }
    }
}