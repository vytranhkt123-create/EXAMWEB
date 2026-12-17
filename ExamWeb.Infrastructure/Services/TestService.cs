using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Application.DTO.Tests;
using ExamWeb.Application.IService;
using ExamWeb.Domain.DomainExceptions;
using ExamWeb.Domain.Entity.Answers;
using ExamWeb.Domain.Entity.ExamAttempts;
using ExamWeb.Domain.Entity.ExamMonitorEvents;
using ExamWeb.Domain.Entity.Questions;
using ExamWeb.Domain.Entity.Tests;
using ExamWeb.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ExamWeb.Infrastructure.Services
{
    public class TestService : ITestService
    {
        private readonly AppDbContext _dbContext;
        private readonly ICurrentUserService _currentUser;
        private readonly IAiAssistantService _aiAssistantService;

        public TestService(
            AppDbContext dbContext,
            ICurrentUserService currentUser,
            IAiAssistantService aiAssistantService)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
            _aiAssistantService = aiAssistantService;
        }

        public async Task<IReadOnlyList<TestListDto>> GetTestsAsync(string? classRoomId = null, CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Tests.AsNoTracking();

            var cleanClassRoomId = NormalizeClassRoomId(classRoomId);
            if (cleanClassRoomId != null)
            {
                query = query.Where(test => test.OnlineClassRoomId == cleanClassRoomId);
            }

            if (_currentUser.IsStudent && _currentUser.AccountId.HasValue)
            {
                var accountId = _currentUser.AccountId.Value;
                query = query.Where(test =>
                    (test.OnlineClassRoomId != null &&
                        _dbContext.ClassRoomMembers.Any(member =>
                            member.RoomId == test.OnlineClassRoomId && member.AccountId == accountId)) ||
                    (test.OnlineClassRoomId == null &&
                        _dbContext.TestStudentAccesses.Any(access =>
                            access.TestId == test.Id && access.AccountId == accountId)));
            }

            var tests = await query
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            return tests.Select(MapList).ToList();
        }

        public async Task<IReadOnlyList<ExamAttemptDto>> GetAttemptsAsync(string testId, CancellationToken cancellationToken = default)
        {
            var attempts = await _dbContext.ExamAttempts
                .AsNoTracking()
                .Where(x => x.TestId == testId)
                .OrderByDescending(x => x.SubmittedAt)
                .Select(x => new ExamAttemptDto
                {
                    Id = x.Id,
                    TestId = x.TestId,
                    AccountId = x.AccountId,
                    MonitoringSessionId = x.MonitoringSessionId,
                    TestName = x.TestName,
                    StudentName = x.StudentName,
                    Score = x.Score,
                    ScoreTotal = x.ScoreTotal,
                    CorrectCount = x.CorrectCount,
                    QuestionCount = x.QuestionCount,
                    DurationSeconds = x.DurationSeconds,
                    IsTimeExpired = x.IsTimeExpired,
                    SubmittedAt = x.SubmittedAt
                })
                .ToListAsync(cancellationToken);

            var accountIds = attempts
                .Where(x => x.AccountId.HasValue)
                .Select(x => x.AccountId!.Value)
                .Distinct()
                .ToList();

            var accounts = accountIds.Count == 0
                ? new Dictionary<int, Domain.Entity.Accounts.Account>()
                : await _dbContext.Accounts
                    .AsNoTracking()
                    .Where(x => accountIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, cancellationToken);

            foreach (var attempt in attempts)
            {
                if (attempt.AccountId.HasValue && accounts.TryGetValue(attempt.AccountId.Value, out var account))
                {
                    attempt.Grade = account.Grade;
                    attempt.ClassName = account.ClassName;
                }
            }

            return attempts;
        }

        public async Task<ExamAttemptDetailDto?> GetAttemptDetailAsync(string testId, string attemptId, CancellationToken cancellationToken = default)
        {
            var attempt = await _dbContext.ExamAttempts
                .AsNoTracking()
                .Where(x => x.TestId == testId && x.Id == attemptId)
                .Select(x => new { x.QuestionResultsJson })
                .SingleOrDefaultAsync(cancellationToken);

            return attempt == null ? null : new ExamAttemptDetailDto
            {
                Results = attempt.QuestionResultsJson == null
                    ? null
                    : JsonSerializer.Deserialize<List<ExamAttemptQuestionDto>>(attempt.QuestionResultsJson)
            };
        }

        public async Task<IReadOnlyList<ScreenMonitorSessionDto>> GetScreenMonitorSessionsAsync(string testId, CancellationToken cancellationToken = default)
        {
            var events = await _dbContext.ExamMonitorEvents
                .AsNoTracking()
                .Where(x => x.TestId == testId)
                .OrderByDescending(x => x.CreatedAt)
                .Take(300)
                .ToListAsync(cancellationToken);

            var activeCutoff = DateTime.UtcNow.AddMinutes(-2);

            return events
                .GroupBy(x => x.SessionId)
                .Select(group =>
                {
                    var orderedEvents = group.OrderByDescending(x => x.CreatedAt).ToList();
                    var latest = orderedEvents[0];
                    var latestImage = orderedEvents.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.ImageDataUrl));

                    return new ScreenMonitorSessionDto
                    {
                        TestId = latest.TestId,
                        TestName = latest.TestName,
                        SessionId = latest.SessionId,
                        StudentName = latest.StudentName,
                        LastEventType = latest.EventType,
                        LastMessage = latest.Message,
                        LastImageDataUrl = latestImage?.ImageDataUrl,
                        LastSeenAt = latest.CreatedAt,
                        EventCount = orderedEvents.Count,
                        IsActive = latest.CreatedAt >= activeCutoff && latest.EventType != "ScreenShareStopped",
                        Events = orderedEvents.Take(12).Select(MapScreenMonitorEvent).ToList()
                    };
                })
                .OrderByDescending(x => x.LastSeenAt)
                .ToList();
        }

        public async Task<TestDetailDto?> GetTestAsync(string testId, CancellationToken cancellationToken = default)
        {
            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return null;
            }

            var assignedStudentIds = await GetAssignedStudentIdsAsync(testId, cancellationToken);
            return MapDetail(test, assignedStudentIds);
        }

        public async Task<TestTakeDto?> GetTestForTakingAsync(string testId, CancellationToken cancellationToken = default)
        {
            await EnsureStudentAccessAsync(testId, "Bạn không được phép làm đề thi này", cancellationToken);

            var test = await LoadTestAsync(testId, true, cancellationToken);
            return test == null ? null : MapTake(test);
        }

        public async Task<TestPracticeDto?> GetTestForPracticeAsync(string testId, CancellationToken cancellationToken = default)
        {
            await EnsureStudentAccessAsync(testId, "Bạn không được phép luyện tập đề thi này", cancellationToken);

            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return null;
            }

            if (!test.AllowPracticeMode)
            {
                throw new DomainException("Đề thi này không cho phép chế độ luyện tập");
            }

            return MapPractice(test);
        }

        public async Task<TestDetailDto> CreateTestAsync(CreateTestRequest request, CancellationToken cancellationToken = default)
        {
            var classRoomId = NormalizeClassRoomId(request.ClassRoomId);
            await EnsureClassRoomExistsAsync(classRoomId, cancellationToken);

            var test = new Test(request.TestName, request.DurationMinutes, request.AllowPracticeMode, classRoomId);
            _dbContext.Tests.Add(test);
            await _dbContext.SaveChangesAsync(cancellationToken);
            var assignedStudentIds = await ResolveAssignedStudentIdsAsync(classRoomId, request.AssignedStudentIds, cancellationToken);
            await ReplaceAssignedStudentsAsync(test.Id, assignedStudentIds, cancellationToken);
            var savedAssignedStudentIds = await GetAssignedStudentIdsAsync(test.Id, cancellationToken);
            return MapDetail(test, savedAssignedStudentIds);
        }

        public async Task<TestDetailDto?> UpdateTestAsync(string testId, UpdateTestRequest request, CancellationToken cancellationToken = default)
        {
            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return null;
            }

            test.ChangeTestName(request.TestName);
            if (request.ClassRoomId != null)
            {
                var classRoomId = NormalizeClassRoomId(request.ClassRoomId);
                await EnsureClassRoomExistsAsync(classRoomId, cancellationToken);
                test.ChangeOnlineClassRoom(classRoomId);
            }
            test.ChangeDurationMinutes(request.DurationMinutes);
            test.ChangeAllowPracticeMode(request.AllowPracticeMode);
            test.UpdateTestSummary();
            await ReplaceAssignedStudentsAsync(testId, request.AssignedStudentIds, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            var assignedStudentIds = await GetAssignedStudentIdsAsync(testId, cancellationToken);
            return MapDetail(test, assignedStudentIds);
        }

        public async Task<bool> DeleteTestAsync(string testId, CancellationToken cancellationToken = default)
        {
            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return false;
            }

            var accessRows = await _dbContext.TestStudentAccesses
                .Where(x => x.TestId == testId)
                .ToListAsync(cancellationToken);
            _dbContext.TestStudentAccesses.RemoveRange(accessRows);
            _dbContext.Tests.Remove(test);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<QuestionDto?> AddQuestionAsync(string testId, SaveQuestionRequest request, CancellationToken cancellationToken = default)
        {
            var questions = await AddQuestionsAsync(testId, [request], cancellationToken);
            return questions?.Single();
        }

        public async Task<IReadOnlyList<QuestionDto>?> AddQuestionsAsync(
            string testId,
            IReadOnlyList<SaveQuestionRequest> requests,
            CancellationToken cancellationToken = default)
        {
            if (requests.Count == 0)
            {
                throw new DomainException("Cần ít nhất một câu hỏi");
            }

            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return null;
            }

            var questionOrderIndex = test.Questions.Count == 0
                ? 0
                : test.Questions.Max(x => x.OrderIndex) + 1;
            var questions = new List<QuestionDto>(requests.Count);
            foreach (var request in requests)
            {
                ValidateQuestionRequest(request);
                var questionType = ParseQuestionType(request.QuestionType);
                var question = test.AddQuestion(request.Content, request.Score, questionOrderIndex++, questionType, request.ImageUrl);
                AddAnswers(question, request.Answers ?? new List<SaveAnswerRequest>(), questionType);
                questions.Add(MapQuestion(question));
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return questions;
        }

        public async Task<QuestionDto?> UpdateQuestionAsync(string testId, string questionId, SaveQuestionRequest request, CancellationToken cancellationToken = default)
        {
            ValidateQuestionRequest(request);

            var test = await LoadTestAsync(testId, true, cancellationToken);
            var question = test?.Questions.FirstOrDefault(x => x.Id == questionId);
            if (test == null || question == null)
            {
                return null;
            }

            question.ChangeContent(request.Content);
            question.ChangeQuestionType(ParseQuestionType(request.QuestionType));
            question.ChangeImageUrl(request.ImageUrl);
            question.ChangeScore(request.Score);
            var existingAnswers = question.Answers.ToList();
            _dbContext.Answers.RemoveRange(existingAnswers);
            question.ClearAnswers();
            AddAnswers(question, request.Answers ?? new List<SaveAnswerRequest>(), question.QuestionType);
            test.UpdateTestSummary();
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MapQuestion(question);
        }

        public async Task<bool> DeleteQuestionAsync(string testId, string questionId, CancellationToken cancellationToken = default)
        {
            var test = await LoadTestAsync(testId, true, cancellationToken);
            var question = test?.Questions.FirstOrDefault(x => x.Id == questionId);
            if (test == null || question == null)
            {
                return false;
            }

            test.DeleteQuestion(questionId);
            _dbContext.Questions.Remove(question);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<SubmitTestResponse?> SubmitTestAsync(string testId, SubmitTestRequest request, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsStudent || !_currentUser.AccountId.HasValue)
            {
                throw new DomainException("Chỉ học sinh mới được nộp bài");
            }

            await EnsureStudentAccessAsync(testId, "Bạn không được phép nộp đề thi này", cancellationToken);

            var account = await _dbContext.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == _currentUser.AccountId.Value, cancellationToken);

            if (account == null)
            {
                throw new DomainException("Tài khoản không hợp lệ");
            }

            var test = await LoadTestAsync(testId, true, cancellationToken);
            if (test == null)
            {
                return null;
            }

            var submittedAnswers = request.Answers ?? new List<SubmitAnswerRequest>();
            var submittedAnswerByQuestion = submittedAnswers
                .GroupBy(x => x.QuestionId)
                .ToDictionary(x => x.Key, x => x.Last());

            var studentName = account.DisplayName;

            var response = new SubmitTestResponse
            {
                TestId = test.Id,
                MonitoringSessionId = request.MonitoringSessionId,
                StudentName = studentName,
                ScoreTotal = test.ScoreTotal,
                QuestionCount = test.QuestionCount,
                DurationSeconds = request.DurationSeconds,
                IsTimeExpired = request.IsTimeExpired
            };

            var questionResults = new List<ExamAttemptQuestionDto>();
            foreach (var question in test.Questions.OrderBy(x => x.OrderIndex))
            {
                submittedAnswerByQuestion.TryGetValue(question.Id, out var submittedAnswer);
                var isFillBlank = question.QuestionType == QuestionType.FillInTheBlank;
                var selectedAnswerText = submittedAnswer?.AnswerText?.Trim();
                var selectedAnswerIds = GetSelectedAnswerIds(submittedAnswer?.AnswerIds, submittedAnswer?.AnswerId);
                var answers = question.Answers.OrderBy(x => x.OrderIndex).ToList();
                var correctAnswers = answers.Where(x => x.IsCorrect).ToList();
                var selectedAnswers = answers.Where(x => selectedAnswerIds.Contains(x.Id)).ToList();
                var isCorrect = isFillBlank
                    ? AnswerGrading.MatchesText(selectedAnswerText, correctAnswers.Select(x => x.Content))
                    : AnswerGrading.MatchesChoices(selectedAnswerIds, correctAnswers.Select(x => x.Id));
                var earned = isCorrect ? question.Score : 0;

                response.Score += earned;
                if (isCorrect)
                {
                    response.CorrectCount++;
                }

                var correctAnswerTexts = correctAnswers.Select(x => x.Content).ToList();
                questionResults.Add(new ExamAttemptQuestionDto
                {
                    QuestionContent = question.Content,
                    QuestionImageUrl = question.ImageUrl,
                    SelectedAnswers = isFillBlank
                        ? (string.IsNullOrWhiteSpace(selectedAnswerText) ? new() : new() { selectedAnswerText })
                        : selectedAnswers.Select(x => x.Content).ToList(),
                    CorrectAnswers = correctAnswerTexts,
                    IsAnswered = isFillBlank ? !string.IsNullOrWhiteSpace(selectedAnswerText) : selectedAnswerIds.Count > 0,
                    IsCorrect = isCorrect,
                    ScoreEarned = earned,
                    ScorePossible = question.Score
                });

                response.Results.Add(new SubmitQuestionResultDto
                {
                    QuestionId = question.Id,
                    QuestionContent = question.Content,
                    SelectedAnswerId = isFillBlank ? null : selectedAnswers.FirstOrDefault()?.Id,
                    SelectedAnswerIds = isFillBlank ? new() : selectedAnswers.Select(x => x.Id).ToList(),
                    SelectedAnswerText = isFillBlank ? selectedAnswerText : selectedAnswers.FirstOrDefault()?.Content,
                    CorrectAnswerId = correctAnswers.FirstOrDefault()?.Id,
                    CorrectAnswerIds = isFillBlank ? new() : correctAnswers.Select(x => x.Id).ToList(),
                    CorrectAnswerText = correctAnswers.FirstOrDefault()?.Content,
                    CorrectAnswerTexts = correctAnswerTexts,
                    IsCorrect = isCorrect,
                    ScoreEarned = earned
                });
            }

            var attempt = new ExamAttempt(
                test.Id,
                test.TestName,
                account.Id,
                studentName,
                response.Score,
                response.ScoreTotal,
                response.CorrectCount,
                response.QuestionCount,
                request.MonitoringSessionId,
                request.DurationSeconds,
                request.IsTimeExpired,
                JsonSerializer.Serialize(questionResults));

            _dbContext.ExamAttempts.Add(attempt);
            await _dbContext.SaveChangesAsync(cancellationToken);
            response.SubmittedAt = attempt.SubmittedAt;

            return response;
        }

        public async Task<string> ExplainQuestionAsync(
            string testId,
            string questionId,
            ExplainQuestionRequest request,
            CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsStudent || !_currentUser.AccountId.HasValue)
            {
                throw new DomainException("Chỉ học sinh mới được sử dụng trợ giảng AI");
            }

            await EnsureStudentAccessAsync(testId, "Bạn không được phép luyện tập đề thi này", cancellationToken);

            var selectedAnswerIds = GetSelectedAnswerIds(request.SelectedAnswerIds, request.SelectedAnswerId);
            if (selectedAnswerIds.Count == 0)
            {
                throw new DomainException("Cần chọn đáp án trước khi yêu cầu giải thích");
            }

            var test = await LoadTestAsync(testId, false, cancellationToken);
            if (test == null)
            {
                throw new DomainException("Không tìm thấy đề thi");
            }

            if (!test.AllowPracticeMode)
            {
                throw new DomainException("Đề thi này không cho phép chế độ luyện tập");
            }

            var question = test.Questions.FirstOrDefault(x => x.Id == questionId);
            if (question == null)
            {
                throw new DomainException("Không tìm thấy câu hỏi");
            }

            var selectedAnswers = question.Answers.Where(x => selectedAnswerIds.Contains(x.Id)).ToList();
            if (question.QuestionType == QuestionType.FillInTheBlank || selectedAnswers.Count != selectedAnswerIds.Count)
            {
                throw new DomainException("Đáp án học sinh chọn không hợp lệ");
            }

            var correctAnswers = question.Answers.Where(x => x.IsCorrect).ToList();
            if (correctAnswers.Count == 0)
            {
                throw new DomainException("Câu hỏi chưa có đáp án đúng");
            }

            if (AnswerGrading.MatchesChoices(selectedAnswerIds, correctAnswers.Select(x => x.Id)))
            {
                throw new DomainException("Chỉ giải thích khi câu trả lời chưa chính xác");
            }

            return await _aiAssistantService.GetExplanationAsync(
                question.Content,
                string.Join("\n", selectedAnswers.OrderBy(x => x.OrderIndex).Select(x => x.Content)),
                string.Join("\n", correctAnswers.OrderBy(x => x.OrderIndex).Select(x => x.Content)),
                cancellationToken);
        }

        public async Task<ScreenMonitorEventDto?> RecordScreenMonitorEventAsync(string testId, ScreenMonitorEventRequest request, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsStudent || !_currentUser.AccountId.HasValue)
            {
                throw new DomainException("Chỉ học sinh mới được ghi nhận theo dõi");
            }

            await EnsureStudentAccessAsync(testId, "Bạn không được phép theo dõi đề thi này", cancellationToken);

            var account = await _dbContext.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == _currentUser.AccountId.Value, cancellationToken);

            if (account == null)
            {
                throw new DomainException("Tài khoản không hợp lệ");
            }

            var test = await _dbContext.Tests
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == testId, cancellationToken);

            if (test == null)
            {
                return null;
            }

            ValidateScreenMonitorEventRequest(request);

            var monitorEvent = new ExamMonitorEvent(
                test.Id,
                test.TestName,
                request.SessionId,
                account.DisplayName,
                request.EventType,
                request.Message,
                request.ImageDataUrl);

            _dbContext.ExamMonitorEvents.Add(monitorEvent);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return MapScreenMonitorEvent(monitorEvent);
        }

        private async Task<bool> HasStudentAccessAsync(string testId, CancellationToken cancellationToken)
        {
            if (_currentUser.IsTeacher)
            {
                return true;
            }

            if (!_currentUser.IsStudent || !_currentUser.AccountId.HasValue)
            {
                return false;
            }

            var test = await _dbContext.Tests
                .AsNoTracking()
                .Where(x => x.Id == testId)
                .Select(x => new { x.OnlineClassRoomId })
                .FirstOrDefaultAsync(cancellationToken);

            if (test == null)
            {
                return false;
            }

            var accountId = _currentUser.AccountId.Value;
            if (!string.IsNullOrWhiteSpace(test.OnlineClassRoomId))
            {
                return await _dbContext.ClassRoomMembers
                    .AsNoTracking()
                    .AnyAsync(
                        member => member.RoomId == test.OnlineClassRoomId && member.AccountId == accountId,
                        cancellationToken);
            }

            return await _dbContext.TestStudentAccesses
                .AsNoTracking()
                .AnyAsync(
                    access => access.TestId == testId && access.AccountId == accountId,
                    cancellationToken);
        }

        private async Task EnsureStudentAccessAsync(string testId, string message, CancellationToken cancellationToken)
        {
            if (!await HasStudentAccessAsync(testId, cancellationToken))
            {
                throw new ForbiddenDomainException(message);
            }
        }

        private static string? NormalizeClassRoomId(string? classRoomId)
        {
            return string.IsNullOrWhiteSpace(classRoomId) ? null : classRoomId.Trim();
        }

        private async Task EnsureClassRoomExistsAsync(string? classRoomId, CancellationToken cancellationToken)
        {
            if (classRoomId == null)
            {
                return;
            }

            var exists = await _dbContext.OnlineClassRooms
                .AsNoTracking()
                .AnyAsync(x => x.Id == classRoomId, cancellationToken);

            if (!exists)
            {
                throw new DomainException("KhÃ³a há»c khÃ´ng tá»“n táº¡i");
            }
        }

        private async Task<IReadOnlyList<int>> ResolveAssignedStudentIdsAsync(
            string? classRoomId,
            IReadOnlyCollection<int>? requestedStudentIds,
            CancellationToken cancellationToken)
        {
            if (requestedStudentIds?.Count > 0 || classRoomId == null)
            {
                return (requestedStudentIds ?? Array.Empty<int>()).ToList();
            }

            return await _dbContext.ClassRoomMembers
                .AsNoTracking()
                .Where(member => member.RoomId == classRoomId)
                .Join(
                    _dbContext.Accounts.AsNoTracking().Where(account => account.Role == AccountRoles.Student),
                    member => member.AccountId,
                    account => account.Id,
                    (member, account) => account.Id)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        private async Task<List<int>> GetAssignedStudentIdsAsync(string testId, CancellationToken cancellationToken)
        {
            return await _dbContext.TestStudentAccesses
                .AsNoTracking()
                .Where(x => x.TestId == testId)
                .Select(x => x.AccountId)
                .OrderBy(x => x)
                .ToListAsync(cancellationToken);
        }

        private async Task ReplaceAssignedStudentsAsync(string testId, IEnumerable<int> studentIds, CancellationToken cancellationToken)
        {
            var normalizedIds = studentIds
                .Where(x => x > 0)
                .Distinct()
                .ToList();

            if (normalizedIds.Count > 0)
            {
                var validCount = await _dbContext.Accounts
                    .CountAsync(x => normalizedIds.Contains(x.Id) && x.Role == AccountRoles.Student, cancellationToken);

                if (validCount != normalizedIds.Count)
                {
                    throw new DomainException("Danh sách học sinh không hợp lệ");
                }
            }

            var existing = await _dbContext.TestStudentAccesses
                .Where(x => x.TestId == testId)
                .ToListAsync(cancellationToken);

            _dbContext.TestStudentAccesses.RemoveRange(existing);

            foreach (var studentId in normalizedIds)
            {
                _dbContext.TestStudentAccesses.Add(new TestStudentAccess(testId, studentId));
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        private async Task<Test?> LoadTestAsync(string testId, bool track, CancellationToken cancellationToken)
        {
            var query = _dbContext.Tests
                .Include(x => x.Questions)
                .ThenInclude(x => x.Answers)
                .AsQueryable();

            if (!track)
            {
                query = query.AsNoTracking();
            }

            return await query.FirstOrDefaultAsync(x => x.Id == testId, cancellationToken);
        }

        private static void ValidateQuestionRequest(SaveQuestionRequest request)
        {
            if (request is null || string.IsNullOrWhiteSpace(request.Content))
            {
                throw new DomainException("Câu hỏi phải có nội dung");
            }

            var answers = request.Answers ?? new List<SaveAnswerRequest>();
            var questionType = ParseQuestionType(request.QuestionType);

            if (request.Score <= 0)
            {
                throw new DomainException("Điểm câu hỏi phải lớn hơn 0");
            }

            if (request.ImageUrl?.Length > 850_000)
            {
                throw new DomainException("Ảnh câu hỏi quá lớn");
            }

            if (questionType == QuestionType.FillInTheBlank)
            {
                if (answers.Count < 1 || answers.Any(x => x is null || string.IsNullOrWhiteSpace(x.Content)))
                {
                    throw new DomainException("Câu điền khuyết cần ít nhất 1 đáp án đúng");
                }

                return;
            }

            if (answers.Count < 2)
            {
                throw new DomainException("Mỗi câu hỏi cần ít nhất 2 đáp án");
            }

            if (answers.Any(x => x is null || string.IsNullOrWhiteSpace(x.Content)))
            {
                throw new DomainException("Nội dung đáp án không được bỏ trống");
            }

            if (!answers.Any(x => x.IsCorrect))
            {
                throw new DomainException("Mỗi câu trắc nghiệm cần ít nhất một đáp án đúng");
            }
        }

        private static void AddAnswers(Question question, IEnumerable<SaveAnswerRequest> answers, QuestionType questionType)
        {
            var answerList = answers.ToList();
            for (var index = 0; index < answerList.Count; index++)
            {
                var answer = answerList[index];
                question.AddAnswer(answer.Content, questionType == QuestionType.FillInTheBlank || answer.IsCorrect, index);
            }
        }

        private static QuestionType ParseQuestionType(string? questionType)
        {
            if (string.IsNullOrWhiteSpace(questionType))
            {
                return QuestionType.MultipleChoice;
            }

            return Enum.TryParse<QuestionType>(questionType.Trim(), true, out var parsed)
                ? parsed
                : throw new DomainException("Loại câu hỏi không hợp lệ");
        }

        private static HashSet<string> GetSelectedAnswerIds(List<string>? answerIds, string? legacyAnswerId)
        {
            if (answerIds != null)
            {
                return answerIds.ToHashSet(StringComparer.Ordinal);
            }

            return string.IsNullOrWhiteSpace(legacyAnswerId) ? new(StringComparer.Ordinal) : new(StringComparer.Ordinal) { legacyAnswerId };
        }

        private static void ValidateScreenMonitorEventRequest(ScreenMonitorEventRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.SessionId))
            {
                throw new DomainException("Phiên theo dõi không được bỏ trống");
            }

            if (string.IsNullOrWhiteSpace(request.EventType))
            {
                throw new DomainException("Loại sự kiện theo dõi không được bỏ trống");
            }

            if (request.ImageDataUrl?.Length > 500_000)
            {
                throw new DomainException("Ảnh theo dõi quá lớn");
            }
        }

        private static TestListDto MapList(Test test)
        {
            return new TestListDto
            {
                Id = test.Id,
                TestName = test.TestName,
                ClassRoomId = test.OnlineClassRoomId,
                DurationMinutes = test.DurationMinutes,
                AllowPracticeMode = test.AllowPracticeMode,
                QuestionCount = test.QuestionCount,
                ScoreTotal = test.ScoreTotal,
                CreatedAt = test.CreatedAt
            };
        }

        private static TestDetailDto MapDetail(Test test, IReadOnlyList<int> assignedStudentIds)
        {
            return new TestDetailDto
            {
                Id = test.Id,
                TestName = test.TestName,
                ClassRoomId = test.OnlineClassRoomId,
                DurationMinutes = test.DurationMinutes,
                AllowPracticeMode = test.AllowPracticeMode,
                QuestionCount = test.QuestionCount,
                ScoreTotal = test.ScoreTotal,
                CreatedAt = test.CreatedAt,
                AssignedStudentIds = assignedStudentIds.ToList(),
                Questions = test.Questions
                    .OrderBy(x => x.OrderIndex)
                    .Select(MapQuestion)
                    .ToList()
            };
        }

        private static QuestionDto MapQuestion(Question question)
        {
            return new QuestionDto
            {
                Id = question.Id,
                Content = question.Content,
                QuestionType = question.QuestionType.ToString(),
                ImageUrl = question.ImageUrl,
                Score = question.Score,
                Answers = question.Answers
                    .OrderBy(x => x.OrderIndex)
                    .Select(MapAnswer)
                    .ToList()
            };
        }

        private static AnswerDto MapAnswer(Answer answer)
        {
            return new AnswerDto
            {
                Id = answer.Id,
                Content = answer.Content,
                IsCorrect = answer.IsCorrect
            };
        }

        private static TestTakeDto MapTake(Test test)
        {
            return new TestTakeDto
            {
                Id = test.Id,
                TestName = test.TestName,
                DurationMinutes = test.DurationMinutes,
                AllowPracticeMode = test.AllowPracticeMode,
                QuestionCount = test.QuestionCount,
                ScoreTotal = test.ScoreTotal,
                Questions = test.Questions
                    .OrderBy(x => x.OrderIndex)
                    .Select(x => new QuestionTakeDto
                    {
                        Id = x.Id,
                        Content = x.Content,
                        QuestionType = x.QuestionType.ToString(),
                        ImageUrl = x.ImageUrl,
                        Score = x.Score,
                        Answers = x.QuestionType == QuestionType.FillInTheBlank
                            ? new List<AnswerOptionDto>()
                            : x.Answers
                                .OrderBy(a => a.OrderIndex)
                                .Select(a => new AnswerOptionDto
                                {
                                    Id = a.Id,
                                    Content = a.Content
                                })
                                .ToList()
                    })
                    .ToList()
            };
        }

        private static TestPracticeDto MapPractice(Test test)
        {
            return new TestPracticeDto
            {
                Id = test.Id,
                TestName = test.TestName,
                DurationMinutes = test.DurationMinutes,
                AllowPracticeMode = test.AllowPracticeMode,
                QuestionCount = test.QuestionCount,
                ScoreTotal = test.ScoreTotal,
                Questions = test.Questions
                    .OrderBy(x => x.OrderIndex)
                    .Select(x => new QuestionPracticeDto
                    {
                        Id = x.Id,
                        Content = x.Content,
                        QuestionType = x.QuestionType.ToString(),
                        ImageUrl = x.ImageUrl,
                        Score = x.Score,
                        Answers = x.Answers
                            .OrderBy(a => a.OrderIndex)
                            .Select(a => new PracticeAnswerOptionDto
                            {
                                Id = a.Id,
                                Content = a.Content,
                                IsCorrect = a.IsCorrect
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        private static ScreenMonitorEventDto MapScreenMonitorEvent(ExamMonitorEvent monitorEvent)
        {
            return new ScreenMonitorEventDto
            {
                Id = monitorEvent.Id,
                TestId = monitorEvent.TestId,
                TestName = monitorEvent.TestName,
                SessionId = monitorEvent.SessionId,
                StudentName = monitorEvent.StudentName,
                EventType = monitorEvent.EventType,
                Message = monitorEvent.Message,
                ImageDataUrl = monitorEvent.ImageDataUrl,
                CreatedAt = monitorEvent.CreatedAt
            };
        }
    }
}
