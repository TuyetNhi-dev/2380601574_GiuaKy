import 'package:material_ui/material_ui.dart';

import '../models.dart';
import '../theme.dart';

/// Một câu hỏi: đoạn văn (nếu có), nội dung, gợi ý và các đáp án.
class QuestionView extends StatelessWidget {
  final AttemptQuestion question;
  final String? passage;
  final bool locked;
  final ValueChanged<String> onTapOption;

  const QuestionView({
    super.key,
    required this.question,
    required this.passage,
    required this.locked,
    required this.onTapOption,
  });

  @override
  Widget build(BuildContext context) {
    final q = question;
    final hasPassage = passage != null;
    final prompt = hasPassage
        ? (q.content.isNotEmpty ? q.content : 'Chọn đáp án đúng cho vị trí [${q.number}]:')
        : 'Chọn đáp án đúng:';

    return ListView(
      padding: const EdgeInsets.all(AppSpace.page),
      children: [
        Text('Part ${q.part} · Câu ${q.number}', style: AppText.titleMd.copyWith(color: AppColors.primary)),
        const SizedBox(height: AppSpace.md),
        Container(
          constraints: BoxConstraints(maxHeight: hasPassage ? 260 : double.infinity),
          padding: const EdgeInsets.all(AppSpace.md),
          decoration: BoxDecoration(
            color: AppColors.surfaceContainer,
            border: Border.all(color: AppColors.outline),
            borderRadius: BorderRadius.circular(AppRadius.lg),
          ),
          child: SingleChildScrollView(
            child: Text(hasPassage ? passage! : q.content, style: AppText.bodyLg),
          ),
        ),
        const SizedBox(height: AppSpace.md),
        Text(prompt, style: AppText.titleMd),
        if (q.hint != null && q.hint!.trim().isNotEmpty) ...[
          const SizedBox(height: AppSpace.xs),
          Text('Gợi ý: ${q.hint}', style: AppText.hint),
        ],
        const SizedBox(height: AppSpace.md),
        for (final o in q.options) ...[
          _OptionTile(option: o, selected: o.label == q.selectedLabel, locked: locked, onTap: () => onTapOption(o.label)),
          const SizedBox(height: 10),
        ],
        Text(
          locked ? 'Đã khóa' : q.selectedLabel != null ? 'Nhấn lại để bỏ chọn' : 'Chưa chọn đáp án',
          style: AppText.labelMd,
        ),
      ],
    );
  }
}

class _OptionTile extends StatelessWidget {
  final AttemptOption option;
  final bool selected;
  final bool locked;
  final VoidCallback onTap;
  const _OptionTile({required this.option, required this.selected, required this.locked, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return Semantics(
      selected: selected,
      button: true,
      child: Material(
        color: selected ? AppColors.primaryContainer.withValues(alpha: 0.5) : AppColors.surface,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(AppRadius.lg),
          side: BorderSide(color: selected ? AppColors.primary : AppColors.outline, width: selected ? 2 : 1),
        ),
        child: InkWell(
          borderRadius: BorderRadius.circular(AppRadius.lg),
          onTap: locked ? null : onTap,
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: 56),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: AppSpace.md, vertical: 12),
              child: Row(children: [
                Container(
                  width: 32,
                  height: 32,
                  alignment: Alignment.center,
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    color: selected ? AppColors.primary : AppColors.surface,
                    border: selected ? null : Border.all(color: AppColors.outline),
                  ),
                  child: Text(option.displayLabel,
                      style: AppText.labelLg.copyWith(color: selected ? AppColors.onPrimary : AppColors.onSurface)),
                ),
                const SizedBox(width: 12),
                Expanded(child: Text(option.content, style: AppText.bodyLg)),
                Icon(selected ? Icons.check_circle : Icons.circle_outlined,
                    size: 20, color: selected ? AppColors.primary : AppColors.muted),
              ]),
            ),
          ),
        ),
      ),
    );
  }
}
