using System.Collections.ObjectModel;
using System.Windows.Documents;
using CommunityToolkit.Mvvm.ComponentModel;
using BudgetTracker.Models;
using BudgetTracker.Services;
using CommunityToolkit.Mvvm.Input;

namespace BudgetTracker.ViewModels;

public enum CommitmentsViewMode { Overview, Loans, Installments, Subscriptions, Bills, Fixed }

public partial class CommitmentsViewModel : ObservableObject
{
    private readonly DataStore _store;

    public ObservableCollection<CommitmentRow> LoanRows { get; } = [];
    public ObservableCollection<CommitmentRow> InstallmentRows { get; } = [];
    public ObservableCollection<CommitmentRow> SubscriptionRows { get; } = [];
    public ObservableCollection<CommitmentRow> BillRows { get; } = [];
    public ObservableCollection<CommitmentRow> FixedRows { get; } = [];
    
    [ObservableProperty]
    public partial decimal LoansMonthlyTotal { get; set; }

    [ObservableProperty] 
    public partial CommitmentsViewMode SelectedView { get; set; } = CommitmentsViewMode.Overview;
    //public partial decimal InstallmentsMonthlyTotal { get; set; }
    
    [ObservableProperty]
    public partial int TotalLoanCount { get; set; }
    
    [ObservableProperty]
    public partial int HiddenLoanCount { get; set; }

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
        FixedRows.Clear();
        BillRows.Clear();
        
        var loans = new List<CommitmentRow>();
        
        foreach (var commitment in _store.Commitments)
        {
            var row = new CommitmentRow(commitment, _store.Transactions, DateTime.Today);

            if (commitment.IsSubscription)
                SubscriptionRows.Add(row);
            
            else if (commitment is { Type: CommitmentType.Loan, Status: CommitmentStatus.Active }
                && row.PaymentsLeft > 0)
                loans.Add(row);
            
            else if (commitment is {Type: CommitmentType.Installment, Status: CommitmentStatus.Active }
                && row.PaymentsLeft > 0)
                InstallmentRows.Add(row);
            
            else if (commitment.Type is CommitmentType.Variable)
                BillRows.Add(row);
            
            else if (commitment.Type is CommitmentType.Fixed)
                FixedRows.Add(row);
            
        }
        
        var sortedLoans = loans.OrderBy(r => r.PaymentsLeft).ThenBy(r => r.Commitment.Name, StringComparer.Ordinal).ToList();

        var shownLoans = SelectedView == CommitmentsViewMode.Overview ? sortedLoans.Take(1) : sortedLoans;
        
        foreach (var r in shownLoans) LoanRows.Add(r);
        
        TotalLoanCount = sortedLoans.Count;
        HiddenLoanCount = sortedLoans.Count - LoanRows.Count;
        LoansMonthlyTotal = LoanRows.Sum(r => r.Commitment.Amount);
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
}