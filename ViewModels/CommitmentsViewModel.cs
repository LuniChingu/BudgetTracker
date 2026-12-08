using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Documents;
using CommunityToolkit.Mvvm.ComponentModel;
using BudgetTracker.Models;
using BudgetTracker.Services;
using CommunityToolkit.Mvvm.Input;

namespace BudgetTracker.ViewModels;

public enum CommitmentsViewMode { Overview, Loans, Installments, Subscriptions, Bills}

public partial class CommitmentsViewModel : ObservableObject
{
    private readonly DataStore _store;

    public ObservableCollection<CommitmentRow> LoanRows { get; } = [];
    public ObservableCollection<CommitmentRow> InstallmentRows { get; } = [];
    public ObservableCollection<CommitmentRow> SubscriptionRows { get; } = [];
    public ObservableCollection<CommitmentRow> BillRows { get; } = [];
    
    [ObservableProperty]
    public partial decimal LoansMonthlyTotal { get; set; }
    
    [ObservableProperty]
    public partial decimal InstallmentsMonthlyTotal { get; set; }

    [ObservableProperty] 
    public partial CommitmentsViewMode SelectedView { get; set; } = CommitmentsViewMode.Overview;
    //public partial decimal InstallmentsMonthlyTotal { get; set; }
    
    [ObservableProperty]
    public partial int TotalLoanCount { get; set; }
    
    [ObservableProperty]
    public partial int TotalInstallmentCount { get; set; }
    
    [ObservableProperty]
    public partial int TotalSubscriptionCount { get; set; }
    
    [ObservableProperty]
    public partial int HiddenLoanCount { get; set; }
    
    [ObservableProperty]
    public partial int HiddenInstallmentCount { get; set; }
    
    [ObservableProperty]
    public partial int HiddenSubscriptionCount { get; set; }
    
    [ObservableProperty]
    public partial decimal SubscriptionsMonthlyTotal { get; set; }
    [ObservableProperty]
    public partial int ActiveSubscriptionCount { get; set; }
    [ObservableProperty]
    public partial int InactiveSubscriptionCount { get; set; }

    public CommitmentsViewModel(DataStore store)
    {
        _store = store;
        Recalculate();
    }

    public ObservableCollection<Commitment> Commitments => _store.Commitments;

