import 'package:material_ui/material_ui.dart';

import '../api.dart';
import '../models.dart';
import '../theme.dart';

class ResultScreen extends StatelessWidget {
  final int attemptId;
  const ResultScreen({super.key, required this.attemptId});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Kết quả bài thi')),
      body: FutureBuilder<AttemptResult>(
        future: Api.getResult(attemptId),
        builder: (context, snap) {
          if (snap.connectionState != ConnectionState.done) return const Center(child: CircularProgressIndicator());
          if (snap.hasError) return Center(child: Text('${snap.error}', style: AppText.bodyMd));
          final r = snap.data!;
          return ListView(
            padding: const EdgeInsets.all(AppSpace.page),
            children: [
              Text(r.examTitle, style: AppText.titleMd.copyWith(color: AppColors.muted)),
              const SizedBox(height: AppSpace.md),
              _ScoreCard(result: r),
              const SizedBox(height: AppSpace.md),
              Row(children: [
                _StatTile(label: 'Đúng', value: r.correctCount, bg: AppColors.successContainer, fg: AppColors.onSuccessContainer),
                const SizedBox(width: AppSpace.sm),
                _StatTile(label: 'Sai', value: r.wrongCount, bg: AppColors.errorContainer, fg: AppColors.onErrorContainer),
                const SizedBox(width: AppSpace.sm),
                _StatTile(label: 'Bỏ qua', value: r.skippedCount, bg: AppColors.surfaceContainer, fg: AppColors.muted),
              ]),
              const SizedBox(height: AppSpace.lg),
              Text('Chi tiết từng câu', style: AppText.titleLg),
              const SizedBox(height: AppSpace.sm),
              for (final item in r.items) _ItemRow(item: item),
              const SizedBox(height: AppSpace.lg),
              OutlinedButton(onPressed: () => Navigator.of(context).pop(), child: const Text('Về danh sách đề')),
            ],
          );
        },
      ),
    );
  }
}

class _ScoreCard extends StatelessWidget {
  final AttemptResult result;
  const _ScoreCard({required this.result});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(AppSpace.lg),
      decoration: BoxDecoration(
        color: AppColors.surface,
        border: Border.all(color: AppColors.outline),
        borderRadius: BorderRadius.circular(AppRadius.lg),
      ),
      child: Column(children: [
        Text('Số câu đúng', style: AppText.bodyMd.copyWith(color: AppColors.muted)),
        const SizedBox(height: AppSpace.xs),
        Text('${result.correctCount}/${result.total}', style: AppText.headlineLg.copyWith(fontSize: 32, height: 40 / 32)),
        const SizedBox(height: AppSpace.sm),
        Text('Điểm Reading quy đổi ≈ ${result.score}/495', style: AppText.titleMd.copyWith(color: AppColors.primary)),
      ]),
    );
  }
}

class _StatTile extends StatelessWidget {
  final String label;
  final int value;
  final Color bg;
  final Color fg;
  const _StatTile({required this.label, required this.value, required this.bg, required this.fg});

  @override
  Widget build(BuildContext context) {
    return Expanded(
      child: Container(
        padding: const EdgeInsets.symmetric(vertical: AppSpace.md),
        decoration: BoxDecoration(color: bg, borderRadius: BorderRadius.circular(AppRadius.md)),
        child: Column(children: [
          Text('$value', style: AppText.headlineMd.copyWith(color: fg)),
          Text(label, style: AppText.labelMd.copyWith(color: fg)),
        ]),
      ),
    );
  }
}

class _ItemRow extends StatelessWidget {
  final ResultItem item;
  const _ItemRow({required this.item});

  @override
  Widget build(BuildContext context) {
    final (icon, color, text) = switch (item.status) {
      'correct' => (Icons.check_circle, AppColors.success, 'Đúng · chọn ${item.selectedLabel}'),
      'wrong' => (Icons.cancel, AppColors.error, 'Sai · chọn ${item.selectedLabel}, đáp án ${item.correctLabel}'),
      _ => (Icons.remove_circle_outline, AppColors.muted, 'Bỏ qua · đáp án ${item.correctLabel}'),
    };
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 12),
      decoration: const BoxDecoration(border: Border(bottom: BorderSide(color: AppColors.outline))),
      child: Row(children: [
        Icon(icon, color: color, size: 20),
        const SizedBox(width: 12),
        SizedBox(width: 92, child: Text('Câu ${item.number}', style: AppText.titleMd)),
        Expanded(child: Text(text, style: AppText.bodyMd)),
        Text('Part ${item.part}', style: AppText.labelMd),
      ]),
    );
  }
}
