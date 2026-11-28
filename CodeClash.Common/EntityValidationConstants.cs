namespace CodeClash.Common;

public static class EntityValidationConstants
{
    public static class Competition
    {
        public const int TitleMinLength = 3;
        public const int TitleMaxLength = 100;

        public const int DescriptionMinLength = 10;
        public const int DescriptionMaxLength = 1000;

        public const int MinTeamMembersCount = 1;
        public const int MaxTeamMembersCount = 10;
    }

    public static class Team
    {
        public const int NameMinLength = 2;
        public const int NameMaxLength = 60;

        public const int MentorNameMinLength = 3;
        public const int MentorNameMaxLength = 80;

        public const int EmailMaxLength = 100;
    }

    public static class TeamMember
    {
        public const int FullNameMinLength = 3;
        public const int FullNameMaxLength = 100;

        public const int SchoolOrUniversityMaxLength = 120;
    }

    public static class ProjectSubmission
    {
        public const int TitleMinLength = 3;
        public const int TitleMaxLength = 120;

        public const int UrlMaxLength = 250;

        public const int MinScore = 0;
        public const int MaxScore = 100;
    }

    public static class JudgeReview
    {
        public const int CommentMinLength = 5;
        public const int CommentMaxLength = 1000;

        public const int MinPoints = 0;
        public const int MaxPoints = 100;
    }
}