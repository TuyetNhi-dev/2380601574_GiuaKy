import 'package:material_ui/material_ui.dart';

import '../api.dart';
import '../models.dart';
import '../theme.dart';
import 'take_screen.dart';

class ExamListScreen extends StatefulWidget {
  const ExamListScreen({super.key});

  @override
  State<ExamListScreen> createState() => _ExamListScreenState();
}

class _ExamListScreenState extends State<ExamListScreen> {
  late Future<List<StudentExam>> _exams = Api.getExams();

  Future<void> _reload() {
    final exams = Api.getExams();
    setState(() {
      _exams = exams;
    });
    return exams;
  }

  Future<void> _open(StudentExam exam) async {
    try {
      final attemptId = exam.inProgressAttemptId ?? await Api.start(exam.id);
      if (!mounted) return;
      await Navigator.of(context).push(MaterialPageRoute(builder: (_) => TakeScreen(attemptId: attemptId)));
      _reload();
    } on ApiException catch (e) {
      if (mounted && !e.unauthorized) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Danh sách đề thi')),
      body: FutureBuilder<List<StudentExam>>(
        future: _exams,
        builder: (context, snap) {
          if (snap.connectionState != ConnectionState.done) return const Center(child: CircularProgressIndicator());
          if (snap.hasError) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(AppSpace.page),
                child: Column(mainAxisSize: MainAxisSize.min, children: [
                  Text('${snap.error}', textAlign: TextAlign.center, style: AppText.bodyMd),
                  const SizedBox(height: AppSpace.md),
                  OutlinedButton(onPressed: _reload, child: const Text('Thử lại')),
                ]),
              ),
            );
          }
          final exams = snap.data!;
          if (exams.isEmpty) {
            return Center(child: Text('Chưa có đề thi nào được xuất bản.', style: AppText.bodyMd.copyWith(color: AppColors.muted)));
          }
          return RefreshIndicator(
            onRefresh: _reload,
            child: ListView.separated(
              padding: const EdgeInsets.all(AppSpace.page),
              itemCount: exams.length,
              separatorBuilder: (_, _) => const SizedBox(height: AppSpace.md),
              itemBuilder: (_, i) => _ExamCard(exam: exams[i], onOpen: () => _open(exams[i])),
            ),
          );
        },
      ),
    );
  }
}

class _ExamCard extends StatelessWidget {
  final StudentExam exam;
  final VoidCallback onOpen;
  const _ExamCard({required this.exam, required this.onOpen});

  @override
  Widget build(BuildContext context) {
    final (label, bg, fg) = exam.inProgressAttemptId != null
        ? ('Đang làm', AppColors.accentContainer, AppColors.onAccentContainer)
        : exam.lastAttemptId != null
            ? ('Đã làm – ${exam.lastCorrect}/${exam.lastTotal}', AppColors.successContainer, AppColors.onSuccessContainer)
            : ('Chưa làm', AppColors.surfaceContainer, AppColors.muted);
    final action = exam.inProgressAttemptId != null
        ? 'Tiếp tục làm bài'
        : exam.lastAttemptId != null
            ? 'Làm lại'
            : 'Bắt đầu thi';

    return Container(
      padding: const EdgeInsets.all(AppSpace.md),
      decoration: BoxDecoration(
        color: AppColors.surface,
        border: Border.all(color: AppColors.outline),
        borderRadius: BorderRadius.circular(AppRadius.lg),
      ),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Expanded(child: Text(exam.title, style: AppText.titleMd)),
          const SizedBox(width: AppSpace.sm),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
            decoration: BoxDecoration(color: bg, borderRadius: BorderRadius.circular(999)),
            child: Text(label, style: AppText.labelMd.copyWith(color: fg)),
          ),
        ]),
        const SizedBox(height: AppSpace.sm),
        Row(children: [
          const Icon(Icons.help_outline, size: 16, color: AppColors.muted),
          const SizedBox(width: AppSpace.xs),
          Text('${exam.questionCount} câu', style: AppText.bodyMd.copyWith(color: AppColors.muted)),
          const SizedBox(width: AppSpace.md),
          const Icon(Icons.schedule, size: 16, color: AppColors.muted),
          const SizedBox(width: AppSpace.xs),
          Text('${exam.durationMinutes} phút', style: AppText.bodyMd.copyWith(color: AppColors.muted)),
        ]),
        const SizedBox(height: AppSpace.md),
        SizedBox(width: double.infinity, child: FilledButton(onPressed: onOpen, child: Text(action))),
      ]),
    );
  }
}
