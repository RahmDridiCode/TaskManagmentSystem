namespace TaskManagmentSystem.ViewModels
{
    public class AssignMembersViewModel
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public List<MemberSelection> Members { get; set; } = new();
    }

    public class MemberSelection
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}
