/// DTO trả về từ StudentExamAppService (backend ABP).
class StudentExam {
  final int id;
  final String title;
  final int questionCount;
  final int durationMinutes;
  final int? inProgressAttemptId;
  final int? lastAttemptId;
  final int? lastCorrect;
  final int? lastTotal;

  StudentExam.fromJson(Map<String, dynamic> j)
      : id = j['id'],
        title = j['title'],
        questionCount = j['questionCount'],
        durationMinutes = j['durationMinutes'],
        inProgressAttemptId = j['inProgressAttemptId'],
        lastAttemptId = j['lastAttemptId'],
        lastCorrect = j['lastCorrect'],
        lastTotal = j['lastTotal'];
}

class AttemptOption {
  /// Nhãn gốc, gửi lên server khi chọn.
  final String label;

  /// Nhãn A–D hiển thị sau khi hoán vị.
  final String displayLabel;
  final String content;

  AttemptOption.fromJson(Map<String, dynamic> j)
      : label = j['label'],
        displayLabel = j['displayLabel'],
        content = j['content'] ?? '';
}

class AttemptQuestion {
  final int questionId;
  final int number;
  final int part;
  final int? groupId;
  final String content;
  final String? hint;
  String? selectedLabel;
  final List<AttemptOption> options;

  AttemptQuestion.fromJson(Map<String, dynamic> j)
      : questionId = j['questionId'],
        number = j['number'],
        part = j['part'],
        groupId = j['groupId'],
        content = j['content'] ?? '',
        hint = j['hint'],
        selectedLabel = j['selectedLabel'],
        options = (j['options'] as List).map((o) => AttemptOption.fromJson(o)).toList();
}

class Attempt {
  final int attemptId;
  final String examTitle;
  final bool isSubmitted;
  final int remainingSeconds;
  final Map<int, String> passages; // groupId -> đoạn văn
  final List<AttemptQuestion> questions;

  Attempt.fromJson(Map<String, dynamic> j)
      : attemptId = j['attemptId'],
        examTitle = j['examTitle'],
        isSubmitted = j['isSubmitted'],
        remainingSeconds = j['remainingSeconds'],
        passages = {for (final p in j['passages'] as List) p['id'] as int: p['passageText'] ?? ''},
        questions = (j['questions'] as List).map((q) => AttemptQuestion.fromJson(q)).toList();
}

class ResultItem {
  final int number;
  final int part;
  final String? selectedLabel;
  final String? correctLabel;

  /// correct | wrong | skipped
  final String status;

  ResultItem.fromJson(Map<String, dynamic> j)
      : number = j['number'],
        part = j['part'],
        selectedLabel = j['selectedLabel'],
        correctLabel = j['correctLabel'],
        status = j['status'];
}

class AttemptResult {
  final String examTitle;
  final int total;
  final int correctCount;
  final int wrongCount;
  final int skippedCount;
  final int score;
  final List<ResultItem> items;

  AttemptResult.fromJson(Map<String, dynamic> j)
      : examTitle = j['examTitle'],
        total = j['total'],
        correctCount = j['correctCount'],
        wrongCount = j['wrongCount'],
        skippedCount = j['skippedCount'],
        score = j['score'],
        items = (j['items'] as List).map((i) => ResultItem.fromJson(i)).toList();
}
