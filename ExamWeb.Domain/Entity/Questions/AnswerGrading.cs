namespace ExamWeb.Domain.Entity.Questions
{
    public static class AnswerGrading
    {
        public static bool MatchesChoices(HashSet<string> selectedIds, IEnumerable<string> correctIds)
        {
            return selectedIds.Count > 0 && selectedIds.SetEquals(correctIds);
        }

        public static bool MatchesText(string? submittedText, IEnumerable<string> acceptedTexts)
        {
            if (string.IsNullOrWhiteSpace(submittedText))
            {
                return false;
            }

            var normalized = NormalizeText(submittedText);
            return acceptedTexts.Any(text => NormalizeText(text) == normalized);
        }

        private static string NormalizeText(string value)
        {
            return string.Join(' ', value.Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                .ToLowerInvariant();
        }
    }
}
