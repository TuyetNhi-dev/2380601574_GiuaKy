import 'dart:async';

import 'package:material_ui/material_ui.dart';

import '../api.dart';
import '../models.dart';
import '../theme.dart';
import '../widgets/question_grid_sheet.dart';
import '../widgets/question_view.dart';
import 'result_screen.dart';

class TakeScreen extends StatefulWidget {
  final int attemptId;
  const TakeScreen({super.key, required this.attemptId});

  @override
  State<TakeScreen> createState() => _TakeScreenState();
}

class _TakeScreenState extends State<TakeScreen> {
  Attempt? _attempt;
  String? _loadError;
  int _index = 0;
  bool _locked = false;
  late DateTime _deadline;
  Duration _left = Duration.zero;
  Timer? _timer;

  /// Các lần lưu đáp án chạy nối tiếp để server nhận đúng thứ tự chọn/bỏ chọn.
  Future<void> _saving = Future.value();

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  Future<void> _load() async {
    try {
      final attempt = await Api.getAttempt(widget.attemptId);
      if (!mounted) return;
      if (attempt.isSubmitted) return _openResult();
      // Thời gian còn lại do server tính, nên mở lại bài vẫn đếm đúng.
      _deadline = DateTime.now().add(Duration(seconds: attempt.remainingSeconds));
      setState(() => _attempt = attempt);
      _tick();
      _timer = Timer.periodic(const Duration(seconds: 1), (_) => _tick());
    } on ApiException catch (e) {
      if (mounted) setState(() => _loadError = e.message);
    }
  }

  void _tick() {
    final left = _deadline.difference(DateTime.now());
    setState(() => _left = left.isNegative ? Duration.zero : left);
    if (_left == Duration.zero && !_locked) _timeUp();
  }

  void _toggle(String label) {
    final q = _attempt!.questions[_index];
    final newLabel = q.selectedLabel == label ? null : label;
    setState(() => q.selectedLabel = newLabel);
    _saving = _saving.then((_) => Api.saveAnswer(widget.attemptId, q.questionId, newLabel)).catchError((Object e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('$e')));
    });
  }

  Future<void> _confirmSubmit() async {
    final missing = _attempt!.questions.where((q) => q.selectedLabel == null).length;
    final ok = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Xác nhận nộp bài'),
        content: Text(missing > 0
            ? 'Bạn còn $missing câu chưa làm. Bạn có chắc muốn nộp bài?'
            : 'Bạn đã làm tất cả các câu. Nộp bài ngay?'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Làm tiếp')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Nộp bài')),
        ],
      ),
    );
    if (ok == true) await _submit();
  }

  Future<void> _submit() async {
    setState(() => _locked = true);
    _timer?.cancel();
    await _saving;
    try {
      await Api.submit(widget.attemptId);
      _openResult();
    } on ApiException catch (e) {
      if (!mounted) return;
      setState(() => _locked = false);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<void> _timeUp() async {
    setState(() => _locked = true);
    _timer?.cancel();
    await _saving;
    try {
      await Api.submit(widget.attemptId);
    } on ApiException catch (_) {
      // Server cũng tự nộp bài khi hết giờ; kết quả vẫn xem được.
    }
    if (!mounted) return;
    await showDialog<void>(
      context: context,
      barrierDismissible: false,
      builder: (context) => AlertDialog(
        title: const Text('Hết giờ làm bài'),
        content: const Text('Đã hết giờ – bài làm đã được tự động nộp.'),
        actions: [FilledButton(onPressed: () => Navigator.pop(context), child: const Text('Xem kết quả'))],
      ),
    );
    _openResult();
  }

  void _openResult() {
    if (!mounted) return;
    Navigator.of(context).pushReplacement(MaterialPageRoute(builder: (_) => ResultScreen(attemptId: widget.attemptId)));
  }

  Future<void> _openGrid() async {
    final i = await showQuestionGrid(context, _attempt!.questions, _index);
    if (i != null) setState(() => _index = i);
  }

  @override
  Widget build(BuildContext context) {
    final attempt = _attempt;
    if (attempt == null) {
      return Scaffold(
        appBar: AppBar(),
        body: Center(child: _loadError == null ? const CircularProgressIndicator() : Text(_loadError!, style: AppText.bodyMd)),
      );
    }

    final q = attempt.questions[_index];
    final isLast = _index == attempt.questions.length - 1;
    final warn = _left.inSeconds <= 5 * 60;
    final mm = _left.inMinutes.toString().padLeft(2, '0');
    final ss = (_left.inSeconds % 60).toString().padLeft(2, '0');

    return Scaffold(
      appBar: AppBar(
        title: Text(attempt.examTitle, overflow: TextOverflow.ellipsis),
        actions: [
          Container(
            margin: const EdgeInsets.only(right: AppSpace.sm),
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
            decoration: BoxDecoration(
              color: warn ? AppColors.accentContainer : AppColors.primaryContainer,
              borderRadius: BorderRadius.circular(999),
            ),
            child: Row(children: [
              Icon(Icons.timer_outlined, size: 18, color: warn ? AppColors.onAccentContainer : AppColors.onPrimaryContainer),
              const SizedBox(width: 6),
              Text('$mm:$ss',
                  semanticsLabel: 'Còn $mm phút $ss giây',
                  style: AppText.labelLg.copyWith(color: warn ? AppColors.onAccentContainer : AppColors.onPrimaryContainer)),
            ]),
          ),
          TextButton(onPressed: _locked ? null : _confirmSubmit, child: const Text('Nộp bài')),
        ],
      ),
      body: QuestionView(
        key: ValueKey(q.questionId),
        question: q,
        passage: q.groupId == null ? null : attempt.passages[q.groupId],
        locked: _locked,
        onTapOption: _toggle,
      ),
      bottomNavigationBar: SafeArea(
        child: Container(
          padding: const EdgeInsets.symmetric(horizontal: AppSpace.page, vertical: 10),
          decoration: const BoxDecoration(
            color: AppColors.surface,
            border: Border(top: BorderSide(color: AppColors.outline)),
          ),
          child: Row(children: [
            OutlinedButton.icon(
              onPressed: _index == 0 ? null : () => setState(() => _index--),
              icon: const Icon(Icons.chevron_left),
              label: const Text('Câu trước'),
            ),
            const Spacer(),
            IconButton.outlined(
              tooltip: 'Mở danh sách câu hỏi',
              onPressed: _openGrid,
              icon: const Icon(Icons.grid_view_rounded, color: AppColors.primary),
            ),
            const Spacer(),
            FilledButton.icon(
              onPressed: isLast ? (_locked ? null : _confirmSubmit) : () => setState(() => _index++),
              icon: Icon(isLast ? Icons.send : Icons.chevron_right),
              iconAlignment: IconAlignment.end,
              label: Text(isLast ? 'Nộp bài' : 'Câu sau'),
            ),
          ]),
        ),
      ),
    );
  }
}
