import 'package:material_ui/material_ui.dart';

import '../models.dart';
import '../theme.dart';

/// Lưới số câu; trả về chỉ số câu được chọn (hoặc null nếu đóng).
Future<int?> showQuestionGrid(BuildContext context, List<AttemptQuestion> questions, int current) {
  return showModalBottomSheet<int>(
    context: context,
    showDragHandle: true,
    isScrollControlled: true,
    backgroundColor: AppColors.surface,
    builder: (context) {
      final answered = questions.where((q) => q.selectedLabel != null).length;
      return SafeArea(
        child: ConstrainedBox(
          constraints: BoxConstraints(maxHeight: MediaQuery.of(context).size.height * 0.7),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(AppSpace.page, 0, AppSpace.page, AppSpace.page),
            child: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text('Danh sách câu hỏi', style: AppText.titleLg),
              const SizedBox(height: AppSpace.xs),
              Text('Đã làm $answered/${questions.length}', style: AppText.bodyMd.copyWith(color: AppColors.muted)),
              const SizedBox(height: AppSpace.md),
              Flexible(
                child: GridView.builder(
                  shrinkWrap: true,
                  itemCount: questions.length,
                  gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(
                      maxCrossAxisExtent: 56, mainAxisSpacing: AppSpace.sm, crossAxisSpacing: AppSpace.sm),
                  itemBuilder: (_, i) {
                    final done = questions[i].selectedLabel != null;
                    final isCurrent = i == current;
                    return Material(
                      color: done ? AppColors.primary : AppColors.surface,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(AppRadius.sm),
                        side: BorderSide(
                            color: isCurrent ? AppColors.accent : (done ? AppColors.primary : AppColors.outline),
                            width: isCurrent ? 2 : 1),
                      ),
                      child: InkWell(
                        borderRadius: BorderRadius.circular(AppRadius.sm),
                        onTap: () => Navigator.of(context).pop(i),
                        child: Center(
                          child: Text('${questions[i].number}',
                              style: AppText.labelLg.copyWith(color: done ? AppColors.onPrimary : AppColors.onSurface)),
                        ),
                      ),
                    );
                  },
                ),
              ),
            ]),
          ),
        ),
      );
    },
  );
}
