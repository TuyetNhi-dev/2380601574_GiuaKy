import 'package:flutter_test/flutter_test.dart';
import 'package:toeic_reading/models.dart';

void main() {
  test('Attempt.fromJson đọc đoạn văn, gợi ý và đáp án đã chọn', () {
    final a = Attempt.fromJson({
      'attemptId': 7,
      'examTitle': 'TOEIC Reading - Test 3',
      'isSubmitted': false,
      'remainingSeconds': 4500,
      'passages': [
        {'id': 3, 'rangeLabel': '131-134', 'passageText': 'Đoạn văn'}
      ],
      'questions': [
        {
          'questionId': 11,
          'number': 131,
          'part': 6,
          'groupId': 3,
          'content': null,
          'hint': 'Gợi ý',
          'selectedLabel': 'B',
          'options': [
            {'label': 'B', 'displayLabel': 'A', 'content': 'x'}
          ],
        }
      ],
    });
    final q = a.questions.single;
    expect(a.passages[q.groupId], 'Đoạn văn');
    expect(q.content, '');
    expect(q.hint, 'Gợi ý');
    expect(q.selectedLabel, 'B');
    expect(q.options.single.displayLabel, 'A');
  });
}
