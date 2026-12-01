namespace final_project.Services
{
    public enum AdminOperationResult
    {
        Succeeded,
        NotFound,
        StoreNotPending,
        StoreNotApproved,
        RejectionReasonRequired,
        ReasonTooLong,
        DuplicateCategoryName
    }
}