    private void Recalculate()
    {
        LoanRows.Clear();
        InstallmentRows.Clear();
        SubscriptionRows.Clear();
        BillRows.Clear();
        
        var loans = new List<CommitmentRow>();
        var installments = new List<CommitmentRow>();
        var subscriptions = new List<CommitmentRow>();
        var bills = new List<CommitmentRow>();
        
        foreach (var commitment in _store.Commitments)
        {
            var row = new CommitmentRow(commitment, _store.Transactions, DateTime.Today);
            
            System.Diagnostics.Debug.WriteLine(
                $"LOOP {commitment.Name}: type {commitment.Type}, status {commitment.Status}, sub {commitment.IsSubscription}");

            if (commitment.IsSubscription)
            {
                subscriptions.Add(row);
                continue;
            }

            if (commitment.Status is not CommitmentStatus.Active) continue;

            if (commitment.Type is CommitmentType.Loan
                     && row.PaymentsLeft > 0)
                loans.Add(row);

            else if (commitment.Type is CommitmentType.Installment
                     && row.PaymentsLeft > 0)
                installments.Add(row);

            else if (commitment.Type is CommitmentType.Variable or CommitmentType.Fixed)
                bills.Add(row);
            
        }
        
        var sortedLoans = loans.OrderBy(r => r.PaymentsLeft).ThenBy(r => r.Commitment.Name, StringComparer.Ordinal).ToList();
        var sortedInstallments = installments.OrderBy(r => r.PaymentsLeft).ThenBy(r => r.Commitment.Name, StringComparer.Ordinal).ToList();
        var activeSubs = subscriptions.Where(r => r.Commitment.Status is CommitmentStatus.Active).OrderBy(r => r.NextDueDate).ThenBy(r => r.Commitment.Name, StringComparer.Ordinal).ToList();
        var allSubs = subscriptions.OrderBy(r => r.Commitment.Status).ThenBy(r => r.NextDueDate).ThenBy(r => r.Commitment.Name, StringComparer.Ordinal).ToList();
        var sortedBills = bills.OrderBy(r => r.SortDate).ToList();
        
        var overview = SelectedView == CommitmentsViewMode.Overview;

        var shownLoans = overview ? sortedLoans.Take(1) : sortedLoans;
        var shownInstallments = overview ? sortedInstallments.Take(2) : sortedInstallments;
        var shownSubs = SelectedView == CommitmentsViewMode.Subscriptions ? allSubs : activeSubs.Take(3);
        
        foreach (var r in shownLoans) LoanRows.Add(r);
        foreach (var r in shownInstallments) InstallmentRows.Add(r);
        foreach (var r in shownSubs) SubscriptionRows.Add(r);
        foreach (var r in sortedBills)
        {
            BillRows.Add(r);
            System.Diagnostics.Debug.WriteLine($"BILL {r.Commitment.Name}: {r.BillState}, sort {r.SortDate:d}");
        }

        TotalLoanCount = sortedLoans.Count;
        HiddenLoanCount = sortedLoans.Count - LoanRows.Count;
        LoansMonthlyTotal = sortedLoans.Sum(r => r.Commitment.Amount);
        
        TotalInstallmentCount = sortedInstallments.Count;
        HiddenInstallmentCount  = sortedInstallments.Count - InstallmentRows.Count;
        InstallmentsMonthlyTotal = sortedInstallments.Sum(r => r.Commitment.Amount);
        
        TotalSubscriptionCount = allSubs.Count;
        HiddenSubscriptionCount = allSubs.Count - SubscriptionRows.Count;
        ActiveSubscriptionCount = activeSubs.Count;
        InactiveSubscriptionCount = subscriptions.Count - activeSubs.Count;
        SubscriptionsMonthlyTotal = subscriptions.Sum(r => r.MonthlyEquivalent);
    }

    [RelayCommand]
    private void ShowView(CommitmentsViewMode mode)
    {
        SelectedView = mode;
    }

    partial void OnSelectedViewChanged(CommitmentsViewMode value) => Recalculate();

    [RelayCommand]
    private void AddCommitment()
    {
        var newCommitment = new Commitment
        {
            Name = "Subscription",
            Type = CommitmentType.Fixed,
            IsSubscription = true,
            InstallmentCount = 5,
            PaymentsAlreadyMade = 3,
            Category = "Emergency"
        };
        _store.Commitments.Add(newCommitment);
        _store.Save();
        Recalculate();
    }

    [RelayCommand]
    private void RemoveCommitment(Commitment? commitment)
    {
        if (commitment is null) return;
        
        _store.Commitments.Remove(commitment);
        _store.Save();
        Recalculate();
    }

    [RelayCommand]
    private void MarkPaid(CommitmentRow row)
    {
        if (row.Commitment.Type is CommitmentType.Variable)
        {
            row.EnteredAmount = row.Commitment.Amount.ToString("0.##", CultureInfo.InvariantCulture);
            row.IsEnteringAmount = true;
            return;
        }
        
        AddBillPayment(row, row.Commitment.Amount);
    }

    [RelayCommand]
    private void ConfirmPaid(CommitmentRow row)
    {
        if (!decimal.TryParse(row.EnteredAmount, out decimal amount) || amount <= 0)
            return;
        
        AddBillPayment(row, amount);
    }
    
    [RelayCommand]
    private void CancelPaid(CommitmentRow row) => row.IsEnteringAmount = false;

    private void AddBillPayment(CommitmentRow row, decimal amount)
    {
        var transaction = new Transaction
        {
            TransactionName = row.Commitment.Name,
            Date = DateTime.Today,
            Amount = amount,
            Category = row.Commitment.Category,
            CommitmentId = row.Commitment.Id,
        };
        
        _store.Transactions.Add(transaction);
        Recalculate();
    }
}