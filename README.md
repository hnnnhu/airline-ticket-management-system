# AeroGate – Airline Ticket Sales Management System

A web system for a ticket-distribution business: ticket inventory, sales, airline policies, customers and promotions, HR and payroll, reporting and audit.
Built in 15 weeks (spring 2026) by a team of 2 for the Enterprise Information Systems course at Saigon University.

**My role:** Lead Business Analyst & front-end – requirements, SRS, business rules, process modeling, screen design, system testing, report and user guide.

---

## 1. Requirements and scope

- Ran a **20-question stakeholder survey** covering functional and non-functional needs.
- Scoped **17 needs in** and **3 explicitly out**: airport and aircraft operations, delivery of physical tickets, and automatic validation of every manual entry.
- Wrote a **22-page SRS** describing the functions, rules and purpose of each of the 8 modules.

## 2. Business modules

| # | Module | Main functions |
|---|---|---|
| 1 | Ticket inventory | Stock per flight and class, stock transactions, low-stock warnings |
| 2 | Sales | Flight search, 5-step booking, order management, cancellation |
| 3 | Airline policies | Fare, change and cancellation policies per airline |
| 4 | CRM & promotions | Individual and enterprise customers, promotion lookup |
| 5 | HR | Employees, positions, attendance, leave |
| 6 | Payroll | Calculation from attendance, review, locking |
| 7 | Reporting | Dashboards per role, Excel export |
| 8 | System & audit | Users, role permissions, audit log |

## 3. Key business rules

| Rule | Description |
|---|---|
| No overbooking | A ticket can never be sold beyond available stock; staff are warned when 5 or fewer remain. |
| Cancellation window | A ticket can be cancelled only 24 hours or more before departure; the seat returns to stock. |
| Booking flow | 5 steps: flight → fare and class → passengers → payment → confirmation with booking code and e-ticket. |
| Payroll | Calculated from attendance (22 standard working days, late after 08:05), reviewed, then locked. |
| Audit trail | Every change to sensitive data is logged with user, time, and values before and after. |
| Access control | Role-based permissions for **Admin**, **Manager** and **Staff**. |

Process improvements proposed during analysis and adopted by the team:
- Merged conflicting Sales and Operations reservation policies into one rule set.
- Recommended a branch-based data ownership model after an impact analysis.

## 4. Business function model

The system is decomposed into 5 functional areas: system administration, HR, ticket inventory, sales, and reporting.

![Business Function Diagram](https://hnnnhu.github.io/aerogate-bfd.jpg)

*Business Function Diagram (labels in Vietnamese, as submitted).*

## 5. Tech stack

| Layer | Technology |
|---|---|
| Application | ASP.NET Core MVC (.NET 10), Razor views |
| Data | Entity Framework Core, SQL Server |
| Security | BCrypt password hashing, role-based authorization filters |
| Reporting | ClosedXML / EPPlus (Excel export) |
| Analysis & design | Draw.io (BFD, flows), Figma (15 screens) |

## 6. Project structure

```
AirlineTicketManagementSystem/
├── Controllers/
│   ├── Admin/      # dashboard, users, permissions, system, reports
│   ├── Manager/    # CRM, HR & payroll, inventory, sales & promotions
│   └── Staff/      # flight search, ticket orders, customers, airline policies, profile
├── Models/  Enums/  ViewModels/  Services/  Filters/
├── Data/           # EF Core DbContext
└── Views/          # Razor views per role
```

## 7. Run locally

Requirements: .NET 10 SDK, SQL Server (local instance).

```bash
cd AirlineTicketManagementSystem
dotnet ef database update
dotnet run
```

The connection string is in `appsettings.json` (`Server=.;Database=AirlineTicketDB;Trusted_Connection=True`).

## 8. Known limitations

- Flight data is entered manually rather than pulled from airline distribution systems.
- Web only; tickets are delivered by email only.
- Proposed next steps: a live connection to a global distribution system (GDS) and a mobile app.

---

More details: [portfolio case study](https://hnnnhu.github.io)
