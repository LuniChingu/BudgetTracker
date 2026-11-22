using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using BudgetTracker.Models;
using BudgetTracker.Services;
using CommunityToolkit.Mvvm.Input;

namespace BudgetTracker.ViewModels;

public partial class CommitmentsViewModel : ObservableObject
{
    private readonly DataStore _store;

    public ObservableCollection<CommitmentRow> LoanRows { get; } = [];
    public ObservableCollection<CommitmentRow> InstallmentRows { get; } = [];
    public ObservableCollection<CommitmentRow> SubscriptionRows { get; } = [];
    public ObservableCollection<CommitmentRow> BillRows { get; } = [];
    
    [ObservableProperty]
    public partial decimal LoansMonthlyTotal { get; set; }
    //public partial decimal InstallmentsMonthlyTotal { get; set; }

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
        foreach (var commitment in _store.Commitments)
        {
            var row = new CommitmentRow(commitment, _store.Transactions, DateTime.Today);

            if (commitment is { Type: CommitmentType.Loan, Status: CommitmentStatus.Active }
                && row.PaymentsLeft > 0)
            {
                LoanRows.Add(row);
            }
            else if (commitment is {Type: CommitmentType.Installment, Status: CommitmentStatus.Active }
                && row.PaymentsLeft > 0)
            {
                InstallmentRows.Add(row);
            }
            else if (commitment.IsSubscription)
            {
                SubscriptionRows.Add(row);
            }
            else if (commitment.Type is CommitmentType.Fixed or CommitmentType.Variable )
            {
                BillRows.Add(row);
            }
        }
        
        LoansMonthlyTotal = LoanRows.Sum(r => r.Commitment.Amount);
    }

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