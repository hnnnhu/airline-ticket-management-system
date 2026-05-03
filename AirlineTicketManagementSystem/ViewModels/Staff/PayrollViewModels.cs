using System;
using System.Collections.Generic;
using System.Linq;

namespace AirlineTicketManagementSystem.ViewModels.Staff
{
    public class SalaryDashboardViewModel
    {
        public SalaryFilterViewModel Filter { get; set; } = new SalaryFilterViewModel();
        public SalarySummaryViewModel SummaryCards { get; set; } = new SalarySummaryViewModel();
        public PayrollBreakdownViewModel Breakdown { get; set; } = new PayrollBreakdownViewModel();
        public List<SalaryHistoryItemViewModel> History { get; set; } = new List<SalaryHistoryItemViewModel>();
        public SalaryChartViewModel Charts { get; set; } = new SalaryChartViewModel();
        public SystemStateViewModel SystemState { get; set; } = new SystemStateViewModel();
    }

    public class SalaryFilterViewModel
    {
        public int SelectedMonth { get; set; }
        public int SelectedYear { get; set; }
        public List<int> AvailableYears { get; set; } = new List<int>();
    }

    public class SalarySummaryViewModel
    {
        public decimal TotalGross { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal NetSalary { get; set; }
        public DateTime? PayDate { get; set; }
        public string Status { get; set; }
        public string StatusCode { get; set; }
    }

    public class PayrollBreakdownViewModel
    {
        public List<EarningItemViewModel> Earnings { get; set; } = new List<EarningItemViewModel>();
        public List<DeductionItemViewModel> Deductions { get; set; } = new List<DeductionItemViewModel>();
    }

    public class EarningItemViewModel
    {
        public string Type { get; set; }
        public string Label { get; set; }
        public decimal Amount { get; set; }
    }

    public class DeductionItemViewModel
    {
        public string Type { get; set; }
        public string Label { get; set; }
        public decimal Amount { get; set; }
    }

    public class SalaryHistoryItemViewModel
    {
        public int Id { get; set; } // Dùng để truyền vào nút Tải PDF
        public string MonthYear { get; set; }
        public decimal Gross { get; set; }
        public decimal Net { get; set; }
        public string Status { get; set; }
        public string StatusCode { get; set; }

        // Phục vụ UX: Tính toán Trend (Tăng/Giảm so với tháng trước)
        public decimal DifferenceFromLastMonth { get; set; }
        public bool IsIncrease => DifferenceFromLastMonth > 0;
    }

    public class SalaryChartViewModel
    {
        public List<string> Labels { get; set; } = new List<string>();
        public List<decimal> GrossData { get; set; } = new List<decimal>();
        public List<decimal> DeductionsData { get; set; } = new List<decimal>();
        public List<decimal> NetTrendData { get; set; } = new List<decimal>();
    }

    public class SystemStateViewModel
    {
        public bool IsEmpty { get; set; } = false;
        public bool HasError { get; set; } = false;
        public string ErrorMessage { get; set; }
    }
}