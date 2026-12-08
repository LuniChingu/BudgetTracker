using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BudgetTracker.Models;

public enum BillState {Due, Overdue, Paid, NotDueThisMonth}

public partial class CommitmentRow : ObservableObject
{
    public CommitmentRow(Commitment commitment, IEnumerable<Transaction> transactions, DateTime month)
    {
        Commitment = commitment;
        
        PaidCount = commitment.PaymentsAlreadyMade + transactions.Count(t => t.CommitmentId == commitment.Id);
        PaymentsLeft = Math.Max(0, commitment.InstallmentCount - PaidCount);
        TotalToPay = commitment.Amount * commitment.InstallmentCount;
        AmountPaid = commitment.Amount * PaidCount;
        RemainingToPay = commitment.Amount * PaymentsLeft;
        Progress = commitment.InstallmentCount > 0 ? Math.Min(100.0, (double)PaidCount / Commitment.InstallmentCount * 100) : 0;
        MonthlyEquivalent = commitment.Amount / Math.Max(1, commitment.IntervalMonths);
        FrequencyText = GetFrequencyText();
        NextDueDate = CalculateNextDueDate();
        IsDueThisMonth = CheckDueThisMonth(month);
        LastDate = commitment.FirstDueDate.AddMonths(Math.Max(0, commitment.InstallmentCount - 1));
        
        if (Commitment.Type is CommitmentType.Fixed or CommitmentType.Variable && !commitment.IsSubscription) CalculateBillState(transactions);
    }
    
    public Commitment Commitment { get; }
    
    public int PaidCount { get; }
    public decimal TotalToPay { get; }
    public decimal AmountPaid { get; }
    public decimal RemainingToPay { get; }
    public int PaymentsLeft { get; }
    public double Progress { get; }
    public string FrequencyText { get; }
    public bool IsDueThisMonth { get; }
    public decimal MonthlyEquivalent { get; }
    public DateTime? NextDueDate { get; }
    public DateTime LastDate { get; }
    
    public BillState BillState { get; private set; }
    public DateTime? CycleDueDate { get; private set; }
    public Transaction? CyclePayment { get; private set; }
    public DateTime SortDate { get; private set; }
    private static bool  IsInThisMonth(DateTime date) => date.Year == DateTime.Today.Year && date.Month == DateTime.Today.Month;

    public string DateLabel => BillState switch
    {
        BillState.Paid => "Paid on",
        BillState.Overdue => "Was due",
        BillState.NotDueThisMonth => "Next due",
        _ => "Due"
    };

    public string DisplayDate
    {
        get
        {
            if (BillState is BillState.Paid && CyclePayment is not null)
                return CyclePayment.Date.ToString("d MMM", CultureInfo.InvariantCulture);
            
            return CycleDueDate?.Date.ToString("d MMM", CultureInfo.InvariantCulture) ?? "-";
        }
    }

    public string DisplayAmount
    {
        get
        {
            if (BillState == BillState.Paid && CyclePayment is not null)
                return $"₪ {CyclePayment.Amount:N0}";
            if (Commitment.Type is CommitmentType.Variable)
                return $"₪ ~{Commitment.Amount:N0}";

            return $"₪ {Commitment.Amount:N0}";
        }
    }

    public string AmountLabel
    {
        get
        {
            if (BillState is BillState.Paid)
                return "Paid";
            if (Commitment.Type is CommitmentType.Variable)
                return "Estimated";

            return "To Pay";
        }
    }

    public string AutoChargeText =>
        CycleDueDate.HasValue && CycleDueDate.Value <= DateTime.Today
            ? "Auto-Charged"
            : "Automatic";

    private string GetFrequencyText() => Commitment.IntervalMonths switch
    {
        <= 0 => "Not set",
        1 => "Monthly",
        2 => "Bimonthly",
        3 => "Quarterly",
        6 => "Biannually",
        12 => "Annually",
        _ => $"Every {Commitment.IntervalMonths} months"
    };

    private bool CheckDueThisMonth(DateTime month)
    {
        if (Commitment.IntervalMonths <= 0) return false;
        int start = Commitment.FirstDueDate.Year * 12 + Commitment.FirstDueDate.Month;
        int current = month.Year * 12 + month.Month;
        if (current < start) return false;

        return (current - start) % Commitment.IntervalMonths == 0;
    }

    private DateTime? CalculateNextDueDate()
    {
        int interval = Math.Max(1, Commitment.IntervalMonths);

        if (Commitment.Type is CommitmentType.Loan or CommitmentType.Installment)
        {
            return PaymentsLeft > 0
                ? Commitment.FirstDueDate.AddMonths(PaidCount * interval)
                : null;
        }

        int k = 0;
        var date = Commitment.FirstDueDate;
        while (date.Date < DateTime.Today)
        {
            k++;
            date = Commitment.FirstDueDate.AddMonths(k * interval);
        }
        
        return date;
    }

    private void CalculateBillState(IEnumerable<Transaction> transactions)
    {
        CyclePayment = null;

        if (Commitment.FirstDueDate == default)
        {
            BillState = BillState.NotDueThisMonth;
            CycleDueDate = null;
            SortDate = DateTime.MaxValue;
            return;
        }
        
        var interval = Math.Max(1, Commitment.IntervalMonths);
        
        var payments = transactions
            .Where(t => t.CommitmentId == Commitment.Id)
            .OrderBy(t => t.Date)
            .ToList();
        
        var paidCount = payments.Count;
        var today = DateTime.Today;
        
        var firstUnpaid = Commitment.FirstDueDate.AddMonths(paidCount * interval);
        var lastPaidDue = Commitment.FirstDueDate.AddMonths((paidCount - 1) * interval);

        if (firstUnpaid < today)
        {
            BillState = Commitment.IsAutoCharge ? BillState.Due : BillState.Overdue;
            CycleDueDate = firstUnpaid;
        }
        else if (IsInThisMonth(firstUnpaid))
        {
            BillState = BillState.Due;
            CycleDueDate = firstUnpaid;
        }
        else if (paidCount > 0 && IsInThisMonth(lastPaidDue))
        {
            BillState = BillState.Paid;
            CycleDueDate = lastPaidDue;
            CyclePayment = payments.Last();
        }
        else
        {
            BillState = BillState.NotDueThisMonth;
            CycleDueDate = firstUnpaid;
        }
        
        SortDate = firstUnpaid;
    }
    
    [ObservableProperty]
    public partial bool IsEnteringAmount { get; set; }

    [ObservableProperty] 
    public partial string EnteredAmount { get; set; } = "";
}